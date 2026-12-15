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

    private void Awake()
    {
        // 从暂停菜单回来时指针是暂停菜单放出来的；从编辑器直接 Play 本场景时也统一成自由指针
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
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
        // 左栏放标题与菜单，右侧留给门扉线稿；所有文字左对齐起排、按钮内文字居中
        float sw = Screen.width;
        float sh = Screen.height;
        float leftW = Mathf.Min(CrtTheme.Px(380f), sw * 0.44f);
        float mx = Mathf.Max(CrtTheme.Px(48f), Mathf.Round(sw * 0.08f));

        // 左侧深色渐变衬底带，让菜单与背景自然分层而不显得拥挤
        float dividerX = mx + leftW + CrtTheme.Px(48f);
        CrtTheme.Fill(new Rect(0f, 0f, dividerX, sh), new Color(0.035f, 0.045f, 0.060f, 0.72f));
        CrtTheme.Fill(new Rect(dividerX, 0f, Mathf.Max(1f, Mathf.Round(CrtTheme.Scale)), sh),
            new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.14f));

        // 右侧：建筑蓝图 × 虚掩之门视觉主图
        DrawDoorwayArtwork(dividerX, sw, sh);

        // 标题区：一枚宽字距小字 kicker 压在 THRESHOLD（BebasNeue 大字，紧字距）上方。
        // 宽字距只在这种"极小字号 + 极短词"的位置成立；按钮标签不再拉字距（那是"AI 海报感"的来源）。
        float ty = Mathf.Max(CrtTheme.Px(44f), Mathf.Round(sh * 0.10f));
        var kicker = CrtTheme.Style(13, CrtTheme.Done, false, false, TextAnchor.MiddleLeft, true);
        CrtTheme.Tracked(new Rect(mx, ty, leftW, CrtTheme.Px(14f)), "OPERATION", kicker, 7f, TextAnchor.MiddleLeft);
        float kickW = CrtTheme.TrackedWidth("OPERATION", kicker, 7f);
        CrtTheme.Tracked(new Rect(mx + kickW + CrtTheme.Px(20f), ty + CrtTheme.Px(1f), leftW, CrtTheme.Px(12f)),
            "FYP // 07", CrtTheme.DataStyle(9, CrtTheme.InkFaint, TextAnchor.MiddleLeft), 1.6f, TextAnchor.MiddleLeft);
        CrtTheme.Rule(new Rect(mx, ty + CrtTheme.Px(18f), leftW * 0.72f, Mathf.Max(1f, Mathf.Round(CrtTheme.Scale))),
            new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.35f));

        float titleY = ty + CrtTheme.Px(30f);
        CrtTheme.Tracked(new Rect(mx - CrtTheme.Px(2f), titleY, leftW, CrtTheme.Px(88f)), "THRESHOLD",
            CrtTheme.Style(86, CrtTheme.Ink, false, false, TextAnchor.MiddleLeft, true, true), 0.5f, TextAnchor.MiddleLeft, true);

        float subY = titleY + CrtTheme.Px(96f);
        CrtTheme.Tracked(new Rect(mx, subY, leftW, CrtTheme.Px(16f)), "THE BEYOND",
            CrtTheme.Style(12, CrtTheme.Done, false, false, TextAnchor.MiddleLeft, true, true), 4.5f, TextAnchor.MiddleLeft, true);
        CrtTheme.Fill(new Rect(mx, subY + CrtTheme.Px(24f), CrtTheme.Px(56f), CrtTheme.Px(2f)), CrtTheme.Done);

        // 左下角：一行手写便签（人留下的痕迹）+ 一行打字机操作提示
        float footY = sh - CrtTheme.Px(104f);
        GUI.Label(new Rect(mx, footY, leftW, CrtTheme.Px(44f)),
            "A door opens into a place without logic.\nReturn before the way back seals.",
            CrtTheme.NoteStyle(16, CrtTheme.InkDim, TextAnchor.LowerLeft));
        GUI.Label(new Rect(mx, sh - CrtTheme.Px(46f), leftW, CrtTheme.Px(18f)),
            "SELECT · RIGHT-CLICK TO DELETE · ESC",
            CrtTheme.DataStyle(9, CrtTheme.InkFaint, TextAnchor.MiddleLeft));

        // 模态子页（设置 / 删除存档 / 覆盖确认）居中弹出
        if (page == Page.Settings)
        {
            MenuUi.Dim(0.72f);
            var panel = MenuUi.Centered(470f, 404f);
            CrtTheme.LightPanel(panel, "SETTINGS");
            if (MenuUi.SettingsPage(panel, false)) page = Page.Root;
            return;
        }

        if (confirm == Confirm.NewGame)
        {
            MenuUi.Dim(0.72f);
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
                    "OVERWRITE SLOT " + pendingSlot, true, pairW))
            {
                confirm = Confirm.None;
                GameFlow.StartNewGame(pendingSlot);
            }
            if (MenuUi.Button(new Rect(px + bw + CrtTheme.Px(12f), py, bw, CrtTheme.Px(MenuUi.RowH)),
                    "CANCEL", "KEEP EXISTING", true, pairW))
                confirm = Confirm.None;
            return;
        }

        if (confirm == Confirm.Delete)
        {
            MenuUi.Dim(0.72f);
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
                    "SLOT " + pendingSlot, true, pairW))
            {
                SaveSystem.Delete(pendingSlot);
                GameFlow.SetStatus("SLOT " + pendingSlot + " DELETED", 3f);
                confirm = Confirm.None;
            }
            if (MenuUi.Button(new Rect(px + bw + CrtTheme.Px(12f), py, bw, CrtTheme.Px(MenuUi.RowH)),
                    "KEEP", "DO NOTHING", true, pairW))
                confirm = Confirm.None;
            return;
        }

        if (page == Page.Delete)
        {
            MenuUi.Dim(0.72f);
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
                    has ? SaveSystem.SavedAtText(s) : "EMPTY", has, groupW, out right);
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
            if (MenuUi.Button(new Rect(px, panel.yMax - CrtTheme.Px(54f), pw, CrtTheme.Px(MenuUi.RowH)), "BACK", "RETURN TO MENU"))
                page = Page.Root;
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
            // 左侧档位序号：给三行档位一条不对称的起点，避免整屏全是"居中块"的死板节奏
            GUI.Label(new Rect(mx, y, CrtTheme.Px(26f), CrtTheme.Px(MenuUi.RowH)),
                "0" + s, CrtTheme.Style(11, has ? CrtTheme.InkDim : CrtTheme.InkFaint,
                    false, false, TextAnchor.MiddleLeft, true));
            bool right;
            bool left = MenuUi.Button(new Rect(mx, y, w, CrtTheme.Px(MenuUi.RowH)),
                has ? "CONTINUE" : "NEW GAME", sub, true, slotW, out right);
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
        GUI.Label(new Rect(mx, y - CrtTheme.Px(2f), w, CrtTheme.Px(14f)),
            "RIGHT-CLICK A SLOT TO DELETE ITS SAVE",
            CrtTheme.Style(9, CrtTheme.InkFaint, false, true, TextAnchor.MiddleCenter));

        y += CrtTheme.Px(20f);
        int link = MenuUi.LinkRow(new Rect(mx, y, w, CrtTheme.Px(20f)),
            new[] { "ARCHIVE", "SETTINGS", "QUIT" },
            new[] { SaveSystem.HasAnySave, true, true });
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

    // ─────────────────────────────────────────────────────────────
    // 蓝途王子风格：建筑蓝图 + 嵌套门框 + 虚掩门缝微光
    // ─────────────────────────────────────────────────────────────

    private static Texture2D doorArtTex;
    private static Texture2D doorGlowTex;

    private void OnDestroy()
    {
        if (doorArtTex != null) { Destroy(doorArtTex); doorArtTex = null; }
        if (doorGlowTex != null) { Destroy(doorGlowTex); doorGlowTex = null; }
    }

    private static void DrawDoorwayArtwork(float leftBound, float sw, float sh)
    {
        float areaW = sw - leftBound;
        if (areaW < CrtTheme.Px(240f) || sh < CrtTheme.Px(300f)) return;

        EnsureDoorwayTextures();

        float maxH = sh * 0.74f;
        float maxW = areaW * 0.74f;
        float artH = Mathf.Min(maxH, maxW * 1.25f);
        float artW = artH * 0.8f;
        var rect = new Rect(
            Mathf.Round(leftBound + (areaW - artW) * 0.5f),
            Mathf.Round((sh - artH) * 0.46f),
            Mathf.Round(artW),
            Mathf.Round(artH));

        var prev = GUI.color;
        float pulse = 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 1.15f);
        GUI.color = new Color(1f, 1f, 1f, pulse);
        GUI.DrawTexture(rect, doorGlowTex);
        GUI.color = Color.white;
        GUI.DrawTexture(rect, doorArtTex);
        GUI.color = prev;
    }

    private static void EnsureDoorwayTextures()
    {
        if (doorArtTex != null && doorGlowTex != null) return;

        const int W = 512, H = 640;
        doorArtTex = new Texture2D(W, H, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        doorGlowTex = new Texture2D(W, H, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var artPx = new Color32[W * H];
        var glowPx = new Color32[W * H];
        Color cyan = CrtTheme.Done;
        Color ink = CrtTheme.Ink;
        Color steel = CrtTheme.InkDim;

        for (int py = 0; py < H; py++)
        {
            float y = (py + 0.5f) / H * 2.5f - 1.25f;
            for (int px = 0; px < W; px++)
            {
                float x = (px + 0.5f) / W * 2f - 1f;
                int idx = py * W + px;

                // 1) 淡蓝图底网格（随径向渐隐）
                float rDist = Mathf.Sqrt(x * x * 1.1f + y * y * 0.7f);
                float radialMask = Mathf.Clamp01(1f - Smooth01(0.45f, 1.15f, rDist));
                float gx = Mathf.Abs(Mathf.Repeat(x + 1f, 0.25f) - 0.125f);
                float gy = Mathf.Abs(Mathf.Repeat(y + 1.25f, 0.25f) - 0.125f);
                float gridLine = Mathf.Max(
                    1f - Smooth01(0f, 0.0055f, gx),
                    1f - Smooth01(0f, 0.0055f, gy));
                float gAlpha = gridLine * radialMask * 0.14f;

                // 2) 外层建筑制图框 + 延伸十字线
                float outerBox = BoxStroke(x, y, -0.78f, 0.78f, -0.92f, 0.94f, 0.0045f);
                float extX = Mathf.Max(
                    SegStroke(x, y, -0.88f, 0.94f, -0.78f, 0.94f, 0.004f),
                    SegStroke(x, y, 0.78f, 0.94f, 0.88f, 0.94f, 0.004f));
                float extY = Mathf.Max(
                    SegStroke(x, y, -0.78f, 0.94f, -0.78f, 1.03f, 0.004f),
                    SegStroke(x, y, 0.78f, 0.94f, 0.78f, 1.03f, 0.004f));

                // 顶部菱形钥匙孔徽记
                float dia = Mathf.Max(
                    SegStroke(x, y, 0f, 1.05f, 0.06f, 0.94f, 0.0045f),
                    Mathf.Max(
                        SegStroke(x, y, 0.06f, 0.94f, 0f, 0.83f, 0.0045f),
                        Mathf.Max(
                            SegStroke(x, y, 0f, 0.83f, -0.06f, 0.94f, 0.0045f),
                            SegStroke(x, y, -0.06f, 0.94f, 0f, 1.05f, 0.0045f))));

                // 3) 三重嵌套门框（层层递进的空间阈值）
                float f1 = ArchStroke(x, y, 0.58f, -0.66f, 0.76f, 0.0045f);
                float f2 = ArchStroke(x, y, 0.46f, -0.66f, 0.63f, 0.0045f);
                float f3 = ArchStroke(x, y, 0.34f, -0.66f, 0.50f, 0.0065f);

                // 地面基准线
                float floorLine = SegStroke(x, y, -0.86f, -0.66f, 0.86f, -0.66f, 0.005f);

                // 4) 门缝光柱 + 地面投影光斑（Glow 贴图）
                float inGap = (x >= 0.08f && x <= 0.335f && y >= -0.655f && y <= 0.495f) ? 1f : 0f;
                float gapGrad = inGap * Mathf.Clamp01((x - 0.06f) / 0.28f);

                // 地面斜投光斑梯形 (y: -0.66 -> -1.08)
                float beam = 0f;
                if (y < -0.66f && y > -1.08f)
                {
                    float t = (-0.66f - y) / 0.42f;
                    float leftE = Mathf.Lerp(0.08f, -0.18f, t);
                    float rightE = Mathf.Lerp(0.34f, 0.72f, t);
                    if (x >= leftE && x <= rightE)
                    {
                        float edgeFade = Mathf.Clamp01(Mathf.Min(x - leftE, rightE - x) / 0.08f);
                        beam = (1f - t) * (1f - t) * edgeFade * 0.52f;
                    }
                }
                // 中心柔和光晕
                float halo = Mathf.Exp(-((x - 0.22f) * (x - 0.22f) * 8f + (y + 0.1f) * (y + 0.1f) * 3.5f)) * 0.35f;
                float glowVal = Mathf.Clamp01(gapGrad * 0.88f + beam + halo);
                Color gCol = Color.Lerp(cyan, Color.white, gapGrad * 0.65f);
                glowPx[idx] = new Color(gCol.r, gCol.g, gCol.b, glowVal);

                // 5) 虚掩的门板（左铰链 -0.34，向内打开到 x = +0.09）
                bool insideDoor = false;
                if (x >= -0.338f && x <= 0.09f)
                {
                    float dt = (x + 0.338f) / 0.428f;
                    float topY = Mathf.Lerp(0.495f, 0.415f, dt);
                    float botY = Mathf.Lerp(-0.655f, -0.595f, dt);
                    if (y >= botY && y <= topY) insideDoor = true;
                }
                float doorEdge = Mathf.Max(
                    Mathf.Max(
                        SegStroke(x, y, -0.338f, 0.495f, 0.09f, 0.415f, 0.006f),
                        SegStroke(x, y, -0.338f, -0.655f, 0.09f, -0.595f, 0.006f)),
                    SegStroke(x, y, 0.09f, 0.415f, 0.09f, -0.595f, 0.007f));
                // 门把手小横杠
                float handle = SegStroke(x, y, 0.01f, -0.10f, 0.055f, -0.10f, 0.007f);

                // 6) 底部四个房间蓝图节点（致敬房间串联玩法）
                float nodes = 0f;
                float activeNode = 0f;
                float ny = -0.82f;
                float[] nxs = { -0.30f, -0.10f, 0.10f, 0.30f };
                for (int i = 0; i < nxs.Length; i++)
                {
                    float b = BoxStroke(x, y, nxs[i] - 0.045f, nxs[i] + 0.045f, ny - 0.045f, ny + 0.045f, 0.0045f);
                    if (i == 0) activeNode = Mathf.Max(activeNode, b);
                    else nodes = Mathf.Max(nodes, b);
                    if (i < nxs.Length - 1)
                        nodes = Mathf.Max(nodes, SegStroke(x, y, nxs[i] + 0.045f, ny, nxs[i + 1] - 0.045f, ny, 0.004f));
                }

                // 合成线稿层
                Color outC = new Color(0f, 0f, 0f, 0f);
                if (insideDoor) outC = new Color(0.04f, 0.05f, 0.07f, 0.94f);
                outC = BlendOver(outC, new Color(steel.r, steel.g, steel.b, gAlpha));
                outC = BlendOver(outC, new Color(steel.r, steel.g, steel.b, Mathf.Max(outerBox, Mathf.Max(extX, extY)) * 0.40f));
                outC = BlendOver(outC, new Color(steel.r, steel.g, steel.b, Mathf.Max(f1, floorLine) * 0.45f));
                outC = BlendOver(outC, new Color(ink.r, ink.g, ink.b, f2 * 0.55f));
                outC = BlendOver(outC, new Color(ink.r, ink.g, ink.b, Mathf.Max(f3, doorEdge) * 0.92f));
                outC = BlendOver(outC, new Color(cyan.r, cyan.g, cyan.b, Mathf.Max(dia, Mathf.Max(handle, activeNode)) * 0.95f));
                outC = BlendOver(outC, new Color(steel.r, steel.g, steel.b, nodes * 0.60f));
                artPx[idx] = outC;
            }
        }

        doorArtTex.SetPixels32(artPx);
        doorArtTex.Apply();
        doorGlowTex.SetPixels32(glowPx);
        doorGlowTex.Apply();
    }

    private static Color BlendOver(Color dst, Color src)
    {
        float a = src.a + dst.a * (1f - src.a);
        if (a <= 0.0001f) return new Color(0f, 0f, 0f, 0f);
        return new Color(
            (src.r * src.a + dst.r * dst.a * (1f - src.a)) / a,
            (src.g * src.a + dst.g * dst.a * (1f - src.a)) / a,
            (src.b * src.a + dst.b * dst.a * (1f - src.a)) / a,
            a);
    }

    private static float SegStroke(float x, float y, float x0, float y0, float x1, float y1, float halfThick)
    {
        float dx = x1 - x0, dy = y1 - y0;
        float len2 = dx * dx + dy * dy;
        float t = len2 > 0.00001f ? Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / len2) : 0f;
        float px = x0 + t * dx - x;
        float py = y0 + t * dy - y;
        float d = Mathf.Sqrt(px * px + py * py);
        return 1f - Smooth01(halfThick * 0.4f, halfThick * 1.4f, d);
    }

    private static float Smooth01(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    private static float BoxStroke(float x, float y, float x0, float x1, float y0, float y1, float halfThick)
    {
        return Mathf.Max(
            Mathf.Max(SegStroke(x, y, x0, y0, x1, y0, halfThick), SegStroke(x, y, x0, y1, x1, y1, halfThick)),
            Mathf.Max(SegStroke(x, y, x0, y0, x0, y1, halfThick), SegStroke(x, y, x1, y0, x1, y1, halfThick)));
    }

    private static float ArchStroke(float x, float y, float halfW, float botY, float topY, float halfThick)
    {
        return Mathf.Max(
            SegStroke(x, y, -halfW, topY, halfW, topY, halfThick),
            Mathf.Max(SegStroke(x, y, -halfW, botY, -halfW, topY, halfThick), SegStroke(x, y, halfW, botY, halfW, topY, halfThick)));
    }
}
