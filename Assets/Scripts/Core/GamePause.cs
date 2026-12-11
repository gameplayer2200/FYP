using System;
using UnityEngine;

/// <summary>
/// 暂停闸门（Core 静态）：暂停时冻结游戏时间、停掉声音；各输入点每帧问一句再决定要不要响应。
///
/// 【为什么只冻结时间不够】
/// <c>Time.timeScale = 0</c> 只是让 deltaTime 归零——Update 照跑，按 E、按 F、按 Q 仍然读得到。
/// 暂停时按 Q 换班，等于在冻结的世界里把玩家瞬移一次。所以凡是直接读 Input 的地方都要先看 <see cref="Paused"/>。
/// 这类"每帧早退"的写法与 <c>PlayerInputGate</c> 同源：不禁用组件，免得打断 Awake/OnEnable 建立的缓存。
///
/// 【为什么不并进 PlayerInputGate】
/// 那个闸门是给"开局部署 / 残档阅读窗"用的，语义是"能看、不能动"；暂停要连视角一起停。
/// 而且暂停菜单要靠"那个闸门此刻有没有被别人锁着"来判断 Esc 该归谁，两者混用会互相误解。
///
/// 鼠标不在这里管：解锁与重锁由暂停菜单按"暂停前是不是锁着"还原（同 SalvageShop 的 wasLocked 做法）。
/// </summary>
public static class GamePause
{
    /// <summary>此刻是否暂停。</summary>
    public static bool Paused { get; private set; }

    /// <summary>暂停状态变化时触发一次（参数 = 是否暂停）。HUD 与演出可以据此收起或定格。</summary>
    public static event Action<bool> Changed;

    /// <summary>暂停 / 继续。重复调用同一状态无副作用。</summary>
    public static void Set(bool paused)
    {
        if (Paused == paused) return;
        Paused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        if (Changed != null) Changed(paused);
    }

    // 域重载 / 重新进 Play 前复位：timeScale 是引擎全局量，不清会把编辑器留在"暂停"里。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Paused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Changed = null;
    }
}
