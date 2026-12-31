using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Metro「03:15 异常报时与静默凝视规则」（World）：
/// 充分利用 Metro 站厅与隧道里两座死停在 03:15 的落地站钟，打造反直觉心理规则玩法：
///   · 进站后定期响起 03:15 异常钟声，站钟指针倒转抽动并升起冷白回声光环；
///   · 规则：**听见报时不要奔跑**——玩家在黄线内停步或以正常走速行走 3.5 秒，
///     回声平息后立即应急补电 +15，并在安全岛地面凝结一件高价值废料「03:15 停摆铜铃」（20 回收点数，每次进站最多凝结 2 次）；
///   · 若在报时期间惊慌冲刺乱跑，立即触发「时间失步」惩罚：电量 -12 + 震屏 + 周围灯组骤暗 3.2 秒，报时中断。
///   · 钟走轨活（提案 §5.2 / M1 §9 N1）：报时 9 秒内站厅轨排「活」一次——踩上去同样失步（掀退由 MetroTrackHazard 做，
///     首次只掀不罚、教学独立记）；补电只在电量 <50% 时发放；铜铃每次进站最多凝结 2 次（随 MetroBlackout.OnVisitBegin 复位）。
///   · 自动避开末班进站（MetroLastArrival）与撤离冲刺段，绝不互相打架。
/// </summary>
public class MetroClockAnomaly : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private MetroLastArrival lastArrival;
    [SerializeField] private MetroLastTrainRush rush;
    [Tooltip("轨道规则（钟走轨活：报时峰值内踩站厅轨排 → 失步）。空则运行时 FindObjectsOfType。")]
    [SerializeField] private MetroTrackHazard hazard;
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
    // 空载步行 3 m/s，最重负载冲刺 6 × 0.55 = 3.3 m/s。按实际水平位移判定。
    [SerializeField] private float maxCalmSpeed = 3.25f;
    [SerializeField] private float runPenaltyDrain = 12f;
    [SerializeField] private float calmRechargeBonus = 15f;
    [Tooltip("静默奖励的补电只在电量低于此百分比时发放（提案 §5.2：去掉「无限电站」）")]
    [SerializeField] private float rechargeBelowPercent = 50f;
    [SerializeField] private Vector3 safeIslandCenterXZ = new Vector3(-47.5f, 94.03f, 130f);

    private float nextIn;
    internal float NextIn => Mathf.Max(0f, nextIn);
    private bool active;
    private float activeUntil;
    private float judgeGraceUntil;
    private float calmTimer;
    private float speedWindowTime;
    private float speedWindowDist;
    private int spawnsThisVisit;
    private MetroStationClock activeClock;
    private GameObject activeHalo;
    private Material haloInstance;
    private MaterialPropertyBlock haloBlock;
    private Vector3 lastPlayerPos;
    private GameObject lastSpawnedReward;
    /// <summary>已订阅 OnChimeDesync 的那份 MetroTrackHazard（引用是运行时找的，不落场景）。</summary>
    private MetroTrackHazard boundHazard;

    public bool IsActive { get { return active; } }
    public float CalmProgress { get { return active ? Mathf.Clamp01(calmTimer / Mathf.Max(0.1f, calmRequiredSeconds)) : 0f; } }
    public int SpawnsThisVisit { get { return spawnsThisVisit; } }
    public int ResolvedCount { get; private set; }
    public GameObject LastSpawnedReward { get { return lastSpawnedReward; } }
    public int PenaltiesTriggered { get; private set; }
    /// <summary>最近一次静默奖励是否真的补了电（Play 测试读它；电量 ≥ rechargeBelowPercent 时为 false）。</summary>
    public bool LastResolveRecharged { get; private set; }

    private void OnEnable()
    {
        // Q1=A 重访重武装：每次进站（PlayerInZone 上升沿）铜铃次数归零。事件由 MetroBlackout 提供（照 OnPowerRestored 的写法）。
        MetroBlackout.OnVisitBegin += HandleVisitBegin;
        BindHazard();
        nextIn = firstDelay;
        if (clocks == null || clocks.Length == 0) clocks = FindObjectsOfType<MetroStationClock>(true);
        if (blackout == null) blackout = FindObjectOfType<MetroBlackout>(true);
        if (lastArrival == null) lastArrival = FindObjectOfType<MetroLastArrival>(true);
        if (rush == null) rush = FindObjectOfType<MetroLastTrainRush>(true);
    }

    private void OnDisable()
    {
        MetroBlackout.OnVisitBegin -= HandleVisitBegin;
        StopAllCoroutines();
        // 报时半途中组件下线：别把轨排留在「活」的状态
        if (hazard != null) hazard.EndChimePeak();
        if (boundHazard != null) boundHazard.OnChimeDesync -= HandleChimeDesync;
        boundHazard = null;
        if (active && activeClock != null) activeClock.StopHands();
        CleanupHalo();
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
        active = false;
    }

    internal void InterruptEcho()
    {
        if (!active) return;
        if (sfxSource) sfxSource.Stop();
        EndEcho(false, false, true);
    }

    private void Update()
    {
        if (GamePause.Paused) return;

        // 报时进行中优先做离站 / 末班进站互斥清理，绝不把光环或惩罚留成脏状态
        if (active)
        {
            if (blackout == null || !blackout.PlayerInZone || MetroPacing.Interrupt
                || (lastArrival != null && (lastArrival.Running || lastArrival.Fired))
                || (rush != null && rush.IsRushing))
            {
                InterruptEcho();
                return;
            }
            TickActiveEcho();
            return;
        }

        if (blackout == null || !blackout.PlayerInZone) return;
        if (lastArrival != null && (lastArrival.Running || lastArrival.Fired)) return;
        if (rush != null && rush.IsRushing) return;

        nextIn = Mathf.Max(0f, nextIn - Time.deltaTime);
        if (nextIn <= 0f && MetroPacing.Ready(this, "指针开始倒转。离开轨排，听到钟声后站定。"))
        {
            nextIn = Random.Range(minInterval, maxInterval);
            TriggerNow();
        }
    }

    /// <summary>立刻触发一次 03:15 异常报时（亦供 Play 测试直接驱动）。</summary>
    public bool TriggerNow()
    {
        if (active) return false;
        if (lastArrival != null && (lastArrival.Running || lastArrival.Fired)) return false;
        if (rush != null && rush.IsRushing) return false;

        var player = PlayerRef.Root;
        if (player == null) return false;
        if (clocks == null || clocks.Length == 0) clocks = FindObjectsOfType<MetroStationClock>(true);

        activeClock = PickNearestClock(player.position);
        if (activeClock != null) activeClock.BeginReverseSpin(echoWindowSeconds);

        active = true;
        activeUntil = Time.time + echoWindowSeconds;
        judgeGraceUntil = Time.time + 0.75f;
        calmTimer = 0f;
        speedWindowTime = 0f;
        speedWindowDist = 0f;
        lastPlayerPos = player.position;

        // 钟走轨活：报时 9 秒内站厅轨排「活」一次——峰值随报时开始 / 结束同步开关（EndEcho / OnDisable 里关）
        BindHazard();
        if (hazard != null) hazard.BeginChimePeak();

        if (sfxSource != null)
        {
            if (activeClock != null) sfxSource.transform.position = activeClock.transform.position;
            if (chimeClip != null) sfxSource.PlayOneShot(chimeClip, 0.9f);
        }

        TensionMeter.Add(0.08f);
        HintToast.Show("03:15 回声报时——别奔跑，别站在轨排上；在黄线内静默 " + calmRequiredSeconds.ToString("F1") + " 秒。", 4.5f);
        CreateHalo(activeClock != null ? activeClock.transform.position + Vector3.up * 1.4f : player.position + Vector3.up * 2.2f);
        StartCoroutine(PulseClockLightsRoutine());
        return true;
    }

    private void TickActiveEcho() => TickEchoStep(Time.deltaTime);

    private void TickEchoStep(float dt)
    {
        var player = PlayerRef.Root;
        if (player == null || Time.time >= activeUntil)
        {
            // 超时未达成但也没乱跑：温和结束
            EndEcho(false, false, false);
            return;
        }

        // 单帧长卡顿 / 暂停恢复（dt > 0.5s）、0.75s 反应宽限期，或正被轨排掀退（钟走轨活 / 幽灵进站 / 带电轨排的分帧推移 ≈10 m/s，
        // 不是玩家在跑）：不误判奔跑，但静默仍照常推进——否则「首次只掀不罚」会被自己的掀退位移吃成一次冲刺罚
        bool beingPushed = hazard != null && hazard.IsPushing;
        if (dt <= 0.0001f || dt > 0.5f || Time.time < judgeGraceUntil || beingPushed)
        {
            lastPlayerPos = player.position;
            speedWindowTime = 0f;
            speedWindowDist = 0f;
            calmTimer += Mathf.Clamp(dt, 0f, 0.25f);
            UpdateHalo();
            if (calmTimer >= calmRequiredSeconds) ResolveSuccess(player.position);
            return;
        }

        Vector3 delta = player.position - lastPlayerPos;
        delta.y = 0f;
        lastPlayerPos = player.position;

        // 0.25s 滑动窗口平滑测速：屏蔽单帧物理推搡/瞬移跳变，仍稳定识别持续奔跑（4m/s）
        if (delta.magnitude > 4f)
        {
            speedWindowTime = 0f;
            speedWindowDist = 0f;
        }
        else
        {
            speedWindowTime += dt;
            speedWindowDist += delta.magnitude;
            if (speedWindowTime >= 0.25f)
            {
                float avgSpeed = speedWindowDist / speedWindowTime;
                speedWindowTime = 0f;
                speedWindowDist = 0f;

                // 电量过低、举盾或侧移时按住 Shift 仍然只能走，不能据此扣电。
                if (avgSpeed > maxCalmSpeed)
                {
                    ApplyDesync("你惊动了 03:15 的回声——报时期间别奔跑！（电量 -" + Mathf.RoundToInt(runPenaltyDrain) + "）");
                    return;
                }
            }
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
        // 提案 §5.2：补电只在电量 < rechargeBelowPercent 时发放——报时不再是「无限电站」；铜铃照常凝结
        bool recharged = false;
        if (BatterySystem.Instance != null && calmRechargeBonus > 0f && BatterySystem.Instance.Battery < rechargeBelowPercent)
        {
            BatterySystem.Instance.Recharge(calmRechargeBonus);
            recharged = true;
        }
        LastResolveRecharged = recharged;

        if (sfxSource != null && resolveClip != null) sfxSource.PlayOneShot(resolveClip, 0.85f);

        GameObject spawned = null;
        if (spawnsThisVisit < maxSpawnsPerVisit && echoRewardPrefab != null)
        {
            spawnsThisVisit++;
            Vector3 drop = ComputeSafeDropPos(playerPos);
            spawned = Instantiate(echoRewardPrefab, drop + Vector3.up * 0.04f, Quaternion.Euler(0f, 35f, 0f), transform);
            spawned.name = "03:15_停摆铜铃";
            lastSpawnedReward = spawned;
        }

        string where = playerPos.y > 99f ? "身边地面" : "安全岛上";
        string bonus = recharged ? "，应急补电 +" + Mathf.RoundToInt(calmRechargeBonus) + "%！" : "。";
        HintToast.Show(spawned != null
            ? "回声平息——" + where + "凝结出「03:15 停摆铜铃」（20 点废料）" + bonus
            : "回声平息——" + (recharged ? "应急电容补电 +" + Mathf.RoundToInt(calmRechargeBonus) + "%！" : "钟声散进了隧道深处。"),
            4.2f);

        EndEcho(true, false, false);
    }

    /// <summary>
    /// 「时间失步」惩罚：电量 -runPenaltyDrain + 震屏 + 周围灯组骤暗 3.2 秒，并中止报时。
    /// 报时期间冲刺（TickActiveEcho）与钟走轨活——踩站厅轨排（MetroTrackHazard.OnChimeDesync）共用同一套。
    /// </summary>
    private void ApplyDesync(string hint)
    {
        PenaltiesTriggered++;
        if (BatterySystem.Instance != null) BatterySystem.Instance.Drain(runPenaltyDrain);
        CameraShake.Impulse(0.10f, 0.5f, 22f);
        TensionMeter.Add(0.14f);
        if (sfxSource != null && chimeClip != null) sfxSource.PlayOneShot(chimeClip, 1.0f);
        HintToast.Show(hint, 3.8f);
        StartCoroutine(DesyncBlackoutRoutine());
        EndEcho(false, true, false);
    }

    /// <summary>钟走轨活：报时峰值内非首次踩站厅轨排。掀退由 MetroTrackHazard 做，这里施加与冲刺相同的失步惩罚并中止报时。</summary>
    private void HandleChimeDesync()
    {
        if (!active) return;
        ApplyDesync("你踩在轨排上听完了报时——时间失步！（电量 -" + Mathf.RoundToInt(runPenaltyDrain) + "）");
    }

    /// <summary>每次进站（MetroBlackout.PlayerInZone 上升沿）：铜铃凝结次数按进站重置（Q1=A 重访重武装）。</summary>
    private void HandleVisitBegin()
    {
        spawnsThisVisit = 0;
    }

    /// <summary>找到场景里的轨道规则并订阅它的钟走轨活回调（引用运行时找，不依赖场景序列化；重复调用幂等）。</summary>
    private void BindHazard()
    {
        if (hazard == null) hazard = FindObjectOfType<MetroTrackHazard>(true);
        if (hazard == null || hazard == boundHazard) return;
        if (boundHazard != null) boundHazard.OnChimeDesync -= HandleChimeDesync;
        hazard.OnChimeDesync += HandleChimeDesync;
        boundHazard = hazard;
    }

    private Vector3 ComputeSafeDropPos(Vector3 playerPos)
    {
        var root = PlayerRef.Root;
        Vector3 fwd = root != null ? root.forward : Vector3.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        else fwd.Normalize();

        Vector3 target;
        if (playerPos.y > 99f)
        {
            // 上层 L2：就地落在玩家前方 1.4m 同层地板上，不跨 55m 扔回一层
            target = playerPos + fwd * 1.4f;
        }
        else
        {
            // 安全岛中间保留通道，避开西侧行李架、站务桌和北口的充电候车区。
            float z = Mathf.Clamp(playerPos.z + fwd.z * 1.4f, 45f, 152f);
            float x = Mathf.Clamp(playerPos.x + fwd.x * 0.6f, -49.0f, -45.6f);
            if (Mathf.Abs(z - 127.22f) < 1f || (z > 135f && z < 138.3f) ||
                (z > 143.5f && z < 149.5f)) x = Mathf.Max(x, -48.25f);
            target = new Vector3(x, playerPos.y + 0.5f, z);
        }

        RaycastHit hit;
        if (Physics.Raycast(target + Vector3.up * 0.5f, Vector3.down, out hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            return new Vector3(target.x, hit.point.y + 0.05f, target.z);
        return new Vector3(target.x, playerPos.y + 0.05f, target.z);
    }

    private void EndEcho(bool resolved, bool penalized, bool silent)
    {
        active = false;
        MetroPacing.Recover();
        if (hazard != null) hazard.EndChimePeak();   // 报时结束 = 钟走轨活峰值结束（平息 / 中止 / 超时 / 离站都走这里）
        if (silent && activeClock != null) activeClock.StopHands();
        CleanupHalo();
        if (!silent && !resolved && !penalized)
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
        // Keep the shared Standard asset unmodified when enabling the halo.
        haloInstance = new Material(haloMaterial);
        haloInstance.EnableKeyword("_EMISSION");
        r.sharedMaterial = haloInstance;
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
        if (haloInstance != null) { Destroy(haloInstance); haloInstance = null; }
    }
}
