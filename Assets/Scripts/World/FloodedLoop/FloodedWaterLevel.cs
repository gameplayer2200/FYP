using UnityEngine;

/// <summary>
/// 水淹区的水位：整张图共用场景里那一片水面（WaterPlane 2），可升可降。
///
/// 设计要点：
/// 1) 水面本身没有 Collider——玩家不会站在水面上，判定只看「脚底相对水位的高度」（FloodedWaterDamage 用）。
/// 2) 水位只在本世界的玩家在场时才走钟（与 DayNightCycle 的 PlayerHere 同一套门控）：
///    链式世界是常驻加载的，只用 y 判断会把站实验室的玩家也判成淹在水中。
/// 3) 所有时间都走 <c>Time.deltaTime</c>，暂停（GamePause，timeScale=0）时自然冻结。
/// 4) 场景状态不入存档（AGENTS.md 存档规则：异世界状态不存），每次进世界从 startY 重新开始。
/// </summary>
public class FloodedWaterLevel : MonoBehaviour
{
    /// <summary>当前场景里的水位组件（供伤害脚本/后续排水阀取用）。</summary>
    public static FloodedWaterLevel Instance { get; private set; }

    [Header("水面")]
    [Tooltip("场景里那片水面（WaterPlane 2）。留空则运行时按名字查找")]
    [SerializeField] private Transform waterSurface;

    [Tooltip("最低水位（排水后的海平面，藏在地面以下）")]
    [SerializeField] private float lowY = 2149.6f;

    [Tooltip("最高水位：涨到这里就不再涨。2156.2 = 淹掉别墅一层（Villa2 1F 地板 2154.1、Villa1 1F 地板 2151.1、温室地板 2151.63 全部在水下），Villa2 两层（2F 地板 2160.1）仍在水面上 3.9 m")]
    [SerializeField] private float highY = 2156.2f;

    [Tooltip("每次进世界时的起始水位")]
    [SerializeField] private float startY = 2149.6f;

    [Header("上涨（自动）")]
    [Tooltip("是否自动上涨；关掉就只能靠外部 Raise/Lower 控制")]
    [SerializeField] private bool autoRise = true;

    [Tooltip("进入世界后延迟多少秒才开始涨（默认 180 = 开局 3 分钟后开始上涨）")]
    [SerializeField] private float riseDelay = 180f;

    [Tooltip("开始上涨前多少秒提示玩家一次（默认 60 = 提前 1 分钟）")]
    [SerializeField] private float warnLead = 60f;

    [Tooltip("上涨前 1 分钟的提示文案")]
    [SerializeField] private string riseWarnHint = "水位还有 1 分钟就要上涨了——快去中间主楼的二层，准备转开楼梯口的排水阀";

    [Tooltip("开始上涨时的提示文案")]
    [SerializeField] private string riseStartHint = "水位开始上涨了——快往中间主楼的二层，打开楼梯口的排水阀";

    [Tooltip("上涨速度（米/秒）：0.05 ≈ 132 秒从低水位涨到最高水位")]
    [SerializeField] private float riseSpeed = 0.05f;

    [Tooltip("下降/排水速度（米/秒）")]
    [SerializeField] private float drainSpeed = 0.12f;

    [Header("世界门控")]
    [Tooltip("本世界场景名；留空则取本物体所在场景名")]
    [SerializeField] private string worldName = "";

    [Header("陆地判定（二楼 = 陆地）")]
    [Tooltip("上层楼板高度：脚底不低于它（且水位还没漫到这一层）就按陆地处理，水的任何影响都不生效。Villa2 2F 地板顶面 = 2160.14")]
    [SerializeField] private float upperFloorY = 2160.14f;

    [Tooltip("站在上层楼板上时脚底的容差（米）：胶囊/台阶/蹲伏的误差余量")]
    [SerializeField] private float upperFloorTolerance = 0.35f;

    private float currentY;
    private float targetY;
    private float elapsedSinceEnter;
    private bool riseStarted;
    private bool warned;

    /// <summary>当前水面世界高度。</summary>
    public float CurrentY { get { return currentY; } }

    /// <summary>场景里那片水面的变换（水下视角用来挂「从水下看」的水面片）。</summary>
    public Transform WaterSurface { get { return waterSurface; } }

    /// <summary>最低 / 最高水位（外部调参用）。</summary>
    public float LowY { get { return lowY; } }
    public float HighY { get { return highY; } }

    /// <summary>本场景名（世界门控用）。</summary>
    public string WorldName
    {
        get { return string.IsNullOrEmpty(worldName) ? gameObject.scene.name : worldName; }
    }

    /// <summary>玩家（当前视角所在世界）此刻是否在本世界。场景名为空 = 单场景直接 Play。</summary>
    public bool PlayerHere
    {
        get
        {
            string c = WorldPresence.Current;
            return string.IsNullOrEmpty(c) || c == WorldName;
        }
    }

    private void Awake()
    {
        Instance = this;
        if (waterSurface == null)
        {
            GameObject go = GameObject.Find("WaterPlane 2");
            if (go != null) waterSurface = go.transform;
        }
        currentY = Mathf.Clamp(startY, lowY, highY);
        targetY = currentY;
        elapsedSinceEnter = 0f;
        riseStarted = false;
        warned = false;
        ApplyY();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!PlayerHere) return;

        if (autoRise && !riseStarted)
        {
            elapsedSinceEnter += Time.deltaTime;
            float warnAt = riseDelay - Mathf.Max(0f, warnLead);
            if (!warned && warnAt > 0f && elapsedSinceEnter >= warnAt)
            {
                warned = true;
                HintToast.Show(riseWarnHint, 4.5f);
            }
            if (elapsedSinceEnter >= riseDelay)
            {
                riseStarted = true;
                targetY = highY;
                HintToast.Show(riseStartHint, 5f);
            }
        }

        if (Mathf.Abs(currentY - targetY) < 0.0005f) return;

        float speed = targetY > currentY ? riseSpeed : drainSpeed;
        currentY = Mathf.MoveTowards(currentY, targetY, speed * Time.deltaTime);
        ApplyY();
    }

    /// <summary>脚底位置的水深（米）；不在水下则为 0。</summary>
    public float DepthAt(Vector3 feetWorldPos)
    {
        return Mathf.Max(0f, currentY - feetWorldPos.y);
    }

    /// <summary>脚底位置是否被淹（水深 ≥ minDepth）。</summary>
    public bool IsSubmerged(Vector3 feetWorldPos, float minDepth = 0.05f)
    {
        return DepthAt(feetWorldPos) >= minDepth;
    }

    /// <summary>上层楼板高度（二楼地板顶面）。</summary>
    public float UpperFloorY { get { return upperFloorY; } }

    /// <summary>
    /// 脚底位置是否站在「上层陆地」上：脚底不低于上层楼板（留一点容差），且水位还没漫到这一层。
    /// 这是「二楼 = 陆地」规则的唯一出处：站在二楼时水的任何影响（掉电/减速/水下滤镜/水下音效）全部不生效。
    /// 若水位被抬到漫过上层楼板，则不再视为陆地（整层被淹）。
    /// </summary>
    public bool IsUpperFloorLand(Vector3 feetWorldPos)
    {
        return feetWorldPos.y >= upperFloorY - upperFloorTolerance
            && currentY < upperFloorY - upperFloorTolerance;
    }

    /// <summary>水的影响深度（米）：上层陆地按 0 计，其余等于 <see cref="DepthAt"/>。</summary>
    public float EffectiveDepthAt(Vector3 feetWorldPos)
    {
        if (IsUpperFloorLand(feetWorldPos)) return 0f;
        return DepthAt(feetWorldPos);
    }

    /// <summary>统一判定：脚底这个位置此刻是否处于「水淹状态」（上层陆地永远返回 false）。</summary>
    public bool IsUnderwaterAt(Vector3 feetWorldPos, float minDepth = 0.05f)
    {
        return EffectiveDepthAt(feetWorldPos) >= minDepth;
    }

    /// <summary>设定目标水位（水会按对应速度向它移动）。immediate=true 则立刻到位。</summary>
    public void SetTargetY(float y, bool immediate = false)
    {
        targetY = Mathf.Clamp(y, lowY, highY);
        if (immediate)
        {
            currentY = targetY;
            ApplyY();
        }
    }

    /// <summary>涨到最高水位。</summary>
    public void Raise() { SetTargetY(highY); }

    /// <summary>排到最低水位（后续排水阀 / 泵调用）。</summary>
    public void Lower() { SetTargetY(lowY); }

    /// <summary>立刻把水位设到某值（测试/重置用）。</summary>
    public void ForceSetY(float y)
    {
        currentY = Mathf.Clamp(y, lowY, highY);
        targetY = currentY;
        ApplyY();
    }

    /// <summary>回到进世界时的初始水位（退出/重开时用）。</summary>
    public void ResetToStart()
    {
        currentY = Mathf.Clamp(startY, lowY, highY);
        targetY = currentY;
        elapsedSinceEnter = 0f;
        riseStarted = false;
        warned = false;
        ApplyY();
    }

    private void ApplyY()
    {
        if (waterSurface == null) return;
        Vector3 p = waterSurface.position;
        p.y = currentY;
        waterSurface.position = p;
    }
}
