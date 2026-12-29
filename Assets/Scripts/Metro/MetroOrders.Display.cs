using UnityEngine;
using static CrtTheme;

public sealed partial class MetroOrders
{
    static readonly Color Glass = new Color(.027f, .051f, .065f, .99f);
    static readonly Color Teal = new Color(.062f, .178f, .21f);
    static readonly Color Rail = new Color(.18f, .25f, .28f);
    static readonly string[] Grades = { "稳定", "波动", "失稳", "临界" };

    static void Write(float x, float y, float width, float height, string line, int px, Color color,
        TextAnchor anchor = TextAnchor.MiddleLeft, bool code = false)
    {
        int size = Mathf.Max(1, Mathf.RoundToInt(px / Scale));
        Label(new Rect(x, y, width, height), line,
            code ? DataStyle(size, color, anchor) : Style(size, color, true, false, anchor, false, true));
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || GamePause.Paused || !Fit || (!Lab && !Station)) return;
        if (!IsOpen && (!Lab || Time.time >= noticeUntil || !PlayerInputGate.CanAct)) return;
        float s = Mathf.Min(Screen.width / 1520f, Screen.height / 884f);
        var before = GUI.matrix;
        int depth = GUI.depth;
        GUI.depth = -93;
        if (IsOpen) {
            float k = UiMotion.Progress("metro.orders.open", .27f);
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, .018f, .025f, .47f * k));
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width * .5f - 510 * s,
                Screen.height * .5f + (-355 + 16 * (1 - k)) * s), Quaternion.identity, Vector3.one * s);
            DrawOrders();
            UiFx.PanelBoot(new Rect(8, 8, 1004, 650), k);
        } else {
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width * .5f - 257 * s, 123 * s),
                Quaternion.identity, Vector3.one * s);
            ChamferPlate(new Rect(0, 0, 514, 50), 8, Glass, Done);
            Write(14, 0, 486, 50, notice, 18, Ink, TextAnchor.MiddleCenter);
        }
        GUI.depth = depth;
        GUI.matrix = before;
    }

    void DrawOrders()
    {
        var body = new Rect(0, 0, 1020, 666);
        CrtChassis.Plate(body, 18, 1);
        Frame(body, InkDim, 18);
        CrtChassis.Rivets(body, 15, InkDim);
        Fill(new Rect(39, 35, 6, 32), Done);
        Write(60, 26, 210, 50, "地铁可选委托", 29, Ink);
        Write(278, 30, 230, 43, $"MTR   /   RUN  {MetroMemory.Visit:00}", 18, Done, TextAnchor.MiddleLeft, true);
        CrtChassis.Vent(new Rect(512, 40, 116, 24), 5, Rail);
        UiFx.Lamp(new Rect(665, 48, 8, 8), Done, 1);
        Write(686, 30, 294, 43, MetroService.Title + "    /    结余 " + SalvageLedger.Points + " 点", 20, Ink, TextAnchor.MiddleRight);
        Rule(new Rect(34, 90, 952, 1), InkDim);
        DrawList();
        DrawBrief();
        Rule(new Rect(34, 587, 952, 1), InkDim);
        Write(42, 596, 440, 44, "W / S   选择       J   接单       F6 / 退格   收起", 17, Ink);
        string line = awaiting >= 0 || PendingBonus > 0 ?
            $"待收容     委托 +{PendingReward}    补贴 +{PendingBonus}" :
            Lab && LastReward + LastBonus > 0 ? $"上批入账     委托 +{LastReward}    补贴 +{LastBonus}" :
            "每趟选一单，同档奖励各领一次";
        Write(490, 596, 484, 44, line, 18, Done, TextAnchor.MiddleRight);
    }

    void DrawList()
    {
        float pos = UiMotion.To("metro.orders.row", Selected, 26);
        Fill(new Rect(65, 132, 2, 414), Rail);
        for (int i = 0; i < Board.Length; i++) {
            float y = 109 + 46 * i;
            var b = Board[i];
            bool selected = i == Selected;
            bool done = MetroMemory.Knows(b.key);
            bool active = i == Signed || i == awaiting;
            var color = active || selected ? Done : done ? InkFaint : InkDim;
            var row = new Rect(38, y, 369, 42);
            if (selected) {
                ChamferPlate(row, 7, Teal, Done);
                UiFx.Sweep(row, UiMotion.Progress("metro.orders.pick", .21f), Done);
            }
            Fill(new Rect(61, y + 16, 10, 10), color);
            if (!done && !active) Fill(new Rect(63, y + 18, 6, 6), Glass);
            Write(90, y, 44, 42, (i + 1).ToString("00"), 18, color, TextAnchor.MiddleLeft, true);
            Write(143, y, 163, 42, b.title, 20, done && !selected ? InkDim : Ink);
            string status = done ? "已结" : i == awaiting ? "待核" : active ? "已接" : "+" + b.reward;
            Write(303, y, 82, 42, status, 18, color, TextAnchor.MiddleRight);
        }
        Fill(new Rect(32, 117 + 46 * pos, 4, 26), Done);
    }

    void DrawBrief()
    {
        int i = Selected;
        var b = Board[i];
        bool done = MetroMemory.Knows(b.key);
        bool expired = i == 8 && travelling && spotted;
        int n = done ? b.target : Measure(i);
        var pane = new Rect(430, 109, 548, 456);
        ChamferPlate(pane, 11, Glass, Rail);
        Scan(pane, .045f);
        Write(454, 126, 310, 48, b.title, 27, Ink);
        Write(776, 126, 174, 48, "+" + b.reward + " 点", 25, Done, TextAnchor.MiddleRight);
        Write(454, 178, 486, 71, b.hint, 19, Ink);
        string stage = done ? "已归档" : expired ? "本趟已暴露" : i == awaiting ? "待收容" :
            i == Signed ? (Ready ? "已达成" : "执行中") : "可选";
        Write(454, 251, 222, 33, stage + "     " + n + " / " + b.target, 18, expired ? Warn : Done);
        Gauge(new Rect(696, 262, 254, 10), n / (float)b.target, 20, expired ? Warn : Done);
        string action = done ? (lastJob == i ? "上批入账   +" + LastReward + " 点" : "本档已领取") :
            awaiting >= 0 ? "请在实验室完成收容" : expired ? "下一趟重试" :
            Signed == i ? "已接单   /   同趟带回异常物并交付" : Signed < 0 ? "J   接单" : "J   换单";
        var key = new Rect(454, 297, 496, 43);
        ChamferPlate(key, 7, done || expired ? Glass : Teal, expired ? Warn : Done);
        if (Signed == i) CrtChassis.Clamps(key, UiMotion.Progress("metro.orders.sign", .2f), Done);
        Write(458, 297, 488, 43, action, 19, expired ? Warn : Ink, TextAnchor.MiddleCenter);
        Rule(new Rect(455, 360, 494, 1), InkDim);
        DrawRates();
    }

    void DrawRates()
    {
        int sum = 0;
        for (int i = 0; i < Monitored; ++i) {
            bool paid = MetroMemory.Knows(Grants[i]);
            bool now = travelling && (held & (1 << i)) != 0;
            bool packed = (returned & (1 << i)) != 0;
            var item = samples[i];
            int value = paid ? 0 : now ? item.Value : packed ? quotes[i] : 0;
            sum += value;
            float x = 452 + i * 102;
            string line = paid ? "已领" : now ? Grades[item.stage] : packed ? "待核" : "未携带";
            Color status = now && !paid && item.stage >= 2 ? Warn : now || packed ? Done : InkDim;
            Write(x, 402, 92, 29, Items[i], 16, now || packed ? Ink : InkDim, TextAnchor.MiddleCenter);
            Write(x, 430, 92, 28, line + (value > 0 ? " +" + value : ""), 16, status, TextAnchor.MiddleCenter);
        }
        Write(454, 368, 494, 32, $"品质补贴    /    预计 +{sum} 点", 18, Done);
        Write(454, 466, 502, 32, "稳定 +2     波动 +0     失稳 +5     临界 +10", 17, Ink);
        Write(454, 500, 498, 51, "归途门 8 米外稳定或持续失稳 6 秒。失稳期间含连续临界 2 秒可领最高补贴。", 16, InkDim);
    }
}
