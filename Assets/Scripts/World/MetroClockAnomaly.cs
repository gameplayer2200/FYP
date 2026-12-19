using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Metro「03:15 异常报时与静默凝视规则」（World）：
/// 充分利用 Metro 站厅与隧道里两座死停在 03:15 的落地站钟，打造反直觉心理规则玩法：
///   · 进站后定期响起 03:15 异常钟声，站钟指针倒转抽动并升起冷白回声光环；
///   · 规则：**听见报时不要奔跑**——玩家只需站在黄线/安全岛内停步静默满 3.5 秒（水平移速低于阈值且不按冲刺），
///     回声平息后立即应急补电 +15，并在安全岛地面凝结一件高价值废料「03:15 停摆铜铃」（20 回收点数，每次进站最多凝结 2 次）；
///   · 若在报时期间惊慌冲刺乱跑，立即触发「时间失步」惩罚：电量 -12 + 震屏 + 周围灯组骤暗 3.2 秒，报时中断。
///   · 自动避开末班进站（MetroLastArrival）与撤离冲刺段，绝不互相打架。
/// </summary>
public class MetroClockAnomaly : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private MetroLastArrival lastArrival;
    [SerializeField] private MetroLastTrainRush rush;
    [SerializeField] private MetroStationClock[] clocks;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip chimeClip;
    [SerializeField] private AudioClip resolveClip;
    [Tooltip("报时平息后在安全岛凝结出的废料预制件（ScrapPickup，20 点）")]
    [SerializeField] private GameObject echoRewardPrefab;
    [SerializeField] private Material haloMaterial;

    [Header("节奏与规则")]
    [SerializeField] private float firstDelay = 80f;
    [SerializeField] private float minInterval = 140f;
    [SerializeField] private float maxInterval = 210f;
    [SerializeField] private int maxSpawnsPerVisit = 2;
    [SerializeField] private float echoWindowSeconds = 9f;
    [SerializeField] private float calmRequiredSeconds = 3.5f;
    [SerializeField] private float maxCalmSpeed = 2.6f;
    [SerializeField] private float runPenaltyDrain = 12f;
    [SerializeField] private float calmRechargeBonus = 15f;
    [SerializeField] private Vector3 safeIslandCenterXZ = new Vector3(-47.5f, 94.03f, 130f);

    private float nextIn;
    private bool active;
    private float activeUntil;
    private float calmTimer;
    private int spawnsThisVisit;
    private MetroStationClock activeClock;
    private GameObject activeHalo;
    private MaterialPropertyBlock haloBlock;
    private Vector3 lastPlayerPos;
    private GameObject lastSpawnedReward;

    public bool IsActive { get { return active; } }
    public float CalmProgress { get { return active ? Mathf.Clamp01(calmTimer / Mathf.Max(0.1f, calmRequiredSeconds)) : 0f; } }
    public int SpawnsThisVisit { get { return spawnsThisVisit; } }
    public int PenaltiesTriggered { get; private set; }
    public int ResolvedCount { get; private set; }
    public GameObject LastSpawnedReward { get { return lastSpawnedReward; } }

    private void OnEnable()
    {
        nextIn = firstDelay;
        if (clocks == null || clocks.Length == 0) clocks = FindObjectsOfType<MetroStationClock>(true);
        if (blackout == null) blackout = FindObjectOfType<MetroBlackout>(true);
        if (lastArrival == null) lastArrival = FindObjectOfType<MetroLastArrival>(true);
        if (rush == null) rush = FindObjectOfType<MetroLastTrainRush>(true);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        CleanupHalo();
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
        active = false;
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (blackout == null || !blackout.PlayerInZone) return;

        if (active)
        {
            TickActiveEcho();
            return;
        }

        // 末班进站或撤离冲刺段不打架
        if (lastArrival != null && (lastArrival.Running || lastArrival.Fired)) return;
        if (rush != null && rush.IsRushing) return;

        nextIn -= Time.deltaTime;
        if (nextIn <= 0f)
        {
            nextIn = Random.Range(minInterval, maxInterval);
            TriggerNow();
        }
    }

    /// <summary>立刻触发一次 03:15 异常报时（亦供 Play 测试直接驱动）。</summary>
    public bool TriggerNow()
    {
        if (active) return false;
        if (lastArrival != null && lastArrival.Running) return false;

        var player = PlayerRef.Root;
        if (player == null) return false;
        if (clocks == null || clocks.Length == 0) clocks = FindObjectsOfType<MetroStationClock>(true);

        activeClock = PickNearestClock(player.position);
        if (activeClock != null) activeClock.BeginReverseSpin(echoWindowSeconds);

        active = true;
        activeUntil = Time.time + echoWindowSeconds;
        calmTimer = 0f;
        lastPlayerPos = player.position;

        if (sfxSource != null)
        {
            if (activeClock != null) sfxSource.transform.position = activeClock.transform.position;
            if (chimeClip != null) sfxSource.PlayOneShot(chimeClip, 0.9f);
        }

        TensionMeter.Add(0.08f);
        HintToast.Show("03:15 回声报时——别奔跑！在黄线内静默 " + calmRequiredSeconds.ToString("F1") + " 秒。", 4.5f);
        CreateHalo(activeClock != null ? activeClock.transform.position + Vector3.up * 1.4f : player.position + Vector3.up * 2.2f);
        StartCoroutine(PulseClockLightsRoutine());
        return true;
    }

    private void TickActiveEcho()
    {
        var player = PlayerRef.Root;
        if (player == null || Time.time >= activeUntil)
        {
            // 超时未达成但也没乱跑：温和结束
            EndEcho(false, false);
            return;
        }

        // 水平速度 + Shift 冲刺检测
        float dt = Mathf.Max(0.0001f, Time.deltaTime);
        Vector3 delta = player.position - lastPlayerPos;
        delta.y = 0f;
        float speed = delta.magnitude / dt;
        lastPlayerPos = player.position;

        bool sprinting = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && speed > 0.6f;
        if (speed > maxCalmSpeed || sprinting)
        {
            // 惊慌奔跑 → 触发时间失步惩罚
            PenaltiesTriggered++;
            if (BatterySystem.Instance != null) BatterySystem.Instance.Drain(runPenaltyDrain);
            CameraShake.Impulse(0.10f, 0.5f, 22f);
            TensionMeter.Add(0.14f);
            if (sfxSource != null && chimeClip != null) sfxSource.PlayOneShot(chimeClip, 1.0f);
            HintToast.Show("你惊动了 03:15 的回声——报时期间别奔跑！（电量 -" + Mathf.RoundToInt(runPenaltyDrain) + "）", 3.8f);
            StartCoroutine(DesyncBlackoutRoutine());
            EndEcho(false, true);
            return;
        }

        // 保持冷静：推进静默进度（光环越收越亮，给玩家明确视觉进度反馈）
        calmTimer += dt;
        UpdateHalo();

        if (calmTimer >= calmRequiredSeconds)
        {
            ResolveSuccess(player.position);
        }
    }

    private void ResolveSuccess(Vector3 playerPos)
    {
        ResolvedCount++;
        if (BatterySystem.Instance != null && calmRechargeBonus > 0f)
            BatterySystem.Instance.Recharge(calmRechargeBonus);

        if (sfxSource != null && resolveClip != null) sfxSource.PlayOneShot(resolveClip, 0.85f);

        GameObject spawned = null;
        if (spawnsThisVisit < maxSpawnsPerVisit && echoRewardPrefab != null)
        {
            spawnsThisVisit++;
            Vector3 drop = ComputeSafeDropPos(playerPos);
            spawned = Instantiate(echoRewardPrefab, drop + Vector3.up * 0.08f, Quaternion.Euler(0f, 35f, 0f));
            spawned.name = "03:15_停摆铜铃";
            lastSpawnedReward = spawned;
        }

        HintToast.Show(spawned != null
            ? "回声平息——安全岛上凝结出「03:15 停摆铜铃」（20 点废料），应急补电 +" + Mathf.RoundToInt(calmRechargeBonus) + "%！"
            : "回声平息——应急电容补电 +" + Mathf.RoundToInt(calmRechargeBonus) + "%！",
            4.2f);

        EndEcho(true, false);
    }

    private Vector3 ComputeSafeDropPos(Vector3 playerPos)
    {
        // 固定落在安全岛（x ∈ [-49.5, -45.6]）玩家前方 1.4m 处，绝不落到带电轨排上
        float z = Mathf.Clamp(playerPos.z + 1.4f, 45f, 152f);
        float x = Mathf.Clamp(safeIslandCenterXZ.x, -49.4f, -45.6f);
        Vector3 candidate = new Vector3(x, playerPos.y + 0.5f, z);
        RaycastHit hit;
        if (Physics.Raycast(candidate, Vector3.down, out hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            return new Vector3(x, hit.point.y + 0.05f, z);
        return new Vector3(x, 94.08f, z);
    }

    private void EndEcho(bool resolved, bool penalized)
    {
        active = false;
        CleanupHalo();
        if (!resolved && !penalized)
            HintToast.Show("03:15 的钟声消散在了隧道深处……", 2.5f);
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
    }

    private IEnumerator PulseClockLightsRoutine()
    {
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl == null) yield break;
        int idx = activeClock != null ? ctrl.FindNearestGroupIndex(activeClock.transform.position) : 0;
        if (idx < 0) yield break;
        for (int i = 0; i < 4 && active; i++)
        {
            ctrl.SetOverride(this, MetroLightController.PriorityAnomaly, idx, i % 2 == 0);
            yield return new WaitForSeconds(0.22f);
        }
        ctrl.ClearOverrides(this);
    }

    private IEnumerator DesyncBlackoutRoutine()
    {
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl == null) yield break;
        ctrl.SetAllOverride(this, MetroLightController.PriorityHighScare, false);
        yield return new WaitForSeconds(3.2f);
        ctrl.ClearOverrides(this);
    }

    private MetroStationClock PickNearestClock(Vector3 playerPos)
    {
        if (clocks == null || clocks.Length == 0) return null;
        MetroStationClock best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < clocks.Length; i++)
        {
            if (clocks[i] == null) continue;
            float d = Vector3.Distance(playerPos, clocks[i].transform.position);
            if (d < bestDist) { bestDist = d; best = clocks[i]; }
        }
        return best;
    }

    private void CreateHalo(Vector3 pos)
    {
        CleanupHalo();
        if (haloMaterial == null) return;
        activeHalo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        activeHalo.name = "03:15_回声光环";
        Destroy(activeHalo.GetComponent<Collider>());
        activeHalo.transform.SetParent(transform, false);
        activeHalo.transform.position = pos;
        var r = activeHalo.GetComponent<Renderer>();
        r.sharedMaterial = haloMaterial;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private void UpdateHalo()
    {
        if (activeHalo == null) return;
        var cam = Camera.main;
        Vector3 eye = cam != null ? cam.transform.position : activeHalo.transform.position + Vector3.back * 5f;
        Vector3 toEye = activeHalo.transform.position - eye;
        toEye.y = 0f;
        if (toEye.sqrMagnitude > 0.01f) activeHalo.transform.rotation = Quaternion.LookRotation(toEye.normalized);
        float k = CalmProgress;
        activeHalo.transform.localScale = Vector3.one * Mathf.Lerp(1.9f, 0.7f, k);
        var r = activeHalo.GetComponent<Renderer>();
        if (r != null)
        {
            if (haloBlock == null) haloBlock = new MaterialPropertyBlock();
            haloBlock.SetColor("_EmissionColor", Color.Lerp(new Color(0.55f, 0.88f, 1f), new Color(0.45f, 1.4f, 1.1f), k) * 2.2f);
            r.SetPropertyBlock(haloBlock);
        }
    }

    private void CleanupHalo()
    {
        if (activeHalo != null) { Destroy(activeHalo); activeHalo = null; }
    }
}
