using UnityEngine;

/// <summary>
/// 门阈校准 / 开局部署的遮罩层。
///
/// 为什么需要它：世界按 E 开门时才激活（见 WorldStreamer.RequestActivation），
/// 激活那一帧要同步实例化整个场景，快则几帧、慢则一两秒。这段等待必须有一个
/// 明确的视觉解释，否则看起来像"卡了"。
///
/// 版式（2026-12-16 重做）：**机体启动序列**。屏幕正中一枚光学环（60 段点阵），
/// 已完成的段随进度点亮，另有一个与进度无关的白色扫描头绕着环转——
/// 环下面依次打出开机自检三行，再往下是真实进度条与读数。
/// 不摆角标、不铺网格、不写长日志：等待页只回答"还要多久"。
///
/// 进度有两种来源：开局部署报真实 N/M；门阈只有"还没好/好了"，进度条按固定节奏爬行。
///
/// 放在 FYP.World 程序集：它与 WorldStreamer 一体，只被 AnywhereDoor / StartupDeployment 调用。
/// </summary>
[DefaultExecutionOrder(31900)]   // 在 CrtOverlay(32000) 之前画，让扫描线覆盖到它
public class ThresholdLoadScreen : MonoBehaviour
{
    /// <summary>犹豫期：等待短于这个时长就当没发生，不显示面板。</summary>
    private const float GraceSeconds = 0.18f;

    /// <summary>进度条从 0 爬到 MaxShownProgress 用多久（门阈模式没有真实进度，纯观感爬行）。</summary>
    private const float CrawlSeconds = 1.1f;
    private const float MaxShownProgress = 0.92f;

    /// <summary>开机自检三行：出现时刻（秒，从面板可见起算）。</summary>
    private static readonly float[] LineAt = { 0.20f, 0.75f, 1.35f };

    private static ThresholdLoadScreen instance;

    private static string worldName;
    private static float shownAt;
    private static bool active;

    /// <summary>退场淡入：从全黑平滑亮到游戏画面（-1 = 没有在退场）。</summary>
    private static float revealAt = -1f;
    private static float revealSeconds = 2.2f;

    /// <summary>
    /// 开局部署模式：进度由装载器真实驱动（而不是门阈那套"爬行到 92% 等 Hide"）。
    /// 两者的差别在于有没有真实进度可报——门阈只有"还没好/好了"，开局部署有 N/M 个世界。
    /// </summary>
    private static bool deploymentMode;
    private static float deploymentProgress;
    private static string deploymentLine = "";

    /// <summary>开始遮蔽：对面世界正在激活。</summary>
    public static void Show(string world)
    {
        worldName = string.IsNullOrEmpty(world) ? "未知层域" : world;
        shownAt = Time.unscaledTime;
        deploymentMode = false;
        active = true;
        Ensure();
    }

    /// <summary>开局部署：进入真实进度模式。</summary>
    public static void ShowDeployment(string title)
    {
        worldName = string.IsNullOrEmpty(title) ? "开局部署" : title;
        shownAt = Time.unscaledTime;
        deploymentMode = true;
        deploymentProgress = 0f;
        deploymentLine = "";
        active = true;
        Ensure();
    }

    /// <summary>更新部署进度（0~1）与下面的说明行。</summary>
    public static void SetDeploymentProgress(float progress, string line)
    {
        deploymentProgress = Mathf.Clamp01(progress);
        if (!string.IsNullOrEmpty(line)) deploymentLine = line;
    }

    /// <summary>结束遮蔽。重复调用安全（门可能因为别的原因提前收手）。</summary>
    public static void Hide()
    {
        active = false;
        worldName = null;
        revealAt = -1f;
    }

    /// <summary>
    /// 遮蔽层退场：保持全黑，然后在 seconds 秒内平滑亮到游戏画面。
    /// 开局部署完成后必须走这里——直接 Hide 会把黑幕一帧撤掉，画面硬切，非常突兀。
    /// </summary>
    public static void Reveal(float seconds)
    {
        revealSeconds = Mathf.Max(0.4f, seconds);
        revealAt = Time.unscaledTime;
        active = true;
        Ensure();
    }

    private static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("ThresholdLoadScreen");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ThresholdLoadScreen>();
    }

    private void OnEnable()
    {
        if (instance == null) instance = this;
    }

    private void Update()
    {
        // 退场：黑幕淡完后才销毁自己，让"从黑慢慢亮起来"完整放完
        if (revealAt >= 0f)
        {
            if (Time.unscaledTime - revealAt >= revealSeconds)
            {
                revealAt = -1f;
                active = false;
            }
            return;
        }

        // 实例只活到不需要为止：不遮蔽时销毁自己，不留一个空 OnGUI 常驻。
        if (!active && instance == this) { Destroy(gameObject); }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void OnGUI()
    {
        if (!active) return;

        float w = Screen.width;
        float h = Screen.height;

        // ── 退场：只画黑幕，alpha 从 1 平滑降到 0（开局交给游戏画面的时刻）──
        if (revealAt >= 0f)
        {
            float rt = Time.unscaledTime - revealAt;
            float k = Mathf.Clamp01(rt / revealSeconds);
            float ease = k * k * (3f - 2f * k);          // smoothstep：起落都不生硬
            float cover = 1f - ease;
            // 开头 0.6 秒叠一点 CRT 上电闪烁：亮起来的过程有"通电"的质感，而不是纯线性淡出
            if (rt < 0.6f) cover = Mathf.Clamp01(cover - 0.07f * Mathf.Abs(Mathf.Sin(rt * 53f)));
            DrawCover(cover, w, h);
            return;
        }

        float waited = Time.unscaledTime - shownAt;
        // 部署模式从第一帧就全黑（玩家一进游戏先看到"开机"，而不是先瞟一眼场景再被盖住）；
        // 门阈模式保留犹豫期，避免短促的开门白闪。
        float grace = deploymentMode ? 0f : GraceSeconds;
        if (waited < grace) return;

        float fade = deploymentMode ? 1f : Mathf.Clamp01((waited - grace) / 0.3f);

        // 整屏压黑：盖住激活瞬间可能出现的半成品画面
        DrawCover(fade, w, h);

        // 进度来源：部署报真实值，门阈只能爬行（完成由 Hide 表达）
        float progress;
        if (deploymentMode) progress = deploymentProgress;
        else
        {
            float cr = Mathf.Clamp01((waited - GraceSeconds) / CrawlSeconds);
            progress = MaxShownProgress * (1f - (1f - cr) * (1f - cr));
        }

        float colW = Mathf.Min(CrtTheme.Px(420f), w - CrtTheme.Px(96f));
        float x = Mathf.Round((w - colW) * 0.5f);
        float y = Mathf.Round(h * 0.5f - CrtTheme.Px(150f));

        // 顶：启动序列标签
        CrtTheme.Tracked(new Rect(x, y, colW, CrtTheme.Px(14f)), "视觉系统 · 启动序列",
            CrtTheme.Style(10, CrtTheme.InkDim, false, false, TextAnchor.MiddleCenter), 3f, TextAnchor.MiddleCenter);

        // 光学环
        float cx = Mathf.Round(w * 0.5f);
        float cy = y + CrtTheme.Px(96f);
        DrawBootRing(cx, cy, progress, waited);

        // 标题
        string title = deploymentMode ? "开局部署" : "门阈校准";
        float ty = cy + CrtTheme.Px(74f);
        CrtTheme.Tracked(new Rect(x, ty, colW, CrtTheme.Px(34f)), title,
            CrtTheme.Style(24, CrtTheme.Ink, false, false, TextAnchor.MiddleCenter), 3f, TextAnchor.MiddleCenter);

        // 开机自检：逐行打出，当前行亮、旧行暗
        string[] lines = { "电源链路 接通", "视觉子系统 上线", "眼机标定 完成" };
        float ly = ty + CrtTheme.Px(42f);
        int last = -1;
        for (int i = 0; i < lines.Length; i++)
            if (waited - GraceSeconds >= LineAt[i]) last = i;

        for (int i = 0; i <= last; i++)
        {
            string typed = CrtTheme.Reveal(lines[i], waited - GraceSeconds - LineAt[i], 30f);
            if (string.IsNullOrEmpty(typed)) continue;
            bool current = i == last;
            GUI.Label(new Rect(x, ly + i * CrtTheme.Px(18f), colW, CrtTheme.Px(16f)),
                "> " + typed,
                CrtTheme.Style(11, current ? CrtTheme.Ink : CrtTheme.InkFaint, false, false, TextAnchor.MiddleCenter));
        }

        // 进度条 + 百分比
        float barY = ly + lines.Length * CrtTheme.Px(18f) + CrtTheme.Px(12f);
        float barW = colW * 0.64f;
        float barX = Mathf.Round(x + (colW - barW) * 0.5f);
        float barH = Mathf.Max(2f, Mathf.Round(CrtTheme.Px(3f)));
        CrtTheme.Fill(new Rect(barX, barY, barW, barH),
            new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.12f));
        CrtTheme.Fill(new Rect(barX, barY, Mathf.Round(barW * Mathf.Clamp01(progress)), barH), CrtTheme.Done);

        // 底部状态：部署报真实行，门阈报目的地
        string status = deploymentMode
            ? (string.IsNullOrEmpty(deploymentLine) ? "读取层域数据" : deploymentLine)
            : "校准通往「" + worldName + "」的门阈";
        GUI.Label(new Rect(x, barY + CrtTheme.Px(12f), colW, CrtTheme.Px(16f)),
            CrtTheme.Reveal(status, waited - GraceSeconds, 34f) + "  " + Mathf.RoundToInt(progress * 100f) + "%",
            CrtTheme.Style(10, CrtTheme.InkFaint, false, false, TextAnchor.MiddleCenter));
    }

    /// <summary>整屏压黑（alpha = 1 时完全不透）。</summary>
    private static void DrawCover(float alpha, float w, float h)
    {
        var prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        GUI.DrawTexture(new Rect(0f, 0f, w, h), CrtTheme.White, ScaleMode.StretchToFill, true);
        GUI.color = prev;
    }

    /// <summary>
    /// 光学环：60 段点阵，已完成的段随进度点亮；一个白色扫描头与进度无关地绕圈转，
    /// 像镜头在对焦。中心四向短刻 + 一个方点收住圆心。
    /// </summary>
    private static void DrawBootRing(float cx, float cy, float progress, float waited)
    {
        const int segs = 60;
        float radius = CrtTheme.Px(54f);
        float dot = Mathf.Max(2f, Mathf.Round(CrtTheme.Scale * 1.8f));
        int lit = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(progress) * segs), 0, segs);
        float head = Mathf.Repeat(waited * 14f, segs);   // 扫描头位置（段）

        for (int i = 0; i < segs; i++)
        {
            float ang = i / (float)segs * Mathf.PI * 2f - Mathf.PI * 0.5f;
            float px = cx + Mathf.Cos(ang) * radius;
            float py = cy + Mathf.Sin(ang) * radius;

            float di = Mathf.Abs(i - head);
            di = Mathf.Min(di, segs - di);
            float glow = Mathf.Clamp01(1f - di / 3f);

            Color c;
            if (i < lit)
                c = Color.Lerp(new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.92f),
                               Color.white, glow * 0.65f);
            else
                c = new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.10f + 0.18f * glow);

            CrtTheme.Fill(new Rect(Mathf.Round(px - dot * 0.5f), Mathf.Round(py - dot * 0.5f), dot, dot), c);
        }

        // 中心：方点 + 四向短刻
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float gap = CrtTheme.Px(7f);
        float len = CrtTheme.Px(9f);
        var inner = new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.85f);
        CrtTheme.Fill(new Rect(cx - t * 0.5f, cy - gap - len, t, len), inner);
        CrtTheme.Fill(new Rect(cx - t * 0.5f, cy + gap, t, len), inner);
        CrtTheme.Fill(new Rect(cx - gap - len, cy - t * 0.5f, len, t), inner);
        CrtTheme.Fill(new Rect(cx + gap, cy - t * 0.5f, len, t), inner);
        CrtTheme.Fill(new Rect(Mathf.Round(cx - t * 0.5f), Mathf.Round(cy - t * 0.5f), t, t), inner);
    }
}