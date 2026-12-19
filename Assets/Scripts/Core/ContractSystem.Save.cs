using System;

/// <summary>
/// 委托的存档那一半：只存已交差的主线进度。
/// 进行中的合同、世界事实、随身物都不存——读档回实验室时，世界状态按现有规则重来。
/// </summary>
public static partial class ContractSystem
{
    [Serializable]
    public class Snapshot
    {
        public int completedCount;
    }

    public static Snapshot Capture()
    {
        return new Snapshot { completedCount = completedCount };
    }

    public static void Restore(Snapshot snapshot)
    {
        RestoreCompleted(snapshot != null ? snapshot.completedCount : 0);
    }
}
