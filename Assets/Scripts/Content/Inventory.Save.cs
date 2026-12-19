using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// <see cref="Inventory"/> 的存档那一半：收容数据库（图鉴）的取出与还原。
/// 拆到独立文件只为守住仓库规矩（pre-commit 拦 >20 KB 的 .cs）：partial 拆分，
/// 类型名、文件主名、GUID 都没变，场景与预制体引用不受影响。
///
/// 只存已收容的档案。随身异常物、箱内暂存、随身废料都不存——它们要带回实验室收容才算收益，
/// 读档回到实验室重新出发，与瘫倒散失是同一条规则（见 <see cref="SaveSystem"/> 类注释）。
/// </summary>
public partial class Inventory
{
    [Serializable]
    public class ArchiveEntry
    {
        public string name;
        public string flavor;
    }

    [Serializable]
    public class ArchiveSnapshot
    {
        public int stored;
        public List<ArchiveEntry> entries = new List<ArchiveEntry>();
    }

    /// <summary>取出收容数据库（供存档）。</summary>
    public ArchiveSnapshot CaptureArchive()
    {
        var s = new ArchiveSnapshot { stored = StoredSpecimenCount };
        for (int i = 0; i < archive.Count; i++)
            s.entries.Add(new ArchiveEntry { name = archive[i].name, flavor = archive[i].flavor });
        return s;
    }

    /// <summary>按快照还原收容数据库，随身与箱内暂存一律清空。传 null = 新游戏。</summary>
    public void RestoreArchive(ArchiveSnapshot s)
    {
        archive.Clear();
        pending.Clear();
        pendingSources.Clear();
        staged.Clear();
        scrap.Clear();
        stagedScrap.Clear();
        KnobCount = 0;
        SpecimenCount = 0;
        StoredSpecimenCount = 0;

        if (s != null)
        {
            StoredSpecimenCount = Mathf.Max(0, s.stored);
            if (s.entries != null)
            {
                for (int i = 0; i < s.entries.Count; i++)
                {
                    var e = s.entries[i];
                    if (e == null) continue;
                    archive.Add(new SpecimenArch { name = e.name ?? "", flavor = e.flavor ?? "" });
                }
            }
        }

        NotifySpecimen();
        if (OnKnobChanged != null) OnKnobChanged(0);
        if (OnScrapChanged != null) OnScrapChanged(0);
    }
}
