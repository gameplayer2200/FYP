using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// CRT / 终端风格 UI 主题（IMGUI 共用件）。
/// 放在 FYP.Core：Player（电量条）/ Interaction（提示条）/ Content（任务与图鉴 HUD）三层都要用，
/// 且只依赖 UnityEngine，不引入 UGUI 依赖（UGUI 侧只借这里的字体与配色）。
///
/// 观感三件套：BebasNeue 大字距标题 + NotoSansMonoCJK 等宽正文 + 工业终端配色
/// （炭黑机柜底 / 冷白刻印字 / 冷青光学色）。面板一律「炭底 + 机柜网格 + 切角战术框 + 标题带」，
/// 不画直角整框、不铺实心卡片。
/// 文案语言：主菜单英文，游戏内中文（2026-12-16 定）；英文装饰小件仍可显式指定 ShareTechMono。
/// 字体走 Resources（Assets/Resources/Sourced/Fonts），缺字体时逐级降级，任何一层都不抛异常。
/// </summary>
public static class CrtTheme
{
    // ── 工业终端 & 战术 HUD 调色板（冷青光学色） ──
    // 炭黑机柜 (#12161A80) + 冷白刻印字 (#E7EEF2) + 冷青光学色 (#4FD2E4)；警示用烧橙、危险用锈红
    public static readonly Color Ink = new Color(0.906f, 0.933f, 0.949f);
    public static readonly Color InkDim = new Color(0.545f, 0.596f, 0.639f);
    public static readonly Color InkFaint = new Color(0.365f, 0.404f, 0.443f);
    public static readonly Color Done = new Color(0.310f, 0.824f, 0.894f);
    public static readonly Color Warn = new Color(0.941f, 0.651f, 0.235f);
    public static readonly Color Danger = new Color(0.890f, 0.263f, 0.267f);
    public static readonly Color PanelBg = new Color(0.071f, 0.086f, 0.102f, 0.80f);

    // ── 菜单 / 模态弹窗深色磨砂面板色板 ──
    public static readonly Color BeigeBg = new Color(0.078f, 0.094f, 0.110f, 0.86f);
    public static readonly Color BeigeHeader = new Color(0.106f, 0.125f, 0.145f, 1f);
    public static readonly Color Charcoal = new Color(0.910f, 0.933f, 0.961f, 1f);
    public static readonly Color CharcoalDim = new Color(0.545f, 0.608f, 0.686f, 1f);
    public static readonly Color CharcoalFaint = new Color(0.329f, 0.376f, 0.439f, 1f);

    // ── 字体 ──
    private static Font mono;
    private static Font display;
    private static Font cjk;
    private static Font legacy;

    /// <summary>终端等宽字体（ShareTechMono）：只用于纯英文小件（主菜单辅文、英文代号）。</summary>
    public static Font Mono
    {
        get
        {
            if (mono == null) mono = Resources.Load<Font>("Sourced/Fonts/ShareTechMono-Regular");
            if (mono == null) mono = Legacy;
            return mono;
        }
    }

    /// <summary>旧名保留：Pixel 与 Mono 同为 ShareTechMono。</summary>
    public static Font Pixel { get { return Mono; } }

    /// <summary>建筑粗野主义艺术展示字体（BebasNeue，英文主标题与居中按钮）。</summary>
    public static Font Display
    {
        get
        {
            if (display == null) display = Resources.Load<Font>("Sourced/Fonts/BebasNeue-Regular");
            if (display == null) display = Mono;
            return display;
        }
    }

    /// <summary>中文等宽字（NotoSansMonoCJKsc）作为兜底；正常走系统比例字体，见下。</summary>
    public static Font Cjk
    {
        get
        {
            if (cjkResolved) return cjk;
            cjkResolved = true;
            cjk = OsCjk();
            if (cjk == null) cjk = Resources.Load<Font>("Sourced/Fonts/NotoSansMonoCJKsc-Regular");
            if (cjk == null) cjk = Mono;
            return cjk;
        }
    }

    private static bool cjkResolved;

    /// <summary>
    /// 系统里的比例中文字体。优先级按"有笔画对比、非等宽"来排：
    /// 微软雅黑 → 苹方 → 思源黑 → 黑体。
    /// 为什么优先系统字体：包内的 NotoSansMonoCJKsc 是**等宽**中文——每个字占同样宽度、
    /// 拉丁字母也被拉成同宽，满屏小字时节奏整齐到发硬，正是"终端 demo 味"。比例中文字体
    /// 保留字形原有的疏密，读起来才像有人排过版。取不到就退回包内字体，任何环境都不缺字形。
    /// </summary>
    private static Font OsCjk()
    {
        string[] names =
        {
            "Microsoft YaHei UI", "Microsoft YaHei", "微软雅黑",
            "PingFang SC", "Source Han Sans SC", "Noto Sans CJK SC", "SimHei"
        };
        try
        {
            var f = Font.CreateDynamicFontFromOSFont(names, 16);
            return f != null && f.dynamic ? f : null;
        }
        catch (System.Exception)
        {
            return null;
        }
    }

    private static Font data;

    /// <summary>
    /// 打字机衬线（Courier Prime）：菜单、档案、时间戳、序号等"被记录下来的东西"用它。
    ///
    /// 为什么不用 ShareTechMono：那套无衬线等宽 + 大字距是"科幻终端"的默认长相，
    /// 满屏都是它就变成一眼 AI。打字机衬线带笔画对比与轻微不规则，读起来像人手写/打出来的档案，
    /// 与冷青的机器界面形成"机器在播报、纸面在记录"的层次。
    /// </summary>
    public static Font Data
    {
        get
        {
            if (data == null) data = Resources.Load<Font>("Sourced/Fonts/CourierPrime-Regular");
            if (data == null) data = Mono;
            return data;
        }
    }

    private static Font note;

    /// <summary>手写体（Caveat）：只给"人留下的痕迹"用（批注、便签、页脚短句），一次画面最多一处。</summary>
    public static Font Note
    {
        get
        {
            if (note == null) note = Resources.Load<Font>("Sourced/Fonts/Caveat-var");
            if (note == null) note = Data;
            return note;
        }
    }

    /// <summary>引擎内置字体（最后兜底，保证 HUD 永远不会因为缺字体而不显示）。</summary>
    public static Font Legacy
    {
        get
        {
            if (legacy == null) legacy = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (legacy == null) legacy = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return legacy;
        }
    }

    // ── 分辨率自适应 ──
    // HUD 以 720p 为基准等比放大：1080p→1.5×、1440p→2×、4K→3×。
    // 下限锁 1 = 窗口再小也是 1:1 像素（绝不缩小导致字形与 1px 线发虚）。
    private static float scaleCache = -1f;
    private static int scaleForHeight = -1;

    /// <summary>当前 HUD 缩放系数（按屏幕高度，1.15~3，保证小窗口也有足够字形像素）。</summary>
    public static float Scale
    {
        get
        {
            if (Screen.height == scaleForHeight && scaleCache > 0f) return scaleCache;
            scaleForHeight = Screen.height;
            scaleCache = Mathf.Clamp(Screen.height / 660f, 1.15f, 3f);
            return scaleCache;
        }
    }

    /// <summary>尺寸换算并取整（整数像素才不会出现半像素发虚）。</summary>
    public static float Px(float v)
    {
        return Mathf.Round(v * Scale);
    }

    /// <summary>字号换算（IMGUI 字号必须是整数；下限 13px = 720p 下最小的辅助字仍可读，不再受中文字形约束）。</summary>
    public static int S(float px)
    {
        return Mathf.Max(13, Mathf.RoundToInt(px * Scale));
    }

    // ── 样式缓存（OnGUI 每帧调用，避免每帧 new GUIStyle 的 GC）──
    private static readonly Dictionary<string, GUIStyle> Styles = new Dictionary<string, GUIStyle>();

    /// <summary>
    /// 取一个文本样式（指定字号/颜色/字体家族/对齐）。
    /// 默认族 = 中文等宽（Noto，中英文都能排）；<paramref name="pixel"/> = ShareTechMono（仅纯英文）；
    /// <paramref name="display"/> = BebasNeue（仅英文标题，中文会掉字形，禁止给中文用）。
    /// </summary>
    public static GUIStyle Style(int size, Color color, bool wrap = true, bool pixel = false, TextAnchor anchor = TextAnchor.UpperLeft, bool display = false, bool bold = false)
    {
        int fs = S(size);
        string kind = display ? "d" : (pixel ? "p" : "m");
        string key = kind + (bold ? "B" : "-") + fs + "|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + (wrap ? 1 : 0) + "|" + (int)anchor;
        GUIStyle st;
        if (Styles.TryGetValue(key, out st) && st != null) return st;

        var baseSkin = GUI.skin != null ? GUI.skin.label : new GUIStyle();
        st = new GUIStyle(baseSkin)
        {
            font = display ? Display : (pixel ? Mono : Cjk),
            fontSize = fs,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            wordWrap = wrap,
            richText = true,
            alignment = anchor,
            clipping = TextClipping.Clip,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };
        st.normal.textColor = color;
        st.hover.textColor = color;
        st.active.textColor = color;
        st.focused.textColor = color;
        Styles[key] = st;
        return st;
    }

    /// <summary>打字机衬线样式（Courier Prime）。用于档案式小字：时间戳、序号、代号、页脚。</summary>
    public static GUIStyle DataStyle(int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
    {
        int fs = S(size);
        string key = "t" + fs + "|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + (wrap ? 1 : 0) + "|" + (int)anchor;
        GUIStyle st;
        if (Styles.TryGetValue(key, out st) && st != null) return st;

        var baseSkin = GUI.skin != null ? GUI.skin.label : new GUIStyle();
        st = new GUIStyle(baseSkin)
        {
            font = Data,
            fontSize = fs,
            wordWrap = wrap,
            richText = true,
            alignment = anchor,
            clipping = TextClipping.Clip,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };
        st.normal.textColor = color;
        st.hover.textColor = color;
        st.active.textColor = color;
        st.focused.textColor = color;
        Styles[key] = st;
        return st;
    }

    /// <summary>手写体样式（Caveat）。只用于单行短句，字号至少 14 才读得清。</summary>
    public static GUIStyle NoteStyle(int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        int fs = Mathf.Max(14, S(size));
        string key = "n" + fs + "|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + (int)anchor;
        GUIStyle st;
        if (Styles.TryGetValue(key, out st) && st != null) return st;

        var baseSkin = GUI.skin != null ? GUI.skin.label : new GUIStyle();
        st = new GUIStyle(baseSkin)
        {
            font = Note,
            fontSize = fs,
            wordWrap = false,
            richText = false,
            alignment = anchor,
            clipping = TextClipping.Clip,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };
        st.normal.textColor = color;
        st.hover.textColor = color;
        st.active.textColor = color;
        st.focused.textColor = color;
        Styles[key] = st;
        return st;
    }

    /// <summary>
    /// 字符串里是否含中文（含全角标点、破折号/框线等 CJK 区块字形）。
    /// 用来决定字体族：含中文就必须走 <see cref="Cjk"/>，Bebas / ShareTechMono 没有这些字形。
    /// </summary>
    public static bool HasCjk(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch >= 0x2E80 && ch <= 0x9FFF) return true;   // CJK 部首 / 标点 / 假名 / 汉字
            if (ch >= 0x3000 && ch <= 0x303F) return true;   // CJK 标点（、。《》「」）
            if (ch >= 0xFF00 && ch <= 0xFFEF) return true;   // 全角字符（，：（））
            if (ch >= 0x2500 && ch <= 0x25FF) return true;   // 框线 / 几何（─ ▓ █ ✓）
            if (ch >= 0xF900 && ch <= 0xFAFF) return true;   // 兼容汉字
        }
        return false;
    }

    // ── 字距（IMGUI 没有 letter-spacing，标题与按钮自己排）──
    private static readonly Dictionary<string, float> charWidths = new Dictionary<string, float>();
    private static readonly Dictionary<char, GUIContent> charContents = new Dictionary<char, GUIContent>();

    private static float CharWidth(char ch, GUIStyle st)
    {
        string key = (st.font != null ? st.font.name : "?") + "|" + st.fontSize + "|" + ch;
        float w;
        if (charWidths.TryGetValue(key, out w)) return w;
        w = st.CalcSize(Content(ch)).x;
        charWidths[key] = w;
        return w;
    }

    private static GUIContent Content(char ch)
    {
        GUIContent c;
        if (!charContents.TryGetValue(ch, out c))
        {
            c = new GUIContent(ch.ToString());
            charContents[ch] = c;
        }
        return c;
    }

    /// <summary>整串按字距排开后的宽度（用于居中/贴右）。</summary>
    public static float TrackedWidth(string text, GUIStyle st, float tracking)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        float w = 0f;
        for (int i = 0; i < text.Length; i++) w += CharWidth(text[i], st) + (i > 0 ? tracking : 0f);
        return w;
    }

    /// <summary>
    /// 逐字绘制（带字距）。style 的垂直对齐生效，水平对齐由 anchor 决定；
    /// 空字符只占位不画。用于主标题与居中按钮的主标签。
    /// </summary>
    public static void Tracked(Rect r, string text, GUIStyle st, float tracking = 2f, TextAnchor anchor = TextAnchor.MiddleCenter, bool shadow = false)
    {
        if (shadow)
        {
            // 深色投影：字后面垫一层近黑，字才从画面里"立"出来（致命公司那种实心感）
            var prevC = GUI.contentColor;
            GUI.contentColor = new Color(0f, 0f, 0f, 0.85f);
            TrackedPass(r, text, st, tracking, anchor, Mathf.Max(1f, Mathf.Round(Scale)));
            GUI.contentColor = prevC;
        }
        TrackedPass(r, text, st, tracking, anchor, 0f);
    }

    private static void TrackedPass(Rect r, string text, GUIStyle st, float tracking, TextAnchor anchor, float offset)
    {
        if (string.IsNullOrEmpty(text)) return;
        float x = r.x + offset;
        if (anchor == TextAnchor.MiddleCenter || anchor == TextAnchor.UpperCenter || anchor == TextAnchor.LowerCenter)
            x = r.x + (r.width - TrackedWidth(text, st, tracking)) * 0.5f + offset;
        else if (anchor == TextAnchor.MiddleRight || anchor == TextAnchor.UpperRight || anchor == TextAnchor.LowerRight)
            x = r.xMax - TrackedWidth(text, st, tracking) + offset;

        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            float w = CharWidth(ch, st);
            if (ch != ' ') GUI.Label(new Rect(x, r.y + offset, w + 2f, r.height), Content(ch), st);
            x += w + tracking;
        }
    }

    /// <summary>普通标签 + 深色投影（不逐字排字距的场合用它）。</summary>
    public static void Label(Rect r, string text, GUIStyle st, bool shadow = true)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (shadow)
        {
            var prevC = GUI.contentColor;
            GUI.contentColor = new Color(0f, 0f, 0f, 0.85f);
            float d = Mathf.Max(1f, Mathf.Round(Scale));
            GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), text, st);
            GUI.contentColor = prevC;
        }
        GUI.Label(r, text, st);
    }

    // ── 贴图 ──
    private static Texture2D white;
    private static Texture2D scan;

    /// <summary>1×1 白纹理：所有实底/描边都靠 GUI.color 上色，避免按颜色建贴图。</summary>
    public static Texture2D White
    {
        get
        {
            if (white == null)
            {
                white = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                white.SetPixel(0, 0, Color.white);
                white.Apply();
            }
            return white;
        }
    }

    /// <summary>16×16 YoRHa 战术网格纹理，Repeat 平铺（替代旧 CRT 粗黑扫描线）。</summary>
    public static Texture2D ScanTex
    {
        get
        {
            if (scan == null)
            {
                const int N = 16;
                scan = new Texture2D(N, N, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Point
                };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                {
                    for (int x = 0; x < N; x++)
                    {
                        bool line = x == 0 || y == 0;
                        bool node = x == 0 && y == 0;
                        byte a = node ? (byte)255 : (line ? (byte)110 : (byte)0);
                        px[y * N + x] = new Color32(0, 0, 0, a);
                    }
                }
                scan.SetPixels32(px);
                scan.Apply();
            }
            return scan;
        }
    }

    /// <summary>实心矩形（tint 由 GUI.color 完成）。</summary>
    public static void Fill(Rect r, Color c)
    {
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, White);
        GUI.color = prev;
    }

    // ── 圆角块（电量电池这类"器件"图标需要圆角，面板/边框仍走直角）──
    private static readonly Dictionary<int, Texture2D> roundCache = new Dictionary<int, Texture2D>();

    /// <summary>
    /// 圆角实心块贴图（按半径缓存）。用圆角矩形的有向距离场生成，
    /// 中间留 2px 可拉伸区，配合 <see cref="RoundFill"/> 做九宫格绘制。
    /// </summary>
    public static Texture2D RoundSolid(int radius)
    {
        int rad = Mathf.Clamp(radius, 1, 48);
        Texture2D t;
        if (roundCache.TryGetValue(rad, out t) && t != null) return t;

        int size = rad * 2 + 2;
        t = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[size * size];
        float half = size * 0.5f;
        float r = rad;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - half;
                float dy = y + 0.5f - half;
                float qx = Mathf.Abs(dx) - (half - r);
                float qy = Mathf.Abs(dy) - (half - r);
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                float a = Mathf.Clamp01(0.5f - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        t.SetPixels32(px);
        t.Apply();
        roundCache[rad] = t;
        return t;
    }

    /// <summary>九宫格铺一张圆角贴图（四角不变形、四边与中心拉伸）。</summary>
    private static void Round9(Rect dst, Texture2D tex, float cornerPx, float midPx)
    {
        float s = tex.width;
        float u0 = 0f, u1 = cornerPx / s, u2 = (cornerPx + midPx) / s, u3 = 1f;
        float[] us = { u0, u1, u2, u3 };
        float[] xs = { dst.x, dst.x + cornerPx, dst.xMax - cornerPx, dst.xMax };
        float[] ys = { dst.y, dst.y + cornerPx, dst.yMax - cornerPx, dst.yMax };
        for (int iy = 0; iy < 3; iy++)
        {
            for (int ix = 0; ix < 3; ix++)
            {
                var d = new Rect(xs[ix], ys[iy], xs[ix + 1] - xs[ix], ys[iy + 1] - ys[iy]);
                if (d.width <= 0f || d.height <= 0f) continue;
                // 圆角矩形上下左右对称，v 不必翻转
                var uv = new Rect(us[ix], us[iy], us[ix + 1] - us[ix], us[iy + 1] - us[iy]);
                GUI.DrawTextureWithTexCoords(d, tex, uv);
            }
        }
    }

    /// <summary>圆角实心块（tint 由 GUI.color 完成，内部会临时改回）。</summary>
    public static void RoundFill(Rect r, Color c, int radius)
    {
        if (r.width <= 0f || r.height <= 0f) return;
        var tex = RoundSolid(radius);
        var prev = GUI.color;
        GUI.color = c;
        Round9(r, tex, Mathf.Min(radius, r.width * 0.5f), 2f);
        GUI.color = prev;
    }

    /// <summary>圆角描边（外壳用）。IMGUI 的 alpha 混合不能"擦除"，所以描边是独立的环形贴图，不是"铺满再挖空"。</summary>
    public static void RoundBorder(Rect r, Color c, int radius, float thickness)
    {
        if (r.width <= 0f || r.height <= 0f) return;
        int rad = Mathf.Clamp(radius, 1, 48);
        int th = Mathf.Clamp(Mathf.RoundToInt(thickness), 1, 12);
        var tex = RoundRing(rad, th);
        var prev = GUI.color;
        GUI.color = c;
        // 九宫格切片必须与贴图内部布局严格一致：
        // 环形贴图的角区边长是 CornerOf(rad, th)，中段固定 2px（见 RoundRing）。
        // 传错会让四个角被切掉一部分，外壳看起来像"括号"而不是圆角矩形。
        Round9(r, tex, CornerOf(rad, th), 2f);
        GUI.color = prev;
    }

    private static readonly Dictionary<int, Texture2D> ringCache = new Dictionary<int, Texture2D>();

    private static readonly Dictionary<int, Texture2D> exactRingCache = new Dictionary<int, Texture2D>();

    /// <summary>
    /// 按目标尺寸**1:1 生成**的圆角描边（不做九宫格拉伸）。
    ///
    /// 为什么需要这个：环形贴图的中段横向切片里同时含左、右两条边，
    /// 九宫格把它横向拉伸时两条边会一起被拉宽/错位，窄尺寸（如 34×58 的电池）
    /// 上直接糊成"括号"。这类小器件尺寸固定、数量极少，按实际像素生成一次再缓存，
    /// 既准确又只多一张 34×58 的贴图。
    /// </summary>
    public static void RoundBorderExact(Rect r, Color c, int radius, float thickness)
    {
        if (r.width <= 0f || r.height <= 0f) return;
        int w = Mathf.Max(2, Mathf.RoundToInt(r.width));
        int h = Mathf.Max(2, Mathf.RoundToInt(r.height));
        int rad = Mathf.Clamp(radius, 1, Mathf.Min(w, h) / 2);
        int th = Mathf.Clamp(Mathf.RoundToInt(thickness), 1, Mathf.Min(w, h) / 2);

        int key = ((w * 512 + h) * 64 + rad) * 16 + th;
        Texture2D t;
        if (!exactRingCache.TryGetValue(key, out t) || t == null)
        {
            t = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            // 圆角矩形环的有向距离场：盒心线 = 半径 rad、半尺寸 (w/2 - th/2, h/2 - th/2)
            float bx = w * 0.5f - th * 0.5f;
            float by = h * 0.5f - th * 0.5f;
            float rIn = Mathf.Max(0.5f, rad - th * 0.5f);
            float hr = th * 0.5f;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f) - (bx - rIn);
                    float dy = Mathf.Abs(y + 0.5f - h * 0.5f) - (by - rIn);
                    float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - rIn;
                    float a = Mathf.Clamp01(hr - Mathf.Abs(d) + 0.5f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            t.SetPixels32(px);
            t.Apply();
            exactRingCache[key] = t;
        }

        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), w, h), t);
        GUI.color = prev;
    }

    // ── 切角底板（按钮底：四角斜切，不用方正的边框块）──
    private static readonly Dictionary<string, Texture2D> plateCache = new Dictionary<string, Texture2D>();

    /// <summary>
    /// 切角底板贴图：白色 + alpha 形状，四角按 <paramref name="c"/> 斜切。
    /// outline = true 时只保留 1px 外缘（描边另画一张，IMGUI 的混合不能"铺满再挖空"）。
    /// </summary>
    private static Texture2D PlateTex(int w, int h, int c, bool outline)
    {
        string key = w + "x" + h + "|" + c + "|" + (outline ? 1 : 0);
        Texture2D t;
        if (plateCache.TryGetValue(key, out t) && t != null) return t;

        t = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,   // 斜边要抗锯齿，硬边反而显脏
        };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Min(x + 0.5f, w - (x + 0.5f));
                float dy = Mathf.Min(y + 0.5f, h - (y + 0.5f));
                float s = dx + dy - c;          // 形状的有向距离（>=0 在内）
                float a;
                if (outline)
                {
                    float edge = Mathf.Min(s, dx, dy);
                    a = s >= 0f ? Mathf.Clamp01(1.5f - edge) : 0f;
                }
                else
                {
                    a = Mathf.Clamp01(s + 0.5f);
                }
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        t.SetPixels32(px);
        t.Apply();
        plateCache[key] = t;
        return t;
    }

    /// <summary>切角底板（按钮 / 列表行底）：<paramref name="chamfer"/> = 斜切边长（像素）。</summary>
    public static void ChamferPlate(Rect r, float chamfer, Color fill, Color edge)
    {
        if (r.width < 4f || r.height < 4f) return;
        int w = Mathf.Max(4, Mathf.RoundToInt(r.width));
        int h = Mathf.Max(4, Mathf.RoundToInt(r.height));
        int c = Mathf.Clamp(Mathf.RoundToInt(chamfer), 2, Mathf.Max(2, Mathf.Min(w, h) / 2));
        var dst = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), w, h);

        var prev = GUI.color;
        if (fill.a > 0.001f)
        {
            GUI.color = fill;
            GUI.DrawTexture(dst, PlateTex(w, h, c, false));
        }
        if (edge.a > 0.001f)
        {
            GUI.color = edge;
            GUI.DrawTexture(dst, PlateTex(w, h, c, true));
        }
        GUI.color = prev;
    }

    /// <summary>
    /// 手机状态栏式电池图标：圆角外壳 + 右侧电极 + 4 格电量。
    /// 充电时下一格呼吸闪烁（表示正在灌入），空格保留淡底，低电量由调用方把颜色换成警示色。
    /// </summary>
    public static void DrawBatteryIcon(Rect r, float ratio, Color c, bool charging)
    {
        if (r.width < 8f || r.height < 6f) return;

        float t = Mathf.Max(1f, Mathf.Round(Scale));
        float bodyW = r.width - t * 2.2f;
        var body = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(bodyW), Mathf.Round(r.height));
        int rad = Mathf.Max(2, Mathf.RoundToInt(body.height * 0.24f));

        // 外壳与电极（电极在右侧，宽度约 2 个线宽）
        RoundBorderExact(body, new Color(c.r, c.g, c.b, c.a * 0.9f), rad, t);
        float nubH = Mathf.Max(2f, Mathf.Round(body.height * 0.36f));
        var nub = new Rect(body.xMax + t * 0.5f, Mathf.Round(body.y + (body.height - nubH) * 0.5f),
            Mathf.Max(2f, Mathf.Round(t * 1.6f)), nubH);
        RoundFill(nub, new Color(c.r, c.g, c.b, c.a * 0.9f), Mathf.Max(1, Mathf.RoundToInt(t * 0.8f)));

        // 内腔分格
        float pad = t * 1.6f;
        var inner = new Rect(body.x + pad, body.y + pad, body.width - pad * 2f, body.height - pad * 2f);
        if (inner.width <= 4f || inner.height <= 2f) return;

        const int cells = 4;
        float gap = Mathf.Max(1f, Mathf.Round(t * 0.9f));
        float cellW = (inner.width - gap * (cells - 1)) / cells;
        int lit = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(ratio) * cells), 0, cells);
        int flow = charging && lit < cells ? lit : -1;
        const float flowAlpha = 0.34f;      // 充电中那一格：常亮半透明，不闪（游戏内 HUD 不放常驻动效）

        for (int i = 0; i < cells; i++)
        {
            var cell = new Rect(Mathf.Round(inner.x + i * (cellW + gap)), Mathf.Round(inner.y),
                Mathf.Round(cellW), Mathf.Round(inner.height));
            if (i < lit) RoundFill(cell, c, 1);
            else if (i == flow) RoundFill(cell, new Color(c.r, c.g, c.b, c.a * flowAlpha), 1);
            else RoundFill(cell, new Color(1f, 1f, 1f, 0.07f * c.a), 1);
        }
    }

    /// <summary>圆角矩形"边框环"贴图（有向距离场生成，按半径+线宽缓存）。</summary>
    private static Texture2D RoundRing(int radius, int thickness)
    {
        int key = radius * 100 + thickness;
        Texture2D t;
        if (ringCache.TryGetValue(key, out t) && t != null) return t;

        // 贴图布局（九宫格切片就按这个算，两边必须一致）：
        //   角区 = CornerOf(radius, thickness)，中段 = 2px
        int corner = CornerOf(radius, thickness);
        int size = corner * 2 + 2;
        t = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        // 描边中心线 = 圆角矩形（半径 radius、半边长 half - thickness/2），
        // 环 = 到中心线的距离落在 ±thickness/2 内。
        float half = size * 0.5f;
        float box = half - thickness * 0.5f;
        float r = Mathf.Max(0.5f, radius - thickness * 0.5f);
        float hr = Mathf.Max(0.5f, thickness * 0.5f);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - half);
                float dy = Mathf.Abs(y + 0.5f - half);
                float qx = dx - (box - r);
                float qy = dy - (box - r);
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                float a = Mathf.Clamp01(0.5f + (hr - Mathf.Abs(d)));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        t.SetPixels32(px);
        t.Apply();
        ringCache[key] = t;
        return t;
    }

    /// <summary>环形贴图的角区边长（RoundRing 与 RoundBorder 必须用同一个公式）。</summary>
    private static int CornerOf(int radius, int thickness)
    {
        return Mathf.Max(2, Mathf.RoundToInt(radius + thickness * 0.5f) + 1);
    }

    private static readonly Dictionary<string, Texture2D> glyphCache = new Dictionary<string, Texture2D>();

    /// <summary>
    /// 像素图标：rows 每行等宽的 '.'=透明、其它=实心。
    ///
    /// 实现是"先把字符网格烘成一张小贴图，再整张缩放画上去"，而不是逐格 DrawTexture：
    /// 逐格画时每格都要取整到设备像素（防半像素缝），22px 画 9 列时每格只剩 2px，
    /// 格与格之间就会露出缝，箭头看起来是一串点。烘成贴图后由采样器负责插值，边缘连续。
    /// </summary>
    public static void PixelGlyph(Rect r, string[] rows, Color c)
    {
        if (rows == null || rows.Length == 0 || r.width <= 0f || r.height <= 0f) return;
        int cols = 0;
        for (int i = 0; i < rows.Length; i++) if (rows[i] != null && rows[i].Length > cols) cols = rows[i].Length;
        if (cols == 0) return;

        string key = cols + "x" + rows.Length + ":" + string.Join("|", rows);
        Texture2D t;
        if (!glyphCache.TryGetValue(key, out t) || t == null)
        {
            t = new Texture2D(cols, rows.Length, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point,   // 像素图标要硬边，不能模糊
            };
            var px = new Color32[cols * rows.Length];
            for (int y = 0; y < rows.Length; y++)
            {
                string row = rows[y] ?? "";
                for (int x = 0; x < cols; x++)
                {
                    bool on = x < row.Length && row[x] != '.' && row[x] != ' ';
                    // 贴图 y 向上，字符行 y 向下 → 翻转
                    px[(rows.Length - 1 - y) * cols + x] = new Color32(255, 255, 255, on ? (byte)255 : (byte)0);
                }
            }
            t.SetPixels32(px);
            t.Apply();
            glyphCache[key] = t;
        }

        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height)), t);
        GUI.color = prev;
    }

    /// <summary>描边（线宽随 HUD 缩放，且取整防糊）。</summary>
    public static void Border(Rect r, Color c)
    {
        float t = Mathf.Max(1f, Mathf.Round(Scale));
        Fill(new Rect(r.x, r.y, r.width, t), c);
        Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
        Fill(new Rect(r.x, r.y, t, r.height), c);
        Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
    }

    /// <summary>
    /// 战术框：切角描边（1.5px 抗锯齿）+ 往里一圈细线。
    /// 双线是"装甲板"读感的一部分：外线是板边，内线是倒角。
    /// </summary>
    public static void Frame(Rect r, Color c, float chamfer = 10f)
    {
        ChamferPlate(r, chamfer, Color.clear, c);
        float inset = Mathf.Max(2f, Px(3f));
        if (r.width > inset * 4f && r.height > inset * 4f)
            ChamferPlate(new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f),
                Mathf.Max(2f, chamfer - inset), Color.clear, new Color(c.r, c.g, c.b, c.a * 0.32f));
    }

    /// <summary>
    /// 切角描边的"擦出"版：<paramref name="k"/> 从 0 到 1 时描边自左向右显形。
    /// 面板开机时用它代替一帧到位的 <see cref="Frame"/>（配套见 UiFx.PanelBoot）。
    /// </summary>
    public static void FrameWipe(Rect r, Color c, float chamfer, float k)
    {
        if (r.width < 4f || r.height < 4f) return;
        k = Mathf.Clamp01(k);
        if (k <= 0f) return;
        int w = Mathf.Max(4, Mathf.RoundToInt(r.width));
        int h = Mathf.Max(4, Mathf.RoundToInt(r.height));
        int ch = Mathf.Clamp(Mathf.RoundToInt(chamfer), 2, Mathf.Max(2, Mathf.Min(w, h) / 2));
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(w * k), h),
            PlateTex(w, h, ch, true), new Rect(0f, 0f, k, 1f));
        GUI.color = prev;
    }

    /// <summary>YoRHa 网格覆盖（16×16 细格；按设备像素平铺）。</summary>
    public static void Scan(Rect r, float alpha = 0.06f)
    {
        if (r.height <= 0f || r.width <= 0f) return;
        var prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha);
        GUI.DrawTextureWithTexCoords(r, ScanTex, new Rect(0f, 0f, r.width / 16f, r.height / 16f));
        GUI.color = prev;
    }

    /// <summary>YoRHa 双线分隔符（带两端小方块）。</summary>
    public static void DoubleRule(float x, float y, float w, Color c, bool ticks = true)
    {
        float t = Mathf.Max(1f, Mathf.Round(Scale));
        float gap = Mathf.Max(2f, Px(2f));
        Fill(new Rect(x, y, w, t), c);
        Fill(new Rect(x, y + t + gap, w, t), new Color(c.r, c.g, c.b, c.a * 0.45f));
        if (ticks)
        {
            float sq = Mathf.Max(3f, Px(4f));
            Fill(new Rect(x, y - (sq - t) * 0.5f, sq, sq), c);
            Fill(new Rect(x + w - sq, y - (sq - t) * 0.5f, sq, sq), c);
        }
    }

    private static Texture2D fadeRule;

    /// <summary>两端渐隐的细线贴图（96×1，白 alpha 渐变；颜色由 GUI.color 上色）。</summary>
    private static Texture2D FadeRuleTex
    {
        get
        {
            if (fadeRule != null) return fadeRule;
            const int N = 96;
            fadeRule = new Texture2D(N, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[N];
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1);
                float a = Mathf.Min(Mathf.Clamp01(t / 0.18f), Mathf.Clamp01((1f - t) / 0.18f));
                a = a * a * (3f - 2f * a);      // 两端用 smoothstep 淡出，中段实心
                px[i] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            fadeRule.SetPixels32(px);
            fadeRule.Apply();
            return fadeRule;
        }
    }

    /// <summary>
    /// 两端渐隐的细线（1px）。所有"分隔"都用它，不用一条从这头贯到那头的实线——
    /// 满屏等长实线是最强的"表格/模板"感来源，渐隐线把视线交给内容而不是框。
    /// </summary>
    public static void Rule(Rect r, Color c)
    {
        if (r.width < 2f || r.height <= 0f) return;
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, FadeRuleTex, ScaleMode.StretchToFill, true);
        GUI.color = prev;
    }

    /// <summary>
    /// HUD 面板（机体装甲板）：炭钢底板 + 板厚倒角 + 铆钉 + 双线切角框 + 铭牌标题带。
    /// 调用方按原来的版式排内容即可（标题带高度 22，内容从 y+27 起）。
    /// </summary>
    public static void Panel(Rect r, string title = null, float bgAlpha = -1f)
    {
        float a = bgAlpha >= 0f ? bgAlpha : 0.84f;
        CrtChassis.Plate(r, Px(10f), a);
        Frame(r, new Color(InkDim.r, InkDim.g, InkDim.b, 0.52f), Px(10f));
        CrtChassis.Rivets(r, Px(7f), new Color(InkDim.r, InkDim.g, InkDim.b, 1f));

        if (!string.IsNullOrEmpty(title))
        {
            float t = Mathf.Max(1f, Mathf.Round(Scale));
            CrtChassis.Nameplate(new Rect(r.x + t, r.y + t, r.width - t * 2f, Px(22f)), title, null, 22f, 11f);
        }
    }

    /// <summary>
    /// 弹窗 / 菜单面板（机体检修面板）：投影 + 装甲底板 + 铆钉 + 双线切角框 + 铭牌标题带（30 高）。
    /// </summary>
    public static void LightPanel(Rect r, string title = null)
    {
        float off = Px(8f);
        Fill(new Rect(r.x + off, r.y + off, r.width, r.height), new Color(0f, 0f, 0f, 0.45f));
        CrtChassis.Plate(r, Px(12f), 0.93f);
        Frame(r, new Color(InkDim.r, InkDim.g, InkDim.b, 0.56f), Px(12f));
        CrtChassis.Rivets(r, Px(8f), new Color(InkDim.r, InkDim.g, InkDim.b, 1f));

        if (!string.IsNullOrEmpty(title))
        {
            float t = Mathf.Max(1f, Mathf.Round(Scale));
            CrtChassis.Nameplate(new Rect(r.x + t, r.y + t, r.width - t * 2f, Px(30f)), title, null, 30f, 13f);
        }
    }

    // ── 高清 64×64 SDF 矢量图标（抗锯齿锐利图形，替代土气文字与低清像素块）──
    private static readonly Dictionary<string, Texture2D> vecIconCache = new Dictionary<string, Texture2D>();

    private static Texture2D GetOrBuildVectorIcon(string key, System.Func<float, float, float> sdf)
    {
        Texture2D tex;
        if (vecIconCache.TryGetValue(key, out tex) && tex != null) return tex;

        const int N = 64;
        tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            float ny = (y + 0.5f) / N * 2f - 1f;
            for (int x = 0; x < N; x++)
            {
                float nx = (x + 0.5f) / N * 2f - 1f;
                float d = sdf(nx, ny);
                float a = Mathf.Clamp01(0.5f - d * (N * 0.5f));
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        vecIconCache[key] = tex;
        return tex;
    }

    private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    private static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
        Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(
            Vector2.Min(new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                        new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
            new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    /// <summary>绘制高清矢量闪电（能源图标）。</summary>
    public static void DrawBoltIcon(Rect r, Color c)
    {
        var tex = GetOrBuildVectorIcon("bolt", (x, y) =>
        {
            var p = new Vector2(x, y);
            float t1 = SdTriangle(p, new Vector2(0.15f, 0.85f), new Vector2(-0.42f, -0.05f), new Vector2(0.05f, -0.05f));
            float t2 = SdTriangle(p, new Vector2(-0.15f, -0.85f), new Vector2(0.42f, 0.05f), new Vector2(-0.05f, 0.05f));
            return Mathf.Min(t1, t2);
        });
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, tex);
        GUI.color = prev;
    }

    /// <summary>绘制高清矢量双箭头（冲刺图标）。</summary>
    public static void DrawSprintIcon(Rect r, Color c)
    {
        var tex = GetOrBuildVectorIcon("sprint", (x, y) =>
        {
            var p = new Vector2(x, y);
            float d1 = Mathf.Min(
                SdSegment(p, new Vector2(-0.55f, 0.50f), new Vector2(-0.05f, 0f)),
                SdSegment(p, new Vector2(-0.55f, -0.50f), new Vector2(-0.05f, 0f)));
            float d2 = Mathf.Min(
                SdSegment(p, new Vector2(0.05f, 0.50f), new Vector2(0.55f, 0f)),
                SdSegment(p, new Vector2(0.05f, -0.50f), new Vector2(0.55f, 0f)));
            return Mathf.Min(d1, d2) - 0.11f;
        });
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, tex);
        GUI.color = prev;
    }

    /// <summary>绘制高清矢量跃升箭头（跳跃图标）。</summary>
    public static void DrawJumpIcon(Rect r, Color c)
    {
        var tex = GetOrBuildVectorIcon("jump", (x, y) =>
        {
            var p = new Vector2(x, y);
            float arrow = Mathf.Min(
                SdSegment(p, new Vector2(-0.45f, 0.12f), new Vector2(0f, 0.62f)),
                SdSegment(p, new Vector2(0.45f, 0.12f), new Vector2(0f, 0.62f)));
            float stem = SdSegment(p, new Vector2(0f, 0.55f), new Vector2(0f, -0.25f));
            float baseLine = SdSegment(p, new Vector2(-0.52f, -0.60f), new Vector2(0.52f, -0.60f));
            return Mathf.Min(Mathf.Min(arrow, stem), baseLine) - 0.11f;
        });
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, tex);
        GUI.color = prev;
    }

    // ── 终端小件 ──

    /// <summary>光标闪烁（开/关），周期与占空比可调。</summary>
    public static bool Blink(float period = 1.1f, float duty = 0.55f)
    {
        return Mathf.Repeat(Time.unscaledTime, period) < period * duty;
    }

    /// <summary>实心方块光标。<paramref name="blink"/> = 是否闪烁；游戏内 HUD 传 false（不做常驻动效）。</summary>
    public static void Cursor(float x, float y, float w = 7f, float h = 13f, float alpha = 0.85f, bool blink = true)
    {
        if (blink && !Blink()) return;
        Fill(new Rect(x, y, Px(w), Px(h)), new Color(Ink.r, Ink.g, Ink.b, alpha));
    }

    /// <summary>打字机：按经过时间逐字显示（多行一起推进）。</summary>
    public static string Reveal(string text, float elapsed, float cps = 38f)
    {
        if (string.IsNullOrEmpty(text)) return text;
        int n = Mathf.Clamp(Mathf.FloorToInt(elapsed * cps), 0, text.Length);
        return n >= text.Length ? text : text.Substring(0, n);
    }

    /// <summary>进度条（终端风格：方块格 + 右侧读数）。</summary>
    public static void Gauge(Rect r, float value01, int cells, Color color)
    {
        float gap = Mathf.Max(1f, Mathf.Round(Scale));
        float cw = (r.width - gap * (cells - 1)) / cells;
        int on = Mathf.Clamp(Mathf.RoundToInt(value01 * cells), 0, cells);
        for (int i = 0; i < cells; i++)
        {
            var cell = new Rect(r.x + i * (cw + gap), r.y, cw, r.height);
            if (i < on) Fill(cell, color);
            else Fill(cell, new Color(color.r, color.g, color.b, 0.16f));
        }
    }

    /// <summary>竖排"胶片"扫描遮罩：给整屏叠一层极淡暗角，让 UI 像贴在显像管上。</summary>
    private static Texture2D vignette;

    public static Texture2D Vignette
    {
        get
        {
            if (vignette != null) return vignette;
            const int N = 64;
            vignette = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x + 0.5f) / N * 2f - 1f;
                    float ny = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny) / 1.414f;
                    float a = Mathf.Clamp01((d - 0.55f) / 0.45f);
                    px[y * N + x] = new Color32(0, 0, 0, (byte)(a * a * 255f));
                }
            }
            vignette.SetPixels32(px);
            vignette.Apply();
            return vignette;
        }
    }
}
