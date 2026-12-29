using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>站况由本档已完成的趟数决定。首趟照常，之后五趟不重复，过 00 号门不会换班。</summary>
[DisallowMultipleComponent]
public sealed partial class MetroService : MonoBehaviour
{
    static readonly string[] Titles = {
        "正常运营", "停电检修", "末班运营", "失物积压", "无人车站", "雨季换乘"
    };
    static readonly string[] Advice = {
        "走东侧过轨板，先到二楼合副闸",
        "长椅区临时停电，旁边的信号柱可补电",
        "复电后，南行第二根信号柱可临时接地",
        "里站柜顶的行李会响，靠近后尽快离开",
        "冲刺会招来暗影，听到脚步就回头",
        "里站雨幕会放大脚步，蹲行或绕开"
    };
    public static string Title => Titles[Mode];
    public static string Advisory => Advice[Mode];
    static int visit, slot, planned;
#if UNITY_EDITOR
    static int review = -1;
    public static void ReviewMode(int mode) => review = Mathf.Clamp(mode, -1, 5);
#endif
    public static int Mode
    {
        get
        {
#if UNITY_EDITOR
            if (review >= 0) return review;
#endif
            // 编辑器里未绑定的一局若手动保存会绑定到第一档。
            int index = Mathf.Max(1, SaveSystem.Slot);
            if (visit != MetroMemory.Visit || slot != index)
            {
                slot = index;
                visit = MetroMemory.Visit;
                planned = Schedule(slot, visit);
            }
            return planned;
        }
    }

    // 每六趟独立排班。不消耗 Unity 随机流，不把临时站况写进存档。
    static int Schedule(int index, int trip)
    {
        int n = Mathf.Max(0, trip - 1);
        if (n % 6 == 0) return 0;
        var draw = new System.Random(unchecked(217 + index * 71 + n / 6 * 379));
        int[] shifts = { 1, 2, 3, 4, 5 };
        for (int i = shifts.Length - 1; i > 0; i--)
        {
            int j = draw.Next(i + 1);
            int tmp = shifts[j];
            shifts[j] = shifts[i];
            shifts[i] = tmp;
        }
        return shifts[n % 6 - 1];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        visit = 0;
#if UNITY_EDITOR
        review = -1;
#endif
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Metro") return;
        var hall = FindObjectOfType<MetroIncidents>();
        if (hall && hall.gameObject.scene == scene && !hall.GetComponent<MetroService>())
            hall.gameObject.AddComponent<MetroService>();
    }

    MetroIncidents hall;
    PortalWindow labDoor;
    bool previewed, outage, spent;
    int applied = -1, appliedVisit;
    float alertAt, searchAfter;
    GameObject socket;
    static bool Live => !GamePause.Paused && PlayerRef.IsReady && !GameFlow.Switching &&
        !GameFlow.RestorePending && PlayerInputGate.CanAct && (!BatterySystem.Instance ||
        (!BatterySystem.Instance.IsDead && !BatterySystem.Instance.IsRecovering));

    void OnEnable()
    {
        hall = GetComponent<MetroIncidents>();
        NoiseBus.OnNoise += Hear;
    }

    void OnDisable()
    {
        NoiseBus.OnNoise -= Hear;
        ClearShift();
    }

    void ClearShift()
    {
        if (socket) { socket.SetActive(false); Destroy(socket); }
        ClearHall();
        previewed = outage = spent = false;
        alertAt = 0;
        applied = -1;
    }

    void LateUpdate()
    {
        if (GamePause.Paused || GameFlow.Switching || GameFlow.RestorePending || !PlayerRef.IsReady) return;
        if (applied != Mode || appliedVisit != MetroMemory.Visit)
        {
            ClearShift();
            applied = Mode;
            appliedVisit = MetroMemory.Visit;
            if (applied == 1 || applied == 2) InstallSocket();
        }
        string world = WorldPresence.Current;
        if (world != MetroReverse.World && sounder) StopEcho();
        if (world == GameFlow.HomeSceneName) { Preview(); return; }
        previewed = false;
        if (world == MetroReverse.World)
        {
            if ((applied == 3 || applied == 5) && MetroReverse.Active) TickHall(MetroReverse.Active);
            return;
        }
        if (world != "Metro" || !Live || !hall.hall.station.PlayerInZone) return;
        if (applied == 1 && !outage && MetroPacing.CarryWindow)
        {
            outage = true;
            // 与强拆电表共用临时供电通道。进入里站、复电或撤离仍按原流程清除。
            MetroPacing.PowerDip(45, hall.bench.position);
        }
    }

    void Preview()
    {
        if (!Live || !PlayerRef.Camera || GameFlow.InMenu) return;
        if (!labDoor)
        {
            if (Time.time < searchAfter) return;
            searchAfter = Time.time + 1;
            foreach (var window in FindObjectsOfType<PortalWindow>())
                if (window.gameObject.scene.name == GameFlow.HomeSceneName && window.TargetWorldName == "Metro")
                { labDoor = window; break; }
            if (!labDoor) return;
        }
        if (!labDoor.SrcFrame) return;
        Transform eye = PlayerRef.Camera.transform;
        var delta = labDoor.SrcFrame.position + Vector3.up * 1.2f - eye.position;
        if (delta.sqrMagnitude > 23 || Vector3.Dot(delta.normalized, eye.forward) < .2f)
            previewed = false;
        if (previewed || labDoor.IsDoorOpen || delta.sqrMagnitude > 13 ||
            Vector3.Dot(delta.normalized, eye.forward) < .77f) return;
        previewed = true;
        HintToast.Show($"地铁 · {Title}　{Advisory}　/　F6 委托", 6);
    }

    // 使用真实信号柱下半段的空位。保留原接收器、广播灯及交互范围。
    void InstallSocket()
    {
        var pole = hall.posts[applied - 1];
        var lens = pole.Find("SignalCamera").GetComponent<MeshFilter>();
        var t = Display(pole, "站务接口", lens.sharedMesh, hall.metal, new Vector3(0, .87f, -.09f));
        socket = t.gameObject;
        t.localScale = Vector3.one * .86f;
        var status = new MaterialPropertyBlock();
        status.SetFloat("_InstrumentPower", 1.15f);
        status.SetFloat("_InstrumentSearch", applied == 1 ? 0 : 1);
        socket.GetComponent<MeshRenderer>().SetPropertyBlock(status);
        socket.AddComponent<MetroTraceMarker>().Bind(applied == 1 ? "检修供电 · 补充 12 电量" : "末班线路 · 接地 15 秒", UseSocket);
    }

    void UseSocket()
    {
        if (!Live || spent || !socket || applied != Mode) return;
        if (applied == 1)
        {
            var battery = BatterySystem.Instance;
            if (!battery || battery.Battery >= 100) { HintToast.Show("检修供电只补充主电池。"); return; }
            battery.Recharge(12);
            HintToast.Show("备用电源已用尽 · 本趟只可补电一次。");
        }
        else
        {
            var track = hall.hall.station.transform.root.GetComponentInChildren<MetroTrackHazard>();
            if (!track || !track.IsLive) { HintToast.Show("接地回路无电 · 先恢复全站供电。"); return; }
            if (track.IsSurging || !ExtractionClock.Armed || ExtractionClock.Remaining < 100)
            { HintToast.Show("末班进站期间禁止接地，请留在黄线内。"); return; }
            track.RegisterGroundZone(socket.transform.position, 23, 15);
            HintToast.Show("南行信号柱周围 23 米内已接地 · 15 秒后恢复。", 4);
        }
        spent = true;
        NoiseBus.Emit(socket.transform.position, .83f);
        socket.SetActive(false);
    }

    void Hear(NoiseBus.Noise sound)
    {
        if ((applied != 4 && applied != 5) || !Live ||
            (sound.Position - PlayerRef.Root.position).sqrMagnitude > .04f) return;
        if (applied == 5) { WetStep(sound); return; }
        if (WorldPresence.Current != "Metro" || sound.Loudness < .99f || Time.time < alertAt ||
            !MetroPacing.CarryWindow || !PlayerRef.Controller || !PlayerRef.Controller.isGrounded ||
            (BatterySystem.Instance && !BatterySystem.Instance.SprintEnabled)) return;
        alertAt = Time.time + 28;
        MetroPacing.ReportRing(sound.Position);
    }
}
