using System;
using UnityEngine;

/// <summary>监狱戒指任务的阶段。</summary>
public enum PrisonRingStage
{
    NotStarted = 0,
    Searching = 1,
    Delivered = 2
}

/// <summary>
/// 「找被关在监狱里的人 → 去上一层的抽屉柜找龙形戒指 → 交还给他 → 怪物消失」的任务进度。
///
/// <para>和 FloodedLoopState 一样是本次 Play 会话内的静态状态：退出 Play / 重启游戏会重置，
/// 适合 OfficePack 这种独立的监狱层域；以后要接入正式存档，再套一个 SaveSystem 分节即可。</para>
/// </summary>
public static class PrisonRingQuestState
{
    /// <summary>当前任务阶段。</summary>
    public static PrisonRingStage Stage { get; private set; }

    /// <summary>戒指是否已经在玩家身上（任务道具不占背包格，不会因瘫倒掉落）。</summary>
    public static bool HasRing { get; private set; }

    /// <summary>是否已经交货（之后 Boss 永久不再出现）。</summary>
    public static bool IsDelivered { get { return Stage == PrisonRingStage.Delivered; } }

    /// <summary>任意状态变化时广播（拾取物、NPC 提示都靠它刷新）。</summary>
    public static event Action OnChanged;

    /// <summary>接受任务：从「没聊过」进入「寻找戒指」。</summary>
    public static void AcceptQuest()
    {
        if (Stage != PrisonRingStage.NotStarted) return;
        Stage = PrisonRingStage.Searching;
        Raise();
    }

    /// <summary>捡到戒指。交货后不能再拿；没接任务就先捡了也会自动进入寻找阶段。</summary>
    public static bool TakeRing()
    {
        if (HasRing || IsDelivered) return false;
        HasRing = true;
        if (Stage == PrisonRingStage.NotStarted) Stage = PrisonRingStage.Searching;
        Raise();
        return true;
    }

    /// <summary>把戒指交给囚犯：消耗戒指并标记已交货。</summary>
    public static bool GiveRing()
    {
        if (!HasRing || IsDelivered) return false;
        HasRing = false;
        Stage = PrisonRingStage.Delivered;
        Raise();
        return true;
    }

    /// <summary>本次 Play 会话内清空（调试 / 以后的新游戏流程调用）。</summary>
    public static void ResetAll()
    {
        Stage = PrisonRingStage.NotStarted;
        HasRing = false;
        Raise();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot()
    {
        Stage = PrisonRingStage.NotStarted;
        HasRing = false;
        OnChanged = null;
    }

    private static void Raise()
    {
        if (OnChanged != null) OnChanged();
    }
}
