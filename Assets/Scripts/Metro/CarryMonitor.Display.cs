using UnityEngine;
using static CrtTheme;

public sealed partial class CarryMonitor
{
    static readonly string[] Code={"LINE 00","M 217","TH-002","00 / 03","R 03"};
    static readonly Color PanelSteel=new Color(.106f,.161f,.177f,.98f);
    static readonly Color Glass=new Color(.024f,.051f,.061f,.98f);
    static Color Tone(int s) => s==0 ? Done : s==1 ? Ink : s==2 ? Warn : Danger;
    static string ActionLabel(int i) => i==Phone?"接听来电":i==Meter?"校准电表":i==Tape?"停止回放":
        i==Rain?"收伞锁扣":"复核票根";
    string Cause()
    {
        if(Lab) return "实验室内停止累积。收容台可登记交付。";
        if(items[focus].muted) return "检修机抑制生效，干扰暂时解除。";
        switch(focus) {
            case Phone: return Calling ? "线路接通中。按回车接听，收起后按 T 挂断。" :
                missed?"存在未接来电。持续占线会引来追踪。":"长时间忽略来电会暴露机体位置。";
            case Meter: return dark?"周围灯组断电。寻找光源或重新调零。":"长时间停留在黑暗区域会使指针偏移。";
            case Tape: return quiet<5?"录音头捕获了响动。静步可减少干扰。":"频繁的跑动、投掷和开柜声会唤醒录音。";
            case Rain: return MetroField.UmbrellaOpen?"正在遮挡巡检镜头。持续撑伞会松动伞扣。":"收伞后缓慢恢复。锁紧可立即稳定。";
            default: return "已换乘 "+transits+" 次。反复通过 00 号门会增加偏差。";
        }
    }
    string Pair()
    {
        if ((focus==Meter || focus==Ticket) && ClockPair) {
            int t=137-(int)ghostTime;
            return "电表 × 回程票     票面倒走   "+(t/60).ToString("00")+":"+(t%60).ToString("00");
        }
        if ((focus==Rain || focus==Phone) && RainPair) return "红伞 × 电话     听筒传来持续雨声";
        if ((focus==Tape || focus==Phone) && EchoPair) return "磁带 × 电话     录音头正在复写来电";
        return "当前未检测到联动";
    }
    static void Type(float x,float y,float w,float h,string s,int n,Color c,
                     TextAnchor side=TextAnchor.MiddleLeft,bool data=false)
    {
        int size=Mathf.Max(1,Mathf.RoundToInt(n/Scale));
        Label(new Rect(x,y,w,h),s,data?DataStyle(size,c,side):Style(size,c,true,false,side,false,true));
    }
    void DrawPanel()
    {
        var e=items[focus];
        var v=e.state;
        Color ink=Tone(v.Stage);
        ChamferPlate(new Rect(0,0,552,534),19,PanelSteel,InkFaint);
        ChamferPlate(new Rect(6,6,540,522),14,Glass,ink);
        Fill(new Rect(30,26,6,32),ink);
        Type(48,19,290,46,"随身稳定仪",26,Ink);
        Type(310,21,207,44,"SG-05   /   "+Code[focus],17,ink,TextAnchor.MiddleRight,true);
        Rule(new Rect(28,76,496,1),InkDim);
        for(int i=0;i<Count;i++) {
            var item=items[i];
            float x=29+i*100;
            var tone=item.held?Tone(item.state.Stage):InkFaint;
            ChamferPlate(new Rect(x,95,93,50),7,i==focus?PanelSteel:Glass,i==focus?tone:InkFaint);
            Type(x,93,93,49,Names[i],17,item.held?Ink:InkFaint,TextAnchor.MiddleCenter);
            if(item.held) Fill(new Rect(x+8,136,77,3),tone);
        }
        Type(33,162,244,42,Names[focus],24,Ink);
        Type(246,162,271,42,Levels[v.Stage]+"   "+Mathf.RoundToInt(v.Amount*100)+" %",23,ink,TextAnchor.MiddleRight);
        if(adjusting) {
            UiFx.Ruler(new Rect(34,216,482,36),InkDim,53,.5f,Ink);
            Fill(new Rect(183,232,184,6),Done);
            Fill(new Rect(32+482*Position,210,5,41),InBand?Done:Warn);
        } else {
            Gauge(new Rect(34,220,482,12),v.Amount,54,ink);
            foreach(float t in Boundaries) Fill(new Rect(33+482*t,215,2,23),Ink);
        }
        string relay=RelayLabel();
        if(relay==null) {
            Type(34,252,483,55,reply??Cause(),19,Ink);
            Type(34,312,483,39,Pair(),17,Done);
        } else {
            Type(34,245,483,38,reply??Cause(),19,Ink);
            Type(34,284,483,32,Pair(),17,Done);
            Fill(new Rect(34,328,3,21),Done);
            Type(46,320,471,37,relay,17,Ink);
        }
        Rule(new Rect(30,367,492,1),InkDim);
        bool ready=!adjusting && Time.time-handleAt<1.3f;
        string button=e.muted?"检修机抑制中":adjusting?"按回车锁定零位":ready?"处理完成":"Enter    "+ActionLabel(focus);
        ChamferPlate(new Rect(33,388,486,54),9,PanelSteel,adjusting?Done:ink);
        Type(33,389,486,50,button,21,adjusting?Done:ink,TextAnchor.MiddleCenter);
        Type(28,454,498,52,"A / D   切换        H / 退格   收起",17,InkDim,TextAnchor.MiddleCenter);
    }
    static readonly float[] Boundaries={.30f,.60f,.85f};
    void OnGUI()
    {
        if (GamePause.Paused || active!=this || count==0 || !Live || InTransit ||
            Event.current.type!=EventType.Repaint || highest<0 || (!IsOpen && !PlayerInputGate.CanAct)) return;
        var matrix=GUI.matrix;
        int depth=GUI.depth;
        float s=Mathf.Min(Screen.width/1600f, Screen.height/900f);
        GUI.depth=-82;
        if(IsOpen) {
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f+106*s,Screen.height*.5f-320*s),Quaternion.identity,Vector3.one*s);
            DrawPanel();
        } else {
            var e=items[highest];
            bool urgent=!Lab && !e.muted && e.state.Stage==3;
            bool show=urgent || outsideRing>0 || Time.time<introEnd || Time.time<warningUntil;
            if(!show || MetroIncidents.Occupied) { GUI.depth=depth; return; }
            if(Time.time<flashUntil) {
                float amount=Mathf.Clamp01((flashUntil-Time.time)*1.5f);
                for(int i=0;i<6;i++) Fill(new Rect(0,Screen.height*Mathf.Repeat(Time.time*.63f+i*.197f,1),
                    Screen.width,(4+i)*s),new Color(.72f,.22f,.11f,amount*.13f));
            }
            GUI.matrix=Matrix4x4.TRS(new Vector3(57*s,Screen.height*.557f),Quaternion.identity,Vector3.one*s);
            Color edge=urgent?Danger:Tone(e.state.Stage);
            string title=outsideRing>0 ? "空席来电    T  挂断 −2 电量" : urgent ?
                Names[highest]+"   /   临界    "+(e.state.Due?"警报":e.state.WarningRemaining.ToString("0.0")+" s") :
                Time.time<warningUntil ? line : "H   检查随身异常物";
            ChamferPlate(new Rect(0,0,452,74),10,Glass,edge);
            Fill(new Rect(14,15,4,44),edge);
            Type(30,6,407,33,title,17,Ink);
            Type(30,35,403,30,urgent?"H   "+ActionLabel(highest):"稳定仪   /   "+Names[highest]+"    "+Levels[e.state.Stage],16,edge);
        }
        GUI.matrix=matrix;
        GUI.depth=depth;
    }
}
