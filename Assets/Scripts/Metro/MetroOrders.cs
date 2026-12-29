using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>地铁支线随玩家装卸。只结算一次正式收容，不改 TH 委托、五格背包和撤离时钟。</summary>
[DisallowMultipleComponent]
public sealed partial class MetroOrders : MonoBehaviour
{
    sealed class Offer
    {
        internal readonly string title, hint, key;
        internal readonly int reward, target;
        internal Offer(string id, string title, int reward, string hint, int target = 1)
        {
            key = "metro.contract." + id;
            this.title = title;
            this.hint = hint;
            this.reward = reward;
            this.target = target;
        }
    }

    static readonly Offer[] Board = {
        new Offer("line", "错接来电", 16, "二楼取空席来电，北口站钟旁取复读磁带。两件一起送进收容台。", 2),
        new Offer("seat", "最后的乘客", 12, "南行候车椅断电后留意空位。趁乘客仍在，翻看椅下凭条。"),
        new Offer("radio", "错误班次", 14, "留意信号柱。听到单响且三灯反向跳动时，按 E 核验并切断伪造广播。"),
        new Offer("robot", "维修记录", 12, "组装检修机，派它巡查调度室或上层回廊，等它带回报告。"),
        new Offer("relay", "声东击西", 18, "在里站转接来电或外放脚步，让巡检车转向声源。不要让它看见你。"),
        new Offer("ticket", "有效凭证", 16, "让查票员放行。可以出示回程票、取号纸，也可以用磁带引开它。"),
        new Offer("gate", "换乘记录", 16, "到里站读取取号纸和换线记录，打开卷帘，再回表站接通站钟线路。", 4),
        new Offer("lost", "失物调查", 20, "第二趟起，查阅失物登记，去里站调查 00 号柜。失主识别牌由你处置。"),
        new Offer("quiet", "静默回收", 24, "交付逆雨红伞。全程避开巡检灯锁定，不要强闯查票员。"),
        new Offer("risk", "超载运输", 30, "同批交付三件失稳或临界异常物。每件都须满足风险补贴的持续时间。", 3)
    };

    public static MetroOrders Active { get; private set; }
    public bool IsOpen { get; private set; }
    public int Selected { get; private set; }
    public int Signed { get; private set; } = -1;
    public int Progress => Signed < 0 ? 0 : Measure(Signed);
    public bool Ready => Signed >= 0 && Progress == Board[Signed].target;
    public int LastReward { get; private set; }
    public int LastBonus { get; private set; }

    Inventory bag;
    MetroIncidents incidents;
    MetroWorkshop workshop;
    Transform exit;
    bool travelling, visitedBelow, seat, radio, report, distracted, passed, inspected, spotted;
    bool hadLock;
    int lastJob = -1;
    float noticeUntil, relayExpiry;
    Vector3 relayPoint;
    string notice;
    static bool Below => WorldPresence.Current == MetroReverse.World;
    static bool Station => WorldPresence.Current == "Metro" || Below;
    static bool Lab => WorldPresence.Current == GameFlow.HomeSceneName;
    static bool Fit => PlayerRef.IsReady && !GameFlow.InMenu && !GameFlow.Switching && !GameFlow.RestorePending &&
        (!BatterySystem.Instance || (!BatterySystem.Instance.IsDead && !BatterySystem.Instance.IsRecovering));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        Active = null;
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene world, LoadSceneMode mode)
    {
        var inv = Inventory.Instance;
        if (!inv) return;
        if (!inv.TryGetComponent(out MetroOrders orders)) orders = inv.gameObject.AddComponent<MetroOrders>();
        if (world.name == "Metro" || !orders.exit) orders.BindStation();
    }

    // 只在表站装入时取组件。归途门位置跟随门配对，不写死坐标。
    void BindStation()
    {
        var world = SceneManager.GetSceneByName("Metro");
        if (!world.IsValid() || !world.isLoaded) return;
        foreach (var root in world.GetRootGameObjects()) {
            if (!incidents) incidents = root.GetComponentInChildren<MetroIncidents>();
            if (!workshop) workshop = root.GetComponentInChildren<MetroWorkshop>();
            if (!exit) {
                var window = root.GetComponentInChildren<PortalWindow>();
                if (window && window.TargetWorldName == GameFlow.HomeSceneName) exit = window.SrcFrame;
            }
        }
    }

    void OnEnable()
    {
        Active = this;
        bag = GetComponent<Inventory>();
        previousStored = bag.StoredSpecimenCount;
        Inventory.OnDeposit += Deposit;
        Inventory.OnSpecimenChanged += CargoChanged;
        WorldPresence.OnChanged += Travel;
        CollapsePenalty.OnCollapseRestart += Collapse;
        NoiseBus.OnNoise += Listen;
        Travel();
    }

    void OnDisable()
    {
        Close();
        Inventory.OnDeposit -= Deposit;
        Inventory.OnSpecimenChanged -= CargoChanged;
        WorldPresence.OnChanged -= Travel;
        CollapsePenalty.OnCollapseRestart -= Collapse;
        NoiseBus.OnNoise -= Listen;
        if (Active == this) Active = null;
    }

    void Travel()
    {
        Close();
        relayExpiry = 0;
        if (Station && !travelling) {
            RetainStaged();
            held = highRisk = 0;
            travelling = true;
            visitedBelow = seat = radio = report = distracted = passed = inspected = spotted = false;
            System.Array.Clear(samples, 0, samples.Length);
            if (!exit) BindStation();
        } else if (!Station && travelling) {
            if (Lab && Fit && (!ExtractionClock.Armed || ExtractionClock.Remaining > 0)) SealReturn();
            else Signed = -1;
            travelling = false;
        }
        if (Below) visitedBelow = true;
    }

    void Collapse(bool home, Vector3 at)
    {
        Close();
        Signed = -1;
        RetainStaged();
        System.Array.Clear(samples, 0, samples.Length);
        spotted = true;
        noticeUntil = 0;
    }

    void Listen(NoiseBus.Noise noise)
    {
        if (!Below || !CarryMonitor.Active || !CarryMonitor.Active.BroadcastingAt(noise.Position)) return;
        relayPoint = noise.Position;
        relayExpiry = Time.time + .7f;
    }

    void Observe()
    {
        if (incidents) {
            seat |= incidents.Current == MetroIncidents.Kind.Passenger && incidents.ClueRead;
            radio |= incidents.Current == MetroIncidents.Kind.Broadcast && incidents.FalseSignal && incidents.Confirmed;
        }
        report |= workshop && !string.IsNullOrEmpty(workshop.LastReport);
        var conductor = MetroConductor.Active;
        if (conductor && Below) {
            passed |= !string.IsNullOrEmpty(conductor.Proof);
            spotted |= conductor.Confronted;
        }
        inspected |= Below && MetroClaim00.Active && MetroClaim00.Active.InspectedThisVisit;
        var station = MetroReverse.Active;
        if (!Below || !station || !station.trolley) return;
        var car = station.trolley;
        // 取伞时巡检车必定启动。听见警报不算暴露，目视追逐才算。
        spotted |= car.SeesPlayer && car.Hunting;
        if (Time.time < relayExpiry && !car.SeesPlayer &&
            (car.State == RailInspector.Mode.Suspicious || car.State == RailInspector.Mode.Investigate)) {
            Vector3 delta = car.Destination - relayPoint;
            distracted |= delta.x * delta.x + delta.z * delta.z < .1f;
        }
    }

    int Measure(int i)
    {
        if (i == awaiting) return Board[i].target;
        if (!travelling) return 0;
        var other = MetroReverse.Active;
        switch (i) {
            case 0: return CountBits(held & Pair);
            case 1: return seat ? 1 : 0;
            case 2: return radio ? 1 : 0;
            case 3: return report ? 1 : 0;
            case 4: return distracted ? 1 : 0;
            case 5: return passed ? 1 : 0;
            case 6: return visitedBelow && other ? (other.ReadReceipt ? 1 : 0) + (other.ReadRecord ? 1 : 0)
                + (other.Open ? 1 : 0) + (other.Linked ? 1 : 0) : 0;
            case 7: return inspected ? 1 : 0;
            case 8: return visitedBelow && !spotted && (held & Rain) != 0 ? 1 : 0;
            default: return Mathf.Min(3, CountBits(highRisk & held));
        }
    }

    static int CountBits(int mask)
    {
        int count = 0;
        while (mask != 0) { mask &= mask - 1; count++; }
        return count;
    }

    static bool Hazard
    {
        get {
            var station = MetroReverse.Active;
            if (station && (station.Transiting || station.Hidden ||
                (Below && station.trolley && station.trolley.Hunting))) return true;
            var conductor = MetroConductor.Active;
            return Station && (MetroIncidents.Occupied ||
                (conductor && conductor.State == MetroConductor.Mode.Chase));
        }
    }

    public bool Open()
    {
        if (IsOpen) return true;
        if (GamePause.Paused || !Fit || (!Station && !Lab) || !PlayerInputGate.CanAct ||
            UiCursorGate.Active || Hazard || MetroField.Busy || MetroWorkshop.Busy) return false;
        hadLock = PlayerInputGate.Locked;
        PlayerInputGate.Set(true);
        UiCursorGate.Acquire();
        IsOpen = true;
        if (awaiting >= 0) Selected = awaiting;
        else if (Signed >= 0) Selected = Signed;
        UiMotion.Mark("metro.orders.open");
        UiMotion.Snap("metro.orders.row", Selected);
        Sound();
        return true;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        UiCursorGate.Release();
        PlayerInputGate.Set(hadLock);
    }

    public void Select(int index)
    {
        if (!IsOpen || GamePause.Paused || index < 0 || index >= Board.Length) return;
        Selected = index;
        UiMotion.Mark("metro.orders.pick");
        Sound();
    }

    public bool Accept()
    {
        if (!IsOpen || GamePause.Paused || !Fit || awaiting >= 0 || MetroMemory.Knows(Board[Selected].key) ||
            (Selected == 8 && travelling && spotted)) return false;
        Signed = Selected;
        Sound();
        UiMotion.Mark("metro.orders.sign");
        return true;
    }

    void Sound()
    {
        var field = MetroField.Current;
        if (!field || !field.latch) return;
        if (!click) {
            click = gameObject.AddComponent<AudioSource>();
            click.playOnAwake = false;
            click.spatialBlend = 0;
        }
        click.PlayOneShot(field.latch, .25f);
    }
    AudioSource click;

    void LateUpdate()
    {
        if (GamePause.Paused) return;
        if (!Fit) { Close(); return; }
        if (travelling) {
            SampleCargo(PlayerInputGate.CanAct ? Time.deltaTime : 0);
            Observe();
        }
        if (IsOpen && (Hazard || !PlayerInputGate.Locked)) { Close(); return; }
        if (!Station && !Lab) return;
        if (Input.GetKeyDown(KeyCode.F6)) { if (IsOpen) Close(); else Open(); return; }
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Backspace)) Close();
        else if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) Select((Selected + Board.Length - 1) % Board.Length);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) Select((Selected + 1) % Board.Length);
        else if (Input.GetKeyDown(KeyCode.J)) Accept();
    }
}
