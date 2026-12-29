using UnityEngine;

public sealed partial class CarryMonitor
{
    // The recording is a noise envelope. No microphone or copy of the carried item.
    float callback, recordedLevel, nextBeat, relayReady;
    int relayKind=-1, beats;
    bool armed, doubled, carousel;
    Entry relayItem;
    AudioSource speaker;

    bool CanDouble => EchoPair && recordedLevel>0 && items[Tape].state.CooldownRemaining<=0;
    string RelayLabel()
    {
        var station=MetroReverse.Active;
        if(!Below || !station || (focus!=Phone && focus!=Tape)) return null;
        if(relayItem!=null) return armed ? "转盘待机 · 取伞后回放，收起后到转盘按 E 取消" : "正在转播 · 远离声源";
        if(Time.time<relayReady) return $"线路冷却   {Mathf.CeilToInt(relayReady-Time.time)} 秒";
        if(focus==Phone)
            return !station.Linked ? "先在表站接通换线记录指定的线路" :
                "Y   转铃至"+(station.WestRelay?"西侧柜列":"东侧走道")+ (CanDouble ? "＋脚步   +25% / +12% · 回拨" : "   +25%   ·   稍后回拨");
        return recordedLevel>0 ? "Y   原地延时回放   +20%   /   收起后 E 转盘预录" :
            "走动录下脚步，或到行李转盘按 E 录制";
    }

    public void ReleaseSignal()
    {
        if(!IsOpen || !Below || !Live || InTransit || GamePause.Paused || Pursuit ||
           (focus!=Phone && focus!=Tape)) return;
        var station=MetroReverse.Active;
        if(!station || (focus==Phone && !station.Linked) || (focus==Tape && recordedLevel<=0)) return;
        Vector3 p=station.transform.InverseTransformPoint(transform.position);
        if(focus==Phone) p=new Vector3(station.WestRelay?-4.97f:5.39f,0,11.68f);
        else if(Mathf.Abs(p.x)>8.8f || p.z<1 || p.z>20.5f || Mathf.Abs(p.y)>1) {
            reply="请在失物厅平层放置回声。";
            return;
        }
        if(!BeginRelay(focus,station,p,false)) return;
        Close();
        HintToast.Show(relayKind==Phone ? "转铃已接通 · 留意随身电话回拨。" : "三秒后在此回放脚步 · 立即离开。",3);
    }

    public void UseCarousel(MetroReverse station)
    {
        if(!Below || !Live || InTransit || GamePause.Paused || !PlayerInputGate.CanAct) return;
        if(armed) {
            CancelRelay();
            HintToast.Show("已撤销转盘预录。");
            return;
        }
        if(!Carried(Tape)) { HintToast.Show("转盘录音接口 · 需北口站钟旁的复读磁带。"); return; }
        if(!station.Linked) { HintToast.Show("转盘无电 · 先按换线记录接通表站线路。"); return; }
        if(!BeginRelay(Tape,station,new Vector3(-2.48f,0,20.24f),!station.Collected)) return;
        carousel=true;
        CarouselSocket.Signal(armed,false);
        Play(kit.click);
        HintToast.Show(armed ? "转盘预录完成 · 取伞后在背面外放。再按 E 取消。" : "转盘启动 · 三秒后在背面外放。",5);
    }

    bool BeginRelay(int kind,MetroReverse station,Vector3 point,bool wait)
    {
        var e=items[kind];
        if(relayItem!=null || Time.time<relayReady || !Free(kind) || !kit ||
           e.state.CooldownRemaining>0 || Afterimage07State.Draining) {
            if(IsOpen) reply="线路忙、冷却或抑制中。";
            else HintToast.Show("线路忙、冷却或抑制中。");
            return false;
        }
        var node=new GameObject("03 · 线路外放");
        node.transform.SetParent(station.transform,false);
        node.transform.localPosition=new Vector3(point.x,.85f,point.z);
        speaker=node.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        speaker.spatialBlend=1;
        speaker.minDistance=3;
        speaker.maxDistance=24;
        speaker.rolloffMode=AudioRolloffMode.Linear;
        relayItem=e;
        relayKind=kind;
        armed=wait;
        doubled=kind==Phone && CanDouble;
        beats=(kind==Tape && recordedLevel>=.9f) || doubled ? 5 : 4;
        e.state.Add(kind==Phone?.25f:.20f);
        if(doubled) items[Tape].state.Add(.12f);
        if(kind==Tape || doubled) recordedLevel=0;
        relayReady=Time.time+18;
        nextBeat=Time.time+(kind==Tape?3:.2f);
        return true;
    }

    internal bool BroadcastingAt(Vector3 point) =>
        emitting && speaker && speaker.transform.position==point;

    internal bool PlayingStepsAt(Vector3 point) =>
        BroadcastingAt(point) && (relayKind==Tape || (doubled && Free(Tape)));

    void TickRelay()
    {
        if(relayItem==null) return;
        var station=MetroReverse.Active;
        if(!station || !speaker || station.Transiting || MetroWorkshop.IsShielded(Names[relayKind])) {
            CancelRelay();
            return;
        }
        if(armed) {
            if(!station.Collected) return;
            armed=false;
            nextBeat=Time.time+1.65f;
        }
        if(Time.time<nextBeat) return;
        if(!speaker.clip && (IsOpen || !PlayerInputGate.CanAct || station.trolley.State==RailInspector.Mode.Idle)) return;
        if(beats==0) { CancelRelay(); return; }
        if(!speaker.clip) {
            speaker.clip=relayKind==Phone?kit.ring:kit.steps;
            speaker.loop=true;
            speaker.Play();
            if(carousel) CarouselSocket.Signal(false,true);
            if(relayKind==Phone) callback=8;
            if(doubled && Free(Tape)) speaker.PlayOneShot(kit.steps,.8f);
            relayReady=Time.time+18;
        }
        // Send actual spatial noise. Sight, range, occlusion and cover still win.
        emitting=true;
        try { NoiseBus.Emit(speaker.transform.position,1); }
        finally { emitting=false; }
        beats--;
        nextBeat=Time.time+1.15f;
    }

    void CancelRelay()
    {
        if(carousel) CarouselSocket.Signal(false,false);
        carousel=false;
        if(speaker) Destroy(speaker.gameObject);
        speaker=null;
        relayItem=null;
        relayKind=-1;
        armed=doubled=false;
    }
}
