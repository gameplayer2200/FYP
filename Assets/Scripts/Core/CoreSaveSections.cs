using System;
using UnityEngine;

/// <summary>
/// Core 自己的存档分节：装备状态（PlayerGear）+ 回收点数（SalvageLedger）+ 已结算遗留任务（ContractSystem）。
/// Content / World 的分节由它们各自的程序集登记，这里只管 Core 内部的这几份状态。
/// 进 Play 时登记一次；SaveSystem 的登记表不依赖各程序集的初始化先后。
/// </summary>
public static class CoreSaveSections
{
    [Serializable]
    private class CoreProgress
    {
        public PlayerGear.Snapshot gear;
        public int points;
        public int recycled;
        public ContractSystem.Snapshot contracts;
    }

    private class Section : SaveSystem.ISaveSection
    {
        public string Key { get { return "core"; } }

        public string Capture()
        {
            return JsonUtility.ToJson(new CoreProgress
            {
                gear = PlayerGear.Capture(),
                points = SalvageLedger.Points,
                recycled = SalvageLedger.Recycled,
                contracts = ContractSystem.Capture()
            });
        }

        public void Restore(string json)
        {
            var p = new CoreProgress();
            if (string.IsNullOrEmpty(json))
            {
                Reset();
                return;
            }
            JsonUtility.FromJsonOverwrite(json, p);
            PlayerGear.Restore(p.gear);
            SalvageLedger.Restore(p.points, p.recycled);
            ContractSystem.Restore(p.contracts);
        }

        public void Reset()
        {
            PlayerGear.ResetAll();
            SalvageLedger.Restore(0, 0);
            ContractSystem.Restore(null);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot()
    {
        SaveSystem.Register(new Section());
    }
}
