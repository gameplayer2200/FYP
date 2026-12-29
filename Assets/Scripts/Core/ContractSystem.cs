using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 旧系统遗留任务状态中枢（Core）。
///
/// 口径：TH-001 ~ TH-005 是**旧系统遗留任务**（历史待办记录），不是委托——
/// 不排序（没有当前 / 下一张 / 主线进度）、没有接单 / 交差 / 进行中状态、瘫倒不清任务；
/// 五条从开局即可做，完成条件挂在全局事实与收容台已入账条目上，条件满足后回实验室自动核验入账。
/// 奖励按难度档定价（同档同酬），与编号、完成顺序无关。
///
/// 设计约束：
/// - 只保存已结算的任务记录（completedIds），不保存进行中的世界状态；
/// - 世界层只上报离散事实，Core 不反向引用 MetroBlackout / FloodedLoopState；
/// - 任务提示板是内容层 UI，状态全部从这里读，避免每个场景各写一套目标。
/// </summary>
public static partial class ContractSystem
{
    public static event Action OnChanged;

    /// <summary>五条遗留任务全部结算的那一刻触发一次（只在自动核验入账里发；读档恢复 / 新游戏重置不触发）。</summary>
    public static event Action OnChainCompleted;

    /// <summary>某条遗留任务刚被自动核验入账（def, 发放点数）；读档恢复 / 新游戏重置不触发。</summary>
    public static event Action<ContractDefinition, int> OnSettled;

    private static readonly HashSet<string> completedIds = new HashSet<string>();
    private static int totalScrapPoints;
    private static int totalSpecimens;
    private static ContractWorldFact facts;
    private static bool hasLeftHome;
    private static bool returnedHome;
    private static readonly HashSet<string> depositedNames = new HashSet<string>();

    public static int CompletedCount { get { return completedIds.Count; } }
    public static int TotalCount { get { return ContractCatalog.Definitions.Length; } }
    public static bool HasCompletedAll { get { return CompletedCount >= TotalCount; } }

    public static bool IsCompleted(ContractDefinition def)
    {
        return def != null && completedIds.Contains(def.id);
    }

    public static ContractDefinition Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        var defs = ContractCatalog.Definitions;
        for (int i = 0; i < defs.Length; i++)
            if (defs[i].id == id) return defs[i];
        return null;
    }

    /// <summary>该条遗留任务的完成条件此刻是否已满足（与是否已结算无关）。</summary>
    public static bool IsSatisfied(ContractDefinition def)
    {
        if (def == null) return false;
        if ((facts & def.requiredFacts) != def.requiredFacts) return false;
        if (def.requiredScrapPoints > 0 && totalScrapPoints < def.requiredScrapPoints) return false;
        if (def.requiredSpecimens > 0 && totalSpecimens < def.requiredSpecimens) return false;
        if (!string.IsNullOrEmpty(def.requiredSpecimen) && !depositedNames.Contains(def.requiredSpecimen)) return false;
        if (def.requireReturn && !(hasLeftHome && returnedHome && WorldPresence.InHome)) return false;
        return true;
    }

    /// <summary>该条遗留任务是否满足入账条件（条件满足 + 未结算 + 人在实验室）。</summary>
    public static bool IsReady(ContractDefinition def)
    {
        return def != null && !completedIds.Contains(def.id) && WorldPresence.InHome && IsSatisfied(def);
    }

    /// <summary>世界里的一次离散事实。重复上报不会改变结果；人在实验室时立刻自动核验。</summary>
    public static void NotifyFact(ContractWorldFact fact)
    {
        if (fact == ContractWorldFact.None) return;
        if ((facts & fact) == fact) return;
        facts |= fact;
        Evaluate();
    }

    /// <summary>异常物已经真正入账（不是刚捡到）。</summary>
    public static void NotifySpecimenDeposited(string name)
    {
        totalSpecimens++;
        if (!string.IsNullOrEmpty(name)) depositedNames.Add(name);
        Evaluate();
    }

    /// <summary>废料已在收容台结算成点数；累计整局已入账点数用于任务核验。</summary>
    public static void NotifySalvageRecycled(int items, int points)
    {
        if (points <= 0) return;
        totalScrapPoints += points;
        Evaluate();
    }

    /// <summary>由 WorldPresence 在穿门后调用：记录离开 / 返回，并在回到实验室时自动核验入账。</summary>
    public static void NotifyWorldChanged()
    {
        if (!WorldPresence.InHome) hasLeftHome = true;
        else if (hasLeftHome) returnedHome = true;
        Evaluate();
    }

    /// <summary>瘫倒：遗留任务没有“进行中”状态，不中止、不清空、不重置（保留此入口供旧调用方安全无效）。</summary>
    public static void NotifyCollapse()
    {
    }

    /// <summary>任务提示板用：把某条遗留任务的目标拆成已 / 未完成。</summary>
    public static ContractObjectiveStatus[] BuildObjectiveStatuses(ContractDefinition def)
    {
        if (def == null) return Array.Empty<ContractObjectiveStatus>();

        var list = new List<ContractObjectiveStatus>(6);
        AddFact(list, def, ContractWorldFact.MetroPower, facts);
        AddFact(list, def, ContractWorldFact.FactorySolved, facts);
        AddFact(list, def, ContractWorldFact.FactoryLockedNight, facts);
        AddFact(list, def, ContractWorldFact.FloodedSafe, facts);
        AddFact(list, def, ContractWorldFact.FloodedDoor, facts);

        if (def.requiredScrapPoints > 0)
        {
            int have = Mathf.Max(0, totalScrapPoints);
            list.Add(new ContractObjectiveStatus
            {
                label = "回收入账点数",
                detail = have + " / " + def.requiredScrapPoints + " 点",
                done = have >= def.requiredScrapPoints
            });
        }

        if (def.requiredSpecimens > 0)
        {
            int have = Mathf.Max(0, totalSpecimens);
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
                label = "入档指定异常物",
                detail = (done ? "已入档 · " : "未入档 · ") + def.requiredSpecimen,
                done = done
            });
        }

        if (def.requireReturn)
        {
            bool done = hasLeftHome && returnedHome && WorldPresence.InHome;
            list.Add(new ContractObjectiveStatus
            {
                label = "返回实验室",
                detail = done ? "已返回" : (hasLeftHome ? "尚未返回" : "尚未出发"),
                done = done
            });
        }
        return list.ToArray();
    }

    /// <summary>新游戏：清空全部进度。</summary>
    public static void ResetProgress()
    {
        completedIds.Clear();
        totalScrapPoints = 0;
        totalSpecimens = 0;
        facts = ContractWorldFact.None;
        hasLeftHome = false;
        returnedHome = false;
        depositedNames.Clear();
        Notify();
    }

    /// <summary>
    /// 按当前全局事实 / 入账条目自动核验：只结算「人在实验室且条件已满足」的未结算任务，奖励计入回收点数。
    /// 全部结算的那一刻触发一次 OnChainCompleted。返回本次新结算的总点数。
    /// </summary>
    public static int Evaluate()
    {
        int awarded = 0;
        bool changed = false;
        bool completedAllNow = false;

        if (WorldPresence.InHome)
        {
            var defs = ContractCatalog.Definitions;
            for (int i = 0; i < defs.Length; i++)
            {
                var def = defs[i];
                if (completedIds.Contains(def.id)) continue;
                if (!IsSatisfied(def)) continue;

                completedIds.Add(def.id);
                awarded += def.reward;
                changed = true;
                if (def.reward > 0) SalvageLedger.AwardContractPoints(def.reward);
                if (OnSettled != null) OnSettled(def, def.reward);
            }
            completedAllNow = changed && completedIds.Count >= TotalCount;
        }

        if (changed)
        {
            Notify();
            if (completedAllNow && OnChainCompleted != null) OnChainCompleted();
        }
        return awarded;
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
        OnSettled = null;
        completedIds.Clear();
        totalScrapPoints = 0;
        totalSpecimens = 0;
        facts = ContractWorldFact.None;
        hasLeftHome = false;
        returnedHome = false;
        depositedNames.Clear();
    }
}
