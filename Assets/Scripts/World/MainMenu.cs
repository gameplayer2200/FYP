using UnityEngine;

/// <summary>
/// 主菜单：挂在 MainMenu 场景的一个空物体上（场景里只有它和一台相机）。
/// 三行档位（有档 = 继续、空档 = 新游戏）/ 删除存档 / 设置 / 退出游戏。进实验室的流程全部交给 <see cref="GameFlow"/>。
///
/// 只在主菜单场景里存在——不是常驻件：进游戏之后它随场景一起卸掉。
/// Build Settings 里它排第 0 项，打包出来的程序从这里启动；编辑器里从任意场景 Play 不受影响
/// （那等于从那个场景直接开局，见 GameFlow 对自动存档的限定）。
/// </summary>
[DefaultExecutionOrder(31900)]
public class MainMenu : MonoBehaviour
{
    private enum Page { Root, Settings, Delete }
    private enum Confirm { None, NewGame, Delete }

    private Page page;
    private Confirm confirm;

    /// <summary>确认框 / 删除页正在处理哪个档位（1 起）。</summary>
    private int pendingSlot = 1;

    /// <summary>入场编排的起点（每次进主菜单重播一遍）。</summary>
    private float introAt;

    /// <summary>当前模态页的键与翻页时刻：换页时重播面板开机动效。</summary>
    private string modalKey = "";
    private float modalAt;

    private void Awake()
    {
        // 从暂停菜单回来时指针是暂停菜单放出来的；从编辑器直接 Play 本场景时也统一成自由指针
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        introAt = Time.unscaledTime;
    }

    private void Update()
    {
        // Esc 只在同一层内退回：设置页 / 删除页 / 新游戏确认 → 根页。根页上 Esc 不做事（避免误退游戏）
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (confirm != Confirm.None) confirm = Confirm.None;
            else if (page != Page.Root) page = Page.Root;
        }
    }

    private void OnGUI()
    {
        // 左栏放标题与菜单，右侧是手持扫描终端主图；所有文字左对齐起排、按钮内文字居中
        float sw = Screen.width;
        float sh = Screen.height;
        float leftW = Mathf.Min(CrtTheme.Px(380f), sw * 0.44f);
        float mx = Mathf.Max(CrtTheme.Px(48f), Mathf.Round(sw * 0.08f));
        float since = Time.unscaledTime - introAt;
        float introK = UiMotion.EaseOutCubic(Mathf.Clamp01(since / 0.5f));

        // 左侧深色衬底带 + 分隔导轨（自上而下长出来，轨道上一排螺栓）
        float dividerX = mx + leftW + CrtTheme.Px(48f);
        CrtTheme.Fill(new Rect(0f, 0f, dividerX, sh), new Color(0.035f, 0.045f, 0.060f, 0.72f * introK));
        float railGrow = UiMotion.EaseOutCubic(Mathf.Clamp01((since - 0.1f) / 0.7f));
        CrtTheme.Fill(new Rect(dividerX, 0f, Mathf.Max(1f, Mathf.Round(CrtTheme.Scale)), sh * railGrow),
            new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.16f));
        float boltS = Mathf.Max(3f, CrtTheme.Px(5f));
        for (float by = CrtTheme.Px(40f); by < sh * railGrow - boltS; by += CrtTheme.Px(76f))
            CrtChassis.Bolt(dividerX - boltS * 0.5f + 0.5f, by, boltS,
                new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.85f));

        // 右侧：手持扫描终端主图（扫描环 / 示波线 / 警示斜纹）
        DrawScannerArt(dividerX, sw, sh, since);

        // 浮尘：给静止的背景一点空气流动
        UiFx.Motes(new Rect(dividerX, 0f, sw - dividerX, sh),
            new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.16f * introK), 26, Time.unscaledTime);

        // 标题区：一枚宽字距小字 kicker 压在 THRESHOLD（BebasNeue 大字，紧字距）上方。
        // 宽字距只在这种"极小字号 + 极短词"的位置成立；按钮标签不再拉字距（那是"AI 海报感"的来源）。
        float ty = Mathf.Max(CrtTheme.Px(44f), Mathf.Round(sh * 0.10f));
        var kicker = CrtTheme.Style(13, CrtTheme.Done, false, false, TextAnchor.MiddleLeft, true);
        CrtTheme.Tracked(new Rect(mx, ty, leftW, CrtTheme.Px(14f)),
            CrtTheme.Reveal("OPERATION", since - 0.05f, 26f), kicker, 7f, TextAnchor.MiddleLeft);
        float kickW = CrtTheme.TrackedWidth("OPERATION", kicker, 7f);
        var prevColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((since - 0.45f) / 0.3f));
        CrtTheme.Tracked(new Rect(mx + kickW + CrtTheme.Px(20f), ty + CrtTheme.Px(1f), leftW, CrtTheme.Px(12f)),
            "FYP // 07", CrtTheme.DataStyle(9, CrtTheme.InkFaint, TextAnchor.MiddleLeft), 1.6f, TextAnchor.MiddleLeft);
        GUI.color = prevColor;
        CrtTheme.Rule(new Rect(mx, ty + CrtTheme.Px(18f), leftW * 0.72f * UiMotion.EaseOutCubic(Mathf.Clamp01((since - 0.15f) / 0.6f)),
                Mathf.Max(1f, Mathf.Round(CrtTheme.Scale))),
            new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.35f));

        // 主标题：逐字打出，光标跟在最后一个字后面（终端开机的手感）
        float titleY = ty + CrtTheme.Px(30f);
        var titleStyle = CrtTheme.Style(86, CrtTheme.Ink, false, false, TextAnchor.MiddleLeft, true, true);
        const string fullTitle = "THRESHOLD";
        int shown = Mathf.Clamp(Mathf.FloorToInt((since - 0.18f) / 0.06f), 0, fullTitle.Length);
        string typed = fullTitle.Substring(0, shown);
        CrtTheme.Tracked(new Rect(mx - CrtTheme.Px(2f), titleY, leftW, CrtTheme.Px(88f)), typed,
            titleStyle, 0.5f, TextAnchor.MiddleLeft, true);
        if (shown < fullTitle.Length)
        {
            float tw = CrtTheme.TrackedWidth(typed, titleStyle, 0.5f);
            CrtTheme.Fill(new Rect(mx + tw + CrtTheme.Px(4f), titleY + CrtTheme.Px(16f), CrtTheme.Px(10f), CrtTheme.Px(58f)),
                new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.9f));
        }

        float subY = titleY + CrtTheme.Px(96f);
        float subK = UiMotion.EaseOutCubic(Mathf.Clamp01((since - 0.8f) / 0.4f));
        GUI.color = new Color(1f, 1f, 1f, subK);
        CrtTheme.Tracked(new Rect(mx, subY, leftW, CrtTheme.Px(16f)), "THE BEYOND",
            CrtTheme.Style(12, CrtTheme.Done, false, false, TextAnchor.MiddleLeft, true, true), 4.5f, TextAnchor.MiddleLeft, true);
        GUI.color = prevColor;
        CrtTheme.Fill(new Rect(mx, subY + CrtTheme.Px(24f), CrtTheme.Px(56f) * subK, CrtTheme.Px(2f)), CrtTheme.Done);

        // 左下角：一行手写便签（人留下的痕迹）+ 一行打字机操作提示
        float footK = Mathf.Clamp01((since - 1.15f) / 0.5f);
        float footY = sh - CrtTheme.Px(104f);
        GUI.color = new Color(1f, 1f, 1f, footK);
        GUI.Label(new Rect(mx, footY, leftW, CrtTheme.Px(44f)),
            "A door opens into a place without logic.\nReturn before the way back seals.",
            CrtTheme.NoteStyle(16, CrtTheme.InkDim, TextAnchor.LowerLeft));
        GUI.Label(new Rect(mx, sh - CrtTheme.Px(46f), leftW, CrtTheme.Px(18f)),
            "SELECT · RIGHT-CLICK TO DELETE · ESC",
            CrtTheme.DataStyle(9, CrtTheme.InkFaint, TextAnchor.MiddleLeft));
        GUI.color = prevColor;

        // 模态页（设置 / 删除存档 / 覆盖确认）换页时重播面板开机
        string key = page + "/" + confirm;
        if (key != modalKey)
        {
            modalKey = key;
            modalAt = Time.unscaledTime;
        }
        float modalRaw = Mathf.Clamp01((Time.unscaledTime - modalAt) / 0.42f);
        float modalK = UiMotion.EaseOutCubic(modalRaw);
        bool modal = page != Page.Root || confirm != Confirm.None;
        if (modal) MenuUi.Dim(0.72f * modalK);

        // 模态子页（设置 / 删除存档 / 覆盖确认）居中弹出
        if (page == Page.Settings)
        {
            var panel = MenuUi.Centered(470f, 404f);
            CrtTheme.LightPanel(panel, "SETTINGS");
            if (MenuUi.SettingsPage(panel, false)) page = Page.Root;
            Boot(panel, modalRaw);
            return;
        }

        if (confirm == Confirm.NewGame)
        {
            var panel = MenuUi.Centered(440f, 244f);
            CrtTheme.LightPanel(panel, "START NEW GAME");
            float px = panel.x + CrtTheme.Px(24f);
            float pw = panel.width - CrtTheme.Px(48f);
            float py = panel.y + CrtTheme.Px(48f);
            GUI.Label(new Rect(px, py, pw, CrtTheme.Px(80f)),
                "Slot " + pendingSlot + " restarts from the laboratory and clears gear and points back to the\n"
                + "starting loadout. The save in this slot (" + SaveSystem.SavedAtText(pendingSlot) + ") will be overwritten.",
                CrtTheme.DataStyle(11, CrtTheme.Ink, TextAnchor.UpperCenter, true));
            py = panel.yMax - CrtTheme.Px(60f);
            float bw = (pw - CrtTheme.Px(12f)) * 0.5f;
            float pairW = Mathf.Max(MenuUi.FitWidth("CONFIRM", "OVERWRITE SLOT " + pendingSlot, CrtTheme.Px(MenuUi.RowH), bw),
                MenuUi.FitWidth("CANCEL", "KEEP EXISTING", CrtTheme.Px(MenuUi.RowH), bw));
            if (MenuUi.Button(new Rect(px, py, bw, CrtTheme.Px(MenuUi.RowH)), "CONFIRM",
                    "OVERWRITE SLOT " + pendingSlot, true, pairW, modalK))
            {
                confirm = Confirm.None;
                GameFlow.StartNewGame(pendingSlot);
            }
            if (MenuUi.Button(new Rect(px + bw + CrtTheme.Px(12f), py, bw, CrtTheme.Px(MenuUi.RowH)),
                    "CANCEL", "KEEP EXISTING", true, pairW, modalK))
                confirm = Confirm.None;
            Boot(panel, modalRaw);
            return;
        }

        if (confirm == Confirm.Delete)
        {
            var panel = MenuUi.Centered(440f, 236f);
            CrtTheme.LightPanel(panel, "DELETE SAVE");
            float px = panel.x + CrtTheme.Px(24f);
            float pw = panel.width - CrtTheme.Px(48f);
            float py = panel.y + CrtTheme.Px(48f);
            string when = SaveSystem.SavedAtText(pendingSlot);
            GUI.Label(new Rect(px, py, pw, CrtTheme.Px(76f)),
                "Slot " + pendingSlot + (string.IsNullOrEmpty(when) ? " is empty." : " · " + when) + "\n"
                + "This save will be permanently deleted. It cannot be recovered.",
                CrtTheme.DataStyle(11, CrtTheme.Ink, TextAnchor.UpperCenter, true));
            py = panel.yMax - CrtTheme.Px(60f);
            float bw = (pw - CrtTheme.Px(12f)) * 0.5f;
            float pairW = Mathf.Max(MenuUi.FitWidth("DELETE", "SLOT " + pendingSlot, CrtTheme.Px(MenuUi.RowH), bw),
                MenuUi.FitWidth("KEEP", "DO NOTHING", CrtTheme.Px(MenuUi.RowH), bw));
            if (MenuUi.Button(new Rect(px, py, bw, CrtTheme.Px(MenuUi.RowH)), "DELETE",
                    "SLOT " + pendingSlot, true, pairW, modalK))
            {
                SaveSystem.Delete(pendingSlot);
                GameFlow.SetStatus("SLOT " + pendingSlot + " DELETED", 3f);
                confirm = Confirm.None;
            }
            if (MenuUi.Button(new Rect(px + bw + CrtTheme.Px(12f), py, bw, CrtTheme.Px(MenuUi.RowH)),
                    "KEEP", "DO NOTHING", true, pairW, modalK))
                confirm = Confirm.None;
            Boot(panel, modalRaw);
            return;
        }

        if (page == Page.Delete)
        {
            var panel = MenuUi.Centered(424f, 332f);
            CrtTheme.LightPanel(panel, "SAVE ARCHIVE");
            float px = panel.x + CrtTheme.Px(24f);
            float pw = panel.width - CrtTheme.Px(48f);
            float py = panel.y + CrtTheme.Px(46f);
            float pStep = CrtTheme.Px(MenuUi.RowH + MenuUi.RowGap);
            bool any = false;
            float groupW = 0f;
            for (int slot = 1; slot <= SaveSystem.SlotCount; slot++)
            {
                bool hasSlot = SaveSystem.GetSummary(slot).exists;
                groupW = Mathf.Max(groupW, MenuUi.FitWidth("DELETE SLOT " + slot,
                    hasSlot ? SaveSystem.SavedAtText(slot) : "EMPTY", CrtTheme.Px(MenuUi.RowH), pw));
            }
            for (int slot = 1; slot <= SaveSystem.SlotCount; slot++)
            {
                int s = slot;
                bool has = SaveSystem.GetSummary(s).exists;
                any |= has;
                bool right;
                bool left = MenuUi.Button(new Rect(px, py, pw, CrtTheme.Px(MenuUi.RowH)), "DELETE SLOT " + s,
                    has ? SaveSystem.SavedAtText(s) : "EMPTY", has, groupW, out right, UiMotion.Stagger(modalRaw, s - 1, 0.12f, 0.5f));
                // 删除只有一条路径：先弹确认框，确认之后才真的删（左键、右键都走这里）
                if (left || right)
                {
                    pendingSlot = s;
                    confirm = Confirm.Delete;
                    return;
                }
                py += pStep;
            }
            if (!any)
                GUI.Label(new Rect(px, py - pStep + CrtTheme.Px(2f), pw, CrtTheme.Px(18f)), "NO SAVES IN ANY SLOT",
                    CrtTheme.Style(11, CrtTheme.InkDim, false, true, TextAnchor.MiddleCenter));
            if (MenuUi.Button(new Rect(px, panel.yMax - CrtTheme.Px(54f), pw, CrtTheme.Px(MenuUi.RowH)), "BACK", "RETURN TO MENU", true, -1f, modalK))
                page = Page.Root;
            Boot(panel, modalRaw);
            return;
        }

        // 根菜单：三行档位按钮 + 一行居中系统链接
        float y = subY + CrtTheme.Px(58f);
        float w = leftW;
        float step = CrtTheme.Px(MenuUi.RowH + MenuUi.RowGap);

        if (GameFlow.Switching)
        {
            GUI.Label(new Rect(mx, y, w, CrtTheme.Px(24f)),
                "ENTERING THE LABORATORY" + (CrtTheme.Blink() ? " _" : ""),
                CrtTheme.DataStyle(12, CrtTheme.Done, TextAnchor.MiddleLeft));
            return;
        }

        // 三行档位：有档 = 继续（读回来），空档 = 新游戏；三行先取同一宽度再画，底板才不会长短不一
        float slotW = 0f;
        for (int slot = 1; slot <= SaveSystem.SlotCount; slot++)
        {
            bool hasSlot = SaveSystem.GetSummary(slot).exists;
            string subSlot = "SLOT " + slot + " · " + (hasSlot ? SaveSystem.SavedAtText(slot) : "EMPTY");
            slotW = Mathf.Max(slotW, MenuUi.FitWidth(hasSlot ? "CONTINUE" : "NEW GAME", subSlot,
                CrtTheme.Px(MenuUi.RowH), w));
        }
        for (int slot = 1; slot <= SaveSystem.SlotCount; slot++)
        {
            int s = slot;
            bool has = SaveSystem.GetSummary(s).exists;
            string sub = "SLOT " + s + " · " + (has ? SaveSystem.SavedAtText(s) : "EMPTY");
            // 入场：三行错峰从左滑入
            float ap = UiMotion.Stagger(since - 0.9f, s - 1, 0.09f, 0.42f);
            // 左侧档位序号：给三行档位一条不对称的起点，避免整屏全是"居中块"的死板节奏
            GUI.color = new Color(1f, 1f, 1f, ap);
            GUI.Label(new Rect(mx, y, CrtTheme.Px(26f), CrtTheme.Px(MenuUi.RowH)),
                "0" + s, CrtTheme.Style(11, has ? CrtTheme.InkDim : CrtTheme.InkFaint,
                    false, false, TextAnchor.MiddleLeft, true));
            GUI.color = prevColor;
            bool right;
            bool left = MenuUi.Button(new Rect(mx, y, w, CrtTheme.Px(MenuUi.RowH)),
                has ? "CONTINUE" : "NEW GAME", sub, true, slotW, out right, ap);
            if (left)
            {
                if (has) GameFlow.LoadSavedGame(s);
                else GameFlow.StartNewGame(s);
                return;
            }
            // 右键 = 删这个档（有档才响应；空档行本身不可点）
            if (right && has)
            {
                pendingSlot = s;
                confirm = Confirm.Delete;
                return;
            }
            y += step;
        }

        // 右键删档的入口提示：不做成按钮，只交代操作方式，避免再加一行可点项
        float tailK = Mathf.Clamp01((since - 1.25f) / 0.45f);
        GUI.color = new Color(1f, 1f, 1f, tailK);
        GUI.Label(new Rect(mx, y - CrtTheme.Px(2f), w, CrtTheme.Px(14f)),
            "RIGHT-CLICK A SLOT TO DELETE ITS SAVE",
            CrtTheme.Style(9, CrtTheme.InkFaint, false, true, TextAnchor.MiddleCenter));
        GUI.color = prevColor;

        y += CrtTheme.Px(20f);
        int link = MenuUi.LinkRow(new Rect(mx, y, w, CrtTheme.Px(20f)),
            new[] { "ARCHIVE", "SETTINGS", "QUIT" },
            new[] { SaveSystem.HasAnySave, true, true }, tailK);
        if (link == 0) page = Page.Delete;
        else if (link == 1) page = Page.Settings;
        else if (link == 2)
        {
#if UNITY_EDITOR
            GameFlow.SetStatus("STOP PLAY TO EXIT IN THE EDITOR");
#else
            Application.Quit();
#endif
        }

        string status = GameFlow.Status;
        if (!string.IsNullOrEmpty(status))
            GUI.Label(new Rect(mx, y + CrtTheme.Px(26f), w, CrtTheme.Px(20f)), status,
                CrtTheme.DataStyle(10, CrtTheme.Warn, TextAnchor.MiddleLeft));
    }

    /// <summary>模态面板的开机效果：内容淡入 + 扫描线与扫光各走一遍（播完零开销）。</summary>
    private static void Boot(Rect panel, float raw)
    {
        UiFx.Veil(panel, UiMotion.EaseOutCubic(raw));
        UiFx.PanelBoot(panel, raw);
    }

    // ─────────────────────────────────────────────────────────────
    // 右侧主图：手持扫描终端——警示斜纹 + 扫描环 + 示波线 + 刻度游标
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// 主图：一台正在工作的手持扫描终端。
    /// 画面语言取《致命公司》那一路——读数、刻度、示波、指示灯，全是"机器在干活"的动感，
    /// 不做装饰性的光晕。整台机器开机时描边自左向右擦出、扫描线自上而下走一遍。
    /// </summary>
    private static void DrawScannerArt(float leftBound, float sw, float sh, float since)
    {
        float areaW = sw - leftBound;
        if (areaW < CrtTheme.Px(240f) || sh < CrtTheme.Px(300f)) return;

        float artH = Mathf.Min(sh * 0.60f, areaW * 0.92f);
        float artW = Mathf.Min(artH * 0.90f, areaW - CrtTheme.Px(40f));
        var r = new Rect(
            Mathf.Round(leftBound + (areaW - artW) * 0.5f),
            Mathf.Round((sh - artH) * 0.46f),
            Mathf.Round(artW),
            Mathf.Round(artH));

        float raw = Mathf.Clamp01((since - 0.25f) / 0.75f);      // 开机进度（未缓动，给扫描线用）
        float k = UiMotion.EaseOutCubic(raw);
        if (k <= 0f) return;

        float time = Time.unscaledTime;
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        Color cyan = CrtTheme.Done, ink = CrtTheme.Ink, dim = CrtTheme.InkDim;
        float pad = CrtTheme.Px(16f);
        var prev = GUI.color;

        // 机体外壳：装甲底板（有板厚）+ 四角铆钉；描边开机时自左向右擦出
        CrtChassis.Plate(r, CrtTheme.Px(12f), 0.82f * k);
        CrtChassis.Rivets(r, CrtTheme.Px(8f), new Color(dim.r, dim.g, dim.b, k));
        CrtTheme.FrameWipe(r, new Color(dim.r, dim.g, dim.b, 0.60f), CrtTheme.Px(12f), k);

        // 上下两条斜纹带：缓慢滚动（装饰用冷青，不用橙——橙只留给警示）
        float bandH = CrtTheme.Px(10f);
        UiFx.Hazard(new Rect(r.x + pad, r.y + pad, r.width - pad * 2f, bandH),
            new Color(cyan.r, cyan.g, cyan.b, 0.30f * k), CrtTheme.Px(14f), time * CrtTheme.Px(9f));
        UiFx.Hazard(new Rect(r.x + pad, r.yMax - pad - bandH, r.width - pad * 2f, bandH),
            new Color(cyan.r, cyan.g, cyan.b, 0.30f * k), CrtTheme.Px(14f), -time * CrtTheme.Px(9f));

        // 读数行：左 = 模式，右 = 扫描臂方位（打字机衬线，像记录在纸上）
        float headY = r.y + pad + bandH + CrtTheme.Px(8f);
        GUI.color = new Color(1f, 1f, 1f, k);
        float sweep = time * 1.15f;                                // 扫描臂角速度（弧度/秒）
        GUI.Label(new Rect(r.x + pad, headY, r.width * 0.6f, CrtTheme.Px(16f)), "FIELD SCAN // LIVE",
            CrtTheme.DataStyle(10, ink, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(r.x + pad, headY, r.width - pad * 2f, CrtTheme.Px(16f)),
            "SWEEP " + Mathf.RoundToInt(Mathf.Repeat(sweep * Mathf.Rad2Deg, 360f)).ToString("000") + "°",
            CrtTheme.DataStyle(10, cyan, TextAnchor.MiddleRight));
        GUI.color = prev;

        // 扫描环（= 机体主镜头）：三圈点阵各自缓慢反向转 + 一根扫描臂 + 被扫到的回波点
        float cx = Mathf.Round(r.x + r.width * 0.5f);
        float waveH = CrtTheme.Px(58f);
        float ringAreaTop = headY + CrtTheme.Px(22f);
        float ringAreaBottom = r.yMax - pad - bandH - CrtTheme.Px(26f) - waveH;
        float cy = Mathf.Round((ringAreaTop + ringAreaBottom) * 0.5f);
        float radius = Mathf.Max(CrtTheme.Px(40f), Mathf.Min(r.width * 0.33f, (ringAreaBottom - ringAreaTop) * 0.40f));
        float dot = Mathf.Max(2f, Mathf.Round(CrtTheme.Scale * 1.6f));

        // 镜筒：外圈一圈齿 + 切角镜座 + 四角螺栓——读成"眼睛"，不是"图表"
        float barrel = radius + CrtTheme.Px(9f);
        UiFx.RingDots(cx, cy, barrel, 72, new Color(dim.r, dim.g, dim.b, 0.58f * k), dot * 1.5f, -time * 0.04f);
        float hb = barrel + CrtTheme.Px(7f);
        var house = new Rect(Mathf.Round(cx - hb), Mathf.Round(cy - hb), Mathf.Round(hb * 2f), Mathf.Round(hb * 2f));
        CrtTheme.Frame(house, new Color(dim.r, dim.g, dim.b, 0.40f * k), CrtTheme.Px(8f));
        CrtChassis.Rivets(house, CrtTheme.Px(4f), new Color(dim.r, dim.g, dim.b, 0.9f * k));

        UiFx.RingDots(cx, cy, radius, 60, new Color(dim.r, dim.g, dim.b, 0.55f * k), dot, time * 0.06f);
        UiFx.RingDots(cx, cy, radius * 0.68f, 40, new Color(dim.r, dim.g, dim.b, 0.44f * k), dot, -time * 0.09f);
        UiFx.RingDots(cx, cy, radius * 0.36f, 24, new Color(cyan.r, cyan.g, cyan.b, 0.46f * k), dot, time * 0.14f);

        // 中心十字短刻
        var cross = new Color(cyan.r, cyan.g, cyan.b, 0.55f * k);
        float cl = CrtTheme.Px(9f);
        CrtTheme.Fill(new Rect(cx - cl, cy - t * 0.5f, cl * 2f, t), cross);
        CrtTheme.Fill(new Rect(cx - t * 0.5f, cy - cl, t, cl * 2f), cross);

        UiFx.RadarSweep(cx, cy, radius, sweep, new Color(cyan.r, cyan.g, cyan.b, 0.85f * k), 18);

        // 回波点：扫描臂扫过之后亮一下再慢慢暗下去（位置固定，不占状态）
        for (int i = 0; i < 5; i++)
        {
            float h1 = Mathf.Abs(Mathf.Sin(i * 12.9898f) * 43758.5453f) % 1f;
            float h2 = Mathf.Abs(Mathf.Sin(i * 78.233f + 1.7f) * 12543.123f) % 1f;
            float ang = h1 * Mathf.PI * 2f;
            float rad = radius * (0.30f + 0.62f * h2);
            float passed = Mathf.Repeat(sweep - ang, Mathf.PI * 2f);   // 扫描臂已经扫过它多久（弧度）
            float echo = Mathf.Exp(-passed * 1.5f) * k;
            float px = cx + Mathf.Cos(ang) * rad;
            float py = cy + Mathf.Sin(ang) * rad;
            float gs = CrtTheme.Px(22f);
            UiFx.Glow(new Rect(px - gs * 0.5f, py - gs * 0.5f, gs, gs),
                new Color(cyan.r, cyan.g, cyan.b, 0.55f * echo));
            float bs = Mathf.Max(2f, Mathf.Round(CrtTheme.Scale * 2f));
            CrtTheme.Fill(new Rect(Mathf.Round(px - bs * 0.5f), Mathf.Round(py - bs * 0.5f), bs, bs),
                Color.Lerp(new Color(dim.r, dim.g, dim.b, 0.30f * k), Color.white, echo));
        }

        // 示波线：一块黑底小窗，线在里面走；窗下一条刻度尺，游标来回扫
        var wave = new Rect(r.x + pad, r.yMax - pad - bandH - CrtTheme.Px(26f) - waveH,
            r.width - pad * 2f, waveH);
        CrtTheme.Fill(wave, new Color(0f, 0f, 0f, 0.30f * k));
        CrtTheme.Frame(wave, new Color(dim.r, dim.g, dim.b, 0.30f * k), CrtTheme.Px(6f));
        UiFx.Wave(wave, new Color(cyan.r, cyan.g, cyan.b, 0.88f * k), time * 2.3f, 0.44f, 2.3f, 1.3f);
        UiFx.Ruler(new Rect(wave.x, wave.yMax + CrtTheme.Px(6f), wave.width, CrtTheme.Px(7f)),
            new Color(dim.r, dim.g, dim.b, 0.55f * k), 40,
            0.5f + 0.5f * Mathf.Sin(time * 0.45f), new Color(cyan.r, cyan.g, cyan.b, 0.95f * k));

        // 顶部：传感桅杆 + 端头信号灯（缓慢明灭）
        float boltS = Mathf.Max(3f, CrtTheme.Px(5f));
        float mastX = Mathf.Round(r.x + r.width * 0.78f);
        float mastH = CrtTheme.Px(30f);
        CrtTheme.Fill(new Rect(mastX - t, r.y - mastH, t * 2f, mastH), new Color(dim.r, dim.g, dim.b, 0.55f * k));
        CrtTheme.Fill(new Rect(mastX - CrtTheme.Px(9f), r.y - mastH * 0.55f, CrtTheme.Px(18f), t),
            new Color(dim.r, dim.g, dim.b, 0.45f * k));
        float tip = CrtTheme.Px(6f);
        UiFx.Lamp(new Rect(mastX - tip * 0.5f, r.y - mastH - tip, tip, tip), cyan,
            k * (0.35f + 0.65f * Mathf.PingPong(time * 0.9f, 1f)));

        // 两侧：关节模块（螺栓 + 散热格栅），像耳朵 / 肩关节
        float modW = CrtTheme.Px(13f), modH = r.height * 0.30f;
        for (int side = -1; side <= 1; side += 2)
        {
            float mx0 = side < 0 ? r.x - modW - CrtTheme.Px(3f) : r.xMax + CrtTheme.Px(3f);
            var mod = new Rect(Mathf.Round(mx0), Mathf.Round(cy - modH * 0.5f), modW, Mathf.Round(modH));
            CrtTheme.Fill(mod, new Color(0.066f, 0.079f, 0.094f, 0.88f * k));
            CrtTheme.Frame(mod, new Color(dim.r, dim.g, dim.b, 0.55f * k), CrtTheme.Px(4f));
            CrtChassis.Bolt(mod.x + (modW - boltS) * 0.5f, mod.y + CrtTheme.Px(5f), boltS, new Color(dim.r, dim.g, dim.b, k));
            CrtChassis.Bolt(mod.x + (modW - boltS) * 0.5f, mod.yMax - CrtTheme.Px(5f) - boltS, boltS, new Color(dim.r, dim.g, dim.b, k));
            CrtChassis.Vent(new Rect(mod.x + CrtTheme.Px(3f), cy - CrtTheme.Px(12f), modW - CrtTheme.Px(6f), CrtTheme.Px(24f)), 4,
                new Color(ink.r, ink.g, ink.b, 0.9f * k));
        }

        // 底部：几根线缆垂下来（长短不一）
        for (int i = 0; i < 4; i++)
        {
            float h1 = Mathf.Abs(Mathf.Sin(i * 91.7f) * 43758.5f) % 1f;
            float cxp = Mathf.Round(r.x + r.width * (0.22f + 0.18f * i));
            float len = CrtTheme.Px(18f + 34f * h1);
            CrtTheme.Fill(new Rect(cxp, r.yMax, t * 2f, len), new Color(0f, 0f, 0f, 0.60f * k));
            CrtTheme.Fill(new Rect(cxp + t * 2f, r.yMax, t, len), new Color(dim.r, dim.g, dim.b, 0.26f * k));
        }

        // 开机：扫描线自上而下走一遍 + 一次扫光
        UiFx.PanelBoot(r, raw);
    }
}
