using UnityEngine;

/// <summary>
/// 电量系统：AI 调查员没有血量，受创掉电；低电量自动关闭部分功能保命；
/// 只有在充电桩充回满电（100）才恢复全部功能。
/// 降级链：≤50 锁冲刺，≤25 锁跳跃，蹲伏不锁。0 = Death01 瘫倒，强制休眠后回任意门旁重启（电量30）。
/// </summary>
public class BatterySystem : MonoBehaviour
{
    public static BatterySystem Instance { get; private set; }
    public static event System.Action<float, bool, bool> OnBatteryChanged; // (电量, 冲刺可用, 跳跃可用)

    [Header("电量")]
    [SerializeField] private float maxBattery = 100f;
    [SerializeField] private float hitDrain = 20f;             // 每次受创掉电（数值待定，Inspector 可调）
    [SerializeField] private float restartBattery = 30f;      // 瘫倒重启时的电量
    [SerializeField] private float chargeRate = 5f;           // 充电速度/秒

    [Header("降级阈值")]
    [SerializeField] private float sprintLockThreshold = 50f; // ≤50 锁冲刺
    [SerializeField] private float jumpLockThreshold = 25f;   // ≤25 锁跳跃

    [Header("瘫倒重启")]
    [Tooltip("重启落点的参照物（实验室的任意门）。留空则原地重启。")]
    [SerializeField] private Transform restartAnchor;
    [SerializeField] private float restartDelay = 3f;
    [SerializeField] private Vector3 restartOffset = new Vector3(1.5f, 0.2f, 0f);
    [Tooltip("重生后起身动画时长（秒）。UAL2_LayToIdle ≈ 1.53s；此期间锁移动。")]
    [SerializeField] private float getUpDuration = 1.5f;

    // 环境耗电速率（电/秒）。由世界规则（如 Metro 停电）经 SetAmbientDrain 设定；
    // 实验室没有世界规则会调它，天然保持 0。
    private float ambientDrain;

    // 手电筒耗电通道（电/秒）。Flashlight 组件设定；与环境耗电独立、叠加扣减。
    private float flashlightDrain;

    // 任务提示板耗电通道（电/秒）。OrderTerminal 组件设定；同样独立叠加。
    private float terminalDrain;

    public float Battery { get; private set; }
    public float MaxBattery { get { return maxBattery; } } // 供 UI / 充电桩判定满电，避免各处硬编码 100
    public bool SprintEnabled { get { return !IsDead && Battery > sprintLockThreshold; } }
    public bool JumpEnabled { get { return !IsDead && Battery > jumpLockThreshold; } }
    public bool IsDead { get; private set; }
    public bool IsCharging { get; private set; }

    /// <summary>
    /// 重生起身中（死亡动画 → 传送 → 爬起来）。期间 PlayerMovement 锁移动输入，
    /// 否则角色会边爬起边滑走。
    /// </summary>
    public bool IsRecovering { get; private set; }

    private PlayerAnimatorProxy anim;
    private bool lastSprint, lastJump;
    private float recoverUntil;   // 起身结束时刻（Time.time 基准）
    private bool restored;        // 读档已经写回过电量：Start 不再用满电覆盖它

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        anim = GetComponentInParent<PlayerAnimatorProxy>(); if (anim == null) anim = GetComponent<PlayerAnimatorProxy>();
    }

    private void Start()
    {
        if (!restored) Battery = maxBattery;
        Notify();
    }

    /// <summary>
    /// 读档还原电量（存档分节在 Start 之前调用，所以 Start 要让路，见 restored）。
    /// 下限取瘫倒重启电量：保存那一刻要是正瘫倒，读回来至少得是能站起来的状态，不能一落地又倒。
    /// </summary>
    public void Restore(float battery)
    {
        Battery = Mathf.Clamp(battery, restartBattery, maxBattery);
        IsDead = false;
        IsRecovering = false;
        restored = true;
        Notify();
    }

    /// <summary>受创接口：怪物攻击/危险区调用。</summary>
    public void TakeHit()
    {
        if (IsDead) return;
        Battery = Mathf.Max(0f, Battery - hitDrain);
        if (anim != null) anim.PlayHit();
        Debug.Log("[Battery] 受创 -" + hitDrain + " 剩余 " + (int)Battery + " 冲刺=" + SprintEnabled + " 跳跃=" + JumpEnabled);
        if (Battery <= 0f) Die();
        else Notify();
    }

    /// <summary>
    /// 一次性按量耗电（超级跳等主动技能用）：
    /// 直接扣固定数值，不播受创动画；扣到 0 同样触发瘫倒。
    /// </summary>
    public void Drain(float amount)
    {
        if (IsDead) return;
        Battery = Mathf.Max(0f, Battery - Mathf.Max(0f, amount));
        if (Battery <= 0f) Die();
        else Notify();
    }

    private void Die()
    {
        IsDead = true;
        if (anim != null) anim.PlayDead();
        Debug.Log("[Battery] 电量归零——强制休眠");
        Invoke(nameof(Restart), restartDelay);
    }

    private void Restart()
    {
        if (restartAnchor != null)
        {
            Vector3 target = restartAnchor.position + restartOffset;
            var pm = GetComponentInParent<PlayerMovement>();
            if (pm != null) pm.TeleportTo(target);
            else PlayerRef.Teleport(target, transform.rotation);
        }
        Battery = restartBattery;
        IsDead = false;

        // 起身：Dead 状态没有任何自动出口（控制器里它是死胡同），必须显式发 GetUp trigger
        // 才能把角色从倒地姿势拉起来。播的是 UAL2_LayToIdle——死亡动画 UAL1_Death01 的逆过程
        //（根骨骼 Y：Death 0.947→0.125，LayToIdle 0.079→0.946，首尾正好接上）。
        if (anim != null) anim.PlayGetUp();
        IsRecovering = true;
        // 用 Update 计时而不是 Invoke：实测 Invoke 的延时在这里不可靠（会立刻触发）
        recoverUntil = Time.time + getUpDuration;

        Notify();
        // 瘫倒 = 撤离失败：背包侧惩罚（携带异常物减半）经 Core 钩子解耦触发；
        // 参数 = 是否真的传送回了实验室（restartAnchor 有效）——WorldStreamer 据此同步「当前世界」登记
        CollapsePenalty.Notify(restartAnchor != null);
        Debug.Log("[Battery] 重启完成，电量 " + (int)Battery + "（起身中，时长 " + getUpDuration + "s，至 t=" + recoverUntil.ToString("F2") + "）");
    }

    /// <summary>起身动画结束：放行动画出口并恢复移动。</summary>
    private void EndRecover()
    {
        IsRecovering = false;
        if (anim != null) anim.SetGetUpDone(true);   // 条件转移 GetUp → Idle
        Debug.Log("[Battery] 起身结束，恢复移动（t=" + Time.time.ToString("F2") + " until=" + recoverUntil.ToString("F2") + "）");
    }

    /// <summary>充电桩调用：true=持续充电（满电自动停止并恢复全部功能）。</summary>
    public void SetCharging(bool on)
    {
        if (IsDead) on = false;
        if (IsCharging == on) return;
        IsCharging = on;
        if (anim != null) anim.SetCharging(on); // 开关都要同步动画：取消充电也要放下手
    }

    /// <summary>世界规则调用：设置环境耗电速率（电/秒）。0 = 无环境消耗（实验室常态）。</summary>
    public void SetAmbientDrain(float ratePerSecond)
    {
        ambientDrain = Mathf.Max(0f, ratePerSecond);
    }

    /// <summary>手电筒组件调用：开灯耗电通道（电/秒），与环境耗电叠加。</summary>
    public void SetFlashlightDrain(float ratePerSecond)
    {
        flashlightDrain = Mathf.Max(0f, ratePerSecond);
    }

    /// <summary>任务提示板组件调用：开机耗电通道（电/秒），与其它通道叠加。</summary>
    public void SetTerminalDrain(float ratePerSecond)
    {
        terminalDrain = Mathf.Max(0f, ratePerSecond);
    }

    private void Update()
    {
        // 起身计时到点 → 放行动画出口 + 恢复移动
        if (IsRecovering && Time.time >= recoverUntil) EndRecover();

        // 持续耗电：停电/黑暗等世界规则 + 手电筒 + 任务提示板。充电与瘫倒期间不耗。
        float drain = ambientDrain + flashlightDrain + terminalDrain;
        if (!IsDead && !IsCharging && drain > 0f)
        {
            Battery = Mathf.Max(0f, Battery - drain * Time.deltaTime);
            if (Battery <= 0f) Die();
            else Notify();
        }

        if (IsCharging && !IsDead)
        {
            Battery = Mathf.Min(maxBattery, Battery + chargeRate * Time.deltaTime);
            Notify();
            if (Battery >= maxBattery)
            {
                if (anim != null) anim.SetCharging(false);
                IsCharging = false;
                Debug.Log("[Battery] 电量已满，全部功能恢复");
            }
        }

        // 机体供电 → 准心（唯一写入者）：镜头亮度跟着电量走，见底时掉帧
        Crosshair.SetSignal(maxBattery > 0f ? Battery / maxBattery : 0f);
    }

    private void Notify()
    {
        bool s = SprintEnabled, j = JumpEnabled;
        if (OnBatteryChanged != null) OnBatteryChanged(Battery, s, j);
        if (s != lastSprint && !s) Debug.Log("[Battery] 供电不足：已关闭 冲刺");
        if (j != lastJump && !j) Debug.Log("[Battery] 供电不足：已关闭 跳跃");
        lastSprint = s; lastJump = j;
    }

    private void OnGUI()
    {
        if (IsDead) return;

        // 左上角：机器人第一视角极简图形遥测（电池图标 + 百分比 + 冲刺/跳跃机能灯；不画长条）
        var pm = GetComponentInParent<PlayerMovement>();
        float charge = pm != null ? pm.ChargeRatio : -1f;
        bool chargingJump = charge >= 0f;

        float ratio = maxBattery > 0f ? Mathf.Clamp01(Battery / maxBattery) : 0f;
        Color c = IsCharging ? CrtTheme.Done : (ratio > 0.5f ? CrtTheme.Done : (ratio > 0.25f ? CrtTheme.Warn : CrtTheme.Danger));

        // 极低电量时呼吸脉冲
        float alpha = 1f;
        if (!IsCharging && ratio <= 0.15f)
            alpha = 0.72f + 0.28f * Mathf.PingPong(Time.unscaledTime * 1.5f, 1f);

        float x = CrtTheme.Px(22f);
        float y = CrtTheme.Px(20f);
        float w = CrtTheme.Px(138f);
        float h = CrtTheme.Px(52f);
        var panel = new Rect(x, y, w, h);
        Color cc = new Color(c.r, c.g, c.b, alpha);

        var prevColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);

        // 战术仪表：炭底 + 切角细框 + 底部一条细线（左端压状态色）
        CrtTheme.Fill(panel, new Color(CrtTheme.PanelBg.r, CrtTheme.PanelBg.g, CrtTheme.PanelBg.b, 0.74f));
        CrtTheme.Frame(panel, new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.34f), CrtTheme.Px(8f));
        float lineH = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        CrtTheme.Fill(new Rect(panel.x, panel.yMax - lineH, panel.width, lineH),
            new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.16f));
        CrtTheme.Fill(new Rect(panel.x, panel.yMax - lineH, CrtTheme.Px(24f), lineH), cc);

        // 第 1 行：手机状态栏式电池图标（圆角外壳 + 电极 + 4 格电量）+ 百分比
        float ix = x + CrtTheme.Px(12f);
        float rowY = y + CrtTheme.Px(10f);
        float batW = CrtTheme.Px(36f);
        float batH = CrtTheme.Px(15f);
        CrtTheme.DrawBatteryIcon(new Rect(ix, rowY, batW, batH), ratio, cc, IsCharging);

        float pctX = ix + batW + CrtTheme.Px(10f);
        GUI.Label(new Rect(pctX, rowY - CrtTheme.Px(4f), panel.xMax - pctX - CrtTheme.Px(10f), CrtTheme.Px(22f)),
            Mathf.CeilToInt(Battery) + "%",
            CrtTheme.Style(14, new Color(c.r, c.g, c.b, 1f), false, true, TextAnchor.MiddleRight));

        // 第 2 行：高清矢量机能图标（冲刺 / 跳跃） + 蓄力跳分格刻度（仅蓄力时亮起）
        float iconY = y + CrtTheme.Px(29f);
        float iconS = CrtTheme.Px(15f);
        Color onC = new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.92f);
        Color offC = new Color(CrtTheme.Danger.r, CrtTheme.Danger.g, CrtTheme.Danger.b, 0.45f);

        CrtTheme.DrawSprintIcon(new Rect(ix, iconY, iconS, iconS), SprintEnabled ? onC : offC);
        CrtTheme.DrawJumpIcon(new Rect(ix + iconS + CrtTheme.Px(10f), iconY, iconS, iconS), JumpEnabled ? onC : offC);

        if (chargingJump)
        {
            // 长条改成 5 段小格：和电池图标同一套"分格 = 能量"的语言
            const int cells = 5;
            float bx = ix + iconS * 2f + CrtTheme.Px(22f);
            float bw = panel.xMax - bx - CrtTheme.Px(12f);
            float gap = CrtTheme.Px(3f);
            float cw = (bw - gap * (cells - 1)) / cells;
            int lit = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(charge) * cells), 0, cells);
            var cJump = charge >= 0.999f ? CrtTheme.Done : CrtTheme.Warn;
            for (int i = 0; i < cells; i++)
            {
                var cell = new Rect(Mathf.Round(bx + i * (cw + gap)), Mathf.Round(iconY + CrtTheme.Px(5f)),
                    Mathf.Round(cw), CrtTheme.Px(4f));
                CrtTheme.Fill(cell, i < lit
                    ? new Color(cJump.r, cJump.g, cJump.b, alpha)
                    : new Color(1f, 1f, 1f, 0.10f * alpha));
            }
        }

        GUI.color = prevColor;
    }
}
