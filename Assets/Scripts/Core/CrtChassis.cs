using UnityEngine;

/// <summary>
/// 机体绘制件（Core，IMGUI 专用）：把 UI 画成"机器人自己身上的零件"。
///
/// 设定：玩家是一台接单调查的机器人，屏幕就是它的视觉系统。所以面板不是"卡片"，
/// 是装甲板——有板厚（上下倒角高光/暗边）、有铆钉、有散热格栅、有铭牌、有状态灯；
/// 按钮悬停不是"发光"，是一对机械卡爪夹上来。配色仍走 CrtTheme 色板（冷青为主，橙只作警示）。
///
/// 全部是"一帧画完、不存状态"的纯绘制；动效节奏由调用方给（见 <see cref="UiMotion"/> / <see cref="UiFx"/>）。
/// </summary>
public static class CrtChassis
{
    /// <summary>装甲底板：炭钢底 + 板厚倒角 + 内嵌暗缝 + 机柜网格。</summary>
    public static void Plate(Rect r, float chamfer = 10f, float alpha = 0.86f)
    {
        if (r.width < 8f || r.height < 8f) return;
        float a = Mathf.Clamp01(alpha);
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));

        CrtTheme.ChamferPlate(r, chamfer, new Color(0.066f, 0.079f, 0.094f, a), Color.clear);
        CrtTheme.Scan(r, 0.05f * a);

        // 板厚：上沿吃光、下沿背光（各 1px，中间那段不碰切角）
        float c = Mathf.Min(chamfer, r.width * 0.4f);
        CrtTheme.Fill(new Rect(r.x + c, r.y, r.width - c * 2f, t), new Color(1f, 1f, 1f, 0.10f * a));
        CrtTheme.Fill(new Rect(r.x + c, r.yMax - t, r.width - c * 2f, t), new Color(0f, 0f, 0f, 0.45f * a));

        // 内嵌暗缝：一圈往里收的倒角，让板子看着有厚度而不是一张贴纸
        float inset = Mathf.Max(2f, CrtTheme.Px(4f));
        if (r.width > inset * 4f && r.height > inset * 4f)
            CrtTheme.Frame(new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f),
                new Color(0f, 0f, 0f, 0.38f * a), Mathf.Max(2f, chamfer - inset * 0.7f));
    }

    /// <summary>四角铆钉：垫圈暗影 + 钉头 + 左上一点高光。</summary>
    public static void Rivets(Rect r, float inset, Color c)
    {
        if (r.width < CrtTheme.Px(30f) || r.height < CrtTheme.Px(30f)) return;
        float s = Mathf.Max(3f, CrtTheme.Px(5f));
        float x0 = r.x + inset, x1 = r.xMax - inset - s;
        float y0 = r.y + inset, y1 = r.yMax - inset - s;
        Rivet(x0, y0, s, c);
        Rivet(x1, y0, s, c);
        Rivet(x0, y1, s, c);
        Rivet(x1, y1, s, c);
    }

    private static void Rivet(float x, float y, float s, Color c)
    {
        int rad = Mathf.Max(1, Mathf.RoundToInt(s * 0.5f));
        CrtTheme.RoundFill(new Rect(x - 1f, y - 1f, s + 2f, s + 2f), new Color(0f, 0f, 0f, 0.60f * c.a), rad);
        CrtTheme.RoundFill(new Rect(x, y, s, s), new Color(c.r, c.g, c.b, 0.50f * c.a), rad);
        CrtTheme.Fill(new Rect(x + s * 0.22f, y + s * 0.22f, s * 0.28f, s * 0.28f),
            new Color(1f, 1f, 1f, 0.55f * c.a));
    }

    /// <summary>单枚螺栓（导轨端头、关节臂上的那种）。</summary>
    public static void Bolt(float x, float y, float s, Color c)
    {
        Rivet(x, y, s, c);
    }

    /// <summary>散热格栅：一排横缝，每条缝下沿带一点高光（像百叶）。</summary>
    public static void Vent(Rect r, int slits, Color c)
    {
        if (r.width < 4f || r.height < 2f) return;
        int n = Mathf.Max(1, slits);
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float gap = r.height / n;
        for (int i = 0; i < n; i++)
        {
            float y = r.y + i * gap;
            CrtTheme.Fill(new Rect(r.x, y, r.width, Mathf.Max(t, gap * 0.42f)),
                new Color(0f, 0f, 0f, 0.58f * c.a));
            CrtTheme.Fill(new Rect(r.x, y + gap * 0.42f + t, r.width, t),
                new Color(1f, 1f, 1f, 0.08f * c.a));
        }
    }

    /// <summary>板缝：一道暗线贴一道高光（两块装甲板拼在一起的那条缝）。</summary>
    public static void Seam(float x, float y, float length, bool vertical, Color c)
    {
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        var dark = new Color(0f, 0f, 0f, 0.45f * c.a);
        var lite = new Color(1f, 1f, 1f, 0.06f * c.a);
        if (vertical)
        {
            CrtTheme.Fill(new Rect(x, y, t, length), dark);
            CrtTheme.Fill(new Rect(x + t, y, t, length), lite);
        }
        else
        {
            CrtTheme.Fill(new Rect(x, y, length, t), dark);
            CrtTheme.Fill(new Rect(x, y + t, length, t), lite);
        }
    }

    /// <summary>
    /// 机械卡爪：左右两端各一个折角卡榫。<paramref name="k"/> 0→1 = 从张开到夹紧。
    /// 按钮悬停用它代替"发光"——是爪子夹上来，不是灯亮了。
    /// </summary>
    public static void Clamps(Rect r, float k, Color c, float arm = 9f)
    {
        if (k <= 0.01f) return;
        k = Mathf.Clamp01(k);
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float a = CrtTheme.Px(arm);
        float spread = (1f - k) * CrtTheme.Px(12f);
        float h = r.height;

        float lx = Mathf.Round(r.x - spread);
        CrtTheme.Fill(new Rect(lx, r.y, t, h), c);
        CrtTheme.Fill(new Rect(lx, r.y, a, t), c);
        CrtTheme.Fill(new Rect(lx, r.yMax - t, a, t), c);

        float rx = Mathf.Round(r.xMax + spread - t);
        CrtTheme.Fill(new Rect(rx, r.y, t, h), c);
        CrtTheme.Fill(new Rect(rx - a + t, r.y, a, t), c);
        CrtTheme.Fill(new Rect(rx - a + t, r.yMax - t, a, t), c);
    }

    /// <summary>
    /// 铭牌标题带：左侧冷青竖标 + 标题 + 右侧散热格栅 + 一枚状态灯。
    /// <paramref name="code"/> 非空时在标题前打一枚钢印编号（打字机衬线）。
    /// </summary>
    public static void Nameplate(Rect r, string title, string code = null, float headerH = 22f, float titlePx = 11f)
    {
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float h = CrtTheme.Px(headerH);
        var band = new Rect(r.x, r.y, r.width, h);
        CrtTheme.Fill(band, new Color(1f, 1f, 1f, 0.05f));
        CrtTheme.Fill(new Rect(r.x, r.y, Mathf.Max(2f, CrtTheme.Px(4f)), h), CrtTheme.Done);

        float x = r.x + CrtTheme.Px(12f);
        if (!string.IsNullOrEmpty(code))
        {
            var cs = CrtTheme.DataStyle(9, CrtTheme.InkFaint, TextAnchor.MiddleLeft);
            CrtTheme.Tracked(new Rect(x, r.y, r.width, h), code, cs, 1.2f, TextAnchor.MiddleLeft);
            x += CrtTheme.TrackedWidth(code, cs, 1.2f) + CrtTheme.Px(8f);
        }

        bool cjk = CrtTheme.HasCjk(title);
        int size = Mathf.RoundToInt(titlePx);
        var st = cjk
            ? CrtTheme.Style(size, CrtTheme.Ink, false, false, TextAnchor.MiddleLeft, false, true)
            : CrtTheme.DataStyle(size, CrtTheme.Ink, TextAnchor.MiddleLeft);
        CrtTheme.Tracked(new Rect(x, r.y, r.xMax - x - CrtTheme.Px(40f), h), title, st,
            cjk ? 0.4f : 1.0f, TextAnchor.MiddleLeft, true);

        // 右端：散热格栅 + 状态灯
        float lamp = CrtTheme.Px(6f);
        UiFx.Lamp(new Rect(r.xMax - lamp - CrtTheme.Px(10f), r.y + (h - lamp) * 0.5f, lamp, lamp),
            CrtTheme.Done, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.1f));
        float ventW = CrtTheme.Px(26f);
        Vent(new Rect(r.xMax - lamp - CrtTheme.Px(18f) - ventW, r.y + h * 0.28f, ventW, h * 0.44f), 3,
            new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.9f));

        CrtTheme.Rule(new Rect(r.x + CrtTheme.Px(6f), r.y + h, r.width - CrtTheme.Px(12f), t),
            new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.32f));
    }
}
