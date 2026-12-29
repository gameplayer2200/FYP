using UnityEngine;
using static CrtTheme;

public sealed partial class MetroWorkshop
{
    static readonly string[] Actions = {"检测", "抑制", "夹爪", "派遣"};
    static readonly string[] Tips = {
        "将随身异常物放上检测台，读取风险和使用记录。",
        "消耗一件普通废料，抑制失稳和回收追踪。",
        "预置一次辅助，用于电表接线与熔芯，或解开前两道伞扣。",
        "选择一段线路，让检修机前往现场并带回记录。"
    };
    static readonly Color ScreenTint = new Color(.026f,.056f,.071f,.98f);
    static readonly Color Steel = new Color(.12f,.16f,.18f,.98f);
    static readonly Color Highlight = new Color(.069f,.241f,.27f,.99f);
    static readonly Color Scope = new Color(.012f,.022f,.027f);
    static void Text(float x,float y,float w,float h,string line,int size,Color color,
        bool data=false,TextAnchor alignment=TextAnchor.MiddleLeft)
    {
        size = Mathf.Max(1,Mathf.RoundToInt(size/CrtTheme.Scale));
        Label(new Rect(x,y,w,h),line,data ? DataStyle(size,color,alignment)
            : Style(size,color,true,false,alignment,false,true));
    }

    void OnGUI()
    {
        if (page == Page.Off || GamePause.Paused || Event.current.type != EventType.Repaint) return;
        var matrix = GUI.matrix;
        int depth = GUI.depth;
        float scale = Mathf.Min(Screen.width/1600f, Screen.height/900f);
        GUI.depth = -95;
        GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width-605*scale, Screen.height*.5f-319*scale),
            Quaternion.identity,Vector3.one*scale);
        ChamferPlate(new Rect(0,0,550,520),18,Steel,InkFaint);
        ChamferPlate(new Rect(6,6,538,508),15,ScreenTint,Done);
        Fill(new Rect(28,27,5,34),Done);
        Text(49,18,272,50,"检修终端",27,Ink);
        Text(287,18,230,50,"MTR / SERVICE   04/04",17,Done,true,TextAnchor.MiddleRight);
        Rule(new Rect(28,74,490,1),InkDim);
        var readout = new Rect(28,90,494,125);
        Fill(readout,Scope);
        Scan(readout,.1f);
        if (page == Page.Sample || page == Page.Quote) DrawAnalysis();
        else if (page == Page.Patrol) DrawRoute();
        else DrawHome();
        Rule(new Rect(28,416,490,1),InkDim);
        Text(33,420,308,36,Shielded ? protectedName + "   /   抑制 " + Mathf.CeilToInt(shieldUntil-Time.time)
            +" s" : "抑制回路    ·    待机",17,Shielded ? Done : InkDim);
        Text(315,420,200,36,assist ? "夹爪辅助   1 / 1" : "夹爪辅助   0 / 1",17,
            assist ? Done : InkDim,false,TextAnchor.MiddleRight);
        string enter = page == Page.Sample ? (Progress<1 ? "检测中" : "完成") :
            page == Page.Quote ? "消耗一件" : page == Page.Patrol ? "派出" : "选择";
        Text(33,459,490,32,"A / D  切换       Enter  "+enter+"       Backspace  "+
            (page == Page.Home ? "退出" : "返回"),17,Ink);
        GUI.matrix = matrix;
        GUI.depth = depth;
    }

    static void Tab(int i,int current,string title,int count)
    {
        float width = 500f/count;
        var r = new Rect(28+i*width,236,width-6,52);
        bool selected = current == i;
        ChamferPlate(r,7,selected ? Highlight : Steel,selected ? Done : InkFaint);
        if (selected) {
            Fill(new Rect(r.x+3,r.y+13,3,26), Done);
            Fill(new Rect(r.xMax-6,r.y+13,3,26), Done);
        }
        Text(r.x,r.y,r.width,r.height,title,21,selected ? Ink : InkDim,false,TextAnchor.MiddleCenter);
    }

    void DrawHome()
    {
        UiFx.RingDots(99,152,46,54,InkDim,2);
        UiFx.RingDots(99,152,26,36,InkFaint,2);
        UiFx.RadarSweep(99,152,43,Time.time*2,Done);
        UiFx.Lamp(new Rect(96,149,6,6),Done,1);
        Text(178,103,320,29,"光学头   /   周边异常活动",17,Done);
        Text(178,132,322,69,MetroIncidents.ScanReport,19,Ink);
        for (int i=0;i<Actions.Length;i++) Tab(i,action,Actions[i],Actions.Length);
        bool notice = message != null && Time.time < messageUntil;
        Text(34,293,490,56,notice ? message : Tips[action],18,notice ? Warn : Ink);
        Text(34,347,490,64,LastReport ?? "巡检记录   /   尚未派遣",16,LastReport == null ? InkDim : Done);
    }

    void DrawAnalysis()
    {
        bool quotePage = page == Page.Quote;
        float k = quotePage ? 1 : Progress;
        Text(48,100,270,44,specimen.name,24,Ink);
        Text(325,100,173,44,$"SAMPLE  {slot+1:00}/{Inventory.Instance.SpecimenCount:00}",
            16,Done,true,TextAnchor.MiddleRight);
        UiFx.Wave(new Rect(48,143,448,45),Done,Time.time*3,.8f,3.7f);
        UiFx.Ruler(new Rect(48,192,448,12),InkDim,41,k,Done);
        if (quotePage) {
            Text(34,223,485,52,"耗材   /   "+quote.name+"  × 1",22,Warn);
            Text(34,279,480,66,"抑制失稳和回收追踪 90 秒。"+
                (specimen.name == "空席来电" ? "同时静音来电。" : ""),19,Ink);
            Text(34,350,485,56,"离站或丢下样品后失效。异常物仍留在背包中。",17,InkDim);
        } else if (k < 1) {
            Text(34,222,485,65,"探针扫描   /   "+Mathf.FloorToInt(100*k)+" %",23,Done);
            Text(34,296,485,42,"保持托架平稳。正在比对异常行为记录。",18,InkDim);
        } else {
            Text(34,222,485,65,Risk(specimen.name)+CarryMonitor.Reading(specimen.name),20,IsShielded(specimen.name) ? Done : Warn);
            Text(34,282,480,102,Behavior(),20,Ink);
        }
    }

    void DrawRoute()
    {
        Text(48,98,403,36,"履带底盘   /   上层线路",18,Done);
        Fill(new Rect(100,159,350,2), InkFaint);
        Fill(new Rect(274,159,2,37),Done);
        Fill(new Rect(route==0?100:275,159,175,3),Done);
        for (int i=0;i<2;i++) {
            float x = i==0 ? 100 : 450;
            Frame(new Rect(x-14,146,28,28),route==i ? Done : InkFaint,6);
            UiFx.Lamp(new Rect(x-4,156,8,8),route==i?Done:InkDim,1);
        }
        UiFx.Lamp(new Rect(270,189,10,10),Done,1);
        Tab(0,route,"调度室",2);
        Tab(1,route,"上层回廊",2);
        Text(34,297,488,56,route==0 ? "核对座机与断线听筒的信号。" : "检查副闸与供电情况。",19,Ink);
        Text(34,352,485,56,"预计 12 秒后归位。离开工位后，报告仍可在此查阅。",17,InkDim);
    }
}
