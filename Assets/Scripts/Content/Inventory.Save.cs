using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// <see cref="Inventory"/> 的存档那一半：已回收异常物记录（供地铁识别牌 / 回程票 / 支线委托等「是否回收过」判定）。
/// 拆到独立文件只为守住仓库规矩：partial 拆分，类型名、文件主名、GUID 都没变，场景与预制体引用不受影响。
///
/// 只存已回收的记录。随身异常物、箱内暂存、随身废料都不存——它们要带回实验室回收才算收益，
/// 读档回到实验室重新出发，与瘫倒散失是同一条规则（见 <see cref="SaveSystem"/> 类注释）。
/// </summary>
public partial class Inventory
{
    [Serializable]
    public class RecycleSnapshot
    {
        public int stored;
        public List<string> names = new List<string>();
    }

    // 已回收异常物的记录（按回收顺序；地铁支线委托按批次核对最近 n 件）。
    readonly List<string> recycledLog = new List<string>();
    readonly HashSet<string> recycledNames = new HashSet<string>();

    /// <summary>该异常物是否已经回收过（识别牌 / 回程票 / 支线委托判定用）。</summary>
    public bool HasRecycled(string name) => recycledNames.Contains(name);

    /// <summary>已回收异常物的名称（按回收顺序）。</summary>
    public IReadOnlyList<string> Recycled => recycledLog;

    void RecordRecycled(List<SpecimenEntry> batch)
    {
        for (int i = 0; i < batch.Count; i++)
        {
            string name = batch[i].name ?? "";
            recycledLog.Add(name);
            if (name.Length > 0) recycledNames.Add(name);
        }
    }

    /// <summary>取出已回收记录（供存档）。</summary>
    public RecycleSnapshot CaptureRecycle()
    {
        var s = new RecycleSnapshot { stored = RecycledSpecimenCount };
        s.names.AddRange(recycledLog);
        return s;
    }

    /// <summary>按快照还原已回收记录，随身与箱内暂存一律清空。传 null = 新游戏。</summary>
    public void RestoreRecycle(RecycleSnapshot s)
    {
        recycledLog.Clear();
        recycledNames.Clear();
        pending.Clear();
        pendingSources.Clear();
        staged.Clear();
        scrap.Clear();
        stagedScrap.Clear();
        KnobCount = 0;
        SpecimenCount = 0;
        RecycledSpecimenCount = 0;

        if (s != null)
        {
            RecycledSpecimenCount = Mathf.Max(0, s.stored);
            if (s.names != null)
            {
                for (int i = 0; i < s.names.Count; i++)
                {
                    string name = s.names[i] ?? "";
                    recycledLog.Add(name);
                    if (name.Length > 0) recycledNames.Add(name);
                }
            }
        }

        NotifySpecimen();
        if (OnKnobChanged != null) OnKnobChanged(0);
        if (OnScrapChanged != null) OnScrapChanged(0);
    }
}
