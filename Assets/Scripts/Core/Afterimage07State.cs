using System;
using UnityEngine;

/// <summary>
/// 电子幽灵 AFTERIMAGE-07 的全局观测状态（Core）。
///
/// 只存「规则事实」与事件，不持有任何 GameObject / Behaviour 引用：
/// 按 ADR-0004 的分层，Player 只读它（三件电量道具的禁用闸门），
/// World 读写它（穿门计数、生成、消失），不产生 Player → World 的反向依赖。
///
/// 规则口径见 design/art/afterimage07-spec.md §2–§3：
/// R1 被观测 → 一瘸一拐靠近；R2 视野外 → 立即瞬移到背后；
/// R3 吸取半径内 → 缓慢掉电 + 电量道具失效；
/// R4 穿门跨世界 → 消失（不跟随）；R5 读档 → 完全停止观测，计数清零。
/// </summary>
public static class Afterimage07State
{
    public const int DefaultSpawnThreshold = 4;

    /// <summary>电子幽灵周围电磁干扰、电量道具失效时的旧系统口吻提示（三件电量道具统一使用）。</summary>
    public const string DisabledHint = "周围有电磁干扰 · 电量道具失效";

    /// <summary>吸取中再次尝试使用电量道具时的短提示（不重复刷屏）。</summary>
    public const string DisabledShortHint = "周围有电磁干扰 · 电量道具失效";

    public enum BanishReason { None, CrossWorld, LoadReset }

    /// <summary>累计「完全跨过门」次数；满 <see cref="SpawnThreshold"/> 次生成一次并清零。</summary>
    public static int CrossCount { get; private set; }

    /// <summary>电子幽灵此刻是否存在于当前世界。</summary>
    public static bool Active { get; private set; }

    /// <summary>玩家是否处于吸取半径内（R3）。</summary>
    public static bool Draining { get; private set; }

    /// <summary>电量道具全局禁用标记（R3 的核心惩罚）：手电 / 探测器 / 任务提示板读它。</summary>
    public static bool PowerDisabled { get { return Draining; } }

    /// <summary>出没阈值，默认 4 次完全穿门（Inspector / 测试可改）。</summary>
    public static int SpawnThreshold { get; set; } = DefaultSpawnThreshold;

    /// <summary>最近一次穿门时，玩家刚穿过的那扇门的位置与朝向（供生成选点参考）。</summary>
    public static Vector3 LastDoorPosition { get; private set; }
    public static Vector3 LastDoorForward { get; private set; }

    /// <summary>满阈值，请求在门附近生成一次（World 层订阅并实例化）。</summary>
    public static event Action<Vector3, Vector3> OnSpawnRequested;
    /// <summary>幽灵被摆脱（穿门 / 读档），World 层据此播溶解或销毁。</summary>
    public static event Action<BanishReason> OnBanished;
    public static event Action<bool> OnActiveChanged;
    public static event Action<bool> OnPowerDisabledChanged;
    public static event Action<int> OnCrossCountChanged;

    public static void SetActive(bool active)
    {
        if (Active == active) return;
        Active = active;
        if (!active) SetDraining(false);
        if (OnActiveChanged != null) OnActiveChanged(active);
    }

    /// <summary>吸取 / 道具禁用的唯一写入口，由幽灵实体按吸取半径每帧同步。</summary>
    public static void SetDraining(bool draining)
    {
        if (Draining == draining) return;
        Draining = draining;
        if (OnPowerDisabledChanged != null) OnPowerDisabledChanged(draining);
    }

    /// <summary>
    /// 玩家完全跨过一扇门（PortalWindow.TryCross 成功后调用）。
    /// 先断观测（R4：绝不跟随玩家跨世界），再累计次数；满阈值则在落地门附近出现一次。
    /// </summary>
    public static void NotifyDoorCrossed(Vector3 doorPos, Vector3 doorForward)
    {
        bool wasActive = Active;
        SetDraining(false);
        SetActive(false);
        if (wasActive && OnBanished != null) OnBanished(BanishReason.CrossWorld);

        LastDoorPosition = doorPos;
        LastDoorForward = doorForward;

        CrossCount++;
        if (OnCrossCountChanged != null) OnCrossCountChanged(CrossCount);

        int threshold = Mathf.Max(1, SpawnThreshold);
        if (CrossCount >= threshold)
        {
            CrossCount = 0;
            if (OnCrossCountChanged != null) OnCrossCountChanged(0);
            Debug.Log("[Afterimage07] 完全穿门累计满 " + threshold + " 次 —— 电子幽灵出现");
            if (OnSpawnRequested != null) OnSpawnRequested(doorPos, doorForward);
        }
    }

    /// <summary>
    /// 存档再读取 / 新游戏（R5）：玩家「完全停止观测」——
    /// 观测链彻底断开、幽灵消失、穿门计数清零、道具禁用立刻解除。
    /// </summary>
    public static void NotifyLoadReset()
    {
        bool wasActive = Active;
        CrossCount = 0;
        SetDraining(false);
        SetActive(false);
        if (wasActive)
        {
            Debug.Log("[Afterimage07] 读档重置 —— 观测链断开、穿门计数清零");
            if (OnBanished != null) OnBanished(BanishReason.LoadReset);
        }
        if (OnCrossCountChanged != null) OnCrossCountChanged(0);
    }

    /// <summary>域重载 / 重新进 Play 前清空静态状态（与 PlayerGear / SaveSystem 同构）。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        CrossCount = 0;
        Active = false;
        Draining = false;
        SpawnThreshold = DefaultSpawnThreshold;
        LastDoorPosition = Vector3.zero;
        LastDoorForward = Vector3.forward;
        OnSpawnRequested = null;
        OnBanished = null;
        OnActiveChanged = null;
        OnPowerDisabledChanged = null;
        OnCrossCountChanged = null;
    }
}
