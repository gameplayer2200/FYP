using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 水淹区「现场清单」：按住 TAB 显示提示（下一步指引 + 方位/距离 + 水位 + 提示条目）与已收集物品，松开关闭。
/// 常驻画面顶部还有一行小字「按住 TAB 查看现场清单」。
///
/// 为什么「已收集」不用 Inventory 记账：
///   Inventory / ScrapPickup / SpecimenPickup 都在 FYP.Content 程序集，而本脚本在 FYP.World 里（World 不引用 Content，见 asmdef）。
///   拾取成功时拾取物都会把自己 SetActive(false)，丢回世界时再恢复；所以「场景里这一个物件还在不在」就是可靠的已收集判据：
///   废料 6 件、异常物 2 件用 GameObject.Find(name) == null；残档读没读用 ArchiveLog.IsRead(id)；任务道具用 FloodedLoopState / FloodedPumpState。
///
/// 与任务终端（OrderBoard）的 TAB 冲突：任务终端按 F 打开时（PlayerGear.OrderTerminalOn）TAB 是它的「展开详情」键，
/// 此时本清单让位不显示（松手再按 TAB 不会误触详情）。
///
/// 挂在运行时自建的 DontDestroyOnLoad 单例上（不依赖场景里的玩家对象——玩家来自起始世界），参考 RobotVisor / EndingSequence。
/// </summary>
[DefaultExecutionOrder(500)]
public class FloodedFieldList : MonoBehaviour
{
    private const string WorldName = "Flooded_Grounds";
    private const string DoorObjectName = "anywhere-door-Flooded-Grounds-A";
    private const KeyCode HoldKey = KeyCode.Tab;

    // 一层地板高度（温室 2151.63）+ 一层齐膝的判定：水位高于它时就应该去转排水手轮，而不是继续在一层硬闯
    private const float OneFloorY = 2151.63f;
    private const float WaterKneeDepthY = 2152.2f;

    // 场景里可回收的物件：名字稳定、拾取后 SetActive(false)（丢回世界会恢复）
    private static readonly string[] ScrapObjects =
    {
        "Scrap_Villa1_GasMask", "Scrap_2F_Clock", "Scrap_2F_Extinguisher",
        "Scrap_GH_Notepad", "Scrap_GH_PowerBox", "Scrap_2F_Radio"
    };
    private static readonly string[] ScrapNames =
    {
        "防毒面具", "挂钟", "灭火器", "记事本", "配电盒", "收音机"
    };
    private static readonly string[] SpecimenObjects = { "Flooded_Specimen_Photo", "Flooded_Specimen_Duck" };
    private static readonly string[] SpecimenNames = { "合影", "橡皮鸭" };
    private static readonly string[] ArchiveIds = { "flood_b1", "flood_b2" };
    private static readonly string[] ArchiveNames = { "温室值班表", "合闸须知" };

    private static FloodedFieldList instance;

    private struct Row
    {
        public string text;
        public GUIStyle style;
        public float height;
        public float gap;
    }

    private bool inWorld;     // 玩家在水淹区
    private bool gated;       // 暂停 / 光标 / 输入被锁 / 任务终端开着 → 不画
    private bool visible;     // 本帧按住 TAB
    private bool hasModel;    // 本次按住期间已刷新过模型
    private float nextRefreshAt;

    private readonly bool[] scrapGot = new bool[6];
    private readonly bool[] specimenGot = new bool[2];
    private readonly bool[] archiveRead = new bool[2];
    private string stepText = "";
    private string stepWhere = "";
    private string depthText = "";
    private bool doorLocked = true;
    private int totalGot;

    private readonly List<Row> left = new List<Row>();
    private readonly List<Row> right = new List<Row>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        if (instance != null) return;
        var go = new GameObject("Flooded Field List");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FloodedFieldList>();
    }

    private static bool InFloodedWorld()
    {
        if (!PlayerRef.IsReady) return false;
        string cur = WorldPresence.Current;
        if (!string.IsNullOrEmpty(cur)) return cur == WorldName;
        return SceneManager.GetActiveScene().name == WorldName;
    }

    private void Update()
    {
        inWorld = InFloodedWorld();
        gated = !inWorld || GamePause.Paused || UiCursorGate.Active || PlayerInputGate.Locked || PlayerGear.OrderTerminalOn;
        visible = !gated && Input.GetKey(HoldKey);

        if (!visible)
        {
            hasModel = false;
            return;
        }

        if (!hasModel || Time.unscaledTime >= nextRefreshAt)
        {
            RefreshModel();
            nextRefreshAt = Time.unscaledTime + 0.3f;
            hasModel = true;
        }
    }

    // ── 数据 ────────────────────────────────────────────────

    private void RefreshModel()
    {
        for (int i = 0; i < ScrapObjects.Length; i++)
            scrapGot[i] = GameObject.Find(ScrapObjects[i]) == null;
        for (int i = 0; i < SpecimenObjects.Length; i++)
            specimenGot[i] = GameObject.Find(SpecimenObjects[i]) == null;
        for (int i = 0; i < ArchiveIds.Length; i++)
            archiveRead[i] = ArchiveLog.IsRead(ArchiveIds[i]);

        var lockComp = FindObjectOfType<FloodedDoorLock>(true);
        doorLocked = lockComp == null || lockComp.IsLocked;

        var w = FloodedWaterLevel.Instance;
        if (w == null) depthText = "";
        else
        {
            float d = w.CurrentY - OneFloorY;
            depthText = d <= 0.05f
                ? "水位：一层已经露出水面"
                : "水位：一层水深 " + d.ToString("F1") + " m";
        }

        string targetName;
        stepText = BuildNextStep(out targetName);
        stepWhere = DescribeTarget(targetName);

        int got = 0;
        for (int i = 0; i < scrapGot.Length; i++) if (scrapGot[i]) got++;
        for (int i = 0; i < specimenGot.Length; i++) if (specimenGot[i]) got++;
        for (int i = 0; i < archiveRead.Length; i++) if (archiveRead[i]) got++;
        got += TaskItemCount();
        totalGot = got;
    }

    private static int TaskItemCount()
    {
        int n = 0;
        if (FloodedLoopState.HasTool) n++;
        if (FloodedLoopState.HasFuel) n++;
        if (FloodedLoopState.HasKey) n++;
        if (FloodedPumpState.HasFuse) n++;
        return n;
    }

    /// <summary>按当前进度挑出「下一步应该做什么」，并给出场景里对应的交互物名字（用来算方位/距离）。</summary>
    private string BuildNextStep(out string targetName)
    {
        var w = FloodedWaterLevel.Instance;
        float water = w != null ? w.CurrentY : 0f;
        bool flooded = water > WaterKneeDepthY;

        if (!doorLocked)
        {
            targetName = DoorObjectName;
            return "锁已经开了——推开温室一层的门离开水淹区";
        }

        // 一层已经齐膝：先把水位打下去，别让玩家泡在水里硬闯
        if (flooded && !FloodedPumpState.PumpStarted)
        {
            if (!FloodedPumpState.HasFuse) { targetName = "Flooded_PumpFuse"; return "水漫上一层了——先去二层北露台桌上拿保险丝"; }
            if (!FloodedPumpState.PowerOn) { targetName = "Flooded_PumpBreaker"; return "去二层北墙的配电箱，装好保险丝再合闸"; }
            if (!FloodedPumpState.BypassClosed) { targetName = "Flooded_BypassValve"; return "去二层南卧两床之间，关掉旁通阀"; }
            targetName = "Flooded_DrainValve";
            return "去二层楼梯口，转起排水手轮";
        }
        if (flooded && FloodedPumpState.PumpStarted)
        {
            targetName = null;
            return "手轮已经转起来了——等水面退下去再下一层";
        }

        // 水面已经退下去（或本来是低水位）：主线 = 找工具/燃料 → 开保险箱 → 取钥匙 → 开锁
        if (!FloodedLoopState.HasTool) { targetName = "Flooded_Tool_Multimeter"; return "去别墅一层找修理工具"; }
        if (!FloodedLoopState.HasFuel) { targetName = "Flooded_Fuel_Canister"; return "去别墅一层找燃料"; }
        if (!FloodedLoopState.SafeOpened) { targetName = "Flooded_Safe"; return "回温室一层，用工具和燃料打开保险箱"; }
        if (!FloodedLoopState.HasKey) { targetName = "Flooded_Key"; return "从保险箱里取出钥匙"; }
        targetName = "Flooded_Keyhole";
        return "把钥匙插进温室一层的锁孔";
    }

    /// <summary>目标物相对玩家的距离与转向（水淹区「地图有点大」的指引）。</summary>
    private static string DescribeTarget(string objectName)
    {
        if (string.IsNullOrEmpty(objectName) || !PlayerRef.IsReady) return "";
        var go = GameObject.Find(objectName);
        if (go == null) return "";

        Vector3 d = go.transform.position - PlayerRef.Root.position;
        d.y = 0f;
        float dist = d.magnitude;
        float bearing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        if (bearing < 0f) bearing += 360f;
        float delta = Mathf.DeltaAngle(PlayerRef.Root.eulerAngles.y, bearing);
        string turn;
        if (Mathf.Abs(delta) <= 15f) turn = "就在正前方";
        else if (delta > 0f) turn = "向右转 " + Mathf.RoundToInt(Mathf.Abs(delta)) + "°";
        else turn = "向左转 " + Mathf.RoundToInt(Mathf.Abs(delta)) + "°";

        return "距离 " + Mathf.Max(1f, Mathf.Round(dist)) + " m  ·  " + turn
               + "（方位 " + Mathf.RoundToInt(bearing).ToString("000") + "°）";
    }

    // ── 绘制 ────────────────────────────────────────────────

    private void OnGUI()
    {
        if (instance != null && instance != this) return;
        if (!inWorld || gated) return;

        if (!visible)
        {
            DrawTabHint();
            return;
        }
        if (!hasModel) return;

        BuildRows();

        float W = CrtTheme.Px(760f);
        float padX = CrtTheme.Px(16f);
        float colGap = CrtTheme.Px(22f);
        float inner = W - padX * 2f;
        float leftW = Mathf.Round((inner - colGap) * 0.56f);
        float rightW = inner - colGap - leftW;
        float headerH = CrtTheme.Px(30f);
        float footerH = CrtTheme.Px(22f);
        float bottomPad = CrtTheme.Px(8f);

        float leftH = RowsHeight(left);
        float rightH = RowsHeight(right);
        float bodyH = Mathf.Max(leftH, rightH);
        float h = headerH + bodyH + footerH + bottomPad;

        float x = (Screen.width - W) * 0.5f;
        float y = Mathf.Max(CrtTheme.Px(18f), (Screen.height - h) * 0.5f);
        var panel = new Rect(x, y, W, h);

        CrtTheme.Panel(panel, "水淹区 · 现场清单");

        float px = panel.x + padX;
        float py = panel.y + headerH;
        DrawRows(left, px, py, leftW);
        DrawRows(right, px + leftW + colGap, py, rightW);

        // 两栏之间的竖分隔
        float sepX = px + leftW + colGap * 0.5f;
        CrtTheme.Fill(new Rect(sepX, py, Mathf.Max(1f, Mathf.Round(CrtTheme.Scale)), bodyH - CrtTheme.Px(4f)),
            new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.28f));

        // 底部：松手即关
        GUI.Label(new Rect(px, panel.y + h - bottomPad - footerH, inner, CrtTheme.Px(18f)),
            "松开 TAB 关闭  ·  继续按住可实时更新", CrtTheme.Style(11, CrtTheme.InkFaint, false));
    }

    private static void DrawTabHint()
    {
        GUIStyle st = CrtTheme.Style(12, CrtTheme.Ink, false, false, TextAnchor.MiddleCenter);
        float w = CrtTheme.Px(230f);
        float h = CrtTheme.Px(20f);
        var r = new Rect((Screen.width - w) * 0.5f, CrtTheme.Px(26f), w, h);
        // 薄暗底 + 投影：白雾 / 亮天空上也读得出来（只在没有面板时出现，不压交互提示）
        CrtTheme.Fill(new Rect(r.x - CrtTheme.Px(8f), r.y - CrtTheme.Px(2f), r.width + CrtTheme.Px(16f), r.height + CrtTheme.Px(4f)),
            new Color(0f, 0f, 0f, 0.34f));
        CrtTheme.Label(r, "按住 TAB 查看现场清单", st, true);
    }

    private void BuildRows()
    {
        left.Clear();
        right.Clear();

        float W = CrtTheme.Px(760f);
        float padX = CrtTheme.Px(16f);
        float colGap = CrtTheme.Px(22f);
        float inner = W - padX * 2f;
        float leftW = Mathf.Round((inner - colGap) * 0.56f);
        float rightW = inner - colGap - leftW;

        // ── 左栏：下一步 + 清单 ──
        GUIStyle section = CrtTheme.Style(12, CrtTheme.Warn, true, false, TextAnchor.UpperLeft, false, true);
        GUIStyle stepSt = CrtTheme.Style(15, CrtTheme.Ink, true, false, TextAnchor.UpperLeft, false, true);
        GUIStyle whereSt = CrtTheme.Style(12, CrtTheme.Done, true, false, TextAnchor.UpperLeft, false, true);
        GUIStyle levelSt = CrtTheme.Style(11, CrtTheme.InkDim, true);

        AddRow(left, "下一步", section, leftW, 3f);
        AddRow(left, stepText, stepSt, leftW, 3f);
        if (!string.IsNullOrEmpty(stepWhere)) AddRow(left, stepWhere, whereSt, leftW, 3f);
        if (!string.IsNullOrEmpty(depthText)) AddRow(left, depthText, levelSt, leftW, 9f);

        AddRow(left, "主线 · 开锁离开", section, leftW, 3f);
        AddTaskRow(left, "修理工具  ·  别墅一层", FloodedLoopState.HasTool, leftW);
        AddTaskRow(left, "燃料  ·  别墅一层", FloodedLoopState.HasFuel, leftW);
        AddTaskRow(left, "修好保险箱  ·  温室一层", FloodedLoopState.SafeOpened, leftW);
        AddTaskRow(left, "取出钥匙", FloodedLoopState.HasKey, leftW);
        AddTaskRow(left, "把钥匙插进锁孔  ·  温室一层", !doorLocked, leftW);
        SetLastGap(left, 9f);

        AddRow(left, "可选 · 排水泵（把水位降下去）", section, leftW, 3f);
        AddTaskRow(left, "保险丝  ·  二层北露台", FloodedPumpState.HasFuse, leftW);
        AddTaskRow(left, "配电箱合闸  ·  二层北墙", FloodedPumpState.PowerOn, leftW);
        AddTaskRow(left, "关掉旁通阀  ·  二层南卧", FloodedPumpState.BypassClosed, leftW);
        AddTaskRow(left, "转起手轮  ·  二层楼梯口", FloodedPumpState.PumpStarted, leftW);

        // ── 右栏：已收集 + 提示 ──
        GUIStyle itemSt = CrtTheme.Style(12, CrtTheme.InkDim, true);
        GUIStyle tipSt = CrtTheme.Style(11, CrtTheme.InkDim, true);

        AddRow(right, Tint("已收集 ", CrtTheme.Ink) + Tint(totalGot + " / 14", CrtTheme.Done), section, rightW, 3f);
        AddRow(right, Tint("异常物  ", CrtTheme.InkDim) + CollectedLine(SpecimenNames, specimenGot), itemSt, rightW, 2f);
        AddRow(right, Tint("残档  ", CrtTheme.InkDim) + CollectedLine(ArchiveNames, archiveRead), itemSt, rightW, 2f);
        AddRow(right, Tint("任务道具  ", CrtTheme.InkDim) + TaskItemLine(), itemSt, rightW, 2f);
        AddRow(right, Tint("废料  ", CrtTheme.InkDim) + CollectedLine(ScrapNames, scrapGot), itemSt, rightW, 9f);

        AddRow(right, "提示", section, rightW, 3f);
        AddRow(right, "· 一层全在水下、二层是干的——水位涨不到二楼", tipSt, rightW, 2f);
        AddRow(right, "· 泡在水里会掉电且走不快；电量掉到 20 就不再掉", tipSt, rightW, 2f);
        AddRow(right, "· 合闸之后、排水之前，一层水里会漏电——别在水里停", tipSt, rightW, 2f);
        AddRow(right, "· 转起手轮，水位就只降不升，不用再跑泵", tipSt, rightW, 2f);
        AddRow(right, "· 瘫倒后会从二层楼梯口重新醒来", tipSt, rightW, 2f);
    }

    // ── 行工具 ──────────────────────────────────────────────

    private static string Tint(string s, Color c)
    {
        return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + s + "</color>";
    }

    private static void AddTaskRow(List<Row> rows, string label, bool done, float width)
    {
        Color c = done ? CrtTheme.Done : CrtTheme.Ink;
        AddRow(rows, Tint((done ? "✓ " : "─ ") + label, c),
            CrtTheme.Style(12, c, true, false, TextAnchor.UpperLeft, false, done), width, 2f);
    }

    private static string CollectedLine(string[] names, bool[] got)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < names.Length; i++)
        {
            if (i > 0) sb.Append("  ");
            sb.Append(Tint((got[i] ? "✓ " : "· ") + names[i], got[i] ? CrtTheme.Done : CrtTheme.InkFaint));
        }
        return sb.ToString();
    }

    private static string TaskItemLine()
    {
        var sb = new System.Text.StringBuilder();
        bool first = true;
        AppendTask(sb, ref first, "修理工具", FloodedLoopState.HasTool);
        AppendTask(sb, ref first, "燃料", FloodedLoopState.HasFuel);
        AppendTask(sb, ref first, "钥匙", FloodedLoopState.HasKey);
        AppendTask(sb, ref first, "保险丝", FloodedPumpState.HasFuse);
        return sb.ToString();
    }

    private static void AppendTask(System.Text.StringBuilder sb, ref bool first, string name, bool got)
    {
        if (!first) sb.Append("  ");
        first = false;
        sb.Append(Tint((got ? "✓ " : "· ") + name, got ? CrtTheme.Done : CrtTheme.InkFaint));
    }

    private static void AddRow(List<Row> rows, string text, GUIStyle style, float width, float gap)
    {
        float h = style.CalcHeight(new GUIContent(text), width);
        if (h < CrtTheme.Px(16f)) h = CrtTheme.Px(16f);
        rows.Add(new Row { text = text, style = style, height = h, gap = gap });
    }

    private static void SetLastGap(List<Row> rows, float gap)
    {
        if (rows.Count == 0) return;
        var last = rows[rows.Count - 1];
        last.gap = gap;
        rows[rows.Count - 1] = last;
    }

    private static float RowsHeight(List<Row> rows)
    {
        float h = 0f;
        for (int i = 0; i < rows.Count; i++) h += rows[i].height + rows[i].gap;
        return h;
    }

    private static void DrawRows(List<Row> rows, float x, float y, float width)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            GUI.Label(new Rect(x, y, width, r.height), r.text, r.style);
            y += r.height + r.gap;
        }
    }
}
