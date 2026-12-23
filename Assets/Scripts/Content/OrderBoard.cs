using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 任务提示板（右上角 HUD，按世界切换形态——读 Core 的 WorldPresence / ContractSystem）：
///  · 实验室：委托台——签下一张主线委托、查看目标、按 C 交差；
///  · 层域：现场任务页——目标清单、下一步、撤离窗口与工厂排班状态。
///
/// 经济规则写在 ContractSystem：**接单不收费，交差发点数**。
/// 这块板只负责让玩家随时知道“我在替谁做什么、下一步是什么、现在能不能交差”。
/// Tab 展开目标详情；F 开机持续耗电的规则仍由 OrderTerminal 负责。
/// </summary>
public class OrderBoard : MonoBehaviour
{
    // 旧场景与 FactorySceneDev 仍会写这个字段；保留为隐藏字段，避免工具 NullReference。
#pragma warning disable 0414
    [SerializeField, HideInInspector] private int targetCount = 5;
#pragma warning restore 0414

    [SerializeField] private KeyCode detailKey = KeyCode.Tab;
    [SerializeField] private KeyCode acceptKey = KeyCode.Return;
    [SerializeField] private KeyCode claimKey = KeyCode.C;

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
    }

    private void OnDestroy()
    {
        ContractSystem.OnChanged -= HandleContractChanged;
        if (renderOwner == this) renderOwner = null;
    }

    private void HandleContractChanged()
    {
        detailShownAt = Time.unscaledTime;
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

        if (!WorldPresence.InHome) return;

        if (Input.GetKeyDown(acceptKey) && ContractSystem.AcceptNext())
        {
            var def = ContractSystem.ActiveDefinition;
            HintToast.Show(def != null
                ? "已承接 " + def.id + "「" + def.title + "」——目标见任务提示板"
                : "已承接委托", 3.5f);
        }

        if (Input.GetKeyDown(claimKey))
        {
            int payout;
            if (ContractSystem.TryClaim(out payout))
            {
                HintToast.Show("委托归档 · +" + payout + " 点 · 结余 " + SalvageLedger.Points + " 点", 4f);
            }
            else if (ContractSystem.HasActive)
            {
                HintToast.Show("条目还没齐——暂时不能归档", 2.8f);
            }
        }
    }
    private static string WorldDisplay(string sceneName)
    {
        switch (sceneName)
        {
            case "SpecimenLab": return "实验室";
            case "Metro": return "Metro 站";
            case "Factory":
            case "FactoryDay":
            case "FactoryNight":
                return FactoryShift.Current == FactoryShift.Phase.Day ? "工厂·昼" : "工厂·夜";
            case "Flooded_Grounds": return "水淹区";
            case "Shrine": return "荒废神社";
            case "OfficePack": return "废弃办公层";
            case "Laboratory": return "废弃实验室";
            case "Shrine_game": return "荒废神社";
            case "OfficePack_game": return "废弃办公层";
            default: return string.IsNullOrEmpty(sceneName) ? "层域" : sceneName;
        }
    }

    private static string WorldNameForDisplay(string sceneName)
    {
        if (GlitchState.Active == GlitchState.Kind.WorldName && !string.IsNullOrEmpty(GlitchState.WorldAlias))
            return GlitchState.WorldAlias;
        return WorldDisplay(sceneName);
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
        return "报酬 " + def.reward + " 点" + (def.bonus > 0 ? " · 奖金 +" + def.bonus : "");
    }

    private static string ContractCounter(bool active)
    {
        int completed = ContractSystem.CompletedCount;
        int total = ContractSystem.TotalCount;
        if (!active) return "主线进度 " + completed + " / " + total;
        int current = Mathf.Min(total, completed + 1);
        return "已完成 " + completed + " / " + total + " · 当前 " + current + " / " + total;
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
        bool active = ContractSystem.HasActive;
        var def = active ? ContractSystem.ActiveDefinition : (inHome ? ContractSystem.OfferDefinition : null);
        var statuses = active ? ContractSystem.BuildObjectiveStatuses() : null;
        bool ready = active && ContractSystem.IsReady;
        bool chainDone = !active && !ContractSystem.HasOffer;
        bool factoryLine = !inHome && IsFactoryWorld(WorldPresence.Current);
        bool extractionLine = !inHome && ExtractionClock.Armed;

        float W = CrtTheme.Px(440f);
        float padX = CrtTheme.Px(12f);
        float w = W - padX * 2f;

        // 正文：逐行登记，高度按实际换行量出来
        var rows = new List<Row>();
        if (active)
        {
            AddRow(rows, Scramble("> " + def.id + "  " + def.title),
                CrtTheme.Style(14, CrtTheme.Ink, true, false, TextAnchor.UpperLeft, false, true), w, 4f);
            AddRow(rows, Scramble("  " + def.world + " · " + def.issuer + " · " + ContractCounter(true)),
                CrtTheme.Style(12, CrtTheme.InkFaint, true), w, 3f);
            AddRow(rows, Scramble("  目标 " + ContractSystem.CompletedObjectiveCount + " / " + statuses.Length
                    + " · " + RewardLine(def)),
                CrtTheme.Style(12, CrtTheme.InkDim, true), w, 4f);
            AddRow(rows, Scramble("> " + ContractSystem.NextStep),
                CrtTheme.Style(13, ready ? CrtTheme.Done : CrtTheme.Warn, true), w, 4f);

            if (inHome)
            {
                AddRow(rows, Scramble(ready ? "[C] 交差并领取 " + def.reward + " + " + def.bonus + " 点" : "目标未完成，暂不能交差"),
                    CrtTheme.Style(12, ready ? CrtTheme.Done : CrtTheme.InkFaint, true), w, 2f);
            }
        }
        else if (inHome && def != null)
        {
            AddRow(rows, Scramble("> 下一张委托 " + def.id + "  " + def.title),
                CrtTheme.Style(14, CrtTheme.Ink, true, false, TextAnchor.UpperLeft, false, true), w, 4f);
            AddRow(rows, Scramble("  " + def.world + " · " + def.issuer + " · " + ContractCounter(false)),
                CrtTheme.Style(12, CrtTheme.InkFaint, true), w, 3f);
            AddRow(rows, Scramble("  " + RewardLine(def) + " · 接单不收费"),
                CrtTheme.Style(12, CrtTheme.InkDim, true), w, 4f);
            AddRow(rows, Scramble("> [Enter] 签署委托，之后从任意门出发"),
                CrtTheme.Style(13, CrtTheme.Done, true), w, 4f);
            if (!string.IsNullOrEmpty(ContractSystem.LastFailure))
                AddRow(rows, Scramble("  " + ContractSystem.LastFailure),
                    CrtTheme.Style(11, CrtTheme.Danger, true), w, 2f);
        }
        else if (inHome && chainDone)
        {
            AddRow(rows, Scramble("> 主线委托全部交差"),
                CrtTheme.Style(14, CrtTheme.Done, true, false, TextAnchor.UpperLeft, false, true), w, 4f);
            AddRow(rows, Scramble("  " + ContractCounter(false) + " · 门阈状态稳定"),
                CrtTheme.Style(12, CrtTheme.InkDim, true), w, 4f);
            AddRow(rows, Scramble("> 可继续探索、采购，或整理收容档案"),
                CrtTheme.Style(13, CrtTheme.Ink, true), w, 2f);
        }
        else
        {
            AddRow(rows, Scramble("> 未承接委托"),
                CrtTheme.Style(14, CrtTheme.Warn, true, false, TextAnchor.UpperLeft, false, true), w, 4f);
            AddRow(rows, Scramble("  回实验室，用任务提示板签署下一张委托"),
                CrtTheme.Style(12, CrtTheme.InkDim, true), w, 4f);
            AddRow(rows, Scramble("> 当前仅记录探索与回收"),
                CrtTheme.Style(13, CrtTheme.InkFaint, true), w, 2f);
        }

        if (factoryLine)
        {
            string text = FactoryShift.ClockReversing
                ? "  挂钟逆行"
                : "  当前班次 " + (FactoryShift.Current == FactoryShift.Phase.Day ? "白班" : "夜班");
            AddRow(rows, Scramble(text), CrtTheme.Style(12, CrtTheme.Warn, true), w, 3f);
        }

        if (extractionLine)
        {
            float r = ExtractionClock.Remaining;
            bool urgent = r <= 120f;
            int mm = (int)r / 60, ss = (int)r % 60;
            string label = r <= 0f ? "  撤离窗口 已关闭" : "  撤离窗口 " + mm + ":" + ss.ToString("00");
            AddRow(rows, Scramble(label), CrtTheme.Style(12, urgent ? CrtTheme.Danger : CrtTheme.Warn, true), w, 3f);
        }

        // 详情：同样按行累加（摘要按全文预留高度，打字机展开时面板不抖）
        var detailRows = new List<Row>();
        if (detail)
        {
            if (active)
            {
                string fullSummary = Scramble(def.summary);
                string shownSummary = CrtTheme.Reveal(fullSummary, Time.unscaledTime - detailShownAt, 70f);
                AddRow(detailRows, shownSummary, CrtTheme.Style(11, CrtTheme.InkDim, true), w, 4f, fullSummary);

                for (int i = 0; i < statuses.Length; i++)
                {
                    var s = statuses[i];
                    AddRow(detailRows, Scramble("[" + Mark(s.done) + "] " + s.label + "  " + s.detail),
                        CrtTheme.Style(12, s.done ? CrtTheme.Done : CrtTheme.Ink, true), w, 2f);
                }

                AddRow(detailRows, Scramble("奖金条件：" + def.bonusText + " · +" + def.bonus + " 点"),
                    CrtTheme.Style(10, CrtTheme.InkFaint, true), w, 2f);
            }
            else if (inHome && def != null)
            {
                string fullSummary = Scramble(def.summary);
                string shownSummary = CrtTheme.Reveal(fullSummary, Time.unscaledTime - detailShownAt, 70f);
                AddRow(detailRows, shownSummary, CrtTheme.Style(11, CrtTheme.InkDim, true), w, 4f, fullSummary);
                AddRow(detailRows, Scramble("奖金条件：" + def.bonusText + " · +" + def.bonus + " 点"),
                    CrtTheme.Style(11, CrtTheme.InkFaint, true), w, 3f);
                AddRow(detailRows, Scramble("回收点数只在回收商店流通；签单本身不记账。"),
                    CrtTheme.Style(11, CrtTheme.InkDim, true), w, 2f);
            }
            else
            {
                AddRow(detailRows, Scramble(inHome ? "主线已全部完成。" : "现场没有可交差的委托。"),
                    CrtTheme.Style(11, CrtTheme.InkDim, true), w, 2f);
            }
        }

        float headerH = CrtTheme.Px(30f);
        float footerH = CrtTheme.Px(24f);
        float detailHead = detail ? CrtTheme.Px(8f) : 0f;
        float bottomPad = CrtTheme.Px(8f);
        float h = headerH + RowsHeight(rows) + footerH + detailHead + RowsHeight(detailRows) + bottomPad;

        var j = EmfStorm.Jitter();
        var panel = new Rect(Screen.width - W - CrtTheme.Px(22f) + j.x, CrtTheme.Px(26f) + j.y, W, h);
        panelBottom = CrtTheme.Px(26f) + h;

        CrtTheme.Panel(panel, "任务终端 " + (inHome ? "LAB" : "FIELD"));

        float x = panel.x + padX;
        float y = panel.y + headerH;
        DrawRows(rows, x, w, ref y);

        // 底部操作提示
        GUI.Label(new Rect(x, y, w, CrtTheme.Px(16f)),
            detail ? "[Tab] 收起目标" : "[Tab] 查看目标与条款",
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
