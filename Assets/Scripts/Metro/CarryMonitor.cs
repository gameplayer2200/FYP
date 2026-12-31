using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>随玩家出生和销毁。五件异常物的读数只属于本局与物品本体，不覆盖存档和图鉴。</summary>
[DisallowMultipleComponent]
public sealed partial class CarryMonitor : MonoBehaviour
{
    const int Phone=0, Meter=1, Tape=2, Ticket=3, Rain=4, Count=5;
    static readonly string[] Names = { "空席来电","逆走电表","复读磁带",MetroReverse.Ticket,MetroReverse.Rain };
    static readonly string[] Levels = { "稳定", "波动", "失稳", "临界" };
    sealed class Entry
    {
        public SpecimenStability state = new SpecimenStability();
        public GameObject source;
        public bool held, muted;
        public int lastStage;
        public float pulse;
    }
    readonly Entry[] items=new Entry[Count];
    static CarryMonitor active;
    Inventory bag;
    StabilityInstrument kit;
    int count, focus, highest, pending=-1;
    float nextRelease, warningUntil;
    bool introduced;
    string fromWorld;

    public static CarryMonitor Active => active;
#if UNITY_EDITOR
    public SpecimenStability TestReading(string name)
    {
        int i=Index(name);
        return i>=0 && Carried(i) ? items[i].state : null;
    }
    public bool TestCalling => Calling;
    public bool TestDark => dark;
#endif
    public bool IsOpen { get; private set; }
    public string Selected => IsOpen ? Names[focus] : "";
    public static string Reading(string name)
    {
        int i=Index(name);
        if (!active || i<0 || !active.items[i].held) return "";
        return "   ·   "+Levels[active.items[i].state.Stage];
    }
    static int Index(string name) => System.Array.IndexOf(Names,name);
    static bool Surface => WorldPresence.Current=="Metro";
    static bool Below => WorldPresence.Current==MetroReverse.World;
    static bool Lab => WorldPresence.Current==GameFlow.HomeSceneName;
    static bool InTransit => MetroReverse.Active && (MetroReverse.Active.Transiting || MetroReverse.Active.Hidden);
    static bool Pursuit => Below && MetroReverse.Active && ((MetroReverse.Active.trolley && MetroReverse.Active.trolley.Hunting) ||
        (MetroConductor.Active && MetroConductor.Active.State==MetroConductor.Mode.Chase));
    static bool Live => PlayerRef.IsReady && PlayerRef.Camera && !GameFlow.Switching &&
        (!BatterySystem.Instance || (!BatterySystem.Instance.IsDead && !BatterySystem.Instance.IsRecovering));
    bool Carried(int i) => items[i].held;
    bool Free(int i) => items[i].held && !items[i].muted;
    static bool CanPulse => !Lab && !InTransit && !Pursuit && !Afterimage07State.Draining &&
        !MetroField.Busy && !MetroWorkshop.Busy && PlayerInputGate.CanAct &&
        (!Surface || MetroPacing.CarryWindow);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        active=null;
        SceneManager.sceneLoaded-=Attach;
        SceneManager.sceneLoaded+=Attach;
    }
    // 场景的 Awake 已结束。常驻场景后续加入时不重复创建机体、模型或输入入口。
    static void Attach(Scene scene, LoadSceneMode mode)
    {
        var inv=Inventory.Instance;
        if (inv && !inv.GetComponent<CarryMonitor>()) inv.gameObject.AddComponent<CarryMonitor>();
    }

    void OnEnable()
    {
        // During a script reload Unity calls OnEnable again without Awake.
        // Rebuild only the missing entries, preserving state across a normal disable.
        if (!bag) bag=GetComponent<Inventory>();
        for(int i=0;i<Count;i++) items[i] ??= new Entry();
        active=this;
        fromWorld=WorldPresence.Current;
        Inventory.OnSpecimenChanged+=Sync;
        WorldPresence.OnChanged+=Travel;
        NoiseBus.OnNoise+=Hear;
        CollapsePenalty.OnCollapseRestart+=Collapse;
        Sync(0,0);
    }
    void OnDisable()
    {
        Inventory.OnSpecimenChanged-=Sync;
        WorldPresence.OnChanged-=Travel;
        NoiseBus.OnNoise-=Hear;
        CollapsePenalty.OnCollapseRestart-=Collapse;
        CancelRelay();
        Close();
        StopSounds();
        if (active==this) { active=null; SpecimenSignal.Clear(); }
    }
    void OnDestroy()
    {
        if (device) Destroy(device.gameObject);
        if (audioOut) Destroy(audioOut);
        if (weather) Destroy(weather);
    }
    void Collapse(bool home, Vector3 at)
    {
        Close();
        StopSounds();
        CancelRelay();
        ClearTransient();
        for(int i=0;i<Count;i++) items[i]=new Entry();
        Sync(0,0);
    }

    void Sync(int carried,int stored)
    {
        var previousTape=items[Tape];
        count=0;
        for(int i=0;i<Count;i++) items[i].held=false;
        for(int slot=0;bag && slot<bag.SpecimenCount;slot++) {
            if(!bag.TryReadCarried(slot,out var arch,out var obj)) continue;
            int i=Index(arch.name);
            if(i<0) continue;
            // 同一个源物丢下再捡不洗掉风险。替换实物才重建状态。
            if (!ReferenceEquals(items[i].source,obj)) items[i]=new Entry { source=obj };
            items[i].held=true;
            count++;
        }
        if(previousTape!=items[Tape] || count==0) recordedLevel=0;
        if(active!=this) return;
        if(relayItem!=null && (!relayItem.held || relayItem!=items[relayKind])) CancelRelay();
        SpecimenSignal.Clear();
        if(count==0) {
            Close();
            ClearTransient();
            StopSounds();
            return;
        }
        if (!kit) kit=Resources.Load<StabilityInstrument>("StabilityInstrument");
        if (IsOpen && !Carried(focus)) Close();
        if(!Carried(Phone)) { missed=false; outsideRing=callback=0; }
        if(!Carried(Tape)) { replayAt=0; recordedLevel=0; doubled=false; }
        if(!Carried(Ticket)) transits=0;
        if(pending>=0 && !Carried(pending)) pending=-1;
        Publish();
    }

    void Travel()
    {
        string to=WorldPresence.Current;
        if (to==fromWorld) return;
        bool transfer=(fromWorld=="Metro" && Below) || (fromWorld==MetroReverse.World && Surface);
        fromWorld=to;
        callback=0;
        CancelRelay();
        Close();
        StopSounds();
        outsideRing=0;
        if(transfer && Carried(Ticket) && !MetroWorkshop.IsShielded(Names[Ticket])) {
            transits++;
            items[Ticket].state.Add(.245f);
        }
        if (Lab) { pending=-1; warningUntil=0; }
    }

    void Publish()
    {
        highest=-1;
        for(int i=0;i<Count;i++) {
            var e=items[i];
            if(!e.held) continue;
            if(highest<0 || items[highest].state.Amount<e.state.Amount) highest=i;
            SpecimenSignal.Set(Names[i],e.state.Stage,e.state.Amount);
        }
    }

    void Update()
    {
        if (GamePause.Paused || active!=this || !bag || count==0) return;
        if (!Live) CancelRelay();
        if (Below && Live) TickRelay();
        if (!Live || InTransit) {
            if(IsOpen) Close();
            StopSounds();
            return;
        }
        float dt=Time.deltaTime;
        if(IsOpen && (Pursuit || !PlayerInputGate.Locked)) Close();
        if (Input.GetKeyDown(KeyCode.H)) { if(IsOpen) Close(); else Open(); return; }
        if(IsOpen) {
            if(Input.GetKeyDown(KeyCode.Backspace)) Close();
            else if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow)) Choose(-1);
            else if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow)) Choose(1);
            else if(Input.GetKeyDown(KeyCode.Y)) ReleaseSignal();
            else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)) Handle();
        }
        if(!introduced && !IsOpen && PlayerInputGate.CanAct) {
            introduced=true;
            introEnd=Time.time+8;
        }
        bool handoff=!IsOpen && !PlayerInputGate.CanAct;
        if(!handoff && !Lab && ClockPair) ghostTime=Mathf.Repeat(ghostTime+dt*(1+3*items[Meter].state.Amount),137);
        if(!handoff && !Lab && !IsOpen) EnvironmentTick(dt);
        for(int i=0;i<Count;i++) {
            Entry e=items[i];
            if (!e.held) continue;
            e.muted=MetroWorkshop.IsShielded(Names[i]);
            // 在实验室、处理界面及过场中不累积风险。抑制仍按真实游戏秒数工作。
            if(e.muted || (!handoff && !IsOpen && !Lab && (e.state.Stage<3 || CanPulse || Rate(i)<0)))
                e.state.Tick(dt,e.muted?0:Rate(i),e.muted);
            if(e.lastStage!=e.state.Stage) StageChanged(i,e);
        }
        Publish();
        if (CanPulse && !IsOpen) Effects();
        if (IsOpen) PositionInstrument(dt);
    }
}
