using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 瘦长鬼影（Slender Man）——**只看不追**。
///
/// <para><b>核心规则（不是追人怪）</b>：</para>
/// <list type="number">
/// <item>玩家在视野内看着它 → 它**完全静止**，不会靠近。</item>
/// <item>玩家移开视线超过 <see cref="unseenBeforeMove"/> 秒 → 它**瞬移**到"比现在更靠近你"的
///       某个锚点（不会直接传到你脸上）。</item>
/// <item>它以当前位置为中心，把周围 8 米内的灯压暗；离开后灯恢复 —— 黑暗是"跟着它走的洞"。</item>
/// <item>它在你身边 <see cref="dangerRadius"/> 米内、且你**没在看着它** → 触发 <see cref="OnCaught"/>。</item>
/// <item>它在场而你没看着它 → 画面升起<b>雪花屏</b>（<see cref="PrisonSlenderSnow"/>）：它已经锁定你了。</item>
/// <item>**连续直视它 <see cref="stareToDispel"/> 秒**（默认 5 秒）→ 它当场消散；过
///       <see cref="respawnDelay"/> 秒后再次重生，从最远的锚点重新寻找玩家。</item>
/// </list>
///
/// <para><b>为什么不用 NavMeshAgent</b>：用寻路追击就退化成第二个 <c>EnemyGhoul</c>。
/// 它的恐怖来自"你不动它不动、你看它它就不动、你一移开视线它就逼近"，是瞬移而不是走过来的。
/// 所以它不需要寻路、不需要 NavMesh；移动节奏由锚点与计时驱动。</para>
///
/// <para><b>外观</b>：配置了 <see cref="visualRoot"/>（Vampire Girl 人形 Boss，见
/// <see cref="PrisonSlenderVisual"/>）时显示模型并播放女性跑步动画，不再生成黑雾；
/// 留空则退回旧版 <see cref="PrisonSlenderFog"/> 运行期自建黑雾。</para>
///
/// <para><b>用法</b>：挂在一个空物体上，在 <see cref="anchors"/> 里按「远 → 近」摆一圈锚点，
/// 在 <see cref="zones"/> 里放好灯区，再拖入 player 与 playerCamera。无需任何运行期配置。</para>
/// </summary>
public class PrisonSlender : MonoBehaviour
{
    [Serializable]
    public class Anchor
    {
        [Tooltip("锚点位置（空物体）")]
        public Transform point;

        [Tooltip("兼容旧场景数据；灯光现在按 Boss 周围半径变化，不再使用这个分区")]
        public int zone = -1;
    }

    [Header("场地")]
    [Tooltip("场景里的灯池（沿用旧灯区分组）。Boss 靠近时按半径压暗其中的灯")]
    [SerializeField] private PrisonLightZone[] zones;

    [Tooltip("它会出现的锚点，建议按「离玩家出生点 远 → 近」排列")]
    [SerializeField] private Anchor[] anchors;

    [Tooltip("把高度差在这个范围内的锚点视为同一层；Boss 只在玩家所在层的锚点里出生和逼近，避免跨层后永远不出现")]
    [SerializeField] private float anchorFloorTolerance = 0.6f;

    [Header("靠近变暗的灯光")]
    [Tooltip("Boss 周围多少米内的灯会变暗")]
    [SerializeField] private float lightDimRadius = 8f;

    [Tooltip("灯变暗后保留的亮度比例（0=全灭，1=不变）")]
    [Range(0f, 1f)]
    [SerializeField] private float lightDimMinIntensity = 0.1f;

    [Tooltip("灯光变暗/恢复的速度（每秒变化多少亮度比例）")]
    [SerializeField] private float lightDimFadeSpeed = 4f;

    [Header("外观（Boss 模型）")]
    [Tooltip("Boss 模型包装根节点（Vampire Girl）。填了就用模型、不再生成黑雾；留空保持旧的黑雾外观")]
    [SerializeField] private Transform visualRoot;

    [Header("玩家")]
    [SerializeField] private Transform player;
    [Tooltip("判定是否在视野内用的相机，留空用 Camera.main")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("射线要打到它身上的高度（相对本物体）")]
    [SerializeField] private float chestHeight = 1.5f;

    [Header("视线判定")]
    [Tooltip("总视角（度）。32~36 比较合适：太宽容易被看见，太窄会导致玩家明明看着它却不算")]
    [SerializeField] private float observeAngle = 34f;

    [Tooltip("超过这个距离就不算看见")]
    [SerializeField] private float observeDistance = 45f;

    [Tooltip("遮挡判定用的层")]
    [SerializeField] private LayerMask blockerMask = ~0;

    [Header("节奏")]
    [Tooltip("进入游戏后多少秒它才出现")]
    [SerializeField] private float spawnDelay = 20f;

    [Tooltip("出现后第一次移动的延迟")]
    [SerializeField] private float firstMoveDelay = 8f;

    [SerializeField] private float moveIntervalMin = 14f;
    [SerializeField] private float moveIntervalMax = 26f;

    [Tooltip("必须「完全没被看见」这么久，它才允许动。这是整个玩法的核心——盯着它它就永远不动")]
    [SerializeField] private float unseenBeforeMove = 1f;

    [Header("危险")]
    [Tooltip("这么近、且没被看着 → 触发")]
    [SerializeField] private float dangerRadius = 3.2f;

    [Tooltip("被抓后把玩家送到这里（留空则只做灯效与事件，不移动玩家）")]
    [SerializeField] private Transform respawnPoint;

    [Tooltip("被抓后的冷却（秒），期间它消失")]
    [SerializeField] private float caughtCooldown = 45f;

    [Header("演出")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip manifestClip;
    [SerializeField] private AudioClip catchClip;

    [Header("凝视驱散")]
    [Tooltip("连续直视它多少秒后它消散")]
    [SerializeField] private float stareToDispel = 5f;

    [Tooltip("被瞪消散后，隔多久重新出现（秒）")]
    [SerializeField] private float respawnDelay = 25f;

    [Tooltip("消散时黑雾淡出的时长（秒）")]
    [SerializeField] private float dispelFadeTime = 1.4f;

    [Header("锁定与雪花屏")]
    [Tooltip("搜索阶段：它看到玩家（无遮挡、在此距离内）就会锁定玩家，之后才开始雪花屏")]
    [SerializeField] private float lockOnRange = 45f;

    [Tooltip("雪花屏开始出现的距离：它离玩家超过这么远就不花屏")]
    [SerializeField] private float snowFarDistance = 28f;

    [Tooltip("雪花屏最严重的距离：再近就封顶")]
    [SerializeField] private float snowNearDistance = 4f;

    [Header("靠近耗电")]
    [Tooltip("离玩家这个距离及以内，按近距速率扣电")]
    [SerializeField] private float powerDrainNearDistance = 3f;
    [Tooltip("离玩家这个距离及以内，按中距速率扣电；再远不扣")]
    [SerializeField] private float powerDrainMidDistance = 8f;
    [Tooltip("近距（3 米及以内）每秒扣电量，单位：电/秒")]
    [SerializeField] private float powerDrainNearPerSecond = 5f;
    [Tooltip("中距（3~8 米）每秒扣电量，单位：电/秒")]
    [SerializeField] private float powerDrainMidPerSecond = 3f;

    private int currentAnchor = -1;
    private float unseenTimer;
    private float moveTimer;
    private float hideTimer;
    private float stareTimer;
    private bool dispelling;
    private float dispelTimer;
    private bool caughtThisRound;
    private bool locked;
    private bool banished;
    private PrisonSlenderFog fog;
    private PrisonSlenderSnow snow;
    private PrisonSlenderVisual visual;
    private BatterySystem batterySystem;
    private Light[] dimLights;
    private float[] dimBaseIntensity;
    private float[] dimFactor;
    private bool dimLightsCollected;

    /// <summary>
    /// 被囚犯永久驱散（交还戒指后）。同一 Play 会话内，即使场景重载新生成的实例也不会再出场。
    /// 退出 Play / 重启游戏后清空。
    /// </summary>
    public static bool PermanentlyBanished { get; private set; }

    /// <summary>玩家此刻是否正看着它。</summary>
    public bool IsObserved { get; private set; }

    /// <summary>它此刻是否在场上。</summary>
    public bool IsActive { get; private set; }

    /// <summary>它是否已经锁定玩家（搜索阶段结束、开始花屏）。</summary>
    public bool IsLocked { get { return locked; } }

    /// <summary>被抓时触发。</summary>
    public event Action OnCaught;

    /// <summary>被盯满 stareToDispel 秒、开始消散时触发。</summary>
    public event Action OnDispelled;

    /// <summary>当前已经连续盯了它多少秒（0 ~ stareToDispel）。</summary>
    public float StareSeconds { get { return stareTimer; } }

    /// <summary>需要连续盯多久才能把它瞪散（秒）。</summary>
    public float StareToDispel { get { return stareToDispel; } }

    /// <summary>它是否正处于被瞪散后的淡出过程。</summary>
    public bool IsDispelling { get { return dispelling; } }

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        StripLegacyPlaceholder();
        visual = visualRoot != null
            ? visualRoot.GetComponentInChildren<PrisonSlenderVisual>(true)
            : GetComponentInChildren<PrisonSlenderVisual>(true);
        fog = GetComponent<PrisonSlenderFog>();
        // 有 Boss 模型时不再生成黑雾；只有在「纯黑雾外观」的旧配置下才自建
        if (visualRoot == null && fog == null) fog = gameObject.AddComponent<PrisonSlenderFog>();
        snow = GetComponent<PrisonSlenderSnow>();
        if (snow == null) snow = gameObject.AddComponent<PrisonSlenderSnow>();
        CollectDimLights();
        SetVisible(false);
        if (PermanentlyBanished) banished = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetBanishState()
    {
        PermanentlyBanished = false;
    }

    /// <summary>
    /// 旧版占位模型（Body / Legs / Head / Arm_L / Arm_R 的胶囊人）已废弃：
    /// 现在的外观是完全程序生成的黑雾（见 <see cref="PrisonSlenderFog"/>）。
    /// 场景里若还留着旧占位子物体，这里当场清掉，免得显形时把它一起打开。
    /// </summary>
    private void StripLegacyPlaceholder()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.GetComponent<PrisonSlenderFog>() != null) continue;
            // Boss 模型的包装子物体（及其整棵子树）不能当旧占位胶囊清掉
            if (visualRoot != null && (child == visualRoot || visualRoot.IsChildOf(child))) continue;
            // 旧占位模型是带 MeshRenderer/MeshFilter 的胶囊；黑雾粒子系统两者都没有
            if (child.GetComponent<MeshRenderer>() != null || child.GetComponent<MeshFilter>() != null)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
    }

    private void Start()
    {
        moveTimer = spawnDelay;
    }

    /// <summary>
    /// 播放器是运行期生成的，编辑器里接不上引用，所以每帧兜底找一次。
    /// </summary>
    private void EnsurePlayerRefs()
    {
        // 本项目所有相机都没打 MainCamera 标签（Camera.main == null），
        // 统一从 PlayerRef 取当前玩家与它的相机；找不到再退回旧写法。
        if (player == null && PlayerRef.Root != null) player = PlayerRef.Root;

        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player == null)
        {
            PlayerMovement pm = FindObjectOfType<PlayerMovement>();
            if (pm != null) player = pm.transform;
        }

        if (playerCamera == null) playerCamera = PlayerRef.Camera;
        if (playerCamera == null && player != null) playerCamera = player.GetComponentInChildren<Camera>(true);
        if (playerCamera == null) playerCamera = Camera.main;
    }

    private void Update()
    {
        TickDimLights();
        if (banished || PermanentlyBanished)
        {
            SetPursuerDrain(0f);
            return;
        }
        // 只有玩家真正身处这个场景时才推进追逐。OfficePack 会在实验室靠近任意门时
        // 提前预载激活；若这里不拦，Boss 会在玩家还在实验室时就开始计时甚至出场。
        string currentWorld = WorldStreamer.CurrentWorld;
        if (!string.IsNullOrEmpty(currentWorld) && currentWorld != gameObject.scene.name)
        {
            SetPursuerDrain(0f);
            if (snow != null) snow.SetStrength(0f);
            return;
        }
        EnsurePlayerRefs();
        if (player == null)
        {
            SetPursuerDrain(0f);
            return;
        }

        if (dispelling)
        {
            SetPursuerDrain(0f);
            dispelTimer -= Time.deltaTime;
            if (dispelTimer <= 0f)
            {
                dispelling = false;
                Deactivate(respawnDelay);
            }
            return;
        }

        if (!IsActive)
        {
            SetPursuerDrain(0f);
            if (snow != null) snow.SetStrength(0f);
            if (hideTimer > 0f)
            {
                hideTimer -= Time.deltaTime;
                if (hideTimer <= 0f) Activate();
            }
            else
            {
                moveTimer -= Time.deltaTime;
                if (moveTimer <= 0f) Activate();
            }
            return;
        }

        IsObserved = ComputeObserved();
        if (fog != null) fog.SetFrozen(IsObserved);
        if (visual != null) visual.SetFrozen(IsObserved);

        // 搜索阶段：还没锁定玩家 → 不花屏。它看到玩家（无遮挡、在 lockOnRange 内）就锁定。
        if (!locked && CheckLockOn()) locked = true;

        // 锁定后按水平距离同时驱动两件事：
        //  1) 雪花屏：越近越强（只看没看着它的时候）；
        //  2) 耗电：3 米及以内 5 电/秒，3~8 米 3 电/秒，8 米以外不扣（被锁定就持续，看着它也在扣）。
        float proximity = 0f;
        float powerDrainRate = 0f;
        if (locked)
        {
            float d = Vector3.Distance(Flat(player.position), Flat(transform.position));
            proximity = Mathf.InverseLerp(snowFarDistance, snowNearDistance, d);
            // 位置换算会有 1e-6 级浮点误差；留 1mm 容差，保证「3m / 8m 整」仍算在以内那一档。
            const float boundaryEpsilon = 0.001f;
            if (d <= powerDrainNearDistance + boundaryEpsilon) powerDrainRate = powerDrainNearPerSecond;
            else if (d <= powerDrainMidDistance + boundaryEpsilon) powerDrainRate = powerDrainMidPerSecond;
        }
        if (snow != null) snow.SetStrength(locked && !IsObserved ? proximity : 0f);
        SetPursuerDrain(powerDrainRate);

        if (IsObserved)
        {
            // 被看见 → 完全定住，计数器归零
            unseenTimer = 0f;
            stareTimer += Time.deltaTime;
            if (stareToDispel > 0f && stareTimer >= stareToDispel)
            {
                Dispel();
                return;
            }
        }
        else
        {
            unseenTimer += Time.deltaTime;
            stareTimer = 0f;
        }

        // 瞬移节奏：到点了 + 玩家确实没在看
        moveTimer -= Time.deltaTime;
        if (moveTimer <= 0f && unseenTimer >= unseenBeforeMove)
        {
            if (!TryMoveCloser()) ResetMoveTimer();
        }

        // 危险判定
        if (!IsObserved && !caughtThisRound && IsActive)
        {
            float d = Vector3.Distance(Flat(player.position), Flat(transform.position));
            if (d <= dangerRadius) TriggerCatch();
        }
    }

    // ---------------- 核心：往玩家方向逼近一个锚点 ----------------

    /// <summary>取离玩家高度最近的锚点层，作为本次出生/移动的楼层。</summary>
    private float NearestAnchorLevelY(float playerY)
    {
        float levelY = playerY;
        float bestDelta = float.MaxValue;
        if (anchors == null) return levelY;

        for (int i = 0; i < anchors.Length; i++)
        {
            Transform t = anchors[i].point;
            if (t == null) continue;
            float delta = Mathf.Abs(t.position.y - playerY);
            if (delta < bestDelta)
            {
                bestDelta = delta;
                levelY = t.position.y;
            }
        }
        return levelY;
    }

    private bool IsAnchorOnLevel(Transform anchor, float levelY)
    {
        return Mathf.Abs(anchor.position.y - levelY) <= anchorFloorTolerance + 0.001f;
    }

    /// <summary>把场景灯区里的灯汇总成 Boss 近身变暗的灯池（去重后缓存原始亮度）。</summary>
    private void CollectDimLights()
    {
        if (dimLightsCollected) return;

        List<Light> unique = new List<Light>();
        if (zones != null)
        {
            for (int i = 0; i < zones.Length; i++)
            {
                PrisonLightZone zone = zones[i];
                if (zone == null) continue;
                Light[] zoneLights = zone.GetLights();
                if (zoneLights == null) continue;
                for (int j = 0; j < zoneLights.Length; j++)
                {
                    Light light = zoneLights[j];
                    if (light != null && !unique.Contains(light)) unique.Add(light);
                }
            }
        }

        dimLights = unique.ToArray();
        dimBaseIntensity = new float[dimLights.Length];
        dimFactor = new float[dimLights.Length];
        for (int i = 0; i < dimLights.Length; i++)
        {
            dimBaseIntensity[i] = dimLights[i].intensity;
            dimFactor[i] = 1f;
        }
        dimLightsCollected = true;
    }

    /// <summary>Boss 在场时，把她当前位置 8m 内的灯平滑压暗；离开、消散或退场后恢复。</summary>
    private void TickDimLights()
    {
        if (!dimLightsCollected) CollectDimLights();
        if (dimLights == null || dimLights.Length == 0) return;

        string world = WorldStreamer.CurrentWorld;
        bool inWorld = string.IsNullOrEmpty(world) || world == gameObject.scene.name;
        bool shouldDim = inWorld && IsActive && !dispelling && !banished && !PermanentlyBanished;
        float step = Mathf.Max(0.01f, lightDimFadeSpeed) * Time.deltaTime;
        float minIntensity = Mathf.Clamp01(lightDimMinIntensity);

        for (int i = 0; i < dimLights.Length; i++)
        {
            Light light = dimLights[i];
            if (light == null) continue;

            float target = 1f;
            if (shouldDim && light.enabled)
            {
                float d = Vector3.Distance(light.transform.position, transform.position);
                if (d <= lightDimRadius) target = minIntensity;
            }

            dimFactor[i] = Mathf.MoveTowards(dimFactor[i], target, step);
            if (light.enabled) light.intensity = dimBaseIntensity[i] * dimFactor[i];
        }
    }

    private bool TryMoveCloser()
    {
        if (anchors == null || anchors.Length == 0) return false;

        Vector3 pPos = player.position;
        float levelY = NearestAnchorLevelY(pPos.y);
        bool currentOnLevel = currentAnchor >= 0
                              && anchors[currentAnchor].point != null
                              && IsAnchorOnLevel(anchors[currentAnchor].point, levelY);
        float currentDist = currentAnchor >= 0 && anchors[currentAnchor].point != null
            ? Vector3.Distance(Flat(pPos), Flat(anchors[currentAnchor].point.position))
            : float.MaxValue;

        // 候选：比现在更靠近玩家，但别近到直接贴脸
        List<int> candidates = new List<int>();
        List<float> dists = new List<float>();

        for (int i = 0; i < anchors.Length; i++)
        {
            Transform t = anchors[i].point;
            if (t == null) continue;
            if (!IsAnchorOnLevel(t, levelY)) continue;

            float d = Vector3.Distance(Flat(pPos), Flat(t.position));
            // 同层才要求「必须更近」；若 Boss 还在别的楼层（例如玩家下楼了），
            // 允许直接换到玩家当前层里安全距离内的锚点，否则它永远不会追下来。
            if (currentOnLevel && d >= currentDist - 1f) continue;
            if (d < dangerRadius * 1.6f) continue;        // 不许直接传到脸上

            candidates.Add(i);
            dists.Add(d);
        }

        if (candidates.Count == 0) return false;

        // 先找最近的候选，再在「距离不超过最近者 1.25 倍」的几个里随机 —— 既有压迫感又不可预测
        float best = float.MaxValue;
        for (int i = 0; i < dists.Count; i++)
            if (dists[i] < best) best = dists[i];

        List<int> top = new List<int>();
        for (int i = 0; i < dists.Count; i++)
            if (dists[i] <= best * 1.25f) top.Add(candidates[i]);

        int pick = top.Count > 0 ? top[UnityEngine.Random.Range(0, top.Count)] : candidates[0];

        MoveTo(pick);
        return true;
    }

    private void MoveTo(int anchorIndex)
    {
        currentAnchor = anchorIndex;
        Transform t = anchors[anchorIndex].point;
        transform.position = t.position;
        transform.rotation = t.rotation;
        if (fog != null) fog.Puff();
        if (visual != null && player != null) visual.FaceToward(player.position);

        // 灯光由 TickDimLights 按当前位置的 8m 半径处理，不再整区熄灯。

        PlayClip(manifestClip);
        ResetMoveTimer();
    }

    private void ResetMoveTimer()
    {
        moveTimer = UnityEngine.Random.Range(moveIntervalMin, moveIntervalMax);
    }

    // ---------------- 触发 ----------------

    private void TriggerCatch()
    {
        caughtThisRound = true;

        PlayClip(catchClip);

        // 附带的电力惩罚：找得到就扣
        if (batterySystem == null) batterySystem = BatterySystem.Instance;
        if (batterySystem == null) batterySystem = FindObjectOfType<BatterySystem>();
        if (batterySystem != null) batterySystem.TakeHit();

        if (respawnPoint != null) MovePlayerTo(respawnPoint.position);

        if (OnCaught != null) OnCaught();

        Deactivate(caughtCooldown);
    }

    private void MovePlayerTo(Vector3 pos)
    {
        CharacterController cc = player.GetComponent<CharacterController>();
        bool wasEnabled = cc != null && cc.enabled;
        if (wasEnabled) cc.enabled = false;
        player.position = pos;
        if (wasEnabled) cc.enabled = true;

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    // ---------------- 出现 / 消失 ----------------

    /// <summary>被玩家连续盯满 stareToDispel 秒：黑雾淡出消散，随后按 respawnDelay 重新出场。</summary>
    private void Dispel()
    {
        dispelling = true;
        dispelTimer = Mathf.Max(0.05f, dispelFadeTime);
        stareTimer = 0f;
        unseenTimer = 0f;

        SetPursuerDrain(0f);
        if (snow != null) snow.Clear();
        if (fog != null)
        {
            fog.SetFrozen(false);
            fog.BeginDisperse(dispelTimer);
        }
        if (visual != null) visual.BeginDisperse(dispelTimer);

        if (OnDispelled != null) OnDispelled();
    }

    private void Activate()
    {
        if (banished || PermanentlyBanished) return;
        if (anchors == null || anchors.Length == 0) return;

        // 从最远的锚点开始
        // 只在玩家所在层的锚点里选，避免人在地面层、它却一直在顶层出生。
        float levelY = NearestAnchorLevelY(player.position.y);
        int start = -1;
        float best = -1f;
        for (int i = 0; i < anchors.Length; i++)
        {
            if (anchors[i].point == null) continue;
            if (!IsAnchorOnLevel(anchors[i].point, levelY)) continue;
            float d = Vector3.Distance(Flat(player.position), Flat(anchors[i].point.position));
            if (d > best) { best = d; start = i; }
        }
        if (start < 0) return;

        currentAnchor = -1;
        caughtThisRound = false;
        dispelling = false;
        stareTimer = 0f;
        locked = false;
        IsActive = true;
        SetVisible(true);

        MoveTo(start);
        PlayClip(manifestClip);

        if (firstMoveDelay > 0f) moveTimer = firstMoveDelay;
    }

    private void Deactivate(float hideFor)
    {
        dispelling = false;
        stareTimer = 0f;
        locked = false;
        IsActive = false;
        SetPursuerDrain(0f);
        if (snow != null) snow.Clear();
        SetVisible(false);
        hideTimer = Mathf.Max(0.5f, hideFor);
        moveTimer = 0f;
    }

    /// <summary>外部强制让它出场（调试用）。</summary>
    public void ForceActivate()
    {
        if (banished || PermanentlyBanished) return;
        dispelling = false;
        stareTimer = 0f;
        moveTimer = 0f;
        hideTimer = 0f;
        Activate();
    }

    /// <summary>外部强制让它退场。</summary>
    public void ForceDeactivate(float seconds)
    {
        Deactivate(seconds);
    }

    /// <summary>
    /// 被囚犯永久驱散（任务奖励）：立刻隐藏、清雪花屏、恢复灯区、停止 BGM 威胁状态，
    /// 并且本局不再重生。与「被瞪消散后还会重生」不同，这个是不可逆的。
    /// </summary>
    public void BanishPermanent()
    {
        if (banished) return;

        banished = true;
        PermanentlyBanished = true;
        dispelling = false;
        dispelTimer = 0f;
        stareTimer = 0f;
        unseenTimer = 0f;
        locked = false;
        caughtThisRound = true;
        hideTimer = 0f;
        moveTimer = 0f;
        IsActive = false;

        SetPursuerDrain(0f);
        if (snow != null) snow.Clear();
        SetVisible(false);
    }

    // ---------------- 视线 ----------------

    private bool ComputeObserved()
    {
        if (playerCamera == null) return false;

        Vector3 eye = playerCamera.transform.position;
        Vector3 target = transform.position + Vector3.up * chestHeight;
        Vector3 to = target - eye;
        float dist = to.magnitude;

        if (dist > observeDistance) return false;
        if (dist < 0.01f) return true;

        float angle = Vector3.Angle(playerCamera.transform.forward, to);
        if (angle > observeAngle * 0.5f) return false;

        RaycastHit hit;
        if (Physics.Linecast(eye, target, out hit, blockerMask, QueryTriggerInteraction.Ignore))
        {
            Transform h = hit.transform;
            if (h != null)
            {
                bool self = h == transform || h.IsChildOf(transform);
                bool selfPlayer = player != null && (h == player || h.IsChildOf(player));
                if (!self && !selfPlayer) return false;   // 被墙/家具挡住
            }
        }

        return true;
    }

    /// <summary>
    /// 搜索阶段：它能不能「看到」玩家（无遮挡且距离在 lockOnRange 内）——看到就锁定玩家。
    /// 从它胸口打到玩家相机的眼睛位置。
    /// </summary>
    private bool CheckLockOn()
    {
        if (playerCamera == null) return false;

        Vector3 from = transform.position + Vector3.up * chestHeight;
        Vector3 eye = playerCamera.transform.position;
        float dist = Vector3.Distance(from, eye);
        if (dist > lockOnRange) return false;

        RaycastHit hit;
        if (Physics.Linecast(from, eye, out hit, blockerMask, QueryTriggerInteraction.Ignore))
        {
            Transform h = hit.transform;
            if (h != null)
            {
                bool self = h == transform || h.IsChildOf(transform);
                bool selfPlayer = player != null && (h == player || h.IsChildOf(player));
                if (!self && !selfPlayer) return false;
            }
        }

        return true;
    }

    private void SetVisible(bool v)
    {
        Renderer[] rs = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rs.Length; i++)
        {
            if (rs[i] != null) rs[i].enabled = v;
        }

        Collider[] cs = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cs.Length; i++)
        {
            if (cs[i] != null) cs[i].enabled = v;
        }

        if (fog != null) fog.SetShown(v);
        if (visual != null) visual.Show(v);
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    /// <summary>Boss 逼近耗电通道：每秒扣电量由 PrisonSlender 按距离算好传进去，不在这里自己计时。</summary>
    private void SetPursuerDrain(float ratePerSecond)
    {
        if (batterySystem == null) batterySystem = BatterySystem.Instance;
        if (batterySystem == null) batterySystem = FindObjectOfType<BatterySystem>();
        if (batterySystem != null) batterySystem.SetPursuerDrain(ratePerSecond);
    }

    private void OnDisable()
    {
        // 场景卸载 / 组件关闭 / 退出 Play 时把耗电通道清掉，免得留在 BatterySystem 上继续扣。
        SetPursuerDrain(0f);
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
