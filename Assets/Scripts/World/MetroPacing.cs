using UnityEngine;

/// <summary>
/// 表站的自然异常共用一段预告和事后缓冲。事件本身仍持有各自的时钟、演出和奖励。
/// 当前实例的寿命是一次留在表站的时间，进里站或卸载即释放，不写入存档。
/// </summary>
public sealed class MetroPacing
{
    private const float CueSeconds = 3f;
    private const float RecoverySeconds = 10f;
    private static MetroPacing current;

    private readonly MetroBlackout station;
    private readonly MetroLastArrival arrival;
    private readonly MetroLastTrainRush rush;
    private readonly MetroClockAnomaly clock;
    private readonly GhostArrivalEvent ghost;
    private readonly EmfStormAnomaly storm;
    private readonly MetroShadowStalker shadow;
    private readonly PowerCabinet cabinet;
    private readonly InteractionRunner interaction;

    private MonoBehaviour incident;
    private bool handling;

    // Both event directors reserve the same window. World does not depend on the Metro assembly.
    public static bool TryIncident(MonoBehaviour owner, bool preview=false)
    {
        var s=current;
        if (s==null || !owner || s.incident || s.pending || s.OtherEvent || s.Rushing || s.LastTrain ||
            s.Solving || (s.shadow && s.shadow.IsManifest) || (!preview && s.Resting)) return false;
        s.incident=owner;
        return true;
    }
    // 使用仪表不能用来打断正在发生的异常。预警、低电和撤离的优先级保持不变。
    public static bool CarryWindow => current!=null && !current.incident && !current.pending &&
        !current.OtherEvent && !current.Rushing && !current.LastTrain &&
        (!current.shadow || !current.shadow.IsManifest);
    public static bool LocalOutage => current!=null && current.meterGroup>=0 && !current.meterLit;
    public static bool MustYield(MonoBehaviour owner) =>
        current==null || current.incident!=owner || Interrupt || current.LastTrain;
    public static void ReleaseIncident(MonoBehaviour owner)
    {
        if (current==null || current.incident!=owner) return;
        current.incident=null;
        Recover();
    }

    private float quietUntil;
    private MonoBehaviour pending;
    private float cueUntil;
    private int meterGroup = -1;
    private bool meterLit;
    private float meterUntil;

    private MetroPacing(MetroBlackout owner)
    {
        station = owner;
        // 都在 MetroGameplay 下。只在进站时查找，常驻的其他世界不参与。
        var root = owner.transform.root;
        arrival = root.GetComponentInChildren<MetroLastArrival>(true);
        rush = root.GetComponentInChildren<MetroLastTrainRush>(true);
        clock = root.GetComponentInChildren<MetroClockAnomaly>(true);
        ghost = root.GetComponentInChildren<GhostArrivalEvent>(true);
        storm = root.GetComponentInChildren<EmfStormAnomaly>(true);
        shadow = root.GetComponentInChildren<MetroShadowStalker>(true);
        cabinet = root.GetComponentInChildren<PowerCabinet>(true);
        if (PlayerRef.Root) interaction = PlayerRef.Root.GetComponent<InteractionRunner>();
        quietUntil = Time.time + RecoverySeconds;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => current = null;

    internal static void Leave(MetroBlackout owner)
    {
        if (current == null || current.station != owner) return;
        current.ClearMeter();
        current.CancelEvents();
        if (current.arrival && current.arrival.Running) current.arrival.StopArrival();
        if (current.rush && current.rush.Triggered) current.rush.StopPresentation();
        if (current.shadow) current.shadow.LeaveStation();
        current = null;
    }

    internal static void Tick(MetroBlackout owner)
    {
        if (!owner.PlayerInZone) { Leave(owner); return; }
        if (current == null || current.station != owner) current = new MetroPacing(owner);
        if (GamePause.Paused) return;

        var p = current;
        if (p.meterGroup >= 0 && Time.time >= p.meterUntil) p.ClearMeter();
        if (p.Solving) p.quietUntil = Mathf.Max(p.quietUntil, Time.time + 2f);
        if (p.pending && (!p.pending.isActiveAndEnabled || p.Blocked(p.pending)))
            p.pending = null;
    }

    private bool Solving
    {
        get
        {
            if (handling || PlayerInputGate.Locked || Afterimage07State.Draining) return true;
            var bat = BatterySystem.Instance;
            if (bat && (bat.IsDead || bat.IsRecovering || bat.IsCharging)) return true;
            var target = interaction ? interaction.Current : null;
            if (target is MetroRobotPart || target is MetroSubBreaker || target is BreakerSwitch) return true;
            return !station.IsRestored && cabinet && PlayerRef.Root &&
                   (cabinet.transform.position - PlayerRef.Root.position).sqrMagnitude <= 16f;
        }
    }

    private bool Rushing => rush && rush.IsRushing;
    private bool LastTrain => arrival && (arrival.Fired || arrival.DueIn <= 24f);
    private bool OtherEvent => (clock && clock.IsActive) || (ghost && ghost.Running) || (storm && storm.Running);
    private bool Resting => Time.time < quietUntil || Solving;

    private bool Blocked(MonoBehaviour source)
    {
        if (incident || Resting || Rushing || LastTrain || OtherEvent || (shadow && shadow.IsManifest)) return true;
        if (PlayerRef.Controller && !PlayerRef.Controller.isGrounded) return true;
        // 低电量时保留站定补电的报时。主动躲避强异常需要的机动能力以机体当前状态为准。
        if (source == clock) return false;
        var bat = BatterySystem.Instance;
        return station.IsRestored || (bat && !bat.SprintEnabled);
    }

    // 原定时到点后等待同一个预告槽，避让不会重抽一整轮随机间隔。
    internal static bool Ready(MonoBehaviour source, string warning)
    {
        var p = current;
        if (p == null || GamePause.Paused || p.Blocked(source)) return false;
        if (!p.pending)
        {
            p.pending = source;
            p.cueUntil = Time.time + CueSeconds;
            HintToast.Show(warning, CueSeconds);
            return false;
        }
        if (p.pending != source || Time.time < p.cueUntil) return false;
        p.pending = null;
        return true;
    }

    internal static void Recover(float seconds = RecoverySeconds)
    {
        if (current == null) return;
        current.pending = null;
        current.quietUntil = Mathf.Max(current.quietUntil, Time.time + seconds);
    }

    // 同帧拾取行车记录时立即让位，避免脚本执行顺序导致一次额外报时惩罚。
    private void CancelEvents()
    {
        pending = null;
        if (clock && clock.IsActive) clock.InterruptEcho();
        if (ghost && ghost.Running) ghost.StopEvent();
        if (storm && storm.Running) storm.StopEvent();
    }

    internal static void BeginEvacuation()
    {
        if (current == null) return;
        current.CancelEvents();
        Recover(current.arrival ? current.arrival.RushGraceSeconds : 8f);
    }

    internal static bool Arriving => current != null && current.arrival && current.arrival.Running;

    internal static bool Interrupt => current == null || current.Solving || current.Rushing ||
        (current.arrival && (current.arrival.Fired || current.arrival.DueIn <= 6f));

    internal static bool AllowShadow
    {
        get
        {
            var p = current;
            if (p == null || p.incident || p.Resting || p.pending || p.OtherEvent || p.LastTrain) return false;
            if (p.shadow && !p.shadow.IsManifest && PlayerRef.Controller && !PlayerRef.Controller.isGrounded) return false;
            var bat = BatterySystem.Instance;
            return !bat || bat.SprintEnabled;
        }
    }

    public static void SetHandling(bool active)
    {
        if (current == null || current.handling == active) return;
        current.handling = active;
        Recover(2f);
    }

    public static void ReportRing(Vector3 origin)
    {
        if (GamePause.Paused || current == null || !current.shadow || current.LastTrain) return;
        current.shadow.Investigate(origin);
    }

    /// <summary>临时电表只影响使用点所在的灯组，不跨区消耗次数。是否消耗使用次数由持有道具的一方决定。</summary>
    public static bool PowerDip(float seconds, Vector3 origin) => SetMeter(false, seconds, origin);
    public static bool RestoreLocal(float seconds, Vector3 origin) => SetMeter(true, seconds, origin);

    private static bool SetMeter(bool lit, float seconds, Vector3 origin)
    {
        var p = current;
        if (p == null || GamePause.Paused || seconds <= 0f || !p.station || !p.station.PlayerInZone) return false;
        var lights = p.station.LightController;
        if (!lights) return false;
        int nearest = lights.FindNearestGroupIndex(origin);
        if (nearest < 0 || IsLit(lights, nearest) == lit) return false;
        p.ClearMeter();
        p.meterGroup = nearest;
        p.meterLit = lit;
        p.meterUntil = Time.time + seconds;
        lights.SetOverride(p.station, MetroLightController.PriorityAnomaly + 1, nearest, lit);
        return true;
    }

    internal static bool IsLit(MetroLightController lights, int index) =>
        current != null && current.meterGroup == index && current.station.LightController == lights
            ? current.meterLit : lights.GetBaseLit(index);

    internal static void OnRestored()
    {
        current?.ClearMeter();
        current?.CancelEvents();
        Recover();
    }

    private void ClearMeter()
    {
        if (meterGroup < 0) return;
        meterGroup = -1;
        if (station && station.LightController) station.LightController.ClearOverrides(station);
    }

    public static string Forecast => current != null ? current.Describe() : "表站线路未接通";

    private string Describe()
    {
        if (arrival && arrival.Fired && !arrival.Running) return "末班车已进站，尽快回归途门";
        if (LastTrain) return "末班进站，退到黄线内，避开轨排";
        if (Rushing) return "撤离窗口已缩短，尽快回归途门";
        if (clock && (clock.IsActive || pending == clock)) return "03:15 回声，离开轨排后站定";
        if (ghost && (ghost.Running || pending == ghost)) return "空车将过站，远离轨排";
        if (storm && (storm.Running || pending == storm)) return "电磁风暴，暂缓使用仪器";
        if (shadow && shadow.IsManifest) return "有脚步跟着你，盯住它或用强光逼退";

        var bat = BatterySystem.Instance;
        bool mobile = !bat || bat.SprintEnabled;
        float echo = clock && clock.isActiveAndEnabled ? clock.NextIn : float.PositiveInfinity;
        float train = mobile && !station.IsRestored && ghost && ghost.isActiveAndEnabled ? ghost.NextIn : float.PositiveInfinity;
        float emf = mobile && !station.IsRestored && station.KilledGroups > 0 && storm && storm.isActiveAndEnabled
            ? storm.NextIn : float.PositiveInfinity;
        float soonest = Mathf.Min(echo, Mathf.Min(train, emf));
        if (arrival && ExtractionClock.Armed && arrival.DueIn <= soonest) return "末班车将进站，留意撤离时间";
        if (float.IsPositiveInfinity(soonest)) return "线路暂时平静";
        if (soonest == echo) return "下次报时 03:15，听到钟声请在黄线内站定";
        return soonest == train ? "隧道有空车回声，远离轨排" : "将有电磁干扰，仪器读数不可信";
    }
}
