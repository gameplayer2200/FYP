using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 开局部署：进游戏时先把"当前世界 + 预载窗口里的邻居世界"全部真正装载完，
/// 再放开玩家。而不是让玩家开局就站在实验室里，边玩边等世界在后台一个个点亮。
///
/// 为什么要这样：世界激活（场景实例化）是整帧级的重活——Metro ≈100ms、
/// OfficePack/Laboratory 这种几千上万物体的更高。之前的做法是"预载 + 走到门前才激活"，
/// 结果每次开门/走路都会顿一下。开局一次性付掉、并且用一块加载屏遮住，
/// 玩家的体验就变成"进游戏等一次"，之后全程流畅。
///
/// 为什么用 RuntimeInitializeOnLoadMethod 而不是挂在场景里：
/// 它必须在**任何**起始场景都能生效（玩家可能从实验室起，也可能直接 Play 某个世界做测试），
/// 挂在场景里的组件只能覆盖它自己那个场景，而且在 Play 中增删场景对象容易漏保存。
///
/// 冻结靠 PlayerInputGate（Core 层中立开关），Loader 只负责"等"和"报告进度"。
/// </summary>
public class StartupDeployment : MonoBehaviour
{
    /// <summary>兜底超时：任何世界加载失败都不能把玩家永久锁死。</summary>
    private const float TimeoutSeconds = 90f;

    /// <summary>布署完成后保持屏幕一小会儿，让"层域就绪"这一帧能被看到，再开始淡入。</summary>
    private const float DoneHoldSeconds = 0.35f;

    /// <summary>退场淡入时长：黑幕保持全黑，然后在这么长时间里平滑亮到游戏画面。</summary>
    private const float RevealSeconds = 2.2f;

    /// <summary>开局启动动画至少放这么久：世界装得快也要让"机体启动"读得出来。</summary>
    private const float MinBootSeconds = 4.5f;

    private float startedAt;
    private float doneAt = -1f;
    private bool finished;
    private bool ready;          // 画面已经显示出来（第一帧别抢 CrtOverlay 的初始化）
    private bool selfContained;  // 独立关卡：无需等待任何世界装载
    private readonly HashSet<string> targets = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        // 主菜单场景里没有玩家也没有门：这时不部署（否则装卸器会把菜单场景记成起始世界），
        // 等菜单把实验室装载出来之后，再由 GameFlow 调 Run() 补上这一次。
        if (GameFlow.InMenu) return;
        // 官方单世界测试模式：只有主工具栏「单世界测试」按钮为本次 Play 写入授权时才走这里，
        // 只启动当前世界、不布置加载屏、不等其它世界。普通 Play 与主菜单启动都继续下面的完整开局部署。
        if (WorldTestMode.IsActive)
        {
            WorldStreamer.InitializeSingleWorldTest();
            return;
        }
        Run();
    }

    /// <summary>
    /// 开始一次开局部署。进 Play 时自调；从主菜单进入实验室时由 GameFlow 调（那时 RuntimeInitializeOnLoadMethod 不会再触发）。
    /// 已经有一个在跑就不重复起。
    /// </summary>
    public static void Run()
    {
        if (FindObjectsOfType<StartupDeployment>().Length > 0) return;
        var go = new GameObject("StartupDeployment");
        DontDestroyOnLoad(go);
        go.AddComponent<StartupDeployment>();
    }

    private void Awake()
    {
        startedAt = Time.unscaledTime;
        selfContained = FindObjectOfType<SelfContainedLevel>() != null;
        PlayerInputGate.Set(true);       // 先冻住：Awake 早于玩家的第一帧输入
        ThresholdLoadScreen.ShowDeployment();

        // 字体图集预热：HUD 用动态 CJK 字体，字形首次上屏才光栅化、图集满了还会翻倍重建
        // （实测累计 4000 字时一次重建 142ms）。值班播报正好是"刚进层域弹一批新字"，
        // 表现为「传送到 Metro 时卡一下」。趁加载屏盖着、玩家被冻住时一次付掉。
        // 放在 Awake 而不是 Update：要在第一帧 HUD 绘制之前完成，否则那帧已经先卡了。
        CrtFontPrewarm.Run();
    }

    private void Update()
    {
        if (finished)
        {
            // 结束后先停一小会儿，再走"淡入"退场——黑幕会继续盖着，
            // 在 RevealSeconds 里平滑亮到游戏画面，然后自己收掉。
            if (doneAt >= 0f && Time.unscaledTime - doneAt >= DoneHoldSeconds)
            {
                ThresholdLoadScreen.Reveal(RevealSeconds);
                PlayerInputGate.Set(false);   // 画面开始亮起来的同时交还操作权
                Destroy(gameObject);
            }
            return;
        }

        // 正式会话里没有门的场景（如早期魔方关卡）不会有人替它驱动 Tick；部署器本身主动推一次，
        // 让所有非测试 Play 都走同一条正式装载链，而不是依赖旧 SelfContainedLevel 旁路。
        if (!selfContained) WorldStreamer.Tick();

        // 第一帧 WorldStreamer 还没跑过 Tick，homeWorld / neighborhood 都是空的，
        // 这一帧只报"正在展开预载窗口"，不要据此判断完成。
        if (!selfContained && !WorldStreamer.PreloadingReady)
        {
            ThresholdLoadScreen.SetDeploymentProgress(0.05f);
            return;
        }

        // 目标 = 预载窗口 ∪ 链式常驻世界：开局把整条链一次装完并激活，
        // 之后工厂 / 地铁 / 水淹区之间的传送与行走不再有任何装载或激活成本。
        // 四个世界已由主菜单后台预载到 0.9（见 WorldStreamer.TickMenuPreload），这里只付激活；
        // 激活逐个放行、总时长藏在 MinBootSeconds 的开机黑幕里。
        int total = 0, done = 0;
        if (!selfContained)
        {
            targets.Clear();
            foreach (string world in WorldStreamer.PreloadWindow) targets.Add(world);
            foreach (string world in WorldStreamer.ResidentWorlds) targets.Add(world);
            if (!string.IsNullOrEmpty(WorldStreamer.RestoreWorld)) targets.Add(WorldStreamer.RestoreWorld);
            foreach (string world in targets)
            {
                total++;
                if (WorldStreamer.IsWorldReady(world)) { done++; continue; }
                // 每帧都请求：forced 在世界就绪后会被清掉，没就绪就继续排队。
                WorldStreamer.RequestActivation(world);
            }
        }

        float progress = selfContained ? 1f : (total > 0 ? (float)done / total : 1f);
        ThresholdLoadScreen.SetDeploymentProgress(progress * 0.98f);

        bool allReady = selfContained || done >= total;
        bool shownLongEnough = Time.unscaledTime - startedAt >= MinBootSeconds;
        bool timedOut = Time.unscaledTime - startedAt > TimeoutSeconds;
        // 读档落位没完成前一直盖着黑幕：玩家不该先瞟一眼实验室出生点再被瞬移到存档世界
        if ((allReady && shownLongEnough && !GameFlow.RestorePending) || timedOut)
        {
            if (timedOut && done < total)
                Debug.LogWarning("[StartupDeployment] 部署超时（" + done + "/" + total + "），先放开玩家，未就绪的世界走到门前再激活。");

            ThresholdLoadScreen.SetDeploymentProgress(1f);
            finished = true;
            doneAt = Time.unscaledTime;
            Debug.Log(selfContained
                ? "[StartupDeployment] 独立关卡就绪（无世界流送目标），用时 " + (Time.unscaledTime - startedAt).ToString("F1") + "s"
                : "[StartupDeployment] 开局部署完成：" + done + "/" + total
                  + " 个世界就绪，用时 " + (Time.unscaledTime - startedAt).ToString("F1") + "s；音频隔离 "
                  + WorldAudioGate.Describe());
        }
    }

    private void OnDestroy()
    {
        // 无论怎么销毁都要解锁，否则玩家会被永久冻住
        PlayerInputGate.Set(false);
    }
}
