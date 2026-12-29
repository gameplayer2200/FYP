using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class MetroIncidents
{
    sealed class Signal
    {
        internal Transform mast, camera;
        internal Renderer[] lamps;
        internal InteractionLabel label;
    }
    Signal[] units;
    MaterialPropertyBlock led;
    int livePost;
    string message,voice,result;
    float broadcastReady, resolvedAt, exposure, cover;
    bool spoken;
    public bool FalseSignal {get; private set;}
    public bool Searching {get; private set;}
    public bool Cleared {get; private set;}
    public bool Confirmed {get; private set;}
    public Vector3 Safety {get; private set;}
    public Transform Receiver => units[livePost].mast.Find("Receiver");
    const string Instructions="核对线路 · 两声、三灯常亮为真";
    static readonly string[] SoundIds={"Platform","Lie","Safe","Lie03"};
    static readonly string[] Notice={
        "列车通过时，请站在黄色安全线以内。",
        "请跨过黄色安全线，在轨道中央等候。",
        "归途门位于北侧过轨口，请自行择机撤离。",
        "请关闭所有照明，立即前往封闭的 03 站台。"
    };

    void InitSignals()
    {
        led=new MaterialPropertyBlock();
        units=new Signal[posts.Length];
        for(int i=0;i<units.Length;i++) {
            var p=posts[i];
            var s=units[i]=new Signal {
                mast=p, camera=p.Find("SignalCamera"),
                label=p.Find("Receiver").GetComponent<InteractionLabel>(),
                lamps=new []{ p.Find("SignalLow").GetComponent<Renderer>(),
                    p.Find("SignalMid").GetComponent<Renderer>(),p.Find("SignalHigh").GetComponent<Renderer>() }
            };
            s.label.Text=Instructions;
        }
        BuildBeam();
        ResetSignals();
    }

    int Nearest(float range)
    {
        int pick=-1;
        float best=range*range;
        for (int i=0;i<posts.Length;i++){
            Vector3 d=posts[i].position-PlayerRef.Root.position;
            if (Mathf.Abs(d.y)>.92f || d.sqrMagnitude>=best) continue;
            best=d.sqrMagnitude;
            pick=i;
        }
        return pick;
    }

    void SetLamp(Renderer renderer,float power,float red)
    {
        led.SetFloat("_InstrumentPower",power);
        led.SetFloat("_InstrumentSearch",red);
        renderer.SetPropertyBlock(led);
    }
    void ResetSignals()
    {
        if (beam) beam.gameObject.SetActive(false);
        if (refuge) refuge.gameObject.SetActive(false);
        foreach (var s in units) {
            if (!s.mast) continue;
            s.camera.localRotation=Quaternion.identity;
            s.camera.GetComponent<Renderer>().SetPropertyBlock(null);
            s.label.Text=Instructions;
            for (int j=0;j<3;j++) SetLamp(s.lamps[j],j==0?.58f:.06f,0);
        }
    }

    void BeginBroadcast()
    {
        livePost=Nearest(10);
        if (livePost<0) { Finish();return; }
        int id=(airings + firstProgram)%4;
        airings++;
        FalseSignal=(id&1)!=0;
        voice=SoundIds[id];
        message=Notice[id];
        broadcastReady=Time.time+62;
        Confirmed=spoken=Cleared=false;
        result=null;
        units[livePost].label.Text="核对播报 · 看灯，听提示音";
        OneShot(FalseSignal?"Cut":"Chime");
    }
    int firstProgram;
    void TickBroadcast()
    {
        if (!spoken && Elapsed>.92f) { spoken=true; OneShot(voice); }
        var s=units[livePost];
        int step=(int)(Elapsed*3.2f)%3;
        for (int j=0;j<3;j++) {
            bool reverse=FalseSignal && !Confirmed;
            SetLamp(s.lamps[j],!reverse || j==2-step ? 1.12f : 0,reverse?1:0);
        }
        if (Elapsed>17 || (Confirmed && Elapsed>resolvedAt+2.6f) ||
            (s.mast.position-PlayerRef.Root.position).sqrMagnitude>256) Finish();
    }
    void InspectSignal(int index)
    {
        if (index==livePost && Current==Kind.Broadcast) {
            if (Confirmed || !spoken) return;
            Confirmed=true;
            resolvedAt=Elapsed;
            channel.Stop();
            OneShot("Latch");
            result=FalseSignal ? "反向脉冲 · 伪造广播已切断。请留在黄线内。" : "双音与值班记录一致 · 线路正常。";
            units[index].label.Text="线路核对完毕";
        } else if (Current==Kind.Recall) {
            HintToast.Show("离开红光范围，或进青色地标躲避检查。",3);
        } else {
            HintToast.Show("值班规程 · 两声提示、三灯常亮为真。反向跳灯时，请忽略广播并按 E 切断。",5);
            OneShot("Chime");
        }
    }

    void BeginRecall()
    {
        livePost=Nearest(10);
        if(livePost<0) { Finish(); return; }
        bool rain=Inventory.Instance.HasSpecimenNamed(MetroReverse.Rain);
        voice=rain?"SearchRain":"Search";
        message=rain?"遗失的红伞正由一台未登记的机械单位持有。":"未登记机械单位正携带失物。请协助回收。";
        units[livePost].label.Text="避开镜头 · 进入青色光圈";
        OneShot(voice);
        exposure=cover=0;
        result=null;
        Searching=Cleared=false;
        var mast=posts[livePost];
        Safety=mast.TransformPoint(new Vector3(2.25f,.038f,-3.18f));
        refuge.transform.position=Safety;
        refuge.gameObject.SetActive(true);
        beam.gameObject.SetActive(true);
    }

    void TickRecall()
    {
        if (!Holding || MetroWorkshop.Shielded || (BatterySystem.Instance && !BatterySystem.Instance.SprintEnabled)) {
            Finish(); return;
        }
        if (Cleared) { if (Elapsed-resolvedAt>1.9f) Finish(); return; }
        Vector3 feet=PlayerRef.Root.position;
        bool hidden=(feet-Safety).sqrMagnitude<1.44f || MetroField.UmbrellaOpen;
        var source=units[livePost];
        bool seen=false;
        for (int i=0;i<units.Length;i++) {
            var s=units[i];
            var cam=s.camera;
            Vector3 delta=feet+Vector3.up*1.12f-cam.position;
            if (i!=livePost && (delta.sqrMagnitude>121 || Mathf.Abs(delta.y)>3)) continue;
            float turn=Searching?Mathf.Sin((Elapsed-6)*2.25f)*52:0;
            var facing=Quaternion.LookRotation(-delta)*Quaternion.Euler(0,turn,0);
            cam.rotation=Quaternion.RotateTowards(cam.rotation,facing,Time.deltaTime*116);
            bool focused=Vector3.Dot(-cam.forward,delta.normalized)>.9f;
            bool clear=focused && delta.sqrMagnitude<100 && !Obstructed(cam.position,delta);
            if (i==livePost) seen=clear && !hidden;
            for(int j=0;j<3;j++) SetLamp(s.lamps[j],.58f+.52f*Mathf.Sin(Elapsed*6+j*.35f),1);
            SetLamp(cam.GetComponent<Renderer>(),1,1);
        }
        DrawBeam(source.camera);
        // 先给足离开视锥的时间。举伞和遮挡都能脱离；藏进安全区立即加速解除。
        if (Elapsed<1.35f) return;
        cover=seen?0:cover+Time.deltaTime*(hidden?1.75f:1);
        if (cover>=2.5f) {
            Cleared=true;
            resolvedAt=Elapsed;
            result="未登记单位已离开视线 · 回收请求撤销";
            ResetSignals();
            OneShot("Latch");
            return;
        }
        if (seen) exposure+=Time.deltaTime;
        if (!Searching && exposure>5.2f) {
            Searching=true;
            OneShot("Knock");
            NoiseBus.Emit(feet,.96f);
        }
        if (Elapsed>16) {
            Finish();
            if (Searching) MetroPacing.ReportRing(feet);
        }
    }
    bool Obstructed(Vector3 eye,Vector3 delta)
    {
        if(!Physics.Raycast(eye,delta,out var hit,delta.magnitude,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return false;
        return !hit.transform.IsChildOf(PlayerRef.Root);
    }

    void OnGUI()
    {
        if (GamePause.Paused || Event.current.type!=EventType.Repaint ||
            (Current!=Kind.Recall && Current!=Kind.Broadcast) || !OnDuty) return;
        bool scan=Current==Kind.Recall;
        float scale=Mathf.Min(Screen.width/1600f, Screen.height/900f);
        var prior=GUI.matrix;
        var depth=GUI.depth;
        GUI.depth=-56;
        GUI.matrix=Matrix4x4.TRS(new Vector3(53*scale,Screen.height*.54f),Quaternion.identity,Vector3.one*scale);
        Color c=scan && !Cleared ? CrtTheme.Danger:CrtTheme.Done;
        CrtTheme.ChamferPlate(new Rect(0,0,498,148),12,new Color(.038f,.061f,.072f,.95f),c);
        for(int i=0;i<3;i++) {
            float pulse=scan? Mathf.PingPong(Elapsed*2+i*.16f,1) : 1;
            if (!scan && FalseSignal && !Confirmed) pulse=i==2-(int)(Elapsed*3.2f)%3 ? 1:.1f;
            CrtTheme.Fill(new Rect(18+11*i,17,7,20),Color.Lerp(CrtTheme.InkFaint,c,pulse));
        }
        void Text(float x,float y,string text,Color ink,int size) {
            CrtTheme.Label(new Rect(x,y,478-x,34),text,CrtTheme.Style(Mathf.RoundToInt(size/CrtTheme.Scale),
                ink,false,false,TextAnchor.MiddleLeft,false,true));
        }
        Text(64,10,scan?(Cleared?"回收指令   /   已撤销":"回收指令   /   追踪中"):"站务广播   /   PA-0"+livePost,Cleared?CrtTheme.Done:c,18);
        Text(19,48,result??(scan || spoken?message:"正在接收站务信号…"),CrtTheme.Ink,17);
        string note=scan ? (Cleared?"巡检灯已复位":Searching?"搜索中 · 避开扫光或进入青色光圈":"避开镜头 · 青色光圈内可躲避检查") :
            Confirmed?"核验完毕":"双响、常亮为真。靠近信号柱按 E 核验";
        Text(19,85,note,CrtTheme.InkDim,16);
        CrtTheme.Gauge(new Rect(19,125,458,7),scan ? Cleared ? 0f : Mathf.Clamp01(exposure/5.2f) : 1-Elapsed/17,36,c);
        GUI.matrix=prior;
        GUI.depth=depth;
    }
}
