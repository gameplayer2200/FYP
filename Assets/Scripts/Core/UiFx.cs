using UnityEngine;

/// <summary>
/// UI 动效绘制件（Core，IMGUI 专用）：把"机器在干活"这件事画出来。
///
/// 气质取的是《致命公司》那一路——工业手持终端、扫描读数、警示斜纹、示波线、指示灯，
/// 而不是装饰性的光晕。所有件都是"一帧画完、不存状态"的纯绘制，
/// 过渡节奏由调用方给的进度值驱动（按键平滑用 <see cref="UiMotion"/>）。
///
/// 贴图按需生成并缓存，尺寸一律过 <see cref="CrtTheme.Px"/>，与其余 HUD 同一套缩放。
/// 配色只用 CrtTheme 的色板：冷青 <see cref="CrtTheme.Done"/> 为主，橙只作警示。
/// </summary>
public static class UiFx
{
    // ── 贴图 ──
    private static Texture2D hazardTex;
    private static Texture2D bandH;
    private static Texture2D bandV;
    private static Texture2D dotTex;

    /// <summary>斜纹（一个周期 = 一条亮带 + 一条暗带，Repeat 平铺）。</summary>
    private static Texture2D HazardTex
    {
        get
        {
            if (hazardTex != null) return hazardTex;
            const int N = 16;
            hazardTex = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float p = Mathf.Repeat((x + y + 1f) / N, 1f);          // 沿对角线走完一个周期
                    float a = Mathf.Clamp01((0.25f - Mathf.Abs(p - 0.25f)) * N + 0.5f);   // 前半周期实心，边缘 1px 抗锯齿
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            hazardTex.SetPixels32(px);
            hazardTex.Apply();
            return hazardTex;
        }
    }

    /// <summary>横向柔光带（64×1，两端渐隐）：扫光用。</summary>
    private static Texture2D BandH
    {
        get
        {
            if (bandH != null) return bandH;
            const int N = 64;
            bandH = new Texture2D(N, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[N];
            for (int i = 0; i < N; i++)
            {
                float s = Mathf.Sin((i + 0.5f) / N * Mathf.PI);
                px[i] = new Color32(255, 255, 255, (byte)(s * s * 255f));
            }
            bandH.SetPixels32(px);
            bandH.Apply();
            return bandH;
        }
    }

    /// <summary>纵向拖尾（1×64，下亮上暗）：扫描线身后那一截余辉。</summary>
    private static Texture2D BandV
    {
        get
        {
            if (bandV != null) return bandV;
            const int N = 64;
            bandV = new Texture2D(1, N, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[N];
            for (int i = 0; i < N; i++)
            {
                float t = (i + 0.5f) / N;      // 贴图 v 向上：底端 0、顶端 1
                px[i] = new Color32(255, 255, 255, (byte)(t * t * 255f));
            }
            bandV.SetPixels32(px);
            bandV.Apply();
            return bandV;
        }
    }

    /// <summary>柔光圆点（32×32）：指示灯光晕、扫描命中点。</summary>
    private static Texture2D DotTex
    {
        get
        {
            if (dotTex != null) return dotTex;
            const int N = 32;
            dotTex = new Texture2D(N, N, TextureFormat.RGBA32, false)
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
                    float dx = (x + 0.5f) / N * 2f - 1f;
                    float dy = (y + 0.5f) / N * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                }
            }
            dotTex.SetPixels32(px);
            dotTex.Apply();
            return dotTex;
        }
    }

    // ── 警示斜纹 ──

    /// <summary>
    /// 斜纹带（45°，可缓慢滚动）。<paramref name="period"/> = 一个亮暗周期的像素宽；
    /// <paramref name="scroll"/> = 沿垂直于条纹方向滚过的像素数（用时间 × 速度喂进来）。
    /// 装饰用冷青/暗白，警示才用橙——主色不许暖黄。
    /// </summary>
    public static void Hazard(Rect r, Color c, float period = 16f, float scroll = 0f)
    {
        if (r.width <= 0f || r.height <= 0f) return;
        float p = Mathf.Max(4f, period);
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTextureWithTexCoords(r, HazardTex, new Rect(scroll / p, scroll / p, r.width / p, r.height / p));
        GUI.color = prev;
    }

    // ── 扫光 / 扫描线 ──

    /// <summary>
    /// 一次横向扫光：柔光带从左扫到右，自动裁在 <paramref name="r"/> 里。
    /// <paramref name="k"/> 是位置进度 0~1（k≤0 或 ≥1 不画，所以播完零开销）。
    /// 悬停瞬间扫一道、面板开机扫一道，都用它。
    /// </summary>
    public static void Sweep(Rect r, float k, Color c, float bandW = 0.42f)
    {
        if (k <= 0f || k >= 1f || r.width <= 0f) return;
        float w = r.width * Mathf.Clamp(bandW, 0.05f, 1f);
        float x = Mathf.Lerp(r.x - w, r.xMax, k);
        float x0 = Mathf.Max(x, r.x);
        float x1 = Mathf.Min(x + w, r.xMax);
        if (x1 <= x0) return;
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTextureWithTexCoords(new Rect(x0, r.y, x1 - x0, r.height), BandH,
            new Rect((x0 - x) / w, 0f, (x1 - x0) / w, 1f));
        GUI.color = prev;
    }

    /// <summary>纵向扫描线：一条亮线自上而下走，身后拖一截余辉。k 为位置进度 0~1。</summary>
    public static void ScanLine(Rect r, float k, Color c, float trail = 28f)
    {
        if (k <= 0f || k >= 1f || r.height <= 0f) return;
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float y = Mathf.Lerp(r.y, r.yMax, k);
        float tr = Mathf.Max(t, trail);
        float top = Mathf.Max(r.y, y - tr);
        if (y > top)
        {
            var prev = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * 0.55f);
            GUI.DrawTextureWithTexCoords(new Rect(r.x, top, r.width, y - top), BandV,
                new Rect(0f, 1f - (y - top) / tr, 1f, (y - top) / tr));
            GUI.color = prev;
        }
        CrtTheme.Fill(new Rect(r.x, Mathf.Round(y), r.width, t), c);
    }

    /// <summary>柔光圆斑（指示灯光晕、扫描命中点）。</summary>
    public static void Glow(Rect r, Color c)
    {
        if (r.width <= 0f || r.height <= 0f) return;
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, DotTex, ScaleMode.StretchToFill, true);
        GUI.color = prev;
    }

    /// <summary>指示灯：方点 + 光晕。<paramref name="on"/> 0~1，0 = 熄灭（只剩暗底）。</summary>
    public static void Lamp(Rect r, Color c, float on)
    {
        on = Mathf.Clamp01(on);
        float pad = Mathf.Max(r.width, r.height) * 1.1f;
        Glow(new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f),
            new Color(c.r, c.g, c.b, c.a * 0.42f * on));
        CrtTheme.Fill(r, new Color(c.r, c.g, c.b, Mathf.Lerp(0.26f, 1f, on) * c.a));
    }

    // ── 示波 / 刻度 ──

    /// <summary>
    /// 示波线：三个不同频率的正弦叠在一起，两端收拢不撞框。
    /// <paramref name="phase"/> 传时间即可（Time.unscaledTime * 速度）。
    /// </summary>
    public static void Wave(Rect r, Color c, float phase, float amp = 0.5f, float freq = 2.2f, float seed = 0f)
    {
        if (r.width < 8f || r.height < 4f) return;
        const int N = 56;
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float segW = r.width / N;
        float mid = r.y + r.height * 0.5f;
        float prev = mid;
        for (int i = 0; i <= N; i++)
        {
            float u = i / (float)N;
            float env = Mathf.Sin(u * Mathf.PI);
            float y = Mathf.Sin(phase + u * freq * Mathf.PI * 2f) * 0.6f
                      + Mathf.Sin(phase * 1.7f + u * freq * 4.3f + seed) * 0.25f
                      + Mathf.Sin(phase * 0.6f - u * 9f + seed * 2f) * 0.15f;
            float py = mid - y * amp * env * r.height * 0.5f;
            if (i > 0)
            {
                float top = Mathf.Min(py, prev) - t * 0.5f;
                CrtTheme.Fill(new Rect(r.x + (i - 1) * segW, top, segW + 1f, Mathf.Abs(py - prev) + t), c);
            }
            prev = py;
        }
    }

    /// <summary>刻度尺：一条底线 + 等分刻度（每 5 格加长）+ 游标。cursor01 &lt; 0 = 不画游标。</summary>
    public static void Ruler(Rect r, Color c, int ticks, float cursor01 = -1f, Color cursorColor = default(Color))
    {
        if (r.width <= 0f) return;
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        int n = Mathf.Max(1, ticks);
        CrtTheme.Fill(new Rect(r.x, r.y, r.width, t), c);
        for (int i = 0; i <= n; i++)
        {
            float x = Mathf.Round(r.x + r.width * i / n);
            float len = (i % 5 == 0) ? r.height : r.height * 0.45f;
            CrtTheme.Fill(new Rect(x, r.y, t, len), c);
        }
        if (cursor01 >= 0f)
        {
            Color cc = cursorColor.a <= 0f ? CrtTheme.Done : cursorColor;
            float cx = Mathf.Round(r.x + r.width * Mathf.Clamp01(cursor01));
            CrtTheme.Fill(new Rect(cx - t, r.y - CrtTheme.Px(2f), t * 3f, r.height + CrtTheme.Px(4f)), cc);
        }
    }

    // ── 环 / 扫描臂 / 浮尘 ──

    /// <summary>点阵环：<paramref name="segs"/> 个点绕一圈，<paramref name="phase"/> 让整圈缓慢转。</summary>
    public static void RingDots(float cx, float cy, float radius, int segs, Color c, float dot, float phase = 0f)
    {
        int n = Mathf.Max(3, segs);
        for (int i = 0; i < n; i++)
        {
            float ang = (i / (float)n) * Mathf.PI * 2f + phase;
            float px = cx + Mathf.Cos(ang) * radius;
            float py = cy + Mathf.Sin(ang) * radius;
            CrtTheme.Fill(new Rect(Mathf.Round(px - dot * 0.5f), Mathf.Round(py - dot * 0.5f), dot, dot), c);
        }
    }

    /// <summary>扫描臂：从圆心朝 <paramref name="angle"/> 方向的一串点，越远越亮（雷达/声呐那一路）。</summary>
    public static void RadarSweep(float cx, float cy, float radius, float angle, Color c, int steps = 16)
    {
        int n = Mathf.Max(2, steps);
        for (int i = 0; i < n; i++)
        {
            float u = (i + 1f) / n;
            float px = cx + Mathf.Cos(angle) * radius * u;
            float py = cy + Mathf.Sin(angle) * radius * u;
            float s = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale * (1f + u)));
            CrtTheme.Fill(new Rect(Mathf.Round(px - s * 0.5f), Mathf.Round(py - s * 0.5f), s, s),
                new Color(c.r, c.g, c.b, c.a * u));
        }
    }

    /// <summary>浮尘：一撮缓慢上飘、明灭的小方点。位置由序号哈希决定，不占状态。</summary>
    public static void Motes(Rect r, Color c, int count, float t)
    {
        float s = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale * 1.2f));
        for (int i = 0; i < count; i++)
        {
            float h1 = Hash(i * 3 + 1), h2 = Hash(i * 3 + 2), h3 = Hash(i * 3 + 3);
            float x = r.x + Mathf.Repeat(h1 + Mathf.Sin(t * 0.21f + h2 * 6.28f) * 0.03f, 1f) * r.width;
            float y = r.y + Mathf.Repeat(h2 - t * (0.008f + h3 * 0.014f), 1f) * r.height;
            float a = (0.25f + 0.75f * h3) * (0.5f + 0.5f * Mathf.Sin(t * (0.6f + h1) + h2 * 6.28f));
            CrtTheme.Fill(new Rect(Mathf.Round(x), Mathf.Round(y), s, s), new Color(c.r, c.g, c.b, c.a * a));
        }
    }

    private static float Hash(int n)
    {
        unchecked
        {
            n = (n << 13) ^ n;
            int v = n * (n * n * 15731 + 789221) + 1376312589;
            return (v & 0x7fffffff) / 2147483647f;
        }
    }

    // ── 面板开机 ──

    /// <summary>
    /// 面板"开机"：一条扫描线自上而下走一遍 + 一道横向扫光。
    /// <paramref name="k"/> 是入场进度 0~1，播完（k≥1）不再画。
    /// </summary>
    public static void PanelBoot(Rect r, float k)
    {
        if (k <= 0f || k >= 1f) return;
        ScanLine(r, k, new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.28f), CrtTheme.Px(36f));
        Sweep(r, Mathf.Clamp01(k * 1.2f), new Color(1f, 1f, 1f, 0.09f), 0.5f);
    }

    /// <summary>入场遮罩：用黑色盖住一块区域，k=0 全盖、k=1 全撤（等于让下面内容淡入）。</summary>
    public static void Veil(Rect r, float k, float strength = 0.92f)
    {
        float a = (1f - Mathf.Clamp01(k)) * strength;
        if (a <= 0.001f) return;
        CrtTheme.Fill(r, new Color(0f, 0f, 0f, a));
    }
}
