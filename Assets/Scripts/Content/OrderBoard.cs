using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 任务提示板（右上角 HUD，按世界切换形态——读 Core 的 WorldPresence / ContractSystem）：
///  · 旧系统遗留任务只读清单：五条记录开局全部可见、不排序（没有当前 / 下一张 / 主线进度），
///    显示难度档、奖励与结算状态；没有 Enter 接单 / C 交差入口；
///  · 条件满足后回实验室自动核验入账，结算时弹出提示；瘫倒不影响任务状态；
///  · 层域里额外显示工厂排班行。
///
/// Tab 展开任务条件详情；F 开机持续耗电的规则仍由 OrderTerminal 负责。
/// </summary>
public class OrderBoard : MonoBehaviour
{
    // 旧场景与 FactorySceneDev 仍会写这个字段；保留为隐藏字段，避免工具 NullReference。
#pragma warning disable 0414
    [SerializeField, HideInInspector] private int targetCount = 5;
#pragma warning restore 0414

    [SerializeField] private KeyCode detailKey = KeyCode.Tab;

    private bool detail;
    private float detailShownAt;

    // 双世界常驻：先到者独占渲染，避免两份面板叠画。
    private static OrderBoard renderOwner;
    private static float panelBottom;
    public static float PanelBottom { get { return panelBottom; } }

    /// <summary>一行文本：高度按换行后的实际排版量出来，面板高度由行高累加，不再靠固定 bodyH 硬凑。</summary>
    private struct Row
    {
        public string text;
        public GUIStyle style;
        public float height;
        public float gap;
    }

    private void Awake()
    {
        if (renderOwner != null && renderOwner != this) return;
        renderOwner = this;
    }

    private void Start()
    {
        ContractSystem.OnChanged += HandleContractChanged;
        ContractSystem.OnSettled += HandleSettled;
    }

    private void OnDestroy()
    {
        ContractSystem.OnChanged -= HandleContractChanged;
        ContractSystem.OnSettled -= HandleSettled;
        if (renderOwner == this) renderOwner = null;
    }

    private void HandleContractChanged()
    {
        detailShownAt = Time.unscaledTime;
    }

    private void HandleSettled(ContractDefinition def, int payout)
    {
        if (renderOwner != null && renderOwner != this) return;
        if (def == null) return;
        HintToast.Show("遗留任务 " + def.id + "「" + def.title + "」自动核验入账 · +" + payout + " 点", 4f);
    }

    private void Update()
    {
        if (!PlayerGear.OrderTerminalOn)
        {
            detail = false;
            return;
        }
        if (GamePause.Paused) return;

        if (Input.GetKeyDown(detailKey))
        {
            detail = !detail;
            detailShownAt = Time.unscaledTime;
        }
    }

    private static bool IsFactoryWorld(string sceneName)
    {
        return sceneName == "Factory" || sceneName == "FactoryDay" || sceneName == "FactoryNight";
    }

    private static string Scramble(string s) { return EmfStorm.Scramble(s); }
    private static string Mark(bool done) { return done ? "✓" : "─"; }

    private static string RewardLine(ContractDefinition def)
    {
        if (def == null) return "";
        return def.difficulty + " · " + def.reward + " 点";
    }

    /// <summary>登记一行文本：高度按换行后的实际排版算（measure 用于打字机展开时按全文预留高度）。</summary>
    private static void AddRow(List<Row> rows, string text, GUIStyle style, float width, float gap, string measure = null)
    {
        float h = style.CalcHeight(new GUIContent(measure ?? text), width);
        if (h < CrtTheme.Px(16f)) h = CrtTheme.Px(16f);
        rows.Add(new Row { text = text, style = style, height = Mathf.Ceil(h), gap = CrtTheme.Px(gap) });
    }

    private static float RowsHeight(List<Row> rows)
    {
        float h = 0f;
        for (int i = 0; i < rows.Count; i++) h += rows[i].height + rows[i].gap;
        return h;
    }

    private static void DrawRows(List<Row> rows, float x, float width, ref float y)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            GUI.Label(new Rect(x, y, width, r.height), r.text, r.style);
            y += r.height + r.gap;
        }
    }

    private void OnGUI()
    {
        if (renderOwner != null && renderOwner != this) return;
        renderOwner = this;

        if (!PlayerGear.OrderTerminalOn)
        {
            panelBottom = CrtTheme.Px(26f);
            return;
        }

        bool inHome = WorldPresence.InHome;
        bool factoryLine = !inHome && IsFactoryWorld(WorldPresence.Current);
        var defs = ContractCatalog.Definitions;

        float W = CrtTheme.Px(440f);
        float padX = CrtTheme.Px(12f);
        float w = W - padX * 2f;

        // 正文：逐行登记，高度按实际换行量出来
        var rows = new List<Row>();
        bool allDone = ContractSystem.HasCompletedAll;
        AddRow(rows, Scramble("> 旧系统遗留任务  " + ContractSystem.CompletedCount + " / " + ContractSystem.TotalCount),
            CrtTheme.Style(14, allDone ? CrtTheme.Done : CrtTheme.Ink, true, false, TextAnchor.UpperLeft, false, true), w, 4f);
        AddRow(rows, Scramble(allDone
                ? "  全部结算 · 门阈状态稳定"
                : "  开局全集 · 不排序 · 条件满足回实验室自动核验入账"),
            CrtTheme.Style(12, CrtTheme.InkFaint, true), w, 4f);

        for (int i = 0; i < defs.Length; i++)
        {
            var def = defs[i];
            bool done = ContractSystem.IsCompleted(def);
            bool satisfied = !done && ContractSystem.IsSatisfied(def);
            string state = done
                ? "已结算 +" + def.reward + " 点"
                : (satisfied ? RewardLine(def) + " · 条件已齐，回实验室核验" : RewardLine(def));
            Color color = done ? CrtTheme.Done : (satisfied ? CrtTheme.Warn : CrtTheme.Ink);
            AddRow(rows, Scramble(" [" + Mark(done) + "] " + def.id + " " + def.title + " · " + state),
                CrtTheme.Style(12, color, true), w, 3f);
        }

        if (factoryLine)
        {
            string text = FactoryShift.ClockReversing
                ? "  挂钟逆行"
                : "  当前班次 " + (FactoryShift.Current == FactoryShift.Phase.Day ? "白班" : "夜班");
            AddRow(rows, Scramble(text), CrtTheme.Style(12, CrtTheme.Warn, true), w, 3f);
        }

        // 详情：五条任务逐条展开摘要、条件与线索（摘要按全文预留高度，打字机展开时面板不抖）
        var detailRows = new List<Row>();
        if (detail)
        {
            for (int i = 0; i < defs.Length; i++)
            {
                var def = defs[i];
                bool done = ContractSystem.IsCompleted(def);
                string fullSummary = Scramble(def.id + " · " + def.summary);
                string shownSummary = CrtTheme.Reveal(fullSummary, Time.unscaledTime - detailShownAt, 70f);
                AddRow(detailRows, shownSummary,
                    CrtTheme.Style(11, done ? CrtTheme.Done : CrtTheme.InkDim, true), w, 3f, fullSummary);

                var statuses = ContractSystem.BuildObjectiveStatuses(def);
                for (int j = 0; j < statuses.Length; j++)
                {
                    var s = statuses[j];
                    AddRow(detailRows, Scramble("  [" + Mark(s.done || done) + "] " + s.label + "  " + s.detail),
                        CrtTheme.Style(11, (s.done || done) ? CrtTheme.Done : CrtTheme.Ink, true), w, 2f);
                }
                if (!string.IsNullOrEmpty(def.fieldHint))
                    AddRow(detailRows, Scramble("  线索：" + def.fieldHint),
                        CrtTheme.Style(10, CrtTheme.InkFaint, true), w, 5f);
            }
        }

        float headerH = CrtTheme.Px(30f);
        float footerH = CrtTheme.Px(24f);
        float detailHead = detail ? CrtTheme.Px(8f) : 0f;
        float bottomPad = CrtTheme.Px(8f);
        float h = headerH + RowsHeight(rows) + footerH + detailHead + RowsHeight(detailRows) + bottomPad;

        var jitter = EmfStorm.Jitter();
        var panel = new Rect(Screen.width - W - CrtTheme.Px(22f) + jitter.x, CrtTheme.Px(26f) + jitter.y, W, h);
        panelBottom = CrtTheme.Px(26f) + h;

        CrtTheme.Panel(panel, "任务终端 " + (inHome ? "LAB" : "FIELD"));

        float x = panel.x + padX;
        float y = panel.y + headerH;
        DrawRows(rows, x, w, ref y);

        // 底部操作提示
        GUI.Label(new Rect(x, y, w, CrtTheme.Px(16f)),
            detail ? "[Tab] 收起详情（只读）" : "[Tab] 展开条件与线索（只读）",
            CrtTheme.Style(11, CrtTheme.InkFaint, false));
        CrtTheme.Cursor(panel.xMax - CrtTheme.Px(22f), y + CrtTheme.Px(2f), 7f, 12f, 0.75f, false);
        y += footerH;

        if (!detail) return;

        CrtTheme.Fill(new Rect(panel.x + CrtTheme.Px(6f), y, panel.width - CrtTheme.Px(12f),
            Mathf.Max(1f, Mathf.Round(CrtTheme.Scale))),
            new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.18f));
        y += detailHead;
        DrawRows(detailRows, x, w, ref y);
    }
}
