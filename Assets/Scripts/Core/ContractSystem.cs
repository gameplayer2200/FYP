using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 主线委托状态中枢（Core）。
///
/// 经济规则：**接单不花点数，交差时发点数**。回收废料仍会在收容台换点，
/// 但点数只用于商店消费，不再作为接任务的入场费。任务目标由世界事实和收容入账共同推进，
/// 玩家不能只靠捡东西过关。
///
/// 设计约束：
/// - 只保存已结算的主线进度（completedCount），不保存进行中的世界状态；
/// - 世界层只上报离散事实，Core 不反向引用 MetroBlackout / FloodedLoopState；
/// - 任务提示板是内容层 UI，状态全部从这里读，避免每个场景各写一套目标。
/// </summary>
public static partial class ContractSystem
{
    public static event Action OnChanged;

    /// <summary>主线全部交差的那一刻触发一次（只在 TryClaim 里发；读档恢复已完成进度不会触发）。</summary>
    public static event Action OnChainCompleted;

    private static int activeIndex = -1;
    private static int completedCount;
    private static int baselineScrapPoints;
    private static int baselineSpecimens;
    private static int totalScrapPoints;
    private static int totalSpecimens;
    private static ContractWorldFact facts;
    private static bool hasLeftHome;
    private static bool returnedHome;
    private static string lastFailure = "";
    private static readonly HashSet<string> depositedNames = new HashSet<string>();

    public static int CompletedCount { get { return completedCount; } }
    public static int TotalCount { get { return ContractCatalog.Definitions.Length; } }
    public static bool HasActive { get { return activeIndex >= 0 && activeIndex < TotalCount; } }
    public static bool HasOffer { get { return completedCount >= 0 && completedCount < TotalCount; } }
    public static string LastFailure { get { return lastFailure; } }

    public static ContractDefinition ActiveDefinition
    {
        get { return HasActive ? ContractCatalog.Definitions[activeIndex] : null; }
    }

    public static ContractDefinition OfferDefinition
    {
        get { return HasOffer ? ContractCatalog.Definitions[completedCount] : null; }
    }
    public static bool IsReady
    {
        get
        {
            var def = ActiveDefinition;
            if (def == null) return false;
            if ((facts & def.requiredFacts) != def.requiredFacts) return false;
            if (def.requiredScrapPoints > 0
                && totalScrapPoints - baselineScrapPoints < def.requiredScrapPoints) return false;
            if (def.requiredSpecimens > 0
                && totalSpecimens - baselineSpecimens < def.requiredSpecimens) return false;
            if (!string.IsNullOrEmpty(def.requiredSpecimen) && !depositedNames.Contains(def.requiredSpecimen)) return false;
            if (def.requireReturn && !(hasLeftHome && returnedHome && WorldPresence.InHome)) return false;
            return true;
        }
    }

    /// <summary>接下一张主线委托。只能在实验室、且当前没有进行中的委托时成功。</summary>
    public static bool AcceptNext()
    {
        if (HasActive || !HasOffer || !WorldPresence.InHome) return false;
        activeIndex = completedCount;
        baselineScrapPoints = totalScrapPoints;
        baselineSpecimens = totalSpecimens;
        hasLeftHome = false;
        returnedHome = false;
        lastFailure = "";
        Notify();
        return true;
    }

    /// <summary>交差：必须目标全部完成、人在实验室。返回实际发放的点数。</summary>
    public static bool TryClaim(out int payout)
    {
        payout = 0;
        var def = ActiveDefinition;
        if (def == null || !IsReady || !WorldPresence.InHome) return false;

        payout = def.reward + (def.bonus > 0 ? def.bonus : 0);
        SalvageLedger.AwardContractPoints(payout);
        completedCount = Mathf.Min(TotalCount, activeIndex + 1);
        activeIndex = -1;
        baselineScrapPoints = 0;
        baselineSpecimens = 0;
        hasLeftHome = false;
        returnedHome = false;
        lastFailure = "";
        bool chainDone = completedCount >= TotalCount;
        Notify();
        if (chainDone && OnChainCompleted != null) OnChainCompleted();
        return true;
    }

    /// <summary>世界里的一次离散事实。重复上报不会改变结果。</summary>
    public static void NotifyFact(ContractWorldFact fact)
    {
        if (fact == ContractWorldFact.None) return;
        if ((facts & fact) == fact) return;
        facts |= fact;
        Notify();
    }

    /// <summary>异常物已经真正入账（不是刚捡到）。</summary>
    public static void NotifySpecimenDeposited(string name)
    {
        totalSpecimens++;
        if (!string.IsNullOrEmpty(name)) depositedNames.Add(name);
        Notify();
    }

    /// <summary>废料已在收容台结算成点数；只累计合同要求的“新回收点数”。</summary>
    public static void NotifySalvageRecycled(int items, int points)
    {
        if (points <= 0) return;
        totalScrapPoints += points;
        Notify();
    }
    /// <summary>由 WorldPresence 在穿门后调用：合同要求先离开实验室，再安全回来。</summary>
    public static void NotifyWorldChanged()
    {
        if (!HasActive) return;
        if (!WorldPresence.InHome) hasLeftHome = true;
        else if (hasLeftHome) returnedHome = true;
        Notify();
    }

    /// <summary>瘫倒 / 现实崩解：本轮委托作废，回实验室可重新接同一张。</summary>
    public static void NotifyCollapse()
    {
        if (!HasActive) return;
        lastFailure = ActiveDefinition.title + "：本轮未完成，委托已作废。";
        activeIndex = -1;
        baselineScrapPoints = 0;
        baselineSpecimens = 0;
        hasLeftHome = false;
        returnedHome = false;
        Notify();
    }

    /// <summary>任务提示板用：把当前合同的每条目标拆成已/未完成。</summary>
    public static ContractObjectiveStatus[] BuildObjectiveStatuses()
    {
        var def = ActiveDefinition;
        if (def == null) return Array.Empty<ContractObjectiveStatus>();

        var list = new List<ContractObjectiveStatus>(6);
        AddFact(list, def, ContractWorldFact.MetroPower, facts);
        AddFact(list, def, ContractWorldFact.FactorySolved, facts);
        AddFact(list, def, ContractWorldFact.FactoryLockedNight, facts);
        AddFact(list, def, ContractWorldFact.FloodedSafe, facts);
        AddFact(list, def, ContractWorldFact.FloodedDoor, facts);

        if (def.requiredScrapPoints > 0)
        {
            int have = Mathf.Max(0, totalScrapPoints - baselineScrapPoints);
            list.Add(new ContractObjectiveStatus
            {
                label = "回收新增点数",
                detail = have + " / " + def.requiredScrapPoints + " 点",
                done = have >= def.requiredScrapPoints
            });
        }

        if (def.requiredSpecimens > 0)
        {
            int have = Mathf.Max(0, totalSpecimens - baselineSpecimens);
            list.Add(new ContractObjectiveStatus
            {
                label = "收容入账异常物",
                detail = have + " / " + def.requiredSpecimens + " 件",
                done = have >= def.requiredSpecimens
            });
        }

        if (!string.IsNullOrEmpty(def.requiredSpecimen))
        {
            bool done = depositedNames.Contains(def.requiredSpecimen);
            list.Add(new ContractObjectiveStatus
            {
                label = "入账指定证物",
                detail = (done ? "已入账 · " : "未入账 · ") + def.requiredSpecimen,
                done = done
            });
        }

        if (def.requireReturn)
        {
            bool done = hasLeftHome && returnedHome && WorldPresence.InHome;
            list.Add(new ContractObjectiveStatus
            {
                label = "撤离并返回实验室",
                detail = done ? "已返回" : (hasLeftHome ? "尚未返回" : "尚未出发"),
                done = done
            });
        }
        return list.ToArray();
    }
    /// <summary>给 HUD 的“下一步”动态提示。</summary>
    public static string NextStep
    {
        get
        {
            var def = ActiveDefinition;
            if (def == null) return HasOffer ? "在实验室接取下一张委托" : "主线委托已完成";
            if (IsReady) return "目标完成——在实验室按 C 交差";
            var statuses = BuildObjectiveStatuses();
            for (int i = 0; i < statuses.Length; i++)
                if (!statuses[i].done) return statuses[i].label + "：" + statuses[i].detail;
            return def.fieldHint;
        }
    }

    /// <summary>当前合同已完成目标数（UI 的 “2/4”）。</summary>
    public static int CompletedObjectiveCount
    {
        get
        {
            var statuses = BuildObjectiveStatuses();
            int n = 0;
            for (int i = 0; i < statuses.Length; i++) if (statuses[i].done) n++;
            return n;
        }
    }

    /// <summary>新游戏：清空全部进度。</summary>
    public static void ResetProgress()
    {
        activeIndex = -1;
        completedCount = 0;
        baselineScrapPoints = 0;
        baselineSpecimens = 0;
        totalScrapPoints = 0;
        totalSpecimens = 0;
        facts = ContractWorldFact.None;
        hasLeftHome = false;
        returnedHome = false;
        lastFailure = "";
        depositedNames.Clear();
        Notify();
    }

    /// <summary>读档：只恢复已交差的主线进度。</summary>
    public static void RestoreCompleted(int count)
    {
        activeIndex = -1;
        completedCount = Mathf.Clamp(count, 0, TotalCount);
        baselineScrapPoints = 0;
        baselineSpecimens = 0;
        totalScrapPoints = 0;
        totalSpecimens = 0;
        facts = ContractWorldFact.None;
        hasLeftHome = false;
        returnedHome = false;
        lastFailure = "";
        depositedNames.Clear();
        Notify();
    }

    private static void AddFact(List<ContractObjectiveStatus> list, ContractDefinition def, ContractWorldFact fact, ContractWorldFact current)
    {
        if ((def.requiredFacts & fact) != fact) return;
        bool done = (current & fact) == fact;
        list.Add(new ContractObjectiveStatus
        {
            label = ContractCatalog.FactLabel(fact),
            detail = done ? "已完成" : "未完成",
            done = done
        });
    }

    private static void Notify()
    {
        if (OnChanged != null) OnChanged();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot()
    {
        // 没有域重载的重复 Play 也要清场；UI 会在场景 Start 时重新订阅。
        OnChanged = null;
        OnChainCompleted = null;
        activeIndex = -1;
        completedCount = 0;
        baselineScrapPoints = 0;
        baselineSpecimens = 0;
        totalScrapPoints = 0;
        totalSpecimens = 0;
        facts = ContractWorldFact.None;
        hasLeftHome = false;
        returnedHome = false;
        lastFailure = "";
        depositedNames.Clear();
    }
}
