using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 跨班继电器（工厂谜题件，挂在两侧厂房的 PowerBox 配电箱上）：
/// **只能在自己这一班合闸，但给的是对面那一班的机器供电**——合闸后状态跨班保留。
///
/// 为什么要有它：原来的三台机器只要人在场就能推闸，换班只是"跑过去"。加了继电器之后，
/// 每台机器都要求"另一班先送电"：白班的机器要先去夜班合闸，夜班深区的送料机要先去
/// 白班合闸。换班从赶路变成安排先后顺序（用户 2026-12-10 选的「跨相位机关链」）。
///
/// 与 MachinePowerSwitch 的对接：按 <see cref="relayId"/> 与机器编号一一对应，
/// 机器在 Interact 时查 <see cref="IsPowered"/>，没有硬引用，场景里只摆组件即可。
/// </summary>
public class ShiftRelay : MonoBehaviour, IInteractable
{
    [Tooltip("供电目标：与 MachinePowerSwitch.machineId 一一对应（0/1=白班，2=夜班深区）")]
    [SerializeField] private int relayId;

    [Tooltip("这个继电器属于哪一班（只能在该班醒着时合闸）")]
    [SerializeField] private FactoryShift.Phase world = FactoryShift.Phase.Day;

    [Tooltip("交互距离（米）")]
    [SerializeField] private float interactionRange = 2.2f;

    [Header("交互方式（避免全是单按 E）")]
    [Tooltip("Instant=按一下；Hold=按住 E 蓄力；Mash=连按 E 蓄能（会缓慢回落）")]
    [SerializeField] private Mode mode = Mode.Instant;
    [Tooltip("Hold 模式需要按住多少秒")]
    [SerializeField] private float holdSeconds = 2.4f;
    [Tooltip("Mash 模式需要累计多少次（每次按 E +1，每秒回落这么多）")]
    [SerializeField] private float mashTarget = 6f;
    [SerializeField] private float mashDecayPerSecond = 2.2f;
    [Tooltip("Turn 模式：目标绿区中心（0~1）与半宽；滚轮每格转动量")]
    [SerializeField] private float turnZoneCenter = 0.68f;
    [SerializeField] private float turnZoneHalf = 0.07f;
    [SerializeField] private float turnStep = 0.05f;

    private enum Mode { Instant, Hold, Mash, Turn }

    /// <summary>是否已合闸（跨班保留；本组件在场景常驻对象上，不随换班重建）。</summary>
    public bool Powered { get; private set; }

    private bool holding;
    private float holdProgress;
    private float mashProgress;
    private bool turning;
    private float turnAngle;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }

    private static readonly Dictionary<int, ShiftRelay> registry = new Dictionary<int, ShiftRelay>();

    private Light glow;
    private Renderer boxRenderer;
    private MaterialPropertyBlock block;

    /// <summary>该编号的继电器是否存在于场景（不存在就不拦机器，避免配漏导致卡死）。</summary>
    public static bool HasRelay(int machineId) { return registry.ContainsKey(machineId); }

    /// <summary>该编号的继电器是否已合闸。</summary>
    public static bool IsPowered(int machineId)
    {
        ShiftRelay r;
        return registry.TryGetValue(machineId, out r) && r != null && r.Powered;
    }

    /// <summary>已合闸的继电器数量（读表提示用）。</summary>
    public static int PoweredCount
    {
        get
        {
            int n = 0;
            foreach (var kv in registry) if (kv.Value != null && kv.Value.Powered) n++;
            return n;
        }
    }

    private void Awake()
    {
        boxRenderer = GetComponent<Renderer>();
        BuildGlow();
        ApplyVisual();
    }

    private void OnEnable()
    {
        registry[relayId] = this;
        ApplyVisual();
    }

    private void OnDisable()
    {
        CancelTurn();
        ShiftRelay cur;
        if (registry.TryGetValue(relayId, out cur) && cur == this) registry.Remove(relayId);
    }

    public void Interact(GameObject player)
    {
        if (Powered)
        {
            HintToast.Show("继电器已合闸——对面的机器有电了");
            return;
        }
        if (!FactoryShift.IsAwake(world))
        {
            HintToast.Show(PhaseName(world) + "歇班——等换班再来合闸");
            return;
        }

        switch (mode)
        {
            case Mode.Hold:
                holding = true;
                holdProgress = 0f;
                HintToast.Show("按住 E 打压——松开会泄压", 2f);
                break;
            case Mode.Mash:
                mashProgress = Mathf.Min(mashTarget, mashProgress + 1f);
                if (mashProgress >= mashTarget) SetPowered();
                break;
            case Mode.Turn:
                if (!turning)
                {
                    turning = true;
                    turnAngle = 0.2f;
                    UiCursorGate.ScrollCaptured = true;
                    HintToast.Show("滚动滚轮转阀门——指针对准绿区后按 E 锁定", 2.5f);
                }
                else if (Mathf.Abs(turnAngle - turnZoneCenter) <= turnZoneHalf)
                {
                    SetPowered();
                }
                else
                {
                    HintToast.Show("还没对准绿区——继续滚动微调", 2f);
                }
                break;
            default:
                SetPowered();
                break;
        }
    }

    private void SetPowered()
    {
        if (Powered) return;
        Powered = true;
        holding = false;
        CancelTurn();
        ApplyVisual();
        string other = world == FactoryShift.Phase.Day ? "夜班" : "白班";
        HintToast.Show("继电器合闸——" + other + "的机器通电了", 3f);
    }

    private void CancelTurn()
    {
        turning = false;
        UiCursorGate.ScrollCaptured = false;
    }

    private void Update()
    {
        if (Powered) return;
        if (GamePause.Paused) return;   // 暂停时 E / 滚轮 / Esc 都归暂停菜单

        if (mode == Mode.Hold && holding)
        {
            if (Input.GetKey(KeyCode.E))
            {
                holdProgress += Time.deltaTime / Mathf.Max(0.1f, holdSeconds);
                if (holdProgress >= 1f) SetPowered();
            }
            else
            {
                // 松手 = 泄压，重新来
                holding = false;
                holdProgress = 0f;
            }
        }

        if (mode == Mode.Mash && mashProgress > 0f)
            mashProgress = Mathf.Max(0f, mashProgress - mashDecayPerSecond * Time.deltaTime);

        if (mode == Mode.Turn && turning)
        {
            float sc = Input.mouseScrollDelta.y;
            if (Mathf.Abs(sc) > 0.01f)
                turnAngle = Mathf.Clamp01(turnAngle - Mathf.Sign(sc) * turnStep);

            var root = PlayerRef.Root;
            if (root != null && Vector3.Distance(root.position, transform.position) > interactionRange + 3f)
                CancelTurn();
            if (Input.GetKeyDown(KeyCode.Escape)) CancelTurn();
        }
    }

    private void OnGUI()
    {
        if (Powered) return;
        float value = 0f;
        string label = null;
        if (mode == Mode.Hold && holding)
        {
            value = holdProgress;
            label = "打压中…";
        }
        else if (mode == Mode.Mash && mashProgress > 0.01f)
        {
            value = mashProgress / Mathf.Max(1f, mashTarget);
            label = "连按 E 蓄能";
        }
        else if (mode == Mode.Turn && turning)
        {
            value = turnAngle;
            label = "滚轮转阀 · 对准绿区按 E 锁定";
        }
        if (label == null) return;

        float W = CrtTheme.Px(260f);
        float H = CrtTheme.Px(34f);
        var r = new Rect((Screen.width - W) * 0.5f, Screen.height * 0.56f, W, H);
        CrtTheme.Panel(r);
        GUI.Label(new Rect(r.x + CrtTheme.Px(8f), r.y + CrtTheme.Px(4f), r.width, CrtTheme.Px(14f)),
            label, CrtTheme.Style(11, CrtTheme.InkDim, false));
        var gauge = new Rect(r.x + CrtTheme.Px(8f), r.y + CrtTheme.Px(18f), r.width - CrtTheme.Px(16f), CrtTheme.Px(8f));
        CrtTheme.Gauge(gauge, value, 12, CrtTheme.Ink);

        if (mode == Mode.Turn && turning)
        {
            float zx = gauge.x + (turnZoneCenter - turnZoneHalf) * gauge.width;
            float zw = turnZoneHalf * 2f * gauge.width;
            CrtTheme.Fill(new Rect(zx, gauge.y, zw, gauge.height),
                new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.55f));
            float mx = gauge.x + turnAngle * gauge.width;
            CrtTheme.Fill(new Rect(mx - 1f, gauge.y - CrtTheme.Px(2f), 2f, gauge.height + CrtTheme.Px(4f)), CrtTheme.Warn);
        }
    }

    private static string PhaseName(FactoryShift.Phase p)
    {
        return p == FactoryShift.Phase.Day ? "白班" : "夜班";
    }

    /// <summary>继电器上方的指示灯：未合闸偏红、已合闸偏绿（同时给箱体一点自发光）。</summary>
    private void BuildGlow()
    {
        if (glow != null) return;
        var go = new GameObject("relay_glow");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.35f, 0.12f);
        glow = go.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 2.6f;
        glow.intensity = 0.9f;
        glow.shadows = LightShadows.None;
        int layer = gameObject.layer;
        if (layer > 0) glow.cullingMask = 1 << layer;
    }

    private void ApplyVisual()
    {
        Color c = Powered ? new Color(0.45f, 1f, 0.62f) : new Color(1f, 0.32f, 0.18f);
        if (glow != null) glow.color = c;

        if (boxRenderer == null) return;
        if (block == null) block = new MaterialPropertyBlock();
        boxRenderer.GetPropertyBlock(block);
        block.SetColor("_EmissionColor", Powered ? c * 0.9f : Color.black);
        boxRenderer.SetPropertyBlock(block);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot() { registry.Clear(); }
}
