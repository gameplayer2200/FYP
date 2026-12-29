using System.Collections;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro「渐渐熄灭」规则中枢：玩家在 Metro 期间，灯组按顺序每 segmentInterval 秒熄一组；
/// 停电开始后玩家缓慢掉电（baseDrain/秒），所在区段已熄灭时再乘 darknessMultiplier；
/// 配电室电闸合对线后 RestoreAll()：全站复明、停止环境耗电、广播 OnPowerRestored
/// （尾节车厢锁、充电桩供电都订阅它）。玩家进站（PlayerInZone 上升沿）广播 OnVisitBegin
/// （重访重武装：威胁层一次性标记各自复位，灯组进度保留）。数值全部 Inspector 可调。
/// </summary>
public class MetroBlackout : MonoBehaviour
{
    /// <summary>全站复明时触发一次。晚加载的对象请同时查 PowerRestored 静态快照。</summary>
    public static event Action OnPowerRestored;

    /// <summary>
    /// 玩家进站（PlayerInZone false→true 上升沿）时触发一次——重访重武装（P1-5，口径 B）：
    /// 订阅方只复位「威胁层」的一次性标记（街机代币 / 暗影堵路提示 / 末班进站 / 报时铜铃…），
    /// 灯组进度、谜题、拾取物、显形一律不动（穿门不复位任何玩法状态，第二次进站不该是空站）。
    /// static 事件，唯一写者 = MetroBlackout 实例的 PlayerInZone setter（上升沿处 Invoke，别处不许 Invoke）。
    /// </summary>
    public static event Action OnVisitBegin;

    /// <summary>静态快照：电已恢复则为真（供后订阅/后加载的对象对齐状态）。</summary>
    public static bool PowerRestored { get; private set; }

    /// <summary>玩家当前是否身处 Metro（每帧刷新；异常事件用它做触发门槛）。private set 是唯一写者，上升沿处发 OnVisitBegin。</summary>
    public bool PlayerInZone
    {
        get { return playerInZone; }
        private set
        {
            if (playerInZone == value) return;
            playerInZone = value;
            if (value && !returningFromReverse) HandleVisitBegin();
        }
    }
    private bool playerInZone;
    // Surface-only anomalies sleep while away. A return through 00 is not a new visit.
    private bool returningFromReverse;
    public bool InMetroTrip => playerInZone || WorldPresence.Current == "MetroReverse";

    /// <summary>已熄灭的灯组数（>0 = 停电进行中）。</summary>
    public int KilledGroups { get { return killedCount; } }

    /// <summary>是否已全站复明。</summary>
    public bool IsRestored { get { return restored; } }

    /// <summary>灯组只读访问（供仲裁中枢与新异常使用）。</summary>
    public LightGroup[] Groups { get { return groups; } }

    /// <summary>同物体的灯光仲裁中枢（运行时自动获取或补挂）。</summary>
    public MetroLightController LightController { get { return lightController; } }

    [Header("灯组（按熄灭顺序排列）")]
    [SerializeField] private LightGroup[] groups;
    [SerializeField] private MetroLightController lightController;

    [Header("世界范围（判定玩家是否身处 Metro，盒形）")]
    [SerializeField] private Vector3 zoneCenter = new Vector3(-34f, 11f, 120f);
    [SerializeField] private Vector3 zoneSize = new Vector3(72f, 42f, 204f);

    [Header("节奏与耗电")]
    [Tooltip("每段的熄灭间隔（秒）。测试时可临时调小观察效果。")]
    [SerializeField] private float segmentInterval = 90f;
    [Tooltip("停电开始后每秒掉电量")]
    [SerializeField] private float baseDrain = 1f;
    [Tooltip("玩家所在区段已熄灭时的掉电倍率（提案：黑暗中 1.5 倍）")]
    [SerializeField] private float darknessMultiplier = 1.5f;
    [Tooltip("玩家离最近灯组不超过该距离视为身处该区段")]
    [SerializeField] private float segmentRadius = 18f;

    [Header("重访重武装（P1-5 口径 B：只复位威胁层，灯组进度保留）")]
    [Tooltip("停电中重进站的缓冲：下一组灯至少还要多少秒才熄（timer 夹到 segmentInterval − 该值，只往下夹）")]
    [SerializeField] private float revisitGraceSeconds = 10f;
    [Tooltip("停电中重进站的提示；{0} = 缓冲秒数")]
    [SerializeField] private string revisitBlackoutHint = "站还是你离开时的样子——下一组灯 {0} 秒后熄";

    [Header("复明演出（走查 2026-12-20 第 17 条）")]
    [Tooltip("灯组从配电室（南）往北依次点亮，每组间隔秒")]
    [SerializeField] private float restoreCascadeStep = 0.35f;
    [Tooltip("每组点亮时一声继电器合闸（3D，落在灯组位置）；开头那声全站低涌也用它。Stage7 接 breaker_surge.wav")]
    [SerializeField] private AudioClip restoreCascadeClip;
    [SerializeField] private float restoreCascadeVolume = 0.4f;

    private Coroutine cascadeRoutine;

    private int killedCount;
    private float timer;
    private bool restored;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        OnPowerRestored = null;
        OnVisitBegin = null;
        PowerRestored = false;
    }

    private void Awake()
    {
        EnsureLightController();
    }

    private void OnEnable()
    {
        EnsureLightController();
        SceneManager.sceneLoaded += HandleSingleSceneLoaded;
    }

    private void OnDisable()
    {
        MetroPacing.Leave(this);
        SceneManager.sceneLoaded -= HandleSingleSceneLoaded;
        // 级联半途被卸载：把还没点亮的灯组一次性对齐到逻辑态，别留半明半暗
        if (cascadeRoutine != null)
        {
            cascadeRoutine = null;
            if (lightController != null) lightController.RestoreAllBase();
        }
    }

    private void HandleSingleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 直接从表站 Play 时当前场景的 OnEnable 已订阅事件，不再清空本次进站的订阅者。
        if (mode == LoadSceneMode.Single && scene != gameObject.scene) ResetStaticState();
    }

    private void EnsureLightController()
    {
        if (lightController == null) lightController = GetComponent<MetroLightController>();
        if (lightController == null) lightController = gameObject.AddComponent<MetroLightController>();
        if (groups != null && groups.Length > 0) lightController.BindGroups(groups);
    }

    private void OnDestroy()
    {
        OnPowerRestored = null;
        OnVisitBegin = null;
        PowerRestored = false;
    }

    private void Update()
    {
        // 「玩家是否身处 Metro 世界内」必须每帧刷新，即使已经合闸复明。
        // 旧实现把这段放在 if (restored) return; 之后：复明那一刻 PlayerInZone 就冻结在
        // 最后一次的值（玩家正站在站内 → true），此后玩家跑去别的世界，Metro 的异常事件
        //（电磁风暴 / 幽灵进站）仍会照常触发——表现就是「在别的世界听到 Metro 的音效」。
        var player = PlayerRef.Root;
        bool inZone = player != null && InZone(player.position);
        PlayerInZone = inZone;
        MetroPacing.Tick(this);
        returningFromReverse = WorldPresence.Current == "MetroReverse";

        if (restored) return;

        if (!inZone)
        {
            // 玩家回实验室：环境耗电清零，熄灭进度保留（世界状态不回滚）
            SetDrain(0f);
            return;
        }

        if (groups == null || groups.Length == 0) return;

        timer += Time.deltaTime;
        if (timer >= segmentInterval && killedCount < groups.Length)
        {
            timer = 0f;
            EnsureLightController();
            if (lightController != null) lightController.SetBaseState(killedCount, false, true);
            else if (groups[killedCount] != null) groups[killedCount].SetOn(false);
            killedCount++;
            TensionMeter.Add(0.06f);
        }

        if (killedCount > 0)
        {
            // 手电开着 = 照明中，不吃黑暗加成（两难：开灯耗电、关灯加倍）
            bool dark = !PlayerGear.FlashlightOn && IsPlayerInDarkSegment(player);
            SetDrain(dark ? baseDrain * darknessMultiplier : baseDrain);
        }
        else SetDrain(0f);
    }

    /// <summary>
    /// 进站上升沿（唯一调用点 = PlayerInZone setter）。停电中重进站先把 timer 夹到 segmentInterval − revisitGraceSeconds
    /// （XF-revisit §5 B：原本「更黑、更狠、没有任何提示的继续」，现在至少 10 s 才熄下一组 + 一句提示），
    /// 再广播 OnVisitBegin 让威胁层各自复位一次性标记。灯组进度 / 谜题 / 拾取物 / 显形一律不动。
    /// </summary>
    private void HandleVisitBegin()
    {
        if (killedCount > 0)
        {
            // 只往下夹：原本就早于缓冲期的 timer 不动（那本来就更宽裕），别把重进站变成「延长停电」
            float cap = Mathf.Max(0f, segmentInterval - revisitGraceSeconds);
            if (timer > cap) timer = cap;
            HintToast.Show(string.Format(revisitBlackoutHint, Mathf.RoundToInt(revisitGraceSeconds)), 3f);
            Debug.Log("[MetroBlackout] 停电中重进站——timer 夹到 " + timer.ToString("F1") + "s（已熄 " + killedCount + " 组）");
        }
        if (OnVisitBegin != null) OnVisitBegin();
    }

    /// <summary>盒形世界判定：Metro 的 Z 区间与实验室天然分离（双世界常驻、零重叠）。</summary>
    private bool InZone(Vector3 p)
    {
        Vector3 d = p - zoneCenter;
        return Mathf.Abs(d.x) <= zoneSize.x * 0.5f
            && Mathf.Abs(d.y) <= zoneSize.y * 0.5f
            && Mathf.Abs(d.z) <= zoneSize.z * 0.5f;
    }

    public bool IsPlayerInDarkSegment(Transform player)
    {
        if (player == null || groups == null || groups.Length == 0) return false;
        int nearestIdx = -1;
        float best = float.MaxValue;
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] == null) continue;
            float d = Vector3.Distance(player.position, groups[i].transform.position);
            if (d < best) { best = d; nearestIdx = i; }
        }
        if (nearestIdx < 0 || best > segmentRadius) return false;
        // 读逻辑供电状态而不是瞬态闪烁：电磁风暴闪烁瞬间不会错误改变黑暗耗电判定
        return lightController != null ? !MetroPacing.IsLit(lightController, nearestIdx) : !groups[nearestIdx].IsOn;
    }

    private void SetDrain(float rate)
    {
        if (BatterySystem.Instance != null) BatterySystem.Instance.SetAmbientDrain(rate);
    }

    /// <summary>配电室电闸合对线后调用：全站复明（灯组从配电室往北依次点亮）、停止环境耗电、广播事件。</summary>
    public void RestoreAll()
    {
        if (restored) return;
        restored = true;
        MetroPacing.OnRestored();
        timer = 0f;
        killedCount = 0;
        EnsureLightController();
        if (lightController != null)
        {
            if (Application.isPlaying && isActiveAndEnabled) cascadeRoutine = StartCoroutine(RestoreCascadeRoutine());
            else lightController.RestoreAllBase();
        }
        else if (groups != null)
        {
            for (int i = 0; i < groups.Length; i++)
                if (groups[i] != null) groups[i].SetOn(true, false);
        }
        SetDrain(0f);
        PowerRestored = true;
        ContractSystem.NotifyFact(ContractWorldFact.MetroPower);
        if (OnPowerRestored != null) OnPowerRestored();
        Debug.Log("[MetroBlackout] 电闸合上——全站复明（灯组从配电室往北依次点亮）");
    }

    /// <summary>
    /// 复明级联（走查 2026-12-20 第 17 条）：先清掉异常覆写（BeginRestoreCascade），
    /// 再按 z 从南（配电室一侧）往北逐组「置真 + 闪两下」，每组一声继电器合闸——玩家站在配电平台上，
    /// 看见、听见电从脚下往站厅涌过去。结尾 RestoreAllBase 兜底对齐。
    /// </summary>
    private IEnumerator RestoreCascadeRoutine()
    {
        lightController.BeginRestoreCascade();

        var order = new int[groups == null ? 0 : groups.Length];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        System.Array.Sort(order, (a, b) =>
        {
            var ga = groups[a]; var gb = groups[b];
            float za = ga != null ? ga.transform.position.z : float.MaxValue;
            float zb = gb != null ? gb.transform.position.z : float.MaxValue;
            return za.CompareTo(zb);
        });

        // 开头一声全站低涌：合闸那一下的电流涌动，不管玩家站在哪都听得见
        PlayCascadeSound(transform.position, 0.75f, restoreCascadeVolume * 0.9f, false);
        for (int k = 0; k < order.Length; k++)
        {
            var g = groups[order[k]];
            if (g == null) continue;
            // 逻辑供电跟着灯走：轮到这组才置真。提前全置真会被级联期间的 ApplyGroup 直接点亮
            lightController.SetBaseState(order[k], true, false);
            g.PlayRestoreFlicker();
            PlayCascadeSound(g.transform.position, 1.3f + k * 0.06f, restoreCascadeVolume, true);
            yield return new WaitForSeconds(restoreCascadeStep);
        }
        yield return new WaitForSeconds(0.35f);   // 等最后一组闪完再对齐，别把它的演出掐掉
        lightController.RestoreAllBase();
        cascadeRoutine = null;
    }

    /// <summary>级联里的每一声：临时音源，放完自毁；3D 的落在灯组位置。挂进本物体的场景，别落进当前活动场景——世界音频隔离按场景静音。</summary>
    private void PlayCascadeSound(Vector3 pos, float pitch, float volume, bool spatial)
    {
        if (restoreCascadeClip == null) return;
        var go = new GameObject("复明级联声");
        go.transform.position = pos;
        if (gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        var src = go.AddComponent<AudioSource>();
        src.clip = restoreCascadeClip;
        src.pitch = pitch;
        src.volume = volume;
        src.spatialBlend = spatial ? 1f : 0f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 4f;
        src.maxDistance = 70f;
        src.dopplerLevel = 0f;
        src.Play();
        Destroy(go, restoreCascadeClip.length / Mathf.Max(0.3f, pitch) + 0.2f);
    }
}
