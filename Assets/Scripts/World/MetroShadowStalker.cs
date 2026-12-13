using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Metro 黑暗畏光潜行存在（World）：**只看不追，纯规则心理恐怖**（无武器、非追砍怪）。
///
/// 核心规则（深度耦合 Metro 的「手电耗电 vs 黑暗加倍」资源两难）：
///   1. 停电 ≥ minKilledGroups（默认 2 组）后在暗区锚点出没；全站复明后退散（末班冲刺段可短暂返场）；
///   2. 玩家直视它（≤34° 且无遮挡）→ **完全静止**；
///   3. 玩家开启手电筒正面照射 ≥1.5 秒 → **被强光逼退**（闪退消失并进入冷却）；
///   4. 玩家背对且不在光束中 → 沿不可见锚点悄然逼近，并令附近灯组短暂闪动作为空间预警；
///   5. 贴身 ≤3.2m 且玩家未直视/未照亮 → 掠袭扣电（TakeHit）+ 惊吓闪退，绝不连续卡死玩家。
/// </summary>
public class MetroShadowStalker : MonoBehaviour
{
    [Header("总开关与门槛")]
    [Tooltip("一键开关：关掉后本存在完全静默")]
    [SerializeField] private bool stalkerEnabled = true;
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private MetroLastTrainRush lastTrainRush;
    [Tooltip("至少熄灭多少组灯后才开始出没")]
    [SerializeField] private int minKilledGroups = 2;

    [Header("锚点与模型")]
    [Tooltip("潜行锚点列表（隧道 B / 隧道 A 暗角 / 上层大厅）")]
    [SerializeField] private Transform[] anchors;
    [Tooltip("可视化轮廓根节点（显隐切换对象）")]
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private float chestHeight = 1.45f;

    [Header("视线与手电规则")]
    [SerializeField] private float observeAngle = 34f;
    [SerializeField] private float observeDistance = 30f;
    [SerializeField] private float beamAngle = 22f;
    [SerializeField] private float beamDistance = 18f;
    [SerializeField] private float repelDuration = 1.5f;
    [SerializeField] private float repelCooldown = 22f;
    [SerializeField] private LayerMask blockerMask = ~0;

    [Header("逼近节奏与掠袭")]
    [SerializeField] private float moveIntervalMin = 10f;
    [SerializeField] private float moveIntervalMax = 18f;
    [SerializeField] private float unseenBeforeMove = 1.2f;
    [SerializeField] private float minJumpDistToPlayer = 5.5f;
    [SerializeField] private float maxJumpDistToPlayer = 32f;
    [SerializeField] private float dangerRadius = 3.2f;
    [SerializeField] private float caughtCooldown = 35f;

    [Header("音效")]
    [SerializeField] private AudioSource fxSource;
    [SerializeField] private AudioClip shiftClip;
    [SerializeField] private AudioClip repelClip;
    [SerializeField] private AudioClip ambushClip;

    private int currentAnchor = -1;
    private float moveTimer = 8f;
    private float unseenTimer;
    private float beamExposure;
    private float hideTimer;
    private bool manifest;

    public bool IsManifest { get { return manifest; } }
    public bool IsObserved { get; private set; }
    public bool IsIlluminated { get; private set; }

    private void Awake()
    {
        SetVisible(false);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
        SetVisible(false);
        manifest = false;
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (!ShouldBeActive())
        {
            if (manifest) Banish(0f);
            return;
        }

        var player = PlayerRef.Root;
        var cam = PlayerRef.Camera;
        if (player == null || cam == null || anchors == null || anchors.Length == 0) return;

        float dt = Time.deltaTime;
        if (hideTimer > 0f)
        {
            hideTimer -= dt;
            return;
        }

        if (!manifest)
        {
            moveTimer -= dt;
            if (moveTimer <= 0f)
            {
                if (TryJumpToAnchor(player, cam, false))
                    moveTimer = Random.Range(moveIntervalMin, moveIntervalMax);
                else
                    moveTimer = 3f;
            }
            return;
        }

        // 面向玩家（仅水平转）
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);

        // 判定直视与手电照射
        IsObserved = CheckInCone(cam, observeAngle, observeDistance);
        IsIlluminated = PlayerGear.FlashlightOn && CheckInCone(cam, beamAngle, beamDistance);

        if (IsIlluminated)
        {
            beamExposure += dt;
            unseenTimer = 0f;
            // 被手电照到微微颤动提示“它怕光”
            if (visualRoot != null)
                visualRoot.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 55f) * 0.04f, 0f, 0f);
            if (beamExposure >= repelDuration)
            {
                if (fxSource != null && repelClip != null) fxSource.PlayOneShot(repelClip, 0.85f);
                HintToast.Show("强光逼退了黑暗里的轮廓", 2.5f);
                Banish(repelCooldown);
                return;
            }
        }
        else
        {
            beamExposure = Mathf.Max(0f, beamExposure - dt * 1.5f);
            if (visualRoot != null) visualRoot.transform.localPosition = Vector3.zero;
        }

        if (IsObserved)
        {
            unseenTimer = 0f;
            TensionMeter.Add(dt * 0.025f);
            return; // 直视即彻底静止
        }

        unseenTimer += dt;

        // 贴身且背对未照亮 → 掠袭扣电后闪退
        float dist = Vector3.Distance(player.position, transform.position);
        if (dist <= dangerRadius && unseenTimer >= 0.45f)
        {
            TriggerAmbush();
            return;
        }

        moveTimer -= dt;
        if (moveTimer <= 0f && unseenTimer >= unseenBeforeMove)
        {
            TryJumpToAnchor(player, cam, true);
            moveTimer = Random.Range(moveIntervalMin, moveIntervalMax);
        }
    }

    private bool ShouldBeActive()
    {
        if (!stalkerEnabled || blackout == null || !blackout.PlayerInZone) return false;
        if (lastTrainRush != null && lastTrainRush.IsRushing) return true;
        return !blackout.IsRestored && blackout.KilledGroups >= minKilledGroups;
    }

    private bool TryJumpToAnchor(Transform player, Camera cam, bool preferCloser)
    {
        float curDist = manifest ? Vector3.Distance(player.position, transform.position) : float.MaxValue;
        var candidates = new List<int>();
        var ctrl = blackout != null ? blackout.LightController : null;

        for (int i = 0; i < anchors.Length; i++)
        {
            if (i == currentAnchor || anchors[i] == null) continue;
            Vector3 p = anchors[i].position;
            float d = Vector3.Distance(player.position, p);
            if (d < minJumpDistToPlayer || d > maxJumpDistToPlayer) continue;
            if (preferCloser && d >= curDist - 1.5f && curDist < 16f) continue;

            // 绝不在玩家正眼皮底下凭空出现
            Vector3 toAnchor = (p + Vector3.up * chestHeight) - cam.transform.position;
            if (Vector3.Angle(cam.transform.forward, toAnchor) < 52f) continue;

            // 优先挑已熄灯区段的锚点；如果全暗或冲刺段则全部允许
            int gIdx = ctrl != null ? ctrl.FindNearestGroupIndex(p) : -1;
            bool inDark = gIdx < 0 || ctrl == null || !ctrl.GetBaseLit(gIdx);
            if (inDark || (lastTrainRush != null && lastTrainRush.IsRushing))
                candidates.Add(i);
        }

        if (candidates.Count == 0) return false;

        // 选离玩家相对更近的前两个候选之一，避免完全随机乱跳
        candidates.Sort((a, b) =>
            Vector3.Distance(player.position, anchors[a].position)
            .CompareTo(Vector3.Distance(player.position, anchors[b].position)));
        int pick = candidates[Random.Range(0, Mathf.Min(2, candidates.Count))];

        currentAnchor = pick;
        transform.position = anchors[pick].position;
        manifest = true;
        beamExposure = 0f;
        unseenTimer = 0f;
        SetVisible(true);

        if (fxSource != null && shiftClip != null) fxSource.PlayOneShot(shiftClip, 0.7f);
        StartCoroutine(PulseNearestLightRoutine(transform.position));
        return true;
    }

    private void TriggerAmbush()
    {
        if (BatterySystem.Instance != null) BatterySystem.Instance.TakeHit();
        CameraShake.Impulse(0.14f, 0.6f, 24f);
        TensionMeter.Add(0.25f);
        if (fxSource != null && ambushClip != null) fxSource.PlayOneShot(ambushClip, 0.95f);
        HintToast.Show("黑暗里有东西掠过了你的后背——开灯或盯住它！", 3.5f);
        StartCoroutine(AmbushBlinkRoutine());
        Banish(caughtCooldown);
    }

    private IEnumerator PulseNearestLightRoutine(Vector3 pos)
    {
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl == null) yield break;
        int idx = ctrl.FindNearestGroupIndex(pos);
        if (idx < 0) yield break;
        // 短暂异动提示玩家暗影换位了
        ctrl.SetOverride(this, MetroLightController.PriorityAmbient, idx, true);
        yield return new WaitForSeconds(0.12f);
        ctrl.SetOverride(this, MetroLightController.PriorityAmbient, idx, false);
        yield return new WaitForSeconds(0.35f);
        ctrl.ClearOverrides(this);
    }

    private IEnumerator AmbushBlinkRoutine()
    {
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl == null) yield break;
        ctrl.SetAllOverride(this, MetroLightController.PriorityHighScare, false);
        yield return new WaitForSeconds(0.65f);
        ctrl.ClearOverrides(this);
    }

    private void Banish(float cooldown)
    {
        manifest = false;
        IsObserved = false;
        IsIlluminated = false;
        beamExposure = 0f;
        currentAnchor = -1;
        hideTimer = cooldown;
        if (visualRoot != null) visualRoot.transform.localPosition = Vector3.zero;
        SetVisible(false);
    }

    private void SetVisible(bool on)
    {
        if (visualRoot != null) visualRoot.SetActive(on);
        else
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }
    }

    private bool CheckInCone(Camera cam, float totalAngle, float maxDist)
    {
        Vector3 eye = cam.transform.position;
        Vector3 target = transform.position + Vector3.up * chestHeight;
        Vector3 delta = target - eye;
        float dist = delta.magnitude;
        if (dist > maxDist || dist < 0.05f) return false;
        if (Vector3.Angle(cam.transform.forward, delta) > totalAngle * 0.5f) return false;

        RaycastHit hit;
        if (Physics.Raycast(eye, delta / dist, out hit, dist, blockerMask, QueryTriggerInteraction.Ignore))
        {
            // 命中自己或玩家自己都算无遮挡
            if (hit.transform.IsChildOf(transform)) return true;
            if (PlayerRef.Root != null && hit.transform.IsChildOf(PlayerRef.Root)) return true;
            return false;
        }
        return true;
    }
}
