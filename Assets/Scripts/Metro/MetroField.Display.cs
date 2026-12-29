using UnityEngine;
using static CrtTheme;

public sealed partial class MetroField
{
    static readonly int[] Angles = {-51,-23,0,24,53};
    static readonly int[] RainOrder = {2,1,0};
    static readonly string[] Lines = {
        "「末班车已停运。请不要在站台逗留。」",
        "「刚才这段脚步，是从箱子里录下来的。」",
        "「你把我带回去以后，谁来关实验室的门？」"
    };
    static readonly string[][] Keys = {
        null,
        new[]{"接听","回拨","挂断封盒"}, new[]{"03","00","17"},
        new[]{"开启表盖","强拆 · 跳闸"}, new[]{"左红  右黑","左黑  右红"},
        new[]{"2 A","10 A","5 A"}, new[]{"−51","−23","0","+24","+53"},
        new[]{"收起回程票"}, new[]{"00:00","02:17","03:15"},
        new[]{"01 站台","00 站台","03 站台"}, new[]{"值班员","失主","乘客"},
        new[]{"伞顶","中环","握柄"}, new[]{"播放","取带封盒"}
    };
    static readonly string[] Names = {"","空席来电","空席来电","逆走电表","逆走电表","逆走电表","逆走电表",
        "零点回程票","零点验票","零点验票","零点验票","逆雨红伞","复读磁带"};
    static readonly string[] Codes = {"","LINE / 00","LINE / REDIAL","M217 / SERVICE","M217 / GND",
        "M217 / FUSE","M217 / ZERO","00 / RETURN","01 / TIME","02 / PLATFORM","03 / HOLDER",
        "03 / RELEASE","TH-002 / PLAYBACK"};
    string[] Options => Keys[(int)panel];
    string Prompt()
    {
        switch (panel)
        {
            case Page.Telephone: return firstDial ? "电话线被剪断了。来电显示空白。" : "回拨记录消失了。线路仍然占用。";
            case Page.Dial: return "拨号盘上只有 3 个号码。值班窗口编号 00。";
            case Page.Panel: return "封条完好。强拆会使附近灯组跳闸。";
            case Page.Wire: return "接入两根表线。左侧接地，右侧正极。";
            case Page.Fuse: return "装入熔芯。铭牌刻着额定值 5 A。";
            case Page.Needle: return "旋转校准旋钮，将回流指针调至零位。";
            case Page.Stub: return "背面印着一行认领记录。复电后前往 00 号门。";
            case Page.Clock: return "核对印章上的时间。";
            case Page.Platform: return "选择认领站台。";
            case Page.Owner: return "确认持票人身份。";
            case Page.Rain: return "玻璃上只有伞的倒影。顺着雨滴解开三道扣。";
            default: return "每次倒带，里面都多出一点声音。";
        }
    }
    static void Text(Rect box,string line,int size,Color ink,TextAnchor a=TextAnchor.MiddleLeft,
        bool data=false,bool bold=true)
    {
        // 本面板已用设计分辨率设置 GUI.matrix，抵消全局字号的二次缩放。
        size = Mathf.Max(1, Mathf.RoundToInt(size / CrtTheme.Scale));
        Label(box,line,data ? DataStyle(size,ink,a) : Style(size,ink,true,false,a,false,bold));
    }
    static void Box(float x,float y,float w,float h,Color color) => Fill(new Rect(x,y,w,h),color);
    static readonly Color Void = new Color(.032f,.056f,.069f,.97f);
    static readonly Color Steel = new Color(.12f,.16f,.18f,.98f);
    static readonly Color CyanGlass = new Color(.09f,.31f,.34f,.92f);
    void Readout()
    {
        Box(25,87,484,113,Void);
        Scan(new Rect(25,87,484,113),.09f);
        if (panel >= Page.Stub && panel <= Page.Owner) {
            for (int i=0;i<31;i++) {
                Box(39+15*i,98,7,3,InkFaint); Box(39+15*i,186,7,3,InkFaint);
            }
            Text(new Rect(44,105,250,35),"MTR  000  /  0217",19,Done,TextAnchor.MiddleLeft,true);
            Text(new Rect(44,137,326,42),"03 站台     ·     失主本人",24,Ink);
            for (int i=0;i<23;i++) Box(366+i*5,114,1+(i*i+3*i)%4,54,Ink);
            return;
        }
        if (panel >= Page.Panel && panel <= Page.Needle) {
            float angle = gauge.Calibration ?? Mathf.Sin(Time.time*2)*58;
            for (int i=-12;i<=12;i++) {
                float x=267+i*17;
                float h=i%3==0?20:10;
                Box(x,140-h,2,h,i==0 ? Done:InkFaint);
            }
            Box(265+angle*3.4f,103,4,44,Mathf.Abs(angle)<1?Done:Warn);
            Text(new Rect(54,146,170,38),"−  GND",18,InkDim,TextAnchor.MiddleLeft,true);
            Text(new Rect(140,146,254,38),"5 A  /  ZERO",18,Done,TextAnchor.MiddleCenter,true);
            Text(new Rect(306,146,174,38),"V  +",18,Danger,TextAnchor.MiddleRight,true);
            return;
        }
        if (panel == Page.Rain) {
            for (int i=0;i<3;i++) {
                bool free = clasps > i;
                Text(new Rect(52,150-i*26,182,30),free?"已解锁":Keys[(int)Page.Rain][2-i],17,free ? Done : Ink);
                Box(138,164-i*26,100,3,free ? Done:InkFaint);
            }
            for(int i=0;i<27;i++){
                float t=Mathf.Repeat(.66f*Time.time+i*.417f,1);
                Box(284+i*7,176-73*t,2,7,Done);
            }
            return;
        }
        bool live = speaker && speaker.isPlaying;
        for (int i=0;i<88;i++) {
            float f=live ? .3f+.7f*Mathf.Abs(Mathf.Sin(i*.37f+Time.time*6)*Mathf.Cos(i*1.6f)) : .12f;
            float h=36*f;
            Box(47+i*5,130-h*.5f,3,h,live ? Done:InkFaint);
        }
        int played = System.Array.IndexOf(recordings,speaker.clip);
        string id = panel == Page.Deck ? "TAPE   /   0"+(1+Mathf.Max(0,played))+"    TH-002" :
            panel == Page.Dial ? "DIAL   /   --" : "LINE   /   00    NO CARRIER";
        Text(new Rect(47,153,421,32),id,17,Done,TextAnchor.MiddleLeft,true);
        Text(new Rect(47,153,438,32),live?"PLAY":"STOP",17,Ink,TextAnchor.MiddleRight,true);
    }
    void OnGUI()
    {
        if (!Inside || MetroWorkshop.Busy || GamePause.Paused || Event.current.type != EventType.Repaint || !Alive) return;
        var matrix = GUI.matrix;
        int depth = GUI.depth;
        GUI.depth=-95;
        if (blackout>0) Box(0,0,Screen.width,Screen.height,new Color(.005f,.01f,.015f,Mathf.Clamp01(blackout*3)));
        float scale = Mathf.Min(Screen.width/1600f, Screen.height/900f);
        if (Busy) {
            bool bad=Time.time < errorEnd;
            if (bad && panel>=Page.Clock && panel<=Page.Owner) {
                float k=Mathf.Clamp01((errorEnd-Time.time-1.6f)*1.5f);
                for (int i=0;i<16;i++) Box(0,Screen.height*Mathf.Repeat(i*.087f+Time.time*.37f,1),
                    Screen.width,scale*7,new Color(.72f,.055f,.05f,.15f*k));
            }
            float slide = 56*(1-Mathf.SmoothStep(0,1,(Time.time-openedAt)*4.6f));
            // 磁带放在箱面左前角，面板避让右边正在转动的双卷盘。
            float x = panel == Page.Deck ? (68-slide)*scale : Screen.width-(602-slide)*scale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(x,Screen.height*.5f-211*scale),
                Quaternion.identity,Vector3.one*scale);
            var rect = new Rect(0,0,534,422);
            ChamferPlate(rect,17,Steel,InkFaint);
            ChamferPlate(new Rect(6,6,522,410),13,Void,bad?Danger:Done);
            Box(26,29,5,37,bad?Danger:Done);
            Text(new Rect(44,18,275,57),Names[(int)panel],28,Ink);
            Text(new Rect(246,22,257,50),Codes[(int)panel],18,Done,TextAnchor.MiddleRight,true);
            Rule(new Rect(27,78,480,1),InkDim);
            Readout();
            Text(new Rect(30,205,478,72),bad?error:string.IsNullOrEmpty(caption)?Prompt():caption,19,bad?Warn:Ink);
            float w=484f/Options.Length;
            for (int i=0;i<Options.Length;i++) {
                var r=new Rect(25+i*w,287,w-5,57);
                bool pick=choice==i;
                ChamferPlate(r,7,pick?CyanGlass:Steel,pick?Done:InkFaint);
                Text(r,Options[i],20,pick?Ink:InkDim,TextAnchor.MiddleCenter);
                if (pick) Box(r.x+12,r.yMax-3,r.width-24,3,Done);
            }
            Rule(new Rect(26,361,482,1),InkFaint);
            Text(new Rect(25,369,478,31),"A / D  选择      Enter  确认      Backspace  离开",16,InkDim,TextAnchor.MiddleCenter);
        } else if (PlayerInputGate.CanAct && !(station && (station.Transiting || station.Hidden))) {
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width-407*scale,Screen.height-292*scale),Quaternion.identity,Vector3.one*scale);
            int row=0;
            void Signal(string label, Color color) {
                int y = -row++*38;
                Box(0,y,340,34,Void); Box(0,y,3,34,color);
                Text(new Rect(13,y,320,34),label,16,color);
            }
            if (WorldPresence.Current=="Metro") {
                if (ringing>0 && Has(Phone)) Signal("来电   [T] 静音 −2 电量   "+ringing.ToString("0.0")+" s",Warn);
                if (Has(Meter) && !spent && (!MetroBlackout.PowerRestored || powerUntil>Time.time)) Signal("[G] 电表供电   15 秒   −6 电量",Done);
            }
            if (Has(MetroReverse.Rain)) Signal(open?"[V] 收伞   降速 · 遮挡巡检灯":wet>0?"[V] 撑伞   水迹 "+wet.ToString("0.0")+" s":"[V] 撑伞   遮挡巡检灯",wet>0?Warn:Done);
        }
        GUI.matrix=matrix;
        GUI.depth=depth;
    }
}
