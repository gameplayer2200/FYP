using UnityEngine;
using static CrtTheme;

public sealed partial class MetroClaim00
{
    enum Page { Off, Register, Choice, Log }
    static readonly string[] Options = { "暂留", "收容", "归还", "修复" };
    static readonly string[] Records = { "02:15", "02:16", "02:17" };
    static readonly string[] Tracks = {
        "脚步声从 00 号柜里传来。第四步之后，机体开始记录站厅的画面。",
        "「我的右手还能动。」画面里，一只左手正把失物登记表贴到玻璃上。",
        "门外有人读出你的编号。机体把最后一句话留在录音里。「别替我签第二次。」"
    };
    static readonly Color Steel = new Color(.11f,.15f,.17f,.98f);
    static readonly Color Glass = new Color(.025f,.056f,.072f,.98f);
    static readonly Color Selected = new Color(.073f,.245f,.25f,.99f);
    Page panel;
    Transform reading;
    float openedAt;
    int choice;
    string notice;
    bool hadLock;
    public bool Busy => panel != Page.Off;

    void Show(Page page, MetroClaim00Point point)
    {
        if (Busy || !PlayerInputGate.CanAct || UiCursorGate.Active) return;
        reading = point.transform;
        hadLock = PlayerInputGate.Locked;
        PlayerInputGate.Set(true);
        UiCursorGate.Acquire();
        openedAt = Time.time;
        panel = page;
        choice = 0;
        notice = null;
    }

    public void Close()
    {
        if (!Busy) return;
        panel = Page.Off;
        reading = null;
        UiCursorGate.Release();
        PlayerInputGate.Set(hadLock);
    }

    public void Select(int index)
    {
        if (GamePause.Paused || (panel != Page.Choice && panel != Page.Log)) return;
        int n = panel == Page.Log ? Records.Length : Options.Length;
        choice = (index % n + n) % n;
        notice = null;
    }

    void ReadInput()
    {
        if (GamePause.Paused) return;
        if (Input.GetKeyDown(KeyCode.Backspace)) { Close(); return; }
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) Select(choice-1);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) Select(choice+1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (panel == Page.Choice) Choose(choice);
            else if (panel == Page.Log && choice < 2) Select(choice+1);
            else
            {
                if (panel == Page.Register && Result == 2 && !recall)
                {
                    recall = true;
                    knocks = 3;
                    nextKnock = Time.time + 1.2f;
                    HintToast.Show("东墙的机体会在巡检车启动后敲三次。别让巡检灯看见你。", 5);
                }
                Close();
            }
        }
    }

    string Consequence()
    {
        switch (choice)
        {
            case 1: return "取下识别牌，占一格。送至实验室合盖收容，写入图鉴并获得 " + Bonus + " 点。";
            case 2: return "替失主签收。每次进站可从失物亭转播一轮敲击声，试着引开巡检车。";
            case 3: return Inventory.Instance && Inventory.Instance.TryGetWorkshopMaterial(out var part)
                ? "消耗「" + part.name + "」一件，修复腕部，接通东墙的黑匣子。"
                : "修复腕部需要一件普通废料。修好后可读取东墙的黑匣子。";
            default: return "让机体留在原处。你随时可以回来，再决定谁是失主。";
        }
    }

    static void Line(float x, float y, float width, float height, string message, int size,
        Color tint, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var font = Style(Mathf.Max(1,Mathf.RoundToInt(size / CrtTheme.Scale)),
            tint,true,false,alignment,false,true);
        Label(new Rect(x,y,width,height),message,font);
    }

    void Tabs(string[] names)
    {
        float step = 480f / names.Length;
        for (int i=0; i<names.Length; i++)
        {
            var r = new Rect(29+i*step,243,step-6,49);
            bool hit = i == choice;
            ChamferPlate(r,6,hit ? Selected : Steel,hit ? Done : InkFaint);
            Line(r.x,r.y,r.width,r.height,names[i],19,hit ? Ink : InkDim,TextAnchor.MiddleCenter);
            if (hit) Fill(new Rect(r.x+10,r.yMax-4,r.width-20,2),Done);
        }
    }

    void Evidence(float y, string key, string label, string destination)
    {
        bool found = key == SerialKey ? HasSerial : MetroMemory.Knows(key);
        UiFx.Lamp(new Rect(41,y+12,7,7),found ? Done : Warn,1);
        Line(61,y,190,32,label,18,Ink);
        Line(240,y,250,32,found ? "已核对" : destination,17,found ? Done : Warn,TextAnchor.MiddleRight);
    }

    void DrawRegister()
    {
        Line(45,99,435,37,"遗失物     noname     /     自动化设备",20,Ink);
        Line(45,139,435,37,"认领人     noname     /     已认领 1 次",20,Warn);
        Line(45,179,435,30,"遗失时间   02:17            地点   03 站台",17,InkDim);
        Evidence(231,SeatKey,"空座凭条","失物亭左侧玻璃");
        Evidence(264,SerialKey,"重复编号","失物亭背面玻璃");
        Evidence(297,MirrorKey,"镜像票根","失物亭右侧玻璃");
        Line(33,337,462,59,Result == 2 ? (recall ? "本次进站已转播。记得避开巡检灯。" :
             "按回车，东墙响起三次敲击声。巡检车启动后生效。") :
             Result == 3 ? "腕部已修复。东墙的黑匣子还在记录。" :
             Result == 1 ? "收容回执已送达。失主一栏被人划掉了。" :
             plate ? "识别牌已经取下。请送回实验室收容。" : Lead(),18,Done);
    }

    void DrawChoice()
    {
        Line(43,96,437,33,"机体编号    noname   /   匹配",21,Done);
        Line(43,133,437,71,"柜子里是另一台你。右腕断线，左手还在攥着那张写着「本人已领回」的票根。",19,Ink);
        Tabs(Options);
        Line(34,300,460,86,notice ?? Consequence(),19,notice == null ? Ink : Warn);
    }

    void DrawRecorder()
    {
        Line(43,94,442,37,"腕部信号恢复     /     本地缓存",20,Ink);
        UiFx.Wave(new Rect(43,137,443,43),Done,Time.time*3,.84f,2.4f+choice);
        UiFx.Ruler(new Rect(43,186,443,15),InkDim,44,Mathf.Repeat((Time.time-openedAt)*.11f,1),Done);
        Tabs(Records);
        Line(34,299,465,94,Tracks[choice],18,Ink);
    }

    void OnGUI()
    {
        if (!Busy || GamePause.Paused || Event.current.type != EventType.Repaint) return;
        var saved = GUI.matrix;
        int depth = GUI.depth;
        float scale = Mathf.Min(Screen.width/1600f,Screen.height/900f);
        float slide = 48*(1-Mathf.SmoothStep(0,1,(Time.time-openedAt)*5));
        GUI.depth = -95;
        GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width-(595-slide)*scale,
            Screen.height*.5f-234*scale),Quaternion.identity,Vector3.one*scale);
        ChamferPlate(new Rect(0,0,532,458),17,Steel,InkFaint);
        ChamferPlate(new Rect(6,6,520,446),13,Glass,Done);
        Fill(new Rect(27,26,5,34),Done);
        Line(47,16,282,52,panel == Page.Register ? "失物登记" :
            panel == Page.Choice ? "失主是你" : "机体黑匣子",27,Ink);
        Line(322,16,177,52,"03   /   #0000",18,Done,TextAnchor.MiddleRight);
        Rule(new Rect(26,74,480,1),InkDim);
        var screen = new Rect(28,89,476,127);
        Fill(screen,new Color(.012f,.025f,.031f));
        Scan(screen,.11f);
        if (panel == Page.Register) DrawRegister();
        else if (panel == Page.Choice) DrawChoice();
        else DrawRecorder();
        Rule(new Rect(26,397,480,1),InkFaint);
        string prompt = panel == Page.Register ? Result == 2 && !recall ?
            "Enter  转播敲击     Backspace  离开" : "Enter  合上登记表" :
            panel == Page.Choice ? "A / D  选择     Enter  确认     Backspace  暂留" :
            "A / D  切换记录     Backspace  退出";
        Line(25,403,482,34,prompt,16,InkDim,TextAnchor.MiddleCenter);
        GUI.matrix = saved;
        GUI.depth = depth;
    }
}
