using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>站内驻留。五种现场事件共用 MetroPacing 的预告、互斥与休息窗口。</summary>
[DisallowMultipleComponent]
public sealed partial class MetroIncidents : MonoBehaviour
{
    public enum Kind { None, Passenger, Broadcast, Loop, Double, Recall }
    public Kind Current { get; private set; }
    public float Elapsed { get; private set; }
    public MetroConcourse hall;
    public Mesh sign, arrow, passenger, head;
    public Vector3 arrowPivot, neck;
    public Material metal;
    public Transform bench;
    public Transform[] posts;
    public AudioClip[] clips;
    static MetroIncidents active;
    readonly Dictionary<string,AudioClip> voices = new Dictionary<string,AudioClip>();
    AudioSource channel;
    Kind incoming;
    float warningEnds, nextCheck, eligibleAt;
    bool inStation;
    int served;
    int airings;
    static int Bit(Kind k) => 1 << (int)k;
    bool Seen(Kind k) => (served & Bit(k)) != 0;
    bool Holding => Inventory.Instance && Inventory.Instance.SpecimenCount > 0;
    bool OnDuty => hall && hall.station.PlayerInZone && WorldPresence.Current == "Metro" &&
        PlayerRef.IsReady && PlayerRef.Camera && !GameFlow.Switching;
    public static string ScanReport => !active ? "站内暂时没有回波" : active.ReadScan();
    public static bool Occupied => active && active.Current != Kind.None;

    string ReadScan()
    {
        switch (Current != Kind.None ? Current : incoming)
        {
            case Kind.Passenger: return "南行通道 · 长椅有重量，没有体温";
            case Kind.Broadcast: return "广播继电器 · 核对两声提示与三盏灯";
            case Kind.Loop: return "调度室 · B 梯出口重叠，逆行找粉笔记号";
            case Kind.Double: return "站务窗 · 玻璃后存在第二组机体回波";
            case Kind.Recall: return "回收指令 · 避开镜头，走进青色安全区";
        }
        if (hall.station.KilledGroups>0 && !Seen(Kind.Passenger)) return "南行候车椅 · 断电后多出三人";
        if (hall.upstream.IsClosed && !Seen(Kind.Loop)) return "B 梯 · 换乘灯箱发回了重复坐标";
        return MetroPacing.Forecast;
    }

    void Awake()
    {
        active = this;
        firstProgram = Random.Range(0,4);
        channel = gameObject.AddComponent<AudioSource>();
        channel.playOnAwake = false;
        channel.volume = .72f;
        foreach (var c in clips) if (c) voices[c.name=="door_knock"?"Knock":c.name] = c;
    }
    void Start()
    {
        InitSeats();
        InitSignals();
        InitPassage();
    }
    void OnDisable()
    {
        if (active == this) EndVisit();
    }
    void OnDestroy()
    {
        if (active == this) active = null;
        DisposeSignals();
    }
    void OneShot(string key)
    {
        if (channel && voices.TryGetValue(key,out var clip)) channel.PlayOneShot(clip);
    }
    Transform Model(string label,Mesh mesh,Transform parent,Vector3 localPos,float yaw=0)
    {
        var go = new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
        var t=go.transform;
        t.SetParent(parent,false);
        t.localPosition=localPos;
        t.localRotation=Quaternion.Euler(0,yaw,0);
        go.layer=hall.ticket.layer;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.GetComponent<MeshRenderer>();
        r.sharedMaterial=metal;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        return t;
    }

    void EndVisit()
    {
        if (WorldPresence.InHome && WorldPresence.Current!="Metro") { served=0; broadcastReady=0; }
        if (!inStation) return;
        Finish();
        inStation=false;
    }

    void Update()
    {
        if (GamePause.Paused) return;
        if (!OnDuty) { EndVisit(); return; }
        if (!inStation) {
            inStation=true;
            eligibleAt=Time.time + 9;
            nextCheck=Time.time;
        }
        TickPassage(Time.deltaTime);
        if (Current != Kind.None) {
            if (MetroPacing.MustYield(this) || MetroField.Busy || MetroWorkshop.Busy ||
                (MetroReverse.Active && MetroReverse.Active.Transiting)) { Finish(); return; }
            Elapsed+=Time.deltaTime;
            switch (Current)
            {
                case Kind.Passenger: TickSeats(); break;
                case Kind.Broadcast: TickBroadcast(); break;
                case Kind.Recall: TickRecall(); break;
                case Kind.Loop: TickLoop(Time.deltaTime); break;
                case Kind.Double: TickDouble(Time.deltaTime); break;
            }
            if (Elapsed> (Current==Kind.Loop?75:Current==Kind.Double?29:32)) Finish();
            return;
        }
        if (incoming!=Kind.None) {
            if (MetroPacing.MustYield(this) || !Eligible(incoming)) { Finish(); return; }
            if (Time.time>=warningEnds) Begin(incoming);
            return;
        }
#if UNITY_EDITOR
        if (Reviewing) return;
#endif
        if (Time.time<nextCheck || Time.time<eligibleAt) return;
        nextCheck=Time.time+.23f;
        Kind k=Choose();
        if (k==Kind.None || !MetroPacing.TryIncident(this)) return;
        incoming=k;
        warningEnds=Time.time+(k==Kind.Loop?1.5f:2.5f);
        HintToast.Show(ReadScan(),warningEnds-Time.time);
    }

    Kind Choose()
    {
        if (!Seen(Kind.Loop) && Eligible(Kind.Loop)) return Kind.Loop;
        if (!Seen(Kind.Double) && Eligible(Kind.Double)) return Kind.Double;
        if (!Seen(Kind.Passenger) && Eligible(Kind.Passenger)) return Kind.Passenger;
        if (!Seen(Kind.Recall) && Holding && Eligible(Kind.Recall) &&
            (airings>0 || hall.station.IsRestored || Inventory.Instance.SpecimenCount>1)) return Kind.Recall;
        if (Eligible(Kind.Broadcast)) return Kind.Broadcast;
        return Kind.None;
    }
    bool Eligible(Kind k)
    {
        switch (k)
        {
            case Kind.Loop: return LoopEligible();
            case Kind.Double: return DoubleEligible();
            case Kind.Passenger: return (hall.station.KilledGroups>0 || MetroPacing.LocalOutage) &&
                    (bench.position-PlayerRef.Root.position).sqrMagnitude < 169;
            case Kind.Broadcast: return Time.time >= broadcastReady && Nearest(10) >= 0;
            case Kind.Recall: return Holding && !MetroWorkshop.Shielded && Nearest(9)>=0 &&
                    (!BatterySystem.Instance || BatterySystem.Instance.SprintEnabled);
            default: return false;
        }
    }
    void Begin(Kind k)
    {
        incoming=Kind.None;
        Current=k;
        Elapsed=0;
        switch (k)
        {
            case Kind.Passenger: BeginSeats(); break;
            case Kind.Broadcast: BeginBroadcast(); break;
            case Kind.Loop: BeginLoop(); break;
            case Kind.Double: BeginDouble(); break;
            case Kind.Recall: BeginRecall(); break;
        }
    }
    void Finish()
    {
        Kind k=Current;
        if (k==Kind.None && incoming==Kind.None) return;
        if (k!=Kind.None && (Elapsed>2.7f || k==Kind.Recall || (k==Kind.Loop && LoopPass>0))) served |= Bit(k);
        if (k==Kind.Loop || k==Kind.Double) EndPassage();
        if (k==Kind.Passenger) EndSeats();
        if (k==Kind.Broadcast || k==Kind.Recall) ResetSignals();
        if (channel) channel.Stop();
        Current=incoming=Kind.None;
        eligibleAt=Time.time+(k==Kind.None?2:10);
        MetroPacing.ReleaseIncident(this);
    }

#if UNITY_EDITOR
    // Preview selects the event and its start time. The normal scene, interactions and clean-up run unchanged.
    public bool Reviewing { get; set; }
    public void Review(Kind k)
    {
        if (!Reviewing || !OnDuty) return;
        if (k==Kind.Broadcast && airings==0) firstProgram=1;
        Finish();
        if (k==Kind.None) return;
        if (!MetroPacing.TryIncident(this,true)) throw new System.InvalidOperationException("Station unavailable");
        Begin(k);
    }
#endif
}
