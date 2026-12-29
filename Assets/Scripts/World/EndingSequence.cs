using UnityEngine;

/// <summary>
/// 五条旧系统遗留任务全部结算后的终局总账（World，运行时自建常驻）。
///
/// 触发：<see cref="ContractSystem.OnChainCompleted"/>——只在最后一条遗留任务被
/// <see cref="ContractSystem.Evaluate"/> 自动核验入账的那一刻触发一次；读档还原已完成进度不会触发
/// （所以读一个"已全部结算"的旧档不会莫名其妙再弹一次结算）。
///
/// 交互：全屏终端结算 + 两个出口——「继续探索」（关掉面板、留在层域里继续回收与整理）与
/// 「返回主菜单」（走 <see cref="GameFlow.GoToMenu"/>，保持整场景切换只有 GameFlow 一个入口）。
/// 面板期间：<see cref="UiCursorGate"/> 接管鼠标、<see cref="PlayerInputGate"/> 冻住操作（打开前状态记下来、
/// 关闭时按原状态还原，见 AGENTS §7.23）；不走 GamePause——暂停菜单看到 foreignModal 会自然让位。
/// </summary>
[DefaultExecutionOrder(32985)]
public class EndingSequence : MonoBehaviour
{
    // 演出节奏（秒，unscaled）：各段按顺序出现，最后才允许操作。
    private const float KickerDelay = 0.30f;
    private const float TitleDelay = 0.55f;
    private const float BodyDelay = 0.90f;
    private const float StatDelay = 1.20f;
    private const float StatStep = 0.16f;
    private const float ButtonDelay = 2.35f;

    private static EndingSequence instance;

    private bool open;
    private bool shownThisRun;   // 本局已接过一次结算：不重复弹
    private float openedAt;
    private bool hadGateLock;
    private bool hadCursorLocked;
    private bool hadCursorVisible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        if (instance != null) return;
        var go = new GameObject("EndingSequence");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<EndingSequence>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    private void OnEnable()
    {
        ContractSystem.OnChainCompleted += HandleChainCompleted;
        ContractSystem.OnChanged += HandleContractChanged;
    }

    private void OnDisable()
    {
        ContractSystem.OnChainCompleted -= HandleChainCompleted;
        ContractSystem.OnChanged -= HandleContractChanged;
        Close();
    }

    /// <summary>新游戏 / 读回未完成进度后，允许下一次「全部结算」再结算一次。</summary>
    private void HandleContractChanged()
    {
        if (ContractSystem.CompletedCount < ContractSystem.TotalCount) shownThisRun = false;
    }

    private void HandleChainCompleted()
    {
        if (open || shownThisRun) return;
        Open();
    }

    /// <summary>手动打开（编辑器验证 / 调试用）。</summary>
    public static void Show()
    {
        if (instance != null) instance.Open();
    }

    /// <summary>此刻结算面板是否打开（测试 / 外部查询用）。</summary>
    public static bool IsOpen { get { return instance != null && instance.open; } }

    private void Open()
    {
        if (open) return;
        open = true;
        shownThisRun = true;
        openedAt = Time.unscaledTime;
        hadGateLock = PlayerInputGate.Locked;
        hadCursorLocked = Cursor.lockState == CursorLockMode.Locked;
        hadCursorVisible = Cursor.visible;
        PlayerInputGate.Set(true);
        UiCursorGate.Acquire();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Close()
    {
        if (!open) return;
        open = false;
        UiCursorGate.Release();
        PlayerInputGate.Set(hadGateLock);
        if (hadCursorLocked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.visible = hadCursorVisible;
        }
    }

    private void GoMenu()
    {
        Close();
        GameFlow.GoToMenu();
    }

    private void Update()
    {
        if (!open) return;
        if (Time.unscaledTime - openedAt < ButtonDelay) return;   // 演出期间先不响应按键

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)
            || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            GoMenu();
    }

    private static string[] StatLabels =
    {
        "遗留任务", "值班时长", "回收废料", "回收点数结余", "机体改装", "应急电芯"
    };

    private static string[] StatValues()
    {
        int upgrades = 0;
        if (PlayerGear.HasReserveCell) upgrades++;
        if (PlayerGear.HasFocusLens) upgrades++;
        if (PlayerGear.HasEchoChamber) upgrades++;
        return new string[]
        {
            ContractSystem.CompletedCount + " / " + ContractSystem.TotalCount,
            FormatDuration(SaveSystem.PlayedSeconds),
            SalvageLedger.Recycled + " 件",
            SalvageLedger.Points + " 点",
            upgrades + " / 3",
            PlayerGear.SpareCells + " / " + PlayerGear.SpareCellMax + " 枚"
        };
    }

    private static string FormatDuration(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int h = total / 3600, m = (total % 3600) / 60, s = total % 60;
        return h > 0
            ? h + ":" + m.ToString("00") + ":" + s.ToString("00")
            : m.ToString("00") + ":" + s.ToString("00");
    }

    private void OnGUI()
    {
        if (!open) return;

        float t = Time.unscaledTime - openedAt;
        var ev = Event.current;
        float W = Screen.width, H = Screen.height;
        float lineH = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));

        // 全屏压暗 + 上下斜纹带：一段结束的机构报表，不是游戏内 HUD。
        CrtTheme.Fill(new Rect(0f, 0f, W, H), new Color(0.012f, 0.018f, 0.024f, 0.93f));
        float bandH = CrtTheme.Px(10f);
        UiFx.Hazard(new Rect(0f, 0f, W, bandH), new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.34f),
            14f, Time.unscaledTime * 0.06f);
        UiFx.Hazard(new Rect(0f, H - bandH, W, bandH), new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.22f),
            14f, -Time.unscaledTime * 0.06f);

        float margin = Mathf.Max(CrtTheme.Px(48f), Mathf.Round(W * 0.10f));
        float colW = Mathf.Min(CrtTheme.Px(820f), W - margin * 2f);
        float x = (W - colW) * 0.5f;
        float y = Mathf.Max(CrtTheme.Px(56f), Mathf.Round(H * 0.11f));

        // ── 顶行：机构代号（左）+ 归档编号（右）──
        if (t >= KickerDelay)
        {
            CrtTheme.Tracked(new Rect(x, y, colW, CrtTheme.Px(14f)), "FYP // 值班结算",
                CrtTheme.DataStyle(10, CrtTheme.Done, TextAnchor.MiddleLeft), 1.2f, TextAnchor.MiddleLeft);
            GUI.Label(new Rect(x, y, colW, CrtTheme.Px(14f)),
                "归档 " + ContractSystem.CompletedCount.ToString("00") + " / " + ContractSystem.TotalCount.ToString("00"),
                CrtTheme.Style(10, CrtTheme.InkFaint, false, false, TextAnchor.MiddleRight));
        }
        y += CrtTheme.Px(26f);

        // ── 标题 ──
        if (t >= TitleDelay)
        {
            CrtTheme.Tracked(new Rect(x, y, colW, CrtTheme.Px(44f)), "遗留任务全部结算",
                CrtTheme.Style(30, CrtTheme.Ink, false, false, TextAnchor.MiddleLeft, false, true), 0.6f, TextAnchor.MiddleLeft, true);
        }
        y += CrtTheme.Px(52f);
        if (t >= TitleDelay)
            CrtTheme.Rule(new Rect(x, y, colW * 0.9f, lineH),
                new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.34f));
        y += CrtTheme.Px(18f);

        // ── 正文（逐字打出）──
        if (t >= BodyDelay)
        {
            const string body = "门阈状态稳定。旧系统遗留的任务已全部核销——你可以继续在层域里回收、整理收容档案，或者就此收工。";
            GUI.Label(new Rect(x, y, colW * 0.94f, CrtTheme.Px(56f)),
                CrtTheme.Reveal(body, t - BodyDelay, 46f),
                CrtTheme.Style(14, CrtTheme.InkDim, true, false, TextAnchor.UpperLeft));
            y += CrtTheme.Px(64f);
        }
        else
        {
            y += CrtTheme.Px(64f);
        }

        // ── 结算表 ──
        float rowH = CrtTheme.Px(30f);
        float panelH = CrtTheme.Px(16f) + rowH * StatLabels.Length + CrtTheme.Px(12f);
        var panel = new Rect(x - CrtTheme.Px(16f), y - CrtTheme.Px(8f), colW + CrtTheme.Px(32f), panelH);
        if (t >= StatDelay)
        {
            CrtTheme.Fill(panel, new Color(CrtTheme.PanelBg.r, CrtTheme.PanelBg.g, CrtTheme.PanelBg.b, 0.42f));
            CrtTheme.Scan(panel, 0.04f);
            CrtTheme.Frame(panel, new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.30f), CrtTheme.Px(12f));
            UiFx.Sweep(panel, Mathf.Repeat((t - StatDelay) * 0.22f, 1f), new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.10f));

            string[] values = StatValues();
            float cy = y;
            for (int i = 0; i < StatLabels.Length; i++)
            {
                if (t >= StatDelay + i * StatStep)
                {
                    CrtTheme.Tracked(new Rect(x, cy, colW * 0.5f, rowH), StatLabels[i],
                        CrtTheme.Style(13, CrtTheme.InkDim, false, false, TextAnchor.MiddleLeft), 0.4f, TextAnchor.MiddleLeft);
                    GUI.Label(new Rect(x, cy, colW, rowH), values[i],
                        CrtTheme.Style(16, CrtTheme.Ink, false, false, TextAnchor.MiddleRight));
                    CrtTheme.Fill(new Rect(x, cy + rowH - lineH, colW, lineH),
                        new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.08f));
                }
                cy += rowH;
            }
        }
        y += panelH + CrtTheme.Px(14f);

        // ── 两个出口：数字键 1 / 2，或点击 ──
        int clicked = -1;
        if (t >= ButtonDelay)
        {
            float btnH = CrtTheme.Px(40f);
            float btnW = colW * 0.52f;
            string[] names = { "继续探索", "返回主菜单" };
            for (int i = 0; i < 2; i++)
            {
                var rect = new Rect(x, y, btnW, btnH);
                bool hover = rect.Contains(ev.mousePosition);
                CrtTheme.Fill(new Rect(rect.x, rect.yMax - lineH, rect.width, lineH),
                    hover ? CrtTheme.Done : new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.14f));
                if (hover)
                {
                    CrtTheme.Fill(new Rect(rect.x, rect.y + CrtTheme.Px(6f), CrtTheme.Px(2f), rect.height - CrtTheme.Px(14f)),
                        CrtTheme.Done);
                    if (ev.type == EventType.MouseDown && ev.button == 0)
                    {
                        ev.Use();
                        clicked = i;
                    }
                }
                GUI.Label(new Rect(rect.x + CrtTheme.Px(12f), rect.y, rect.width, rect.height - lineH),
                    (i + 1) + "  " + names[i],
                    CrtTheme.Style(15, hover ? Color.white : CrtTheme.Ink, false, false, TextAnchor.MiddleLeft));
                y += btnH + CrtTheme.Px(4f);
            }

            GUI.Label(new Rect(x, y + CrtTheme.Px(2f), colW, CrtTheme.Px(16f)),
                "数字键 1 / 2 或点击选择", CrtTheme.Style(10, CrtTheme.InkFaint, false, false, TextAnchor.MiddleLeft));
        }

        if (clicked == 0) Close();
        else if (clicked == 1) GoMenu();
    }
}
