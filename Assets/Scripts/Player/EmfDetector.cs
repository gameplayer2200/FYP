using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 探索道具·探测器：把异常「扫」出来。
///
/// 它驱动 FYP/ScanMatrix 那套全局量（_Global_Transition_value / _Global_Effect_center），
/// 球面波从玩家身上向外推，把挂了 <see cref="ScanTarget"/> 的物体显形。
/// 那个着色器是「显现」型——波没扫到就完全透明，所以异常物平时是看不见的，必须靠它找。
///
/// 两档（选中探测器格后按 F）：
///   · 短按 —— 近距脉冲：半径小、快、省电，找手边的异常物；
///   · 长按 —— 深度扫描：半径大、慢、费电，波前更宽、残留更久。
///
/// 一次扫描会产生两路视觉，波前严格同步（共用同一组全局量）：
///   · 物体显形 —— 本组件把 ScanTarget 的材质换成 FYP/ScanMatrix；
///   · 场地扫过 —— <see cref="ScanWaveOverlay"/> 叠一层全屏数字波，
///     让地板、墙面、天花板本身被字符雨扫过去（不换材质，单纯叠画面）。
///
/// F 是全项目统一的"使用道具"键：滚轮选中哪一格，F 就归哪一格
/// （见 PlayerGear.SelectedGearKey——选中格里是哪件道具就归哪件）。
/// </summary>
[DisallowMultipleComponent]
public partial class EmfDetector : MonoBehaviour
{
    [Header("按键")]
    [SerializeField] private KeyCode scanKey = KeyCode.F;
    [Tooltip("按住超过这个秒数算深度扫描；更短则松手时触发近距脉冲")]
    [SerializeField] private float holdThreshold = 0.6f;

    [Header("近距脉冲（短按）—— 找手边的异常物")]
    [SerializeField] private float shortRadius = 12f;
    [SerializeField] private float shortExpand = 0.85f;
    [SerializeField] private float shortHold = 0.45f;
    [SerializeField] private float shortRetract = 1.2f;
    [Tooltip("一次近距脉冲的耗电")]
    [SerializeField] private float shortDrain = 3f;

    [Header("深度扫描（长按）—— 整间屋子显形")]
    [SerializeField] private float longRadius = 30f;
    [SerializeField] private float longExpand = 2f;
    [SerializeField] private float longHold = 0.9f;
    [SerializeField] private float longRetract = 2.2f;
    [Tooltip("一次深度扫描的耗电")]
    [SerializeField] private float longDrain = 8f;
    [Tooltip("机体改装「回波腔」的扫描耗电倍率")]
    [SerializeField] private float echoChamberDrainScale = 0.6f;
    [Tooltip("深度扫描时额外扫的环境宿主（留空 = 只扫 ScanTarget 标记的物体）。\n它的渲染器只在扫描期间换成显隐材质，收回阶段还原")]
    [SerializeField] private Transform envRoot;
    [Tooltip("环境换材的渲染器上限，防止大场景一次换几千个")]
    [SerializeField] private int envMaxRenderers = 600;
    [Tooltip("另一个可选目标宿主：它的所有渲染器也算扫描目标（演示/临时用，正式内容请挂 ScanTarget）")]
    [SerializeField] private Transform targetRoot;

    [Header("场地数字波")]
    [Tooltip("扫描时把周围场地（墙/地/天花板）数字化扫过去。关掉只保留物体显形")]
    [SerializeField] private bool waveOverlay = true;
    [Tooltip("波前厚度倍率：短按窄、深扫宽，好区分两档")]
    [SerializeField] private float waveBandShort = 0.8f;
    [SerializeField] private float waveBandLong = 1.8f;

    [Header("素材（留空则从 Resources/Scan 自动加载）")]
    [SerializeField] private ComputeShader whiteNoiseGenerator;
    [SerializeField] private Texture fontTexture;
    [SerializeField] private string shaderName = "FYP/ScanMatrix";

    [Header("观感")]
    [Tooltip("显形亮度")]
    [SerializeField] private float intensity = 1.1f;
    [Tooltip("波前的软边宽度（米）")]
    [SerializeField] private float edgeSoftness = 1.5f;
    [SerializeField] private bool colored;
    [SerializeField] private bool showDebugOsd;

    private const int NoiseSize = 512;

    private Material scanMaterial;
    private RenderTexture whiteNoise;
    private Shader scanShader;

    private enum Phase { Idle, Expand, Hold, Retract }
    private Phase phase = Phase.Idle;
    private float phaseTimer;
    private float activeMaxRadius = 12f;

    /// <summary>最近一次扫描的半径（描边据此只高亮范围内的目标）。</summary>
    public static float CurrentScanRadius { get; private set; } = 12f;
    private float activeExpand = 0.85f;
    private float activeHold = 0.45f;
    private float activeRetract = 1.2f;
    private bool deepScan;

    private bool pressing;
    private bool longFired;
    private float pressTime;

    // 目标物体：记下原材质，销毁/禁用时还原，避免离场后世界一直隐形
    private readonly List<Renderer> targetSwapped = new List<Renderer>();
    private readonly List<Material[]> targetOriginals = new List<Material[]>();

    // 环境临时换材（只在深度扫描期间存在）
    private readonly List<Renderer> envSwapped = new List<Renderer>();
    private readonly List<Material[]> envOriginals = new List<Material[]>();

    // 场地数字波（全屏叠加，挂在玩家相机上）
    private ScanWaveOverlay overlay;
    private ScanHighlighter highlighter;
    private float activeBandScale = 1f;

    // ─────────────────────────────────────────────────────────────
    // 生命周期
    // ─────────────────────────────────────────────────────────────

    private void OnEnable()
    {
        // 组件可能在域重载后才被启用（双玩家守卫会整组禁用玩家）：素材与目标都要重建
        if (scanMaterial == null) return;
        CollectTargets();
    }

    private void Start()
    {
        if (!ResolveAssets()) { enabled = false; return; }
        BuildWhiteNoise();
        BuildMaterial();
        CollectTargets();
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyGlobals();
        EnsureOverlay();
    }

    /// <summary>
    /// 把场地数字波挂到玩家相机上。挂在相机而不是本物体：
    /// OnRenderImage 只有相机上的组件才会被调用。
    /// 找不到相机或着色器不支持时静默降级，物体显形那一路照常工作。
    ///
    /// 玩家可能在探测器之后才加载（异世界是 Additive 装载的），所以这里不记忆"试过了"，
    /// 每帧被 Update 调一次，等 PlayerRef.Camera 就绪即挂载；真失败才关掉开关不再重试。
    /// </summary>
    private void EnsureOverlay()
    {
        if (!waveOverlay || overlay != null) return;

        var cam = PlayerRef.Camera;
        if (cam == null) return;

        overlay = cam.GetComponent<ScanWaveOverlay>();
        if (overlay == null) overlay = cam.gameObject.AddComponent<ScanWaveOverlay>();
        if (overlay == null) return;

        if (!overlay.Setup())
        {
            Destroy(overlay);
            overlay = null;
            waveOverlay = false;   // 素材缺失或着色器不支持：别再每帧试了
        }
    }

    /// <summary>
    /// 扫描描边（互动点/敌人/物品）挂到相机上。与场地数字波同一位置、同一挂载时机。
    /// 描边只读全局量、不碰 ScanTarget 那一路，所以缺素材也不影响显形。
    /// </summary>
    private void EnsureHighlighter()
    {
        if (highlighter != null) return;

        // 挂到主相机。不能只认 PlayerRef.Camera：工厂场景里它可能为 null
        // （7 个相机全 Untagged，玩家相机也没打 MainCamera 标签），
        // 只等它会让描边永远挂不上。这里按可靠性依次退让。
        Camera cam = PlayerRef.Camera;
        if (cam == null) cam = Camera.main;
        if (cam == null)
        {
            var cs = UnityEngine.Object.FindObjectsOfType<Camera>(true);
            for (int i = 0; i < cs.Length; i++)
                if (cs[i] != null && cs[i].isActiveAndEnabled) { cam = cs[i]; break; }
        }
        if (cam == null) return;

        highlighter = cam.GetComponent<ScanHighlighter>();
        if (highlighter == null) highlighter = cam.gameObject.AddComponent<ScanHighlighter>();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 世界是 Additive 加载的：新世界里的 ScanTarget 要当场接管
        CollectTargets();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        EndEnvSwap();
        RestoreTargets();
        if (whiteNoise != null) { whiteNoise.Release(); Destroy(whiteNoise); whiteNoise = null; }
        if (scanMaterial != null) { Destroy(scanMaterial); scanMaterial = null; }
        if (overlay != null) overlay.Clear();
        // 本组件不在了，别让全局量继续把东西按在透明状态
        Shader.SetGlobalFloat("_Global_Transition_value", 1f);
        Shader.SetGlobalFloat("_Global_Highlight_Value", 0f);
    }

    private void OnDisable()
    {
        phase = Phase.Idle;
        phaseTimer = 0f;
        pressing = false;
        longFired = false;
        EndEnvSwap();
        RestoreTargets();
        if (overlay != null) overlay.Clear();
        Shader.SetGlobalFloat("_Global_Transition_value", 1f);
        Shader.SetGlobalFloat("_Global_Highlight_Value", 0f);
    }

    // ─────────────────────────────────────────────────────────────
    // 输入与状态机
    // ─────────────────────────────────────────────────────────────

    private void Update()
    {
        HandleInput();
        if (phase != Phase.Idle)
        {
            AdvancePhase();
            FeedNoise();
        }
        EnsureOverlay();   // 玩家可能在探测器之后才加载（Additive 世界），相机就绪后再挂
        EnsureHighlighter();
        ApplyGlobals();
    }

    private void HandleInput()
    {
        // 暂停：连同按住状态一起清掉，免得继续游戏的那一帧把没按完的扫描补发出去
        if (GamePause.Paused) { pressing = false; longFired = false; return; }

        // F 是共用键：只有当前选中格是探测器时才归它用，
        // 否则按下 F 是手电筒的事，这里必须完全不响应（连状态一起清掉）。
        if (PlayerGear.SelectedGearKey != PlayerGear.ItemKeyEmfDetector)
        {
            pressing = false;
            longFired = false;
            return;
        }

        if (Input.GetKeyDown(scanKey))
        {
            pressing = true;
            longFired = false;
            pressTime = Time.time;
        }

        if (!pressing) return;

        if (!longFired && Input.GetKey(scanKey) && Time.time - pressTime >= holdThreshold)
        {
            longFired = true;
            StartScan(true);
        }

        if (Input.GetKeyUp(scanKey))
        {
            if (!longFired) StartScan(false);
            pressing = false;
            longFired = false;
        }
    }

    private void AdvancePhase()
    {
        phaseTimer += Time.deltaTime;
        switch (phase)
        {
            case Phase.Expand:
                if (phaseTimer >= activeExpand) { phase = Phase.Hold; phaseTimer = 0f; }
                break;
            case Phase.Hold:
                if (phaseTimer >= activeHold) { phase = Phase.Retract; phaseTimer = 0f; EndEnvSwap(); }
                break;
            case Phase.Retract:
                if (phaseTimer >= activeRetract) { phase = Phase.Idle; phaseTimer = 0f; }
                break;
        }
    }

    /// <summary>这两档要能被别处调用（剧情脚本 / 电闸联动），所以做成 public。</summary>
    public void StartScan(bool deep)
    {
        if (phase != Phase.Idle) return;
        if (scanMaterial == null) return;

        // 电子幽灵 R3 吸取期间：探测器无法发起扫描（核心惩罚）
        if (Afterimage07State.PowerDisabled)
        {
            HintToast.Show(Afterimage07State.DisabledHint);
            return;
        }

        // 读「此刻在身上」而不是「拿到过」：丢下探测器后不能还能扫描
        if (!PlayerGear.IsHeld(PlayerGear.ItemKeyEmfDetector))
        {
            HintToast.Show("没有探测器——实验室出发前记得带上");
            return;
        }

        var battery = BatterySystem.Instance;
        if (battery == null || battery.IsDead)
        {
            HintToast.Show("电量耗尽——探测器开不了机");
            return;
        }

        deepScan = deep;
        activeMaxRadius = deep ? longRadius : shortRadius;
        CurrentScanRadius = activeMaxRadius;   // 描边只认这次扫描的实际半径
        activeExpand = deep ? longExpand : shortExpand;
        activeHold = deep ? longHold : shortHold;
        activeRetract = deep ? longRetract : shortRetract;
        activeBandScale = deep ? waveBandLong : waveBandShort;

        scanMaterial.SetFloat("_Scan_Radius_Scale", activeMaxRadius);
        scanMaterial.SetFloat("_Scan_Softness", edgeSoftness);
        scanMaterial.SetFloat("_Scan_Intensity", intensity);

        float scanDrain = deep ? longDrain : shortDrain;
        if (PlayerGear.HasEchoChamber) scanDrain *= Mathf.Clamp(echoChamberDrainScale, 0f, 1f);
        battery.Drain(scanDrain);

        // 扫描波发出的一瞬间广播（2026-12-16 第 2 批）：波里的异常物自动上传图鉴（ScanPulse → SpecimenPickup）
        ScanPulse.Pulse(ResolveOrigin(), activeMaxRadius);

        if (deep && envRoot != null) BeginEnvSwap();

        phase = Phase.Expand;
        phaseTimer = 0f;
        HintToast.Show(deep ? "深扫 · 整间屋子的线路醒了过来" : "脉冲 · 手边有什么闪了一下");
    }

    private void FeedNoise()
    {
        if (whiteNoiseGenerator == null || whiteNoise == null) return;
        whiteNoiseGenerator.SetInt("_session_rand_seed", Mathf.CeilToInt(Time.time * 6f));
        whiteNoiseGenerator.SetTexture(0, "_white_noise", whiteNoise);
        whiteNoiseGenerator.Dispatch(0, NoiseSize / 8, NoiseSize / 8, 1);
    }

    // ─────────────────────────────────────────────────────────────
    // 全局量
    // ─────────────────────────────────────────────────────────────

    private Vector3 ResolveOrigin()
    {
        if (PlayerRef.Camera != null) return PlayerRef.Camera.transform.position;
        if (PlayerRef.Root != null) return PlayerRef.Root.position;
        return transform.position;
    }

    private void ApplyGlobals()
    {
        float fraction;
        switch (phase)
        {
            case Phase.Expand:
                fraction = activeExpand > 0.0001f ? Mathf.Clamp01(phaseTimer / activeExpand) : 1f;
                break;
            case Phase.Hold:
                fraction = 1f;
                break;
            case Phase.Retract:
                fraction = activeRetract > 0.0001f ? 1f - Mathf.Clamp01(phaseTimer / activeRetract) : 0f;
                break;
            default:
                fraction = 0f;   // 待机＝波半径 0：挂了 ScanTarget 的物体是隐形的，得扫才现
                break;
        }

        // 场地数字波：和物体显形用同一个 fraction 换算半径，两路波前严格重合。
        // 半径归零时 Push 会自己关掉后处理，待机没有额外开销。
        if (overlay != null) overlay.Push(ResolveOrigin(), fraction * activeMaxRadius, activeBandScale);

        if (scanMaterial == null) return;

        Shader.SetGlobalFloat("_Global_Transition_value", fraction);
        Shader.SetGlobalVector("_Global_Effect_center", ResolveOrigin());
        // 描边专用：收回阶段结束后必须是 0，否则高亮会一直挂着。
        // 不能用 _Global_Transition_value 代替——那个量在 OnDisable/OnDestroy
        // 被有意压成 1（防止显形物永久隐形），描边读它会一直亮。
        Shader.SetGlobalFloat("_Global_Highlight_Value", phase == Phase.Idle ? 0f : fraction);
        Shader.SetGlobalTexture("global_font_texture", fontTexture);
        Shader.SetGlobalTexture("global_white_noise", whiteNoise);
        Shader.SetGlobalInt("global_colored", colored ? 1 : 0);
    }
}
