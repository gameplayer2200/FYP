using UnityEngine;

/// <summary>
/// 电量系统：AI 调查员没有血量，受创掉电；低电量自动关闭部分功能保命；
/// 只有在充电桩充回满电（100）才恢复全部功能。
/// 降级链：≤50 锁冲刺，≤25 锁跳跃，蹲伏不锁。0 = Death01 瘫倒，强制休眠后回实验室休眠舱重启（电量30）。
/// </summary>
public class BatterySystem : MonoBehaviour
{
    public static BatterySystem Instance { get; private set; }
    public static event System.Action<float, bool, bool> OnBatteryChanged; // (电量, 冲刺可用, 跳跃可用)

    [Header("电量")]
    [SerializeField] private float maxBattery = 100f;
    [Tooltip("机体改装「备用电芯」提供的额外上限")]
    [SerializeField] private float reserveCellBonus = 25f;
    [SerializeField] private float hitDrain = 20f;             // 每次受创掉电（数值待定，Inspector 可调）
    [SerializeField] private float restartBattery = 30f;      // 瘫倒重启时的电量
    [SerializeField] private float chargeRate = 5f;           // 充电速度/秒
    [Tooltip("消耗一枚应急电芯后立即回的电量（回收商店可重复购买）")]
    [SerializeField] private float spareCellCharge = 45f;

    [Header("降级阈值")]
    [SerializeField] private float sprintLockThreshold = 50f; // ≤50 锁冲刺
    [SerializeField] private float jumpLockThreshold = 25f;   // ≤25 锁跳跃

    [Header("瘫倒重启")]
    [Tooltip("重启落点的参照物（实验室休眠舱内的出生锚点）。留空则原地重启。")]
    [SerializeField] private Transform restartAnchor;
    [SerializeField] private float restartDelay = 3f;
    [SerializeField] private Vector3 restartOffset = Vector3.zero;
    [Tooltip("重启后镜头俯仰（度，正值=低头），与休眠舱开局视角一致")]
    [SerializeField] private float restartPitch = 12f;
    [Tooltip("重生后起身动画时长（秒）。UAL2_LayToIdle ≈ 1.53s；此期间锁移动。")]
    [SerializeField] private float getUpDuration = 1.5f;

    // 环境耗电速率（电/秒）。由世界规则（如 Metro 停电）经 SetAmbientDrain 设定；
    // 实验室没有世界规则会调它，天然保持 0。
    private float ambientDrain;

    // 手电筒耗电通道（电/秒）。Flashlight 组件设定；与环境耗电独立、叠加扣减。
    private float flashlightDrain;

    // 扫描器耗电通道（电/秒）。EmfDetector 开机时设定；与环境/手电独立、叠加扣减。
    private float scannerDrain;


    // 异常吸取通道（电/秒）。电子幽灵 AFTERIMAGE-07 经 SetAnomalyDrain 设定；
    // 与环境/手电/终端三条通道独立叠加，不覆盖既有耗电语义（规格 §3.3 / §8）。
    private float anomalyDrain;

    // Boss 逼近通道（电/秒）。PrisonSlender 按距离设定：锁定时越近越高；
    // 与其它通道独立叠加，离开 / 消散 / 被永久驱散时由 Boss 置 0。
    private float pursuerDrain;

    public float Battery { get; private set; }
    public float MaxBattery
    {
        get { return maxBattery + (PlayerGear.HasReserveCell ? Mathf.Max(0f, reserveCellBonus) : 0f); }
    } // 供 UI / 充电桩判定满电，避免各处硬编码 100
    public bool SprintEnabled { get { return !IsDead && Battery > sprintLockThreshold; } }
    public bool JumpEnabled { get { return !IsDead && Battery > jumpLockThreshold; } }
    public bool IsDead { get; private set; }
    public bool IsCharging { get; private set; }
    // “平面相位”统一闸门：由异常魔方按持有者登记，仅在真实伤害/耗电入口拦截，不在这里回充电量。
    private static readonly System.Collections.Generic.HashSet<int> dimensionalPhaseOwners = new System.Collections.Generic.HashSet<int>();
    public static bool IsDimensionalPhaseActive { get { return dimensionalPhaseOwners.Count > 0; } }
    public static int DimensionalPhaseOwnerCount { get { return dimensionalPhaseOwners.Count; } }
    public static int PhaseBlockedHits { get; private set; }
    public static int PhaseBlockedDrains { get; private set; }
    public static void EnterDimensionalPhase(int ownerId) { dimensionalPhaseOwners.Add(ownerId); }
    public static void ExitDimensionalPhase(int ownerId) { dimensionalPhaseOwners.Remove(ownerId); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetDimensionalPhaseGate() { dimensionalPhaseOwners.Clear(); PhaseBlockedHits = 0; PhaseBlockedDrains = 0; }

    /// <summary>
    /// 重生起身中（死亡动画 → 传送 → 爬起来）。期间 PlayerMovement 锁移动输入，
    /// 否则角色会边爬起边滑走。
    /// </summary>
    public bool IsRecovering { get; private set; }

    private PlayerAnimatorProxy anim;
    private bool lastSprint, lastJump;
    private float recoverUntil;   // 起身结束时刻（Time.time 基准）
    private bool restored;        // 读档已经写回过电量：Start 不再用满电覆盖它
    private float appliedMaxBattery = -1f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        anim = GetComponentInParent<PlayerAnimatorProxy>(); if (anim == null) anim = GetComponent<PlayerAnimatorProxy>();
    }

    private void Start()
    {
        bool wasRestored = restored;
        appliedMaxBattery = MaxBattery;
        if (!wasRestored) Battery = appliedMaxBattery;
        else Battery = Mathf.Min(Battery, appliedMaxBattery);
        restored = false;   // 之后的容量变化都代表玩家刚装上新电芯，要即时并入当前电量
        Notify();
    }

    /// <summary>
    /// 读档还原电量（存档分节在 Start 之前调用，所以 Start 要让路，见 restored）。
    /// 下限取瘫倒重启电量：保存那一刻要是正瘫倒，读回来至少得是能站起来的状态，不能一落地又倒。
    /// </summary>
    public void Restore(float battery)
    {
        // 这里只按机体的绝对上限收口（基础 + 备用电芯）；真正的当前上限要等 GearComponents.Sync
        // 在所有存档分节还原后对齐，免得两节的遍历顺序决定这份存档能不能保住扩容后的电量。
        float absoluteMax = maxBattery + Mathf.Max(0f, reserveCellBonus);
        Battery = Mathf.Clamp(battery, restartBattery, absoluteMax);
        IsDead = false;
        IsRecovering = false;
        restored = true;
        Notify();
    }

    /// <summary>受创接口：怪物攻击/危险区调用。</summary>
    public void TakeHit()
    {
        if (IsDead) return;
        if (IsDimensionalPhaseActive) { PhaseBlockedHits++; return; }
        Battery = Mathf.Max(0f, Battery - hitDrain);
        if (anim != null) anim.PlayHit();
        Debug.Log("[Battery] 受创 -" + hitDrain + " 剩余 " + (int)Battery + " 冲刺=" + SprintEnabled + " 跳跃=" + JumpEnabled);
        if (Battery <= 0f) Die();
        else Notify();
    }

    /// <summary>
    /// 一次性按量耗电（主动技能 / 奖励惩罚等用）：
    /// 直接扣固定数值，不播受创动画；扣到 0 同样触发瘫倒。
    /// </summary>
    public void Drain(float amount)
    {
        if (IsDead) return;
        if (IsDimensionalPhaseActive) { if (amount > 0f) PhaseBlockedDrains++; return; }
        Battery = Mathf.Max(0f, Battery - Mathf.Max(0f, amount));
        if (Battery <= 0f) Die();
        else Notify();
    }

    /// <summary>一次性补充电量（不播充电桩动画，用于应急补电 / 奖励回复）。</summary>
    public void Recharge(float amount)
    {
        if (IsDead || amount <= 0f) return;
        Battery = Mathf.Min(maxBattery, Battery + amount);
        Notify();
    }

    private void Die()
    {
        // 应急电芯：电量归零时自动顶上——消耗一枚、不瘫倒、不回实验室，直接回到能行动的电量。
        if (PlayerGear.TryConsumeSpareCell())
        {
            Battery = Mathf.Min(MaxBattery, Mathf.Max(1f, spareCellCharge));
            if (anim != null) anim.PlayHit();
            HintToast.Show("应急电芯接管供电 · 电量回 " + Mathf.CeilToInt(Battery) + "%（剩 " + PlayerGear.SpareCells + " 枚）", 3f);
            Debug.Log("[Battery] 应急电芯接管供电，当前电量 " + (int)Battery + "，余量 " + PlayerGear.SpareCells + " 枚");
            Notify();
            return;
        }
        IsDead = true;
        if (anim != null) anim.PlayDead();
        Debug.Log("[Battery] 电量归零——强制休眠");
        Invoke(nameof(Restart), restartDelay);
    }

    /// <summary>
    /// 找实验室休眠舱的重生锚点。正常从实验室出发时 restartAnchor 已在身上；
    /// 若当前是世界场景里的玩家（锚点为空），就到常驻的 SpecimenLab 场景里借实验室玩家的锚点，
    /// 保证任何世界里瘫倒都回到休眠舱重启，而不是原地复活。
    /// </summary>
    private Transform ResolveRestartAnchor()
    {
        if (restartAnchor != null) return restartAnchor;
        var lab = UnityEngine.SceneManagement.SceneManager.GetSceneByName("SpecimenLab");
        if (lab.IsValid() && lab.isLoaded)
        {
            foreach (var root in lab.GetRootGameObjects())
            {
                foreach (var other in root.GetComponentsInChildren<BatterySystem>(true))
                {
                    if (other != null && other != this && other.restartAnchor != null)
                        return other.restartAnchor;
                }
            }
        }
        return null;
    }

    private void Restart()
    {
        Vector3 collapsePoint = transform.position;   // 倒地位置（瘫倒后随身物掉这儿，2026-12-16 第 2 批）
        Transform anchor = ResolveRestartAnchor();
        if (anchor != null)
        {
            Vector3 target = anchor.position + anchor.TransformDirection(restartOffset);
            Quaternion rot = Quaternion.Euler(0f, anchor.eulerAngles.y, 0f);
            var pm = GetComponentInParent<PlayerMovement>();
            if (pm != null)
            {
                pm.TeleportTo(target, rot);
                pm.SetLook(anchor.eulerAngles.y, restartPitch);
            }
            else PlayerRef.Teleport(target, rot);
            // 场景侧（休眠舱舱盖）据此把状态复位到与开局一致
            RestartHooks.NotifyTeleport(anchor);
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
        CollapsePenalty.Notify(anchor != null, collapsePoint);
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

    /// <summary>扫描器组件调用：开机读数耗电通道（电/秒），与环境 / 手电耗电叠加。</summary>
    public void SetScannerDrain(float ratePerSecond)
    {
        scannerDrain = Mathf.Max(0f, ratePerSecond);
    }

    /// <summary>异常吸取通道（电/秒）：电子幽灵在吸取半径内时设定，离开或消失时置 0。</summary>
    public void SetAnomalyDrain(float ratePerSecond)
    {
        anomalyDrain = Mathf.Max(0f, ratePerSecond);
    }

    /// <summary>Boss 逼近通道（电/秒）：离玩家越近值越大，锁定结束后由 Boss 置 0。</summary>
    public void SetPursuerDrain(float ratePerSecond)
    {
        pursuerDrain = Mathf.Max(0f, ratePerSecond);
    }

    private void Update()
    {
        SyncMaxBattery();

        // 起身计时到点 → 放行动画出口 + 恢复移动
        if (IsRecovering && Time.time >= recoverUntil) EndRecover();

        // 持续耗电：停电/黑暗等世界规则 + 手电筒 + 扫描器 + 电子幽灵吸取 + Boss 逼近吸取。充电与瘫倒期间不耗。
        float drain = ambientDrain + flashlightDrain + scannerDrain + anomalyDrain + pursuerDrain;
        if (!IsDead && !IsCharging && drain > 0f && !IsDimensionalPhaseActive)
        {
            Battery = Mathf.Max(0f, Battery - drain * Time.deltaTime);
            if (Battery <= 0f) Die();
            else Notify();
        }

        if (IsCharging && !IsDead)
        {
            float cap = MaxBattery;
            Battery = Mathf.Min(cap, Battery + chargeRate * Time.deltaTime);
            Notify();
            if (Battery >= cap)
            {
                if (anim != null) anim.SetCharging(false);
                IsCharging = false;
                Debug.Log("[Battery] 电量已满，全部功能恢复");
            }
        }

        // 机体供电 → 准心（唯一写入者）：镜头亮度跟着电量走，见底时掉帧
        float max = MaxBattery;
        Crosshair.SetSignal(max > 0f ? Battery / max : 0f);
    }

    /// <summary>
    /// 上限变了就把差额并进当前电量：买到「备用电芯」当场多一格可用电，
    /// 读档时 Core 与 Player 分节的还原顺序也不会把多出来的容量吞掉。
    /// </summary>
    private void SyncMaxBattery()
    {
        float cap = MaxBattery;
        if (appliedMaxBattery < 0f)
        {
            appliedMaxBattery = cap;
            if (restored) Battery = Mathf.Clamp(Battery, 0f, cap);
            return;
        }
        float delta = cap - appliedMaxBattery;
        if (Mathf.Abs(delta) <= 0.001f) return;
        appliedMaxBattery = cap;
        if (!IsDead)
        {
            Battery = restored
                ? Mathf.Clamp(Battery, 0f, cap)
                : Mathf.Clamp(Battery + delta, 0f, cap);
            Notify();
        }
        else
        {
            Battery = Mathf.Min(Battery, cap);
        }
    }

    /// <summary>读档 / 商店装配后立即对齐当前上限；即使本帧还没进 Update 也能读到正确电量。</summary>
    public void SyncUpgradeState() { SyncMaxBattery(); }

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

        // 左上角：能源舱——电池图标 + 紧挨着的百分比 + 冲刺 / 跳跃机能灯（不画长条、不画蓄力格）。
        // 常态完全静止：没有任何常驻动画，视线只在需要读数时才回到这里。
        float max = MaxBattery;
        float ratio = max > 0f ? Mathf.Clamp01(Battery / max) : 0f;
        Color c = IsCharging ? CrtTheme.Done : (ratio > 0.5f ? CrtTheme.Done : (ratio > 0.25f ? CrtTheme.Warn : CrtTheme.Danger));

        float x = CrtTheme.Px(22f);
        float y = CrtTheme.Px(20f);
        float w = CrtTheme.Px(112f);
        float h = CrtTheme.Px(52f);
        var panel = new Rect(x, y, w, h);
        Color cc = new Color(c.r, c.g, c.b, 1f);

        // 装甲底板（有板厚）+ 铆钉 + 双线切角框 + 底部状态线（左端压状态色）
        CrtChassis.Plate(panel, CrtTheme.Px(8f), 0.88f);
        CrtTheme.Frame(panel, new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.50f), CrtTheme.Px(8f));
        CrtChassis.Rivets(panel, CrtTheme.Px(5f), new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 1f));
        float lineH = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        CrtTheme.Fill(new Rect(panel.x, panel.yMax - lineH, panel.width, lineH),
            new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.16f));
        CrtTheme.Fill(new Rect(panel.x, panel.yMax - lineH, CrtTheme.Px(24f), lineH), cc);

        // 第 1 行：电池图标 + 百分比（紧贴图标右侧，不再拉到面板右端）
        float ix = x + CrtTheme.Px(12f);
        float rowY = y + CrtTheme.Px(10f);
        float batW = CrtTheme.Px(36f);
        float batH = CrtTheme.Px(15f);
        CrtTheme.DrawBatteryIcon(new Rect(ix, rowY, batW, batH), ratio, cc, IsCharging);

        float pctX = ix + batW + CrtTheme.Px(7f);
        GUI.Label(new Rect(pctX, rowY - CrtTheme.Px(4f), panel.xMax - pctX - CrtTheme.Px(8f), CrtTheme.Px(22f)),
            Mathf.CeilToInt(Battery) + "%",
            CrtTheme.Style(14, c, false, true, TextAnchor.MiddleLeft));

        // 第 2 行：冲刺 / 跳跃机能灯（亮 = 可用，暗红 = 已被降级锁掉）
        float iconY = y + CrtTheme.Px(29f);
        float iconS = CrtTheme.Px(15f);
        Color onC = new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.92f);
        Color offC = new Color(CrtTheme.Danger.r, CrtTheme.Danger.g, CrtTheme.Danger.b, 0.45f);

        CrtTheme.DrawSprintIcon(new Rect(ix, iconY, iconS, iconS), SprintEnabled ? onC : offC);
        CrtTheme.DrawJumpIcon(new Rect(ix + iconS + CrtTheme.Px(10f), iconY, iconS, iconS), JumpEnabled ? onC : offC);
    }
}
