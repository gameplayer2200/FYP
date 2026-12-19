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
                HintToast.Show("委托交差 —— +" + payout + " 点（当前 " + SalvageLedger.Points + " 点）", 4f);
            }
            else if (ContractSystem.HasActive)
            {
                HintToast.Show("目标尚未全部完成，暂时不能交差", 2.8f);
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

        float detailH = 0f;
        if (detail)
        {
            if (active) detailH = CrtTheme.Px(62f + statuses.Length * 20f);
            else if (inHome) detailH = CrtTheme.Px(92f);
            else detailH = CrtTheme.Px(42f);
        }

        float W = CrtTheme.Px(440f);
        float bodyH = inHome ? (active ? CrtTheme.Px(102f) : CrtTheme.Px(112f)) : CrtTheme.Px(88f);
        float h = CrtTheme.Px(30f) + bodyH;
        if (factoryLine) h += CrtTheme.Px(24f);
        if (extractionLine) h += CrtTheme.Px(24f);
        h += CrtTheme.Px(22f) + detailH;

        var j = EmfStorm.Jitter();
        var panel = new Rect(Screen.width - W - CrtTheme.Px(22f) + j.x, CrtTheme.Px(26f) + j.y, W, h);
        panelBottom = CrtTheme.Px(26f) + h;

        CrtTheme.Panel(panel, "FYP // 任务终端 " + (inHome ? "LAB" : "FIELD"));
        HeaderLamp(panel, inHome, ready || chainDone);

        float x = panel.x + CrtTheme.Px(12f);
        float y = panel.y + CrtTheme.Px(27f);
        float w = panel.width - CrtTheme.Px(24f);

        if (active)
        {
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)),
                Scramble("> " + def.id + "  " + def.title), CrtTheme.Style(14, CrtTheme.Ink, true));
            y += CrtTheme.Px(24f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)),
                Scramble("  " + def.world + " · " + def.issuer + " · " + ContractCounter(true)),
                CrtTheme.Style(12, CrtTheme.InkFaint, false));
            y += CrtTheme.Px(21f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)),
                Scramble("  目标 " + ContractSystem.CompletedObjectiveCount + " / " + statuses.Length
                    + " · " + RewardLine(def)),
                CrtTheme.Style(12, CrtTheme.InkDim, false));
            y += CrtTheme.Px(22f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)), Scramble("> " + ContractSystem.NextStep),
                CrtTheme.Style(13, ready ? CrtTheme.Done : CrtTheme.Warn, false));
            y += CrtTheme.Px(24f);

            if (inHome)
            {
                GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)),
                    Scramble(ready ? "[C] 交差并领取 " + def.reward + " + " + def.bonus + " 点" : "目标未完成，暂不能交差"),
                    CrtTheme.Style(12, ready ? CrtTheme.Done : CrtTheme.InkFaint, false));
                y += CrtTheme.Px(22f);
            }
        }
        else if (inHome && def != null)
        {
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)),
                Scramble("> 下一张委托 " + def.id + "  " + def.title), CrtTheme.Style(14, CrtTheme.Ink, true));
            y += CrtTheme.Px(24f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)),
                Scramble("  " + def.world + " · " + def.issuer + " · " + ContractCounter(false)),
                CrtTheme.Style(12, CrtTheme.InkFaint, false));
            y += CrtTheme.Px(21f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)), Scramble("  " + RewardLine(def) + " · 接单不收费"),
                CrtTheme.Style(12, CrtTheme.InkDim, false));
            y += CrtTheme.Px(22f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)), Scramble("> [Enter] 签署委托，之后从任意门出发"),
                CrtTheme.Style(13, CrtTheme.Done, false));
            y += CrtTheme.Px(24f);
            if (!string.IsNullOrEmpty(ContractSystem.LastFailure))
            {
                GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)), Scramble("  " + ContractSystem.LastFailure),
                    CrtTheme.Style(11, CrtTheme.Danger, false));
                y += CrtTheme.Px(21f);
            }
        }
        else if (inHome && chainDone)
        {
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)), Scramble("> 主线委托全部交差"),
                CrtTheme.Style(14, CrtTheme.Done, true));
            y += CrtTheme.Px(24f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)), Scramble("  " + ContractCounter(false) + " · 门阈状态稳定"),
                CrtTheme.Style(12, CrtTheme.InkDim, false));
            y += CrtTheme.Px(22f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)), Scramble("> 可继续探索、采购，或整理收容档案"),
                CrtTheme.Style(13, CrtTheme.Ink, false));
            y += CrtTheme.Px(24f);
        }
        else
        {
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)), Scramble("> 未承接委托"),
                CrtTheme.Style(14, CrtTheme.Warn, true));
            y += CrtTheme.Px(24f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)), Scramble("  回实验室，用任务提示板签署下一张委托"),
                CrtTheme.Style(12, CrtTheme.InkDim, false));
            y += CrtTheme.Px(22f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)), Scramble("> 当前仅记录探索与回收"),
                CrtTheme.Style(13, CrtTheme.InkFaint, false));
            y += CrtTheme.Px(24f);
        }
        if (factoryLine)
        {
            string text;
            if (FactoryShift.ClockReversing)
            {
                text = "  挂钟在倒走——怀表暂时拨不动";
            }
            else
            {
                text = "  当前 " + (FactoryShift.Current == FactoryShift.Phase.Day ? "白班" : "夜班")
                    + " · 按 Q 用怀表换班";
            }
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)), Scramble(text),
                CrtTheme.Style(12, CrtTheme.Warn, false));
            y += CrtTheme.Px(24f);
        }

        if (extractionLine)
        {
            float r = ExtractionClock.Remaining;
            bool urgent = r <= 120f;
            bool visible = !urgent || Mathf.Repeat(Time.unscaledTime, 1f) < 0.62f;
            if (visible)
            {
                int mm = (int)r / 60, ss = (int)r % 60;
                string label = r <= 0f ? "  撤离窗口 已关闭" : "  撤离窗口 " + mm + ":" + ss.ToString("00");
                GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)), Scramble(label),
                    CrtTheme.Style(12, urgent ? CrtTheme.Danger : CrtTheme.Warn, false));
            }
            y += CrtTheme.Px(24f);
        }

        GUI.Label(new Rect(x, panel.yMax - CrtTheme.Px(20f), w, CrtTheme.Px(16f)),
            detail ? "[Tab] 收起目标" : "[Tab] 查看目标与条款",
            CrtTheme.Style(11, CrtTheme.InkFaint, false));
        CrtTheme.Cursor(panel.xMax - CrtTheme.Px(22f), panel.yMax - CrtTheme.Px(19f), 7f, 12f, 0.75f);

        if (!detail) return;

        float dy = panel.yMax - detailH;
        CrtTheme.Fill(new Rect(panel.x + CrtTheme.Px(6f), dy, panel.width - CrtTheme.Px(12f),
            Mathf.Max(1f, Mathf.Round(CrtTheme.Scale))),
            new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.18f));

        if (active)
        {
            string summary = CrtTheme.Reveal(Scramble(def.summary), Time.unscaledTime - detailShownAt, 70f);
            GUI.Label(new Rect(x, dy + CrtTheme.Px(8f), w, CrtTheme.Px(36f)), summary,
                CrtTheme.Style(11, CrtTheme.InkDim, false));

            float oy = dy + CrtTheme.Px(46f);
            for (int i = 0; i < statuses.Length; i++)
            {
                var s = statuses[i];
                GUI.Label(new Rect(x, oy, w, CrtTheme.Px(18f)),
                    Scramble("[" + Mark(s.done) + "] " + s.label + "  " + s.detail),
                    CrtTheme.Style(12, s.done ? CrtTheme.Done : CrtTheme.Ink, false));
                oy += CrtTheme.Px(20f);
            }

            GUI.Label(new Rect(x, oy + CrtTheme.Px(2f), w, CrtTheme.Px(16f)),
                Scramble("奖金条件：" + def.bonusText + " · +" + def.bonus + " 点"),
                CrtTheme.Style(10, CrtTheme.InkFaint, false));
        }
        else if (inHome && def != null)
        {
            string summary = CrtTheme.Reveal(Scramble(def.summary), Time.unscaledTime - detailShownAt, 70f);
            GUI.Label(new Rect(x, dy + CrtTheme.Px(8f), w, CrtTheme.Px(34f)), summary,
                CrtTheme.Style(11, CrtTheme.InkDim, false));
            GUI.Label(new Rect(x, dy + CrtTheme.Px(44f), w, CrtTheme.Px(18f)),
                Scramble("奖金条件：" + def.bonusText + " · +" + def.bonus + " 点"),
                CrtTheme.Style(11, CrtTheme.InkFaint, false));
            GUI.Label(new Rect(x, dy + CrtTheme.Px(64f), w, CrtTheme.Px(18f)),
                Scramble("合同点数只用于商店；接单本身不扣点。"),
                CrtTheme.Style(11, CrtTheme.InkDim, false));
        }
        else
        {
            GUI.Label(new Rect(x, dy + CrtTheme.Px(8f), w, CrtTheme.Px(18f)),
                Scramble(inHome ? "主线已全部完成。" : "现场没有可交差的委托。"),
                CrtTheme.Style(11, CrtTheme.InkDim, false));
        }
    }

    private static void HeaderLamp(Rect panel, bool inHome, bool lit)
    {
        bool on = inHome || (lit && CrtTheme.Blink(1.6f, 0.5f));
        var c = on ? CrtTheme.Ink : CrtTheme.InkFaint;
        float lx = panel.xMax - CrtTheme.Px(20f);
        float ly = panel.y + CrtTheme.Px(6f);
        CrtTheme.Fill(new Rect(lx, ly, CrtTheme.Px(7f), CrtTheme.Px(7f)),
            new Color(c.r, c.g, c.b, on ? 0.95f : 0.35f));
    }
}
