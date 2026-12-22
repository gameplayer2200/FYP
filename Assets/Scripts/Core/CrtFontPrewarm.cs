using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 字体图集预热：把界面会用到的全部字符光栅化进动态字体图集。
///
/// 为什么需要这个：HUD 用动态字体（NotoSansMonoCJKsc，16MB OTF / 或系统 CJK）。动态字体的字形是
/// 第一次被请求时才光栅化的，图集塞满还会翻倍重建。实测成本（Unity 2022.3）：
///   首次 489 字 → 图集 1024×1024，14~19ms
///   累计 2000 字 → 图集 1024×2048，66ms
///   累计 4000 字 → 图集 2048×2048，**142ms**
/// 而值班播报正好是"刚进层域就弹出的一批新字"——于是玩家感受到的是
/// 「传送到 Metro 时卡一下」/「右上角播报出来时卡一下」。二者是同一件事。
///
/// 做法：把 Assets/Resources/CrtCharset.txt 里的字符按界面实际用到的每个 CJK 字号全部请求一遍，
/// 图集在这一刻定型，之后任何文案上屏都是命中缓存（实测二次请求 ≈0.1ms）。
///
/// 挪到主菜单（2026-12 启动提速）：整批一次性烤实测 1319 字 × 9 字号要 1.3–1.6s，以前全砸在开局部署那一帧。
/// 现在主菜单出现 0.35s 后由 <see cref="TickMenuBackground"/> 在菜单期一次性烤完，进游戏时 <see cref="Run"/>
/// 直接命中已完成、零开销；若玩家在预热开始前就点了开始，StartupDeployment.Awake 的 Run() 同步补齐。
///
/// ⚠️ 不能跨帧分字号/分字符预热：实测按帧逐个字号请求后，图集只有 2048×2048，
/// GetCharacterInfo 检查 11871 个"字符×字号"里缺失 10552 个（只剩最后一个字号的字形）；
/// 同一帧内把全部字号请求完则 missing=0、图集 4096×4096。所以必须一次同步请求完。
///
/// 字符表由 Editor 菜单 FYP/UI/生成字体预热字符表 扫描脚本生成，改了文案后重跑一次即可。
/// 资源缺失时静默跳过——预热是优化，不是功能依赖。
/// </summary>
public static class CrtFontPrewarm
{
    private const string CharsetPath = "CrtCharset";

    /// <summary>
    /// 界面实际用到的 CJK 动态字号（CrtTheme.Style 传入的 px 值，经 S() 换算；已逐个核对调用点）。
    /// 10 小字 / 11 读数与副行 / 12 正文与订单 / 13 交互与播报 / 14 提示与订单标题 / 15 菜单大按钮 /
    /// 16 残档与对话正文 / 17 商店商品名 / 28 商店标题。
    /// 旧表的 26、30 没有任何 CJK 调用点（18 是 Mono 价格数字，走 pixel:true，不属 CJK），已移除。
    /// 必须覆盖所有实际字号：同一个字在不同 fs 下是独立字形；新增字号时记得同步这里。
    /// </summary>
    private static readonly int[] Sizes = { 10, 11, 12, 13, 14, 15, 16, 17, 28 };

    /// <summary>主菜单首帧后先等这么久再开始后台预热（秒，unscaled），别和入场动效抢主线程。</summary>
    private const float MenuStartDelaySeconds = 0.35f;

    private static bool done;
    private static bool started;          // 已取到字符表与字体
    private static bool unavailable;      // 字符表缺失 / 字体非动态 → 直接视为完成
    private static string chars;
    private static Font font;
    private static readonly List<int> warmSizes = new List<int>();
    private static float spentMs;         // 预热实际占用主线程的累计耗时（不含帧间等待）
    private static float menuFirstTickAt = -1f;

    /// <summary>预热是否已完成（诊断/测试用）。</summary>
    public static bool Done { get { return done; } }

    /// <summary>最近一次预热的字符数与耗时，供日志诊断。</summary>
    public static string LastReport { get; private set; }

    /// <summary>
    /// 主菜单期间的后台预热：由 MainMenu.Update 每帧调用（只发起，不关心细节）。
    /// 首帧后等 MenuStartDelaySeconds，再一次性同步烤完（必须同帧，见类注释）。
    /// 若玩家在此之前点了开始，StartupDeployment.Awake 的 Run() 会同步完成整批。
    /// </summary>
    public static void TickMenuBackground()
    {
        if (done) return;
        if (menuFirstTickAt < 0f) menuFirstTickAt = Time.unscaledTime;
        if (Time.unscaledTime - menuFirstTickAt < MenuStartDelaySeconds) return;
        Run();
    }

    /// <summary>
    /// 同步一次烤完全部字号（幂等；已完成直接返回 0）。
    /// 不在主菜单时（直接 Play 实验室）由 StartupDeployment.Awake 调；在菜单里没开始就点击开始时也由它兜底。
    /// 返回本次预热覆盖的字符数（0 表示已完成 / 已跳过）。
    /// </summary>
    public static int Run()
    {
        if (done) return 0;
        if (!EnsureReady()) return 0;
        float t0 = Time.realtimeSinceStartup;
        for (int i = 0; i < warmSizes.Count; i++)
            font.RequestCharactersInTexture(chars, warmSizes[i], FontStyle.Normal);
        spentMs += (Time.realtimeSinceStartup - t0) * 1000f;
        Finish();
        return done && !unavailable ? chars.Length : 0;
    }

    /// <summary>首次真正要干活时才取字符表与字体；失败则标记完成并记录原因。</summary>
    private static bool EnsureReady()
    {
        if (started) return true;
        started = true;
        spentMs = 0f;

        TextAsset asset = Resources.Load<TextAsset>(CharsetPath);
        if (asset == null || string.IsNullOrEmpty(asset.text))
        {
            unavailable = true;
            done = true;
            LastReport = "字符表缺失（" + CharsetPath + "），跳过预热";
            Debug.LogWarning("[字体预热] " + LastReport
                             + "。跑一次菜单 FYP/UI/生成字体预热字符表 即可生成。");
            return false;
        }

        Font f = CrtTheme.Cjk;
        if (f == null || !f.dynamic)
        {
            unavailable = true;
            done = true;
            LastReport = "字体非动态，无需预热";
            return false;
        }

        chars = asset.text;
        font = f;
        warmSizes.Clear();
        for (int i = 0; i < Sizes.Length; i++)
        {
            int fs = CrtTheme.S(Sizes[i]);
            if (!warmSizes.Contains(fs)) warmSizes.Add(fs);   // 低分辨率下 S() 下限 13 会让多个 px 落到同一 fs
        }
        return true;
    }

    private static void Finish()
    {
        if (done) return;
        done = true;
        Texture atlas = font != null && font.material != null ? font.material.mainTexture : null;
        string size = atlas != null ? atlas.width + "×" + atlas.height : "?";
        LastReport = chars.Length + " 字 × " + warmSizes.Count + " 字号，累计 " + spentMs.ToString("F0") + "ms，图集 " + size;
        Debug.Log("[字体预热] 完成：" + LastReport);
    }

    /// <summary>重置（域重载/重新开局后允许再预热一次）。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        done = false;
        started = false;
        unavailable = false;
        chars = null;
        font = null;
        warmSizes.Clear();
        spentMs = 0f;
        menuFirstTickAt = -1f;
        LastReport = null;
    }
}
