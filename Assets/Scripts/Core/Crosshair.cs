using UnityEngine;

/// <summary>
/// 屏幕中心准心。自动生成（无需场景摆放），OnGUI 直绘，沿用 CrtTheme 的磷光绿。
///
/// 默认常显——第一人称的基本读数，也让"朝哪儿扫"有个参照；
/// 当随身带着探测器且滚轮选中它时整体亮一档，等于告诉玩家
/// "现在按 F 就是往准心方向扫"。
///
/// 可读性优先：中心留空（不糊住屏幕正中要看的那个像素）、
/// 亮线下面垫一层深色描边（浅色地板上也能看清）、线宽取整防发虚。
/// </summary>
[DefaultExecutionOrder(31500)]
public class Crosshair : MonoBehaviour
{
    private static Crosshair instance;

    [Header("形状（720p 基准，随屏幕等比放大）")]
    [Tooltip("中心留空半径：准心不能挡住屏幕正中要看的那个像素")]
    [SerializeField] private float gap = 6f;

    [Tooltip("四条刻度的长度")]
    [SerializeField] private float length = 11f;

    [Tooltip("线宽（会取整成整数像素，避免发虚）")]
    [SerializeField] private float thickness = 2f;

    [Tooltip("正中小点的边长，0 = 不画")]
    [SerializeField] private float dot = 3f;

    [Header("颜色")]
    [Tooltip("平时的不透明度")]
    [SerializeField] private float alpha = 0.80f;

    [Tooltip("选中探测器时的不透明度（亮一档）")]
    [SerializeField] private float readyAlpha = 1f;

    [Tooltip("亮线下面垫的深色描边，浅色场景靠它把准心从背景里拉出来。0 = 不描边")]
    [SerializeField] private float outlineAlpha = 0.55f;

    [Tooltip("常显。关掉后只在选中探测器时出现")]
    [SerializeField] private bool alwaysOn = true;

    // ── 长按丢道具的蓄力圈（由 Player 层 HeldItem 写入）──────────────────────
    // Core 不能反向引用 Player（ADR-0004），所以沿用 GlitchState / EmfStorm 那套
    // 「玩法层写入、UI 层读取」的静态桥：HeldItem 逐帧写进度，本类只负责画。
    private static float holdRatio = -1f;   // <0 = 不显示
    private static int holdOwnerId;         // 写入方实例 ID（0 = 无主）

    /// <summary>
    /// 写入长按蓄力进度 0~1。
    /// 
    /// 【为什么必须带 owner】场景里同时存在多个 HeldItem（实测工厂 6 个），
    /// 未携带的那些每帧都会走到"清除"分支。若清除是无条件的，
    /// 手上那件刚写的进度会被其它实例立刻抹成 -1——表现为「道具丢了但白圈不出现」。
    /// 加归属后只有写入者自己（或强制清除）能清掉这圈。
    /// </summary>
    public static void SetHoldCharge(float ratio, int owner)
    {
        holdRatio = ratio;
        holdOwnerId = owner;
    }

    /// <summary>清除蓄力圈。只有当前持有者能清，避免被其它未携带的道具抹掉。</summary>
    public static void ClearHoldCharge(int owner)
    {
        if (holdOwnerId != 0 && holdOwnerId != owner) return;   // 不是我的进度，不动
        holdRatio = -1f;
        holdOwnerId = 0;
    }

    /// <summary>强制清除（换世界 / 域重载等全局收场用，不校验归属）。</summary>
    public static void ClearHoldChargeForce()
    {
        holdRatio = -1f;
        holdOwnerId = 0;
    }

    // 域重载/进入 Play 前复位：静态字段不会自动清零，防止圈卡在显示状态。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetHoldStatic() { holdRatio = -1f; holdOwnerId = 0; signal = 1f; }

    // ── 电力信号（由 Player 层 BatterySystem 每帧写入）──
    // 准心是机器人自己的光学设备：电量见底时它跟着变暗、掉帧，这比进度条更像"是我在看"。
    private static float signal = 1f;

    /// <summary>写入 0~1 的机体供电（电量比例）。只有一个写入者：BatterySystem。</summary>
    public static void SetSignal(float ratio) { signal = Mathf.Clamp01(ratio); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        if (instance != null) return;

        // 场景里已经手动摆了一个就用它（方便在 Inspector 里调手感）
        var found = FindAnyObjectByType<Crosshair>();
        if (found != null)
        {
            instance = found;
            return;
        }

        var go = new GameObject("Crosshair");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Crosshair>();
        // 准心跨场景常驻：新实例建立时把上一场景可能残留的蓄力圈清掉
        ClearHoldChargeForce();
    }

    private void OnGUI()
    {
        if (GamePause.Paused) return;   // 暂停时鼠标是自由指针，准心收起
        // 模态界面（回收商店等）拿走指针时也收起：准心只属于第一人称，界面里由界面自己画指针
        if (UiCursorGate.Active || PlayerInputGate.Locked) return;
        if (!PlayerRef.IsReady) return;  // 没有玩家（主菜单场景）就没有可瞄的东西

        // 探测器在手 + 选中探测器格（2）= 准备扫描
        // 蓄力圈先画：它不受 alwaysOn 约束（准心可能被关掉，但蓄力反馈必须给）。
        if (holdRatio >= 0f) DrawHoldRing(Screen.width * 0.5f, Screen.height * 0.5f, holdRatio);

        bool ready = PlayerGear.HasEmfDetector && PlayerGear.SelectedIndex == 2;
        if (!alwaysOn && !ready) return;

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        float g = CrtTheme.Px(gap);
        float l = Mathf.Max(2f, CrtTheme.Px(length * 0.85f));
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale * 1.1f));
        float d = Mathf.Max(0f, CrtTheme.Px(2f));

        // 描边比亮线粗一圈，压在下面
        if (outlineAlpha > 0.005f)
        {
            float ot = t + 2f;
            Bar(cx, cy, g - 1f, l + 1f, ot, new Color(0f, 0f, 0f, outlineAlpha));
            if (d >= 1f) Dot(cx, cy, d + 2f, new Color(0f, 0f, 0f, outlineAlpha));
        }

        float a = ready ? readyAlpha : alpha;
        a *= 0.35f + 0.65f * Mathf.Clamp01(signal);
        if (signal < 0.3f && !CrtTheme.Blink(0.16f, 0.55f)) return;   // 供电见底：镜头掉帧
        Color c = ready
            ? new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, a)
            : new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, a);

        Bar(cx, cy, g, l, t, c);
        if (d >= 1f) Dot(cx, cy, d, c);
        if (ready) DrawScanRing(cx, cy);
    }

    /// <summary>
    /// 探测器在手时的扫描环：12 个刻点绕准心旋转，亮段是"正在扫的那个方向"。
    /// 不动画贴图、只排点，和准心同一套画法。
    /// </summary>
    private static void DrawScanRing(float cx, float cy)
    {
        float radius = CrtTheme.Px(26f);
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float len = CrtTheme.Px(6f);
        float phase = Time.unscaledTime * 0.9f;
        for (int i = 0; i < 12; i++)
        {
            float ang = i / 12f * Mathf.PI * 2f;
            float a = 0.14f + 0.86f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang - phase)), 6f);
            var col = new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, a);
            float px = cx + Mathf.Cos(ang) * radius;
            float py = cy + Mathf.Sin(ang) * radius;
            CrtTheme.Fill(new Rect(Mathf.Round(px - t * 0.5f), Mathf.Round(py - len * 0.5f), t, len), col);
        }
    }

    private static void Bar(float cx, float cy, float gap, float len, float thick, Color c)
    {
        CrtTheme.Fill(new Rect(cx - thick * 0.5f, cy - gap - len, thick, len), c); // 上
        CrtTheme.Fill(new Rect(cx - thick * 0.5f, cy + gap, thick, len), c);       // 下
        CrtTheme.Fill(new Rect(cx - gap - len, cy - thick * 0.5f, len, thick), c); // 左
        CrtTheme.Fill(new Rect(cx + gap, cy - thick * 0.5f, len, thick), c);       // 右
    }

    private static void Dot(float cx, float cy, float size, Color c)
    {
        CrtTheme.Fill(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), c);
    }

    // ─────────────────────────────────────────────────────────────
    // 长按丢道具的蓄力圈
    // ─────────────────────────────────────────────────────────────

    /// <summary>圈上点数。32 段在 720p 下已经够圆，再多只会多画几十个方块。</summary>
    private const int RingSegments = 32;

    /// <summary>
    /// 准心外圈的蓄力白圈：从正上方顺时针填充，已充能段亮白、未充能段暗白做底圈。
    /// 选择"点阵圆"而不是圆环贴图：CrtTheme.RoundBorderExact 需要按尺寸生成贴图，
    /// 半径一变就要重生成；点阵只是 32 个 Fill，还能天然表达"填充进度"。
    /// </summary>
    private static void DrawHoldRing(float cx, float cy, float ratio)
    {
        // 半径取 24px：准心外沿是 gap(6)+length(11)=17px，留 7px 空隙，不糊住准心
        float radius = CrtTheme.Px(24f);
        float t = Mathf.Clamp01(ratio);
        bool full = t >= 0.999f;
        float dot = Mathf.Max(2f, Mathf.Round(CrtTheme.Scale * 3f)) + (full ? 1f : 0f);

        Color lit  = new Color(1f, 1f, 1f, 0.95f);   // 已充能：亮白
        Color rest = new Color(1f, 1f, 1f, 0.22f);   // 未充能：暗白（底圈，能看出还差多少）
        Color dark = new Color(0f, 0f, 0f, 0.55f);   // 深色描边：浅色场景里白点才不糊

        for (int i = 0; i < RingSegments; i++)
        {
            // 起点 = 正上方（-90°），顺时针排布
            float ang = (i / (float)RingSegments) * Mathf.PI * 2f - Mathf.PI * 0.5f;
            float px = cx + Mathf.Cos(ang) * radius;
            float py = cy + Mathf.Sin(ang) * radius;

            // 描边比亮块大一圈，垫在下面
            CrtTheme.Fill(new Rect(px - dot * 0.5f - 1f, py - dot * 0.5f - 1f, dot + 2f, dot + 2f), dark);
            bool on = (i / (float)RingSegments) < t;
            CrtTheme.Fill(new Rect(px - dot * 0.5f, py - dot * 0.5f, dot, dot), on ? lit : rest);
        }
    }
}
