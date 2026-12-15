using UnityEngine;

/// <summary>
/// 菜单小件（暂停菜单与主菜单共用）：终端风格的按钮 / 滑条 / 开关，以及"设置"页本身。
/// 全部走 IMGUI + CrtTheme，与 HUD、回收商店是同一套画法；菜单组件挂在一个空物体上就能画，
/// 不需要在场景里摆 Canvas。
///
/// 【排版定式（2026-12-16）】按钮文字居中、底板不再存在：一行文字 + 一条随文字收窄的分隔细线，
/// 悬停时才浮出切角柔光。主标签中文走 Noto、英文走 BebasNeue 大字距，副行一律居中；
/// 档位 / 时间 / 状态做成居中副行，不用"左标签 + 右侧数值"的表格。
///
/// 鼠标交互沿用回收商店的做法（见 SalvageShop.OnGUI）：整行可点、按下即算点击（ev.Use），
/// 不等抬起——FPS 里的菜单是"点一下就走"的东西，按住没有意义。
/// 滑条是唯一要按住拖的件：用 GUIUtility.hotControl 记住"正被拖着的是我"，拖出轨道也继续跟手。
/// </summary>
public static class MenuUi
{
    /// <summary>按钮行高（720p 基准，随屏幕等比放大）。主标签 + 副行需要两行的高度。</summary>
    public const float RowH = 48f;
    public const float RowGap = 18f;

    /// <summary>按屏幕居中的矩形（尺寸按 720p 基准给）。</summary>
    public static Rect Centered(float w, float h)
    {
        float W = CrtTheme.Px(w), H = CrtTheme.Px(h);
        return new Rect(Mathf.Round((Screen.width - W) * 0.5f), Mathf.Round((Screen.height - H) * 0.5f), W, H);
    }

    /// <summary>整屏压暗。菜单盖在游戏画面上时先把画面压下去一档，文字才读得清。</summary>
    public static void Dim(float alpha = 0.62f)
    {
        CrtTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, alpha));
    }

    /// <summary>
    /// 按钮行宽（与 <see cref="Button"/> 同一套量法）：文字宽 + 内边距，受 <paramref name="maxW"/> 限制。
    /// 成组按钮（主菜单档位、暂停菜单）先取本组最大值再统一传宽度，几行才会一样长。
    /// </summary>
    public static float FitWidth(string label, string sub = null, float rowH = RowH, float maxW = 99999f)
    {
        bool cjk = CrtTheme.HasCjk(label) || CrtTheme.HasCjk(sub);
        var big = BigStyle(cjk, rowH, CrtTheme.Ink);
        float textW = CrtTheme.TrackedWidth(label ?? "", big, cjk ? CjkTracking : LatinTracking);
        if (!string.IsNullOrEmpty(sub))
        {
            bool subCjk = CrtTheme.HasCjk(sub);
            var small = SmallStyle(subCjk, CrtTheme.InkDim);
            textW = Mathf.Max(textW, CrtTheme.TrackedWidth(sub, small, subCjk ? CjkSubTracking : LatinSubTracking));
        }
        float padX = Mathf.Clamp(maxW - textW, CrtTheme.Px(28f), CrtTheme.Px(56f));
        return Mathf.Max(CrtTheme.Px(120f), Mathf.Min(maxW, textW + padX));
    }

    /// <summary>中文标签字距：中文方块字本就有内建间距，再加字距会变得机械（原 1.3 太"排版软件默认"）。</summary>
    private const float CjkTracking = 0.4f;
    private const float LatinTracking = 1.2f;
    private const float CjkSubTracking = 0.4f;
    private const float LatinSubTracking = 0.6f;

    /// <summary>主标签样式：中文走 Noto（不加字距）；英文回到 BebasNeue 压缩大字（艺术字），但字距收紧。</summary>
    private static GUIStyle BigStyle(bool cjk, float rowH, Color c)
    {
        int size = cjk
            ? (rowH >= CrtTheme.Px(44f) ? 15 : 13)
            : (rowH >= CrtTheme.Px(44f) ? 21 : 16);
        return cjk
            ? CrtTheme.Style(size, c, false, false, TextAnchor.MiddleCenter, false, true)
            : CrtTheme.Style(size, c, false, false, TextAnchor.MiddleCenter, true, true);
    }

    /// <summary>副行样式：中文 Noto；英文用打字机衬线（时间戳 / 档位号读起来像记录在纸上）。</summary>
    private static GUIStyle SmallStyle(bool cjk, Color c)
    {
        return cjk
            ? CrtTheme.Style(10, c, false, false, TextAnchor.MiddleCenter)
            : CrtTheme.DataStyle(10, c, TextAnchor.MiddleCenter);
    }

    /// <summary>
    /// 文字行按钮（无底板）。
    /// 常态只有一条极淡的分隔细线交代"这是一行"，线的宽度 = 内容宽，所以按钮既不方也不拖长；
    /// 悬停时铺一层低透明度的切角柔光（不描边）、线转冰川青、文字提亮。点击热区仍是整行。
    /// 主标签居中：中文 Noto、英文 BebasNeue 大字距；sub 非空时作为第二行小字（档位、保存时间、一句话说明）。
    /// <paramref name="plateW"/> &gt; 0 时强制用该宽度（成组按钮传同一个值，几行就一样长）。
    /// </summary>
    public static bool Button(Rect r, string label, string sub = null, bool enabled = true, float plateW = -1f)
    {
        bool rightDown;
        return Button(r, label, sub, enabled, plateW, out rightDown);
    }

    /// <summary>
    /// 同上，但额外回报「右键按下」——档位行用它做删除入口（右键 = 删档并弹确认，见 MainMenu）。
    /// 左键照旧是点击；两个键都在热区内、都调 ev.Use()，不会互相穿透。
    /// </summary>
    public static bool Button(Rect r, string label, string sub, bool enabled, float plateW, out bool rightDown)
    {
        rightDown = false;
        var ev = Event.current;
        bool twoLine = !string.IsNullOrEmpty(sub);
        bool cjk = CrtTheme.HasCjk(label) || CrtTheme.HasCjk(sub);

        float fittedW = plateW > 0f ? Mathf.Min(r.width, plateW) : FitWidth(label, sub, r.height, r.width);
        float bodyH = Mathf.Min(r.height, CrtTheme.Px(46f));
        var body = new Rect(
            Mathf.Round(r.x + (r.width - fittedW) * 0.5f),
            Mathf.Round(r.y + (r.height - bodyH) * 0.5f),
            Mathf.Round(fittedW),
            Mathf.Round(bodyH));

        bool hover = enabled && r.Contains(ev.mousePosition);

        // 悬停：一层极淡的切角柔光 + 描边（只画一次；早先 fill 与 edge 分两次画，
        // 等于把同一块板子叠了两遍，边缘发死）
        if (hover)
        {
            CrtTheme.ChamferPlate(body, CrtTheme.Px(9f),
                new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.055f),
                new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.60f));
        }

        // 分隔：短、两端渐隐的细线（常态 30% 宽，悬停 62%）——不再用贯穿整行的实线
        float lineH = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float lineW = body.width * (hover ? 0.62f : 0.30f);
        CrtTheme.Rule(new Rect(body.x + (body.width - lineW) * 0.5f, body.yMax - lineH, lineW, lineH),
            hover
                ? new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.85f)
                : new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, enabled ? 0.20f : 0.07f));

        // 悬停时文字整体右移 2px（细微的"被点到"反馈），不做额外的引导符——行宽最窄时引导符会压到字
        float shift = hover ? CrtTheme.Px(2f) : 0f;

        var textRect = new Rect(body.x + shift, body.y, body.width, body.height - lineH);
        Color c = !enabled ? CrtTheme.InkFaint : (hover ? Color.white : CrtTheme.Ink);
        var bigDraw = BigStyle(cjk, r.height, c);
        if (twoLine)
        {
            CrtTheme.Tracked(new Rect(textRect.x, textRect.y + textRect.height * 0.08f,
                    textRect.width, textRect.height * 0.54f),
                label, bigDraw, cjk ? CjkTracking : LatinTracking, TextAnchor.MiddleCenter, true);

            bool subCjk = CrtTheme.HasCjk(sub);
            Color sc = !enabled ? CrtTheme.InkFaint : (hover ? CrtTheme.Done : CrtTheme.InkDim);
            var smallDraw = SmallStyle(subCjk, sc);
            CrtTheme.Tracked(new Rect(textRect.x, textRect.y + textRect.height * 0.56f,
                    textRect.width, textRect.height * 0.36f),
                sub, smallDraw, subCjk ? CjkSubTracking : LatinSubTracking);
        }
        else
        {
            CrtTheme.Tracked(textRect, label, bigDraw, cjk ? CjkTracking : LatinTracking, TextAnchor.MiddleCenter, true);
        }

        if (hover && ev.type == EventType.MouseDown)
        {
            if (ev.button == 0)
            {
                ev.Use();
                return true;
            }
            if (ev.button == 1)
            {
                ev.Use();
                rightDown = true;
            }
        }
        return false;
    }

    /// <summary>
    /// 一排居中的文字链接（ARCHIVE · SETTINGS · QUIT）。返回被点的索引，没点返回 -1。
    /// 排版同样居中，悬停时该段变白并出现青色下划线。
    /// </summary>
    public static int LinkRow(Rect r, string[] items, bool[] enabled = null)
    {
        if (items == null || items.Length == 0) return -1;

        bool cjk = CrtTheme.HasCjk(string.Join("", items));
        var st = CrtTheme.Style(11, CrtTheme.InkDim, false, !cjk, TextAnchor.MiddleLeft);
        float track = cjk ? 1.4f : 2.2f;
        float gap = CrtTheme.Px(18f);
        float dotW = st.CalcSize(new GUIContent("·")).x;
        float total = 0f;
        for (int i = 0; i < items.Length; i++)
        {
            total += CrtTheme.TrackedWidth(items[i], st, track);
            if (i < items.Length - 1) total += gap * 2f + dotW;
        }

        var ev = Event.current;
        float x = r.x + (r.width - total) * 0.5f;
        int clicked = -1;
        for (int i = 0; i < items.Length; i++)
        {
            bool on = enabled == null || i >= enabled.Length || enabled[i];
            float w = CrtTheme.TrackedWidth(items[i], st, track);
            var hit = new Rect(x, r.y, w, r.height);
            bool hover = on && hit.Contains(ev.mousePosition);

            var seg = CrtTheme.Style(11, !on ? CrtTheme.InkFaint : (hover ? Color.white : CrtTheme.InkDim),
                false, !cjk, TextAnchor.MiddleLeft);
            CrtTheme.Tracked(hit, items[i], seg, track, TextAnchor.MiddleLeft);
            if (hover)
            {
                CrtTheme.Fill(new Rect(hit.x, hit.y + hit.height - CrtTheme.Px(2f), hit.width, CrtTheme.Px(1f)), CrtTheme.Done);
                if (ev.type == EventType.MouseDown && ev.button == 0)
                {
                    ev.Use();
                    clicked = i;
                }
            }

            x += w;
            if (i < items.Length - 1)
            {
                float half = (gap * 2f + dotW) * 0.5f - dotW * 0.5f;
                GUI.Label(new Rect(x + half, r.y, dotW, r.height), "·",
                    CrtTheme.Style(11, CrtTheme.InkFaint, false, !cjk, TextAnchor.MiddleCenter));
                x += gap * 2f + dotW;
            }
        }
        return clicked;
    }

    /// <summary>
    /// 滑条：居中的"标签 · 读数"一行 + 黑曜石轨道 + 冰川青填充 + 亮白游标。
    /// </summary>
    public static float Slider(Rect r, string label, float value, float min, float max, float step, string valueText)
    {
        float lineH = CrtTheme.Px(18f);
        var line = CrtTheme.Style(13, CrtTheme.Ink, false,
            !CrtTheme.HasCjk(label) && !CrtTheme.HasCjk(valueText), TextAnchor.MiddleCenter);
        GUI.Label(new Rect(r.x, r.y, r.width, lineH),
            label + "  <color=#" + ColorUtility.ToHtmlStringRGB(CrtTheme.Done) + ">·  " + valueText + "</color>", line);

        var track = new Rect(r.x + r.width * 0.16f, r.y + lineH + CrtTheme.Px(12f), r.width * 0.68f, CrtTheme.Px(6f));
        int steps = Mathf.Max(1, Mathf.RoundToInt((max - min) / step));
        float tNorm = Mathf.Clamp01((value - min) / Mathf.Max(0.0001f, max - min));
        CrtTheme.Fill(track, new Color(1f, 1f, 1f, 0.12f));
        CrtTheme.Fill(new Rect(track.x, track.y, track.width * tNorm, track.height), CrtTheme.Done);
        float thumbW = CrtTheme.Px(6f);
        float tx = Mathf.Clamp(track.x + track.width * tNorm - thumbW * 0.5f, track.x, track.xMax - thumbW);
        CrtTheme.Fill(new Rect(tx, track.y - CrtTheme.Px(2f), thumbW, track.height + CrtTheme.Px(4f)), Color.white);

        var ev = Event.current;
        var hit = new Rect(r.x, r.y, r.width, track.yMax - r.y);
        int id = GUIUtility.GetControlID(label.GetHashCode(), FocusType.Passive, hit);
        bool mine = GUIUtility.hotControl == id;
        if (hit.Contains(ev.mousePosition))
        {
            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                GUIUtility.hotControl = id;
                mine = true;
            }
            if (mine && (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag))
            {
                float t = Mathf.Clamp01((ev.mousePosition.x - track.x) / track.width);
                value = min + Mathf.Round(t * steps) * step;
                ev.Use();
            }
        }
        if (mine && ev.type == EventType.MouseUp)
        {
            GUIUtility.hotControl = 0;
            ev.Use();
        }
        return Mathf.Clamp(value, min, max);
    }

    /// <summary>
    /// 设置页（暂停菜单与主菜单共用同一份；<paramref name="chinese"/> 决定文案语言，主菜单要英文）。
    /// 返回 true = 玩家点了"返回"。
    /// 每改一项立刻生效并落盘——没有"确定"这一步，也不会因为忘了保存而丢设置。
    /// </summary>
    public static bool SettingsPage(Rect panel, bool chinese = true)
    {
        float x = panel.x + CrtTheme.Px(22f);
        float w = panel.width - CrtTheme.Px(44f);
        float y = panel.y + CrtTheme.Px(38f);
        float row = CrtTheme.Px(60f);

        float v = Slider(new Rect(x, y, w, row), chinese ? "鼠标灵敏度" : "MOUSE SENSITIVITY", GameSettings.Sensitivity,
            GameSettings.SensitivityMin, GameSettings.SensitivityMax, 0.1f, "×" + GameSettings.Sensitivity.ToString("F2"));
        if (!Mathf.Approximately(v, GameSettings.Sensitivity)) { GameSettings.Sensitivity = v; ApplyAndSave(); }
        y += row;

        v = Slider(new Rect(x, y, w, row), chinese ? "主音量" : "MASTER VOLUME", GameSettings.Volume, 0f, 1f, 0.05f,
            Mathf.RoundToInt(GameSettings.Volume * 100f) + "%");
        if (!Mathf.Approximately(v, GameSettings.Volume)) { GameSettings.Volume = v; ApplyAndSave(); }
        y += row;

        // 没调过视野时滑条停在玩家相机此刻的值上（主菜单里没有玩家，报的是预制件原值 60）
        v = Slider(new Rect(x, y, w, row), chinese ? "视野" : "FIELD OF VIEW", GameSettings.EffectiveFov,
            GameSettings.FovMin, GameSettings.FovMax, 5f,
            Mathf.RoundToInt(GameSettings.EffectiveFov) + "°");
        if (!Mathf.Approximately(v, GameSettings.EffectiveFov)) { GameSettings.Fov = v; ApplyAndSave(); }
        y += row + CrtTheme.Px(2f);

        string fsLabel = chinese ? "全屏" : "FULLSCREEN";
        string fsState = chinese ? (GameSettings.Fullscreen == 1 ? "开启" : "关闭")
                                 : (GameSettings.Fullscreen == 1 ? "ON" : "OFF");
        bool fs = Button(new Rect(x, y, w, CrtTheme.Px(44f)), fsLabel, fsState)
            ? GameSettings.Fullscreen != 1
            : GameSettings.Fullscreen == 1;
        if (fs != (GameSettings.Fullscreen == 1)) { GameSettings.Fullscreen = fs ? 1 : 0; ApplyAndSave(); }

        string resetLabel = chinese ? "恢复默认" : "RESET DEFAULTS";
        string backLabel = chinese ? "返回" : "BACK";
        float bw = (w - CrtTheme.Px(14f)) * 0.5f;
        float by = panel.yMax - CrtTheme.Px(56f);
        float bh = CrtTheme.Px(42f);
        float pairW = Mathf.Max(FitWidth(resetLabel, null, bh, bw),
            FitWidth(backLabel, null, bh, bw));
        if (Button(new Rect(x, by, bw, bh), resetLabel, null, true, pairW))
        {
            GameSettings.Sensitivity = 1f;
            GameSettings.Volume = 1f;
            GameSettings.Fov = 0f;
            GameSettings.Fullscreen = -1;
            ApplyAndSave();
        }
        return Button(new Rect(x + bw + CrtTheme.Px(14f), by, bw, bh), backLabel, null, true, pairW);
    }

    private static void ApplyAndSave()
    {
        GameSettings.Apply();
        GameSettings.Save();
    }
}