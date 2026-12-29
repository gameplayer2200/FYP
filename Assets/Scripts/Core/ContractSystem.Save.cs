using System;

/// <summary>
/// 遗留任务的存档那一半：只存已自动核验入账的条目（completedIds）。
/// 进行中的世界事实、随身物都不存——读档回实验室时，世界状态按现有规则重来。
/// 旧档只有 completedCount（旧顺序链口径：前 n 条已交差），读档时按目录顺序迁移成对应条目。
/// </summary>
public static partial class ContractSystem
{
    [Serializable]
    public class Snapshot
    {
        public int completedCount;
        public string[] completedIds;
    }

    public static Snapshot Capture()
    {
        var ids = new string[completedIds.Count];
        completedIds.CopyTo(ids);
        return new Snapshot { completedCount = completedIds.Count, completedIds = ids };
    }

    public static void Restore(Snapshot snapshot)
    {
        completedIds.Clear();
        totalScrapPoints = 0;
        totalSpecimens = 0;
        facts = ContractWorldFact.None;
        hasLeftHome = false;
        returnedHome = false;
        depositedNames.Clear();

        if (snapshot != null)
        {
            if (snapshot.completedIds != null && snapshot.completedIds.Length > 0)
            {
                for (int i = 0; i < snapshot.completedIds.Length; i++)
                    if (Find(snapshot.completedIds[i]) != null) completedIds.Add(snapshot.completedIds[i]);
            }
            else if (snapshot.completedCount > 0)
            {
                var defs = ContractCatalog.Definitions;
                int n = Math.Min(snapshot.completedCount, defs.Length);
                for (int i = 0; i < n; i++) completedIds.Add(defs[i].id);
            }
        }
        Notify();
    }
}
