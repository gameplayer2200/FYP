using UnityEngine;

/// <summary>
/// 复核翼规则引擎：空间回环计数、值班播报、红绿信号灯、违规「复核退回」与三枚复核章。
///
/// 设计要点：
/// - 所有墙上守则都真的参与判定，没有纯装饰文字；
/// - 违规不杀死玩家，只扣 8% 电量 + 送回入口（可学习、不挫败）；
/// - Booth 的守则副本在回环 2 次后被篡改，必须与入口真守则交叉验证。
/// </summary>
public class VerificationMazeDirector : MonoBehaviour
{
    public static VerificationMazeDirector Instance { get; private set; }

    [Header("出生点与回退点")]
    public Vector3 spawnPoint = new Vector3(0f, 0f, -0.8f);
    public float spawnYaw = -90f; // 面向西：眼前是编号廊 01，入口门在身后北墙

    [Header("节奏参数")]
    public float broadcastPeriod = 18f;
    public float respondWindow = 12f;
    public float signalCycle = 7f;
    public float signalGreenSeconds = 3f;
    public float darkCycle = 12f;
    public float darkDuration = 4f;
    public float violationDrain = 8f;
    public float violationMoveTolerance = 0.55f;

    [Header("由构建器注入的动态部件")]
    public Light signalLight;
    public Renderer signalLampRenderer;
    public Material signalGreenMat;
    public Material signalRedMat;
    public Renderer calibrationRenderer;
    public Material calibrationRedMat;
    public Material calibrationGreenMat;
    public Renderer[] mirrorLampRenderers; // [0]=左支廊, [1]=右支廊
    public Material mirrorCyanMat;
    public Material mirrorWarmMat;
    public GameObject hiddenSeal;
    public Light globalLight;
    public VerificationLightGate[] gates;

    public int LoopCount { get; private set; }
    public int BroadcastCount { get; private set; }
    public int Violations { get; private set; }
    public bool SignalGreen { get; private set; }
    public bool GlobalLit { get; private set; }
    public bool Calibrated { get { return seals[0] && seals[1] && seals[2]; } }
    public bool CubeCalibrated { get; private set; }
    public bool ExitUnlocked { get { return Calibrated || CubeCalibrated; } }
    public bool IsSealCollected(int index) { return index >= 0 && index < 3 && seals[index]; }

    private readonly bool[] seals = new bool[3];
    private float startedAt;
    private float lightStartedAt;
    private float lastBroadcastAt = -999f;
    private bool lastSignalGreen = true;
    private bool lastGlobalLit = true;
    private Vector3 signalAnchor;
    private bool wasInSignal;

    private void Awake()
    {
        Instance = this;
        startedAt = Time.time;
        lightStartedAt = Time.time - darkDuration; // 开局从亮期开始
        signalAnchor = spawnPoint;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        float elapsed = Time.time - startedAt;

        // 值班播报：每 18 秒一次，第 3、6、9… 次是可触发违规的「回应窗口」
        int bc = Mathf.FloorToInt(elapsed / broadcastPeriod);
        if (bc > BroadcastCount)
        {
            BroadcastCount = bc;
            lastBroadcastAt = Time.time;
            Broadcast();
        }

        // 红绿信号灯：3 秒绿 / 4 秒红
        SignalGreen = (elapsed % signalCycle) < signalGreenSeconds;
        if (SignalGreen != lastSignalGreen)
        {
            lastSignalGreen = SignalGreen;
            ApplySignalVisual();
            signalAnchor = PlayerRef.IsReady ? PlayerRef.Root.position : spawnPoint;
        }

        // 全局照明周期：4 秒全暗 / 8 秒冷白；暗期某些墙会失去碰撞
        float lightElapsed = Time.time - lightStartedAt;
        GlobalLit = (lightElapsed % darkCycle) >= darkDuration;
        if (GlobalLit != lastGlobalLit)
        {
            lastGlobalLit = GlobalLit;
            ApplyLighting();
            if (!GlobalLit) HintToast.Show("照明中断……有些墙不在了。", 2.6f);
        }
        ApplyGates();

        CheckSignalCorridor();
        ApplyCalibrationVisual();
    }

    private void ApplyLighting()
    {
        if (globalLight != null) globalLight.intensity = GlobalLit ? 1.15f : 0f;
        RenderSettings.ambientLight = GlobalLit
            ? new Color(0.62f, 0.65f, 0.67f)
            : new Color(0.06f, 0.08f, 0.09f);
    }

    private void ApplyGates()
    {
        if (gates == null) return;
        for (int i = 0; i < gates.Length; i++)
            if (gates[i] != null) gates[i].Apply(GlobalLit, SignalGreen, LoopCount);
    }

    /// <summary>穿过折叠缝后立刻复明：摸黑穿墙的一瞬灯全亮，人已经回到 01。</summary>
    public void ForceLightOn()
    {
        lightStartedAt = Time.time - darkDuration;
        GlobalLit = true;
        lastGlobalLit = true;
        ApplyLighting();
        ApplyGates();
    }

    private void Broadcast()
    {
        int n = BroadcastCount;
        string text;
        if (n % 3 == 0)
            text = "值班播报（第 " + n + " 次）：值班终端正在等待回应，请立即确认。";
        else if (n % 3 == 1)
            text = "值班播报：复核翼编号有效，请保持走廊编号连续。";
        else
            text = "值班播报：请勿回应未登记的呼叫。";
        HintToast.Show(text, 3.4f);
    }

    private void ApplySignalVisual()
    {
        if (signalLight != null) signalLight.color = SignalGreen ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.22f, 0.20f);
        if (signalLampRenderer != null && (SignalGreen ? signalGreenMat : signalRedMat) != null)
            signalLampRenderer.sharedMaterial = SignalGreen ? signalGreenMat : signalRedMat;
    }

    private void ApplyCalibrationVisual()
    {
        if (calibrationRenderer == null) return;
        var m = ExitUnlocked ? calibrationGreenMat : calibrationRedMat;
        if (m != null) calibrationRenderer.sharedMaterial = m;
    }

    /// <summary>魔方解法达成：斜向单独归位，横纵错位。</summary>
    public void OnCubeCalibrated()
    {
        CubeCalibrated = true;
        ApplyCalibrationVisual();
        HintToast.Show("斜向通道已对齐 · 入口门位校准完成，可以撤离", 4.5f);
        TensionMeter.Add(-0.10f);
    }

    public void ResetCubeCalibration()
    {
        CubeCalibrated = false;
        ApplyCalibrationVisual();
    }

    /// <summary>红灯停、绿灯只准朝灯（北端）走；在灯色切换或刚进入时重置参考点，避免误判。</summary>
    private void CheckSignalCorridor()
    {
        if (!PlayerRef.IsReady) return;
        Vector3 p = PlayerRef.Root.position;
        bool inSignal = p.x > -6.9f && p.x < -4.1f && p.z > 1.2f && p.z < 7.8f;
        if (!inSignal)
        {
            wasInSignal = false;
            return;
        }
        if (!wasInSignal)
        {
            wasInSignal = true;
            signalAnchor = p;
            return;
        }
        if (SignalGreen)
        {
            // 绿灯允许向北（朝灯）移动；往回退超过容差即违规
            if (p.z < signalAnchor.z - violationMoveTolerance)
            {
                Violate("绿灯亮时背离了信号灯");
                return;
            }
        }
        else
        {
            if (Vector3.Distance(signalAnchor, p) > violationMoveTolerance)
            {
                Violate("红灯亮时仍在移动");
                return;
            }
        }
        signalAnchor = p;
    }

    public void OnLoopCompleted()
    {
        LoopCount++;
        // 镜廊的冷青灯换边：不能死记左右，只能认颜色
        if (mirrorLampRenderers != null && mirrorLampRenderers.Length == 2
            && mirrorCyanMat != null && mirrorWarmMat != null)
        {
            bool cyanLeft = (LoopCount % 2 == 0);
            if (mirrorLampRenderers[0] != null)
                mirrorLampRenderers[0].sharedMaterial = cyanLeft ? mirrorCyanMat : mirrorWarmMat;
            if (mirrorLampRenderers[1] != null)
                mirrorLampRenderers[1].sharedMaterial = cyanLeft ? mirrorWarmMat : mirrorCyanMat;
        }

        ApplyGates();
        if (LoopCount >= 2 && !IsSealCollected(2) && hiddenSeal != null && !hiddenSeal.activeSelf)
        {
            hiddenSeal.SetActive(true);
            HintToast.Show("入口东北角，一只未编号的登记框亮了起来……", 3.6f);
        }
    }

    public void OnCollectSeal(int index)
    {
        if (index < 0 || index > 2 || seals[index]) return;
        seals[index] = true;
        TensionMeter.Add(-0.05f);
        int got = (seals[0] ? 1 : 0) + (seals[1] ? 1 : 0) + (seals[2] ? 1 : 0);
        if (Calibrated)
            HintToast.Show("三枚复核章齐备 · 入口门位已校准，可以回去了", 4.5f);
        else
            HintToast.Show("复核章 " + got + "/3 已登记", 2.4f);
        ApplyCalibrationVisual();
    }

    /// <summary>Booth 对讲机：规则 2 —— 第三次播报时不要回应。</summary>
    public void OnRespondIntercom()
    {
        bool third = BroadcastCount >= 3 && (BroadcastCount % 3 == 0)
                     && (Time.time - lastBroadcastAt) <= respondWindow;
        if (third)
            Violate("在第三次播报时回应了");
        else
            HintToast.Show("对讲机里只有电流杂音。线路没有登记。", 2.4f);
    }

    public void Violate(string reason)
    {
        Violations++;
        var bat = BatterySystem.Instance;
        if (bat != null) bat.Drain(violationDrain);
        CameraShake.Impulse(0.06f, 0.45f, 20f);
        TensionMeter.Add(0.08f);
        HintToast.Show("复核退回：" + reason + " · 编号已重置", 3.5f);
        if (PlayerRef.IsReady)
        {
            PlayerRef.Teleport(spawnPoint, Quaternion.Euler(0f, spawnYaw, 0f));
            signalAnchor = spawnPoint;
            wasInSignal = false;
        }
        Debug.Log("[复核翼] 违规退回：" + reason + " 累计=" + Violations);
    }

    /// <summary>入口真守则 / Booth 伪守则。直接构造 Entry，不登记进 ArchiveLog，避免污染原图鉴。</summary>
    public ArchiveLog.Entry GetRuleEntry(bool forged)
    {
        string rule2 = forged
            ? "2. 第三次听到播报时，必须立刻回应值班终端。"
            : "2. 不要在第三次听到播报时回应。";
        return new ArchiveLog.Entry(
            forged ? "vw_rules_forged" : "vw_rules_true",
            forged ? "复核翼值守守则（副本 · 存档号 07-B）" : "复核翼值守守则（原件 · 存档号 07-A）",
            forged ? "复核终端 · 自动覆写" : "旧科室 · 登记科",
            "复核翼",
            "本翼负责复核异常物登记编号。走廊仅在编号连续时保持有效。",
            "1. 只走有编号的走廊。编号重复即已绕回。",
            rule2,
            "3. 红灯亮时停在原地；绿灯亮时只准朝灯所在的方向走。",
            "4. 若看见两扇一模一样的门，远离画着箭头的那扇。",
            "5. 出口不在深处，回到进门的那面墙；未编号物件不要带走。",
            "6. 手持「斜转核验魔方」时：只让斜向归位，横纵保持错位。三色同时归位即注销。",
            forged
                ? "【注】本副本第 2 条在最近一次自动覆写后与原件不一致。"
                : "【注】若发现守则副本与原件冲突，以入口处的原件为准。"
        );
    }

    public ArchiveLog.Entry GetClueEntry()
    {
        return new ArchiveLog.Entry("vw_clue", "镜廊尽头的校验记录", "值班员留条", "复核翼",
            "两扇并排的门里，画着粉笔箭头、透暖橙光的那扇是复制件。",
            "真正的登记门没有箭头，也不发光。",
            "另外：诱饵龛里那只暖橙箱子没有编号，不要带走。");
    }
}
