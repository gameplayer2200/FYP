using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class CarryMonitor
{
    Transform device, needle, clasp;
    readonly Renderer[] leds=new Renderer[Count];
    MaterialPropertyBlock block;
    float openAt, switchedAt, introEnd, flashUntil, handleAt, reading;
    bool adjusting, gotScroll;
    public float Position => .5f-.5f*Mathf.Cos((Time.time-switchedAt)*3.25f);
    public bool InBand => Mathf.Abs(Position-.5f)<.19f;
    public static void TicketPunched()
    {
        if (!active || !active.Carried(Ticket)) return;
        active.transits=0;
        active.items[Ticket].state.Resolve();
    }
    public static void BeginSuppression(string name)
    {
        int i=Index(name);
        if(!active || i<0 || !active.Carried(i)) return;
        active.items[i].muted=true;
        active.items[i].state.Resolve();
        if(i==Phone) {
            Silenced();
            if(Field) Field.Answer();
        }
        if(i==Tape || i==Phone) active.replayAt=0;
        if(active.pending==i) active.pending=-1;
        active.StopSounds();
        active.Publish();
    }
    void BuildInstrument()
    {
        device=new GameObject("SG-05 · 随身稳定仪").transform;
        device.SetParent(PlayerRef.Camera.transform,false);
        block=new MaterialPropertyBlock();
        for(int i=0;i<kit.meshes.Length;i++) {
            var m=kit.meshes[i];
            var obj=new GameObject(m.name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(device,false);
            obj.transform.localPosition=kit.pivots[i];
            obj.GetComponent<MeshFilter>().sharedMesh=m;
            var r=obj.GetComponent<MeshRenderer>();
            r.sharedMaterial=kit.finish;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            if (i==1) needle=obj.transform;
            if (i>=2 && i<7) leds[i-2]=r;
            if (i==7) clasp=obj.transform;
        }
    }
    public void Open()
    {
        if(IsOpen || GamePause.Paused || !Live || count==0 || !kit || !PlayerInputGate.CanAct ||
           UiCursorGate.Active || InTransit || MetroField.Busy || MetroWorkshop.Busy) return;
        if(Pursuit || (Surface && !MetroPacing.CarryWindow)) {
            HintToast.Show("先避开巡检，等线路恢复后再检查。");
            return;
        }
        if(!device) BuildInstrument();
        IsOpen=true;
        gotScroll=UiCursorGate.ScrollCaptured;
        UiCursorGate.Acquire();
        UiCursorGate.ScrollCaptured=true;
        PlayerInputGate.Set(true);
        MetroPacing.SetHandling(true);
        int selected=bag.TryReadSelectedSpecimen(out var arch,out _)?Index(arch.name):-1;
        focus=highest>=0 && items[highest].state.Stage>=2 ? highest :
              selected>=0 && Carried(selected) ? selected : highest;
        openAt=switchedAt=Time.time;
        handleAt=Time.time-2;
        adjusting=false;
        reply=null;
        reading=0;
        device.gameObject.SetActive(true);
        PositionInstrument(0);
        Play(kit.snap,.38f);
    }
    public void Close()
    {
        if(!IsOpen) return;
        IsOpen=false;
        if(device) device.gameObject.SetActive(false);
        UiCursorGate.Release();
        UiCursorGate.ScrollCaptured=gotScroll;
        PlayerInputGate.Set(false);
        MetroPacing.SetHandling(false);
    }
    public void Choose(int direction)
    {
        if(!IsOpen || GamePause.Paused || direction==0) return;
        do { focus=(focus+Count+(direction>0 ? 1:-1))%Count; } while (!Carried(focus));
        Play(kit.click,.42f);
        switchedAt=Time.time;
        reply=null;
        adjusting=false;
    }
    public void Handle()
    {
        if(!IsOpen || GamePause.Paused || !Carried(focus) || Time.time-handleAt<.35f) return;
        var e=items[focus];
        if(e.muted) { reply="检修机抑制中，样品已锁定。"; return; }
        if(e.state.CooldownRemaining>0 && e.state.Amount==0 && !Calling) return;
        switch(focus) {
            case Phone:
                if(Field) Field.Answer();
                Silenced();
                if(audioOut) audioOut.Stop();
                Play(kit.voice);
                CrossTalk();
                reply=Surface ? MetroPacing.Forecast : "电话里说，下一班车不会停靠。";
                break;
            case Meter:
                if(!adjusting) {
                    adjusting=true;
                    switchedAt=Time.time;
                    Play(kit.click);
                    reply="按下回车，让游标停在青色缺口内。";
                    return;
                }
                if(!InBand) {
                    Play(kit.click);
                    reply="指针偏离零位。等游标回到中央再按。";
                    return;
                }
                adjusting=false;
                reply="表针归零。放电次数保持不变。";
                break;
            case Ticket:
                transits=0;
                ghostTime=0;
                reply="02:17  /  复核完成。进站仍需原票验票。";
                break;
            case Tape:
                if(relayKind==Tape) CancelRelay();
                recordedLevel=0;
                replayAt=0;
                if(audioOut) audioOut.Stop();
                quiet=0;
                reply="压带轮已分离。自动回放停止。";
                break;
            case Rain:
                if(Field) Field.LowerCanopy();
                reply="伞扣锁紧。地面的水迹仍会留下。";
                break;
        }
        handleAt=Time.time;
        e.state.Resolve();
        e.lastStage=0;
        if(pending==focus) pending=-1;
        Play(kit.stamp,.45f);
        Publish();
    }

    void PositionInstrument(float dt)
    {
        var cam=PlayerRef.Camera;
        float k=Mathf.SmoothStep(0,1,(Time.time-openAt)/.32f);
        float z=Mathf.Max(.245f,cam.nearClipPlane+.13f);
        float u=2*z*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Min(1,cam.aspect*9/16);
        float bounce=1-Mathf.Clamp01((Time.time-handleAt)/.3f);
        device.localScale=Vector3.one*(u*1.49f);
        device.localPosition=new Vector3(-.277f*u,(-.015f-.71f*(1-k)+.003f*Mathf.Sin(Time.time*2))*u,z);
        device.localRotation=Quaternion.Euler(-4-22*(1-k),-9,2+1.7f*bounce);
        float target=adjusting ? Position : items[focus].state.Amount;
        reading=Mathf.Lerp(reading,target,1-Mathf.Exp(-dt*13));
        float shake=items[focus].state.Stage*Mathf.Sin(42*Time.time)*.52f;
        needle.localRotation=Quaternion.Euler(0,0,58-116*(adjusting?target:reading)+shake);
        clasp.localPosition=kit.pivots[7]+Vector3.down*(bounce*.012f);
        for(int i=0;i<Count;i++) {
            var e=items[i];
            float power=!e.held ? .02f : i==focus ? 1.06f:.49f;
            if(e.held && e.state.Stage>=2) power*=.81f+.30f*Mathf.Cos(Time.time*7f);
            block.SetFloat("_InstrumentPower",power);
            block.SetFloat("_InstrumentSearch",e.held ? Mathf.Clamp01((e.state.Stage-1)*.52f):0);
            leds[i].SetPropertyBlock(block);
        }
    }
}
