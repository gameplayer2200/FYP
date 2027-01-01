using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Metro「轨道规则」（World）：把隧道地表分成三类——轨排、过轨板 / 绝缘检修区、其余（安全岛 / 走道 / 站台）。
/// 四条规则共用同一套脚点判定（世界坐标矩形）。
///   1. <b>黄线规则</b>（复明前）：幽灵进站的峰值那几秒站在轨排上会被风压掀退，第一次只掀不罚；
///   2. <b>复电轨排</b>（复明后）：轨排带电，踩上去扣电并弹回，过轨板与绝缘检修区安全；
///   3. <b>末班进站</b>（冲刺段）：只提高裸轨电击，过轨板、检修区、车厢和临时接地始终安全。
///   4. <b>钟走轨活</b>（03:15 报时峰值，MetroClockAnomaly 驱动）：报时 9 s 内站厅段轨排「活」一次，
///      首次只掀不罚（独立 chimeTaught，不吃掉幽灵进站的教学），之后掀退 + 由 MetroClockAnomaly 施加失步惩罚。
/// 伤害 = <see cref="BatterySystem.Drain"/> + 镜头震动 + 张力，冷却内不重复；
/// 掀退沿用归途敲击的做法：用 CharacterController 分帧推移，不碰速度、不碰传送门。
/// 区域数据（世界坐标 XZ 矩形）由编辑器工具 MetroSceneDev.Stage9 写入。
/// </summary>
[DefaultExecutionOrder(20)]
public class MetroTrackHazard : MonoBehaviour
{
    /// <summary>一块 XZ 平面矩形区域（忽略高度：整条隧道的床面是同一块平面碰撞）。</summary>
    [System.Serializable]
    public class Zone
    {
        public string name;
        public float xMin, xMax, zMin, zMax;
        /// <summary>轨排专用的两个安全道中心 x（被掀退时朝更近的那个方向推）。</summary>
        public float safeXLeft, safeXRight;

        public bool Contains(Vector3 p, float edge = 0f)
        {
            return p.x >= xMin - edge && p.x <= xMax + edge
                && p.z >= zMin - edge && p.z <= zMax + edge;
        }
    }

    [Header("引用")]
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private GhostArrivalEvent ghost;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip zapClip;

    [Header("区域（世界坐标）")]
    [Tooltip("轨排：两条轨道各自的区段（钢轨外侧各放 0.3m 余量）")]
    public Zone[] tracks;
    [Tooltip("过轨板与绝缘检修区：复电后踩在这里不算踩轨排")]
    public Zone[] pads;

    [Header("黄线规则（幽灵进站峰值）")]
    [SerializeField] private float arrivalDrain = 25f;
    [SerializeField] private float arrivalPush = 3f;
    [SerializeField] private string arrivalTeachText = "风压把你从轨排上掀开——有车要进站时，别站在轨道上。";
    [SerializeField] private string arrivalHitText = "风压把你掀翻在轨道上。（电量 -25）";

    [Header("复电轨排")]
    [SerializeField] private float railDrain = 8f;
    [SerializeField] private float railPush = 1.2f;
    [SerializeField] private float railCooldown = 2f;
    [SerializeField] private string railText = "轨排带电！请走过轨板。";
    [Header("复电预警")]
    [Tooltip("合闸瞬间给一次预警（设计稿 gameplay-v2 §4.2「合闸瞬间提示」），不等玩家踩轨才教")]
    [SerializeField] private string railLiveText = "两侧轨排已通电。沿黄线内侧行走，横穿请走过轨板。";
    [Tooltip("延后这么久再弹：合闸那条「电闸合上」提示条同一帧先占屏，提示条是单槽、新的盖旧的")]
    [SerializeField] private float railLiveHintDelay = 2.6f;

    [Header("末班进站")]
    [SerializeField] private float surgeDrain = 12f;
    [SerializeField] private float surgePush = 3f;
    [SerializeField] private float surgeCooldown = 3f;
    [SerializeField] private string surgeText = "末班车进站！退回黄线内或走过轨板。";

    [Header("钟走轨活（03:15 报时峰值；MetroClockAnomaly 驱动）")]
    [Tooltip("站厅段的 z 范围：报时期间只有这一段的轨排会「活」（提案 §5.2：站厅轨排）。过轨板 / 检修区 / 接地保护内仍安全。")]
    [SerializeField] private float chimeHallZMin = 126f, chimeHallZMax = 142f;
    [SerializeField] private string chimeTeachText = "钟声一响，轨排把你掀开——站钟走针的时候，别站在轨道上。";

    private struct GroundZone
    {
        public Vector3 center;
        public float radiusSqr;
        public float expireAt;
        public bool warnedSoon;
    }

    private readonly List<GroundZone> activeGroundZones = new List<GroundZone>(4);

    private float cooldown;
    private bool pushing;
    private bool taughtThisPeak;
    /// <summary>钟走轨活是否已教过（实例字段：MetroTrackHazard 场景里只有一份，但按 AGENTS §7 #14 不做静态）。与幽灵进站的 TaughtArrival 分开记。</summary>
    private bool chimeTaught;
    private bool chimeTaughtThisPeak;

    /// <summary>复电后轨排是否带电。</summary>
    public bool IsLive { get; private set; }
    /// <summary>当前生效的临时接地回路数量（MetroSignalRelay 驱动）。</summary>
    public int ActiveGroundCount { get { return activeGroundZones.Count; } }
    /// <summary>幽灵进站是否处在峰值判定阶段（由 GhostArrivalEvent 的峰值事件驱动）。</summary>
    public bool IsArrivalPeak { get; private set; }
    /// <summary>03:15 报时峰值是否进行中（MetroClockAnomaly 报时开始 / 结束时驱动，持续 9 s）。</summary>
    public bool IsChimePeak { get; private set; }
    /// <summary>末班进站演出是否进行中（由 MetroLastArrival 驱动）。</summary>
    public bool IsSurging { get; private set; }
    /// <summary>黄线规则是否已经教过一次（之后开始扣电）。</summary>
    public bool TaughtArrival { get; private set; }
    /// <summary>钟走轨活是否已经教过一次（之后开始失步惩罚）。独立于 <see cref="TaughtArrival"/>：两者共用会让幽灵进站与报时的教学互相吃掉（M1 §9 N1）。</summary>
    public bool ChimeTaught { get { return chimeTaught; } }
    /// <summary>报时峰值内非首次踩站厅轨排：掀退由本组件做，「失步」惩罚（电量 -12 + 骤黑 3.2 s + 中止报时）由 MetroClockAnomaly 施加。</summary>
    public event System.Action OnChimeDesync;
    /// <summary>掀退进行中（CharacterController 分帧推移，约 0.3 s）。MetroClockAnomaly 用它把这段被迫位移排除在「报时期间奔跑」判定外。</summary>
    public bool IsPushing { get { return pushing; } }
    /// <summary>本局累计扣电次数（Play 测试读它）。</summary>
    public int Hits { get; private set; }
    /// <summary>最近一次判定的名字（teach / arrival / chimeTeach / chime / rail / surge，Play 测试读它）。</summary>
    public string LastEvent { get; private set; } = "";

    private void OnEnable()
    {
        MetroBlackout.OnPowerRestored += HandleRestored;
        if (MetroBlackout.PowerRestored) IsLive = true;
        if (ghost != null)
        {
            ghost.OnPeakBegin += HandlePeakBegin;
            ghost.OnPeakEnd += HandlePeakEnd;
        }
    }

    private void OnDisable()
    {
        MetroBlackout.OnPowerRestored -= HandleRestored;
        if (ghost != null)
        {
            ghost.OnPeakBegin -= HandlePeakBegin;
            ghost.OnPeakEnd -= HandlePeakEnd;
        }
        IsArrivalPeak = false;
        IsChimePeak = false;
        activeGroundZones.Clear();
    }

    private void HandleRestored()
    {
        IsLive = true;
        StartCoroutine(ShowRailLiveHintRoutine());
    }

    private IEnumerator ShowRailLiveHintRoutine()
    {
        yield return new WaitForSeconds(railLiveHintDelay);
        if (IsLive) HintToast.Show(railLiveText, 4f);
    }

    private void HandlePeakBegin() { IsArrivalPeak = true; taughtThisPeak = false; }
    private void HandlePeakEnd() { IsArrivalPeak = false; }

    public bool OnTrack(Vector3 p)
    {
        if (tracks == null) return false;
        for (int i = 0; i < tracks.Length; i++) if (tracks[i] != null && tracks[i].Contains(p)) return true;
        return false;
    }

    // Permanent insulation is checked before peak events. Give a little leeway at
    // the edge where the capsule still has a foot on the bevel of a crossing.
    const float PadEdge = .12f;

    public bool OnPad(Vector3 p)
    {
        if (pads == null) return false;
        foreach (var pad in pads)
            if (pad != null && pad.Contains(p, PadEdge)) return true;
        return false;
    }

    /// <summary>该点是否处在继电柱的临时接地保护区内。</summary>
    public bool IsGroundedAt(Vector3 p)
    {
        for (int i = 0; i < activeGroundZones.Count; i++)
        {
            Vector3 d = p - activeGroundZones[i].center;
            d.y = 0f;
            if (d.sqrMagnitude <= activeGroundZones[i].radiusSqr) return true;
        }
        return false;
    }

    /// <summary>信号继电柱调用：把 center 周围 radius 米内的轨排临时接地 seconds 秒（期间直接跨轨安全）。</summary>
    public void RegisterGroundZone(Vector3 center, float radius, float seconds)
    {
        activeGroundZones.Add(new GroundZone
        {
            center = center,
            radiusSqr = radius * radius,
            expireAt = Time.time + Mathf.Max(1f, seconds),
            warnedSoon = false
        });
    }

    private void TickGroundZones()
    {
        float now = Time.time;
        for (int i = activeGroundZones.Count - 1; i >= 0; i--)
        {
            var gz = activeGroundZones[i];
            if (!gz.warnedSoon && now >= gz.expireAt - 3f)
            {
                gz.warnedSoon = true;
                activeGroundZones[i] = gz;
                HintToast.Show("接地回路即将重合——3 秒后轨排恢复带电！", 2.5f);
            }
            if (now >= gz.expireAt)
            {
                activeGroundZones.RemoveAt(i);
                HintToast.Show("接地结束——轨排恢复带电，过轨请走板子。", 2.8f);
            }
        }
    }

    /// <summary>先排除绝缘面与有效接地，再由 Update 决定裸轨的风险类型。</summary>
    public bool InDanger(Vector3 p) => OnTrack(p) && !OnPad(p) && !IsGroundedAt(p);

    /// <summary>末班进站只改变裸轨上的电击强度。</summary>
    public void SetSurging(bool on) { IsSurging = on; }

    /// <summary>测试驱动：直接进入 / 退出幽灵进站峰值。</summary>
    public void DebugSetArrivalPeak(bool on) { if (on) HandlePeakBegin(); else HandlePeakEnd(); }

    /// <summary>测试驱动：无视复明流程直接给轨排送 / 断电。</summary>
    public void DebugSetLive(bool on) { IsLive = on; }

    /// <summary>钟走轨活开始（MetroClockAnomaly.TriggerNow 调用）：报时 9 s 内站厅轨排「活」一次，本轮峰值的教学豁免重新计。</summary>
    public void BeginChimePeak() { IsChimePeak = true; chimeTaughtThisPeak = false; }

    /// <summary>钟走轨活结束（报时平息 / 中止 / 超时 / 离站 / 组件下线都调）。</summary>
    public void EndChimePeak() { IsChimePeak = false; }

    /// <summary>钟走轨活判定：站厅段（z chimeHallZMin~chimeHallZMax）的轨排，且不在过轨板 / 检修区 / 接地保护内。末班进站期间归 surge 规则，这里不算。</summary>
    public bool InChimeDanger(Vector3 p)
    {
        if (IsSurging || p.z < chimeHallZMin || p.z > chimeHallZMax) return false;
        return InDanger(p);
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (cooldown > 0f) cooldown -= Time.deltaTime;
        if (pushing) return;
        var root = PlayerRef.Root;
        if (root == null || blackout == null || !blackout.PlayerInZone) return;

        if (activeGroundZones.Count > 0) TickGroundZones();

        Vector3 p = root.position;
        if (!InDanger(p) || cooldown > 0f) return;

        if (IsSurging)
        {
            Hit(surgeDrain, surgePush, surgeCooldown, $"{surgeText}（电量 -{surgeDrain:0.#}）", 0.22f, "surge");
            return;
        }

        if (IsArrivalPeak)
        {
            // 教学节拍：第一次只掀不罚，并且这一轮峰值里都不再罚（被箱子挡住没掀出去也不补刀）
            if (!TaughtArrival || taughtThisPeak)
            {
                if (!TaughtArrival)
                {
                    TaughtArrival = true;
                    TensionMeter.Add(0.06f);
                    HintToast.Show(arrivalTeachText, 4.5f);
                }
                taughtThisPeak = true;
                LastEvent = "teach";
                cooldown = 1.5f;
                StartCoroutine(PushRoutine(p, arrivalPush));
                return;
            }
            Hit(arrivalDrain, arrivalPush, 1.5f, arrivalHitText, 0.14f, "arrival");
            return;
        }

        if (IsChimePeak && InChimeDanger(p))
        {
            // 钟走轨活（提案 §5.2 / M1 §9 N1）：报时 9 s 内踩站厅轨排 = 失步。教学节拍与幽灵进站分开记（chimeTaught 独立实例字段）：
            // 首次只掀不罚，且本轮峰值内不补刀；之后掀退 + 交给 MetroClockAnomaly 施加「失步」惩罚（电量 -12 + 骤黑 3.2 s + 中止报时）。
            if (!chimeTaught || chimeTaughtThisPeak)
            {
                if (!chimeTaught)
                {
                    chimeTaught = true;
                    TensionMeter.Add(0.06f);
                    HintToast.Show(chimeTeachText, 4.5f);
                }
                chimeTaughtThisPeak = true;
                LastEvent = "chimeTeach";
                cooldown = 1.5f;
                StartCoroutine(PushRoutine(p, arrivalPush));
                return;
            }
            chimeTaughtThisPeak = true;
            LastEvent = "chime";
            Hits++;
            cooldown = 1.5f;
            StartCoroutine(PushRoutine(p, arrivalPush));
            if (OnChimeDesync != null) OnChimeDesync();
            return;
        }

        if (IsLive) Hit(railDrain, railPush, railCooldown, $"{railText}（电量 -{railDrain:0.#}）", 0.10f, "rail");
    }

    private void Hit(float drain, float push, float cd, string text, float tension, string ev)
    {
        if (BatterySystem.Instance != null) BatterySystem.Instance.Drain(drain);
        MetroPacing.Recover();
        CameraShake.Impulse(0.10f, 0.55f, 20f);
        TensionMeter.Add(tension);
        HintToast.Show(text, 3.2f);
        if (sfxSource != null && zapClip != null) sfxSource.PlayOneShot(zapClip, 0.9f);
        Hits++;
        LastEvent = ev;
        cooldown = cd;
        StartCoroutine(PushRoutine(PlayerRef.Root.position, push));
    }

    /// <summary>朝离脚下更近的那条安全道水平推移（只用 CharacterController.Move，碰墙自然停）。</summary>
    private IEnumerator PushRoutine(Vector3 from, float dist)
    {
        pushing = true;
        yield return null; // 等一帧稳定，避免和玩家自己的 Move 抢同一帧
        var cc = PlayerRef.Controller;
        var root = PlayerRef.Root;
        if (cc != null && root != null && cc.enabled)
        {
            Vector3 dir = SafeDirection(root.position);
            const float dur = 0.3f;
            float e = 0f;
            while (e < dur)
            {
                float dt = Time.deltaTime;
                e += dt;
                if (cc != null && cc.enabled) cc.Move(dir * (dist / dur) * dt);
                yield return null;
            }
        }
        pushing = false;
    }

    private Vector3 SafeDirection(Vector3 p)
    {
        Zone z = null;
        if (tracks != null) for (int i = 0; i < tracks.Length; i++) if (tracks[i].Contains(p)) { z = tracks[i]; break; }
        float left = z != null ? z.safeXLeft : -47.5f;
        float right = z != null ? z.safeXRight : -39.0f;
        return Mathf.Abs(p.x - left) <= Mathf.Abs(p.x - right) ? Vector3.left : Vector3.right;
    }
}
