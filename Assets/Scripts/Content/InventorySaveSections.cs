using UnityEngine;

/// <summary>
/// Content 程序集的存档分节：已回收异常物记录（供地铁玩法判定「是否回收过」）。
/// 登记入口见 <see cref="SaveSystem"/>；读档发生在实验室场景装载之后，那时 <see cref="Inventory.Instance"/> 已经就绪。
/// </summary>
public static class InventorySaveSections
{
    private class Section : SaveSystem.ISaveSection
    {
        public string Key { get { return "inventory"; } }

        public string Capture()
        {
            var inv = Inventory.Instance;
            return inv == null ? null : JsonUtility.ToJson(inv.CaptureRecycle());
        }

        public void Restore(string json)
        {
            var inv = Inventory.Instance;
            if (inv == null) return;
            if (string.IsNullOrEmpty(json))
            {
                Reset();
                return;
            }
            var s = new Inventory.RecycleSnapshot();
            JsonUtility.FromJsonOverwrite(json, s);
            inv.RestoreRecycle(s);
        }

        public void Reset()
        {
            var inv = Inventory.Instance;
            if (inv != null) inv.RestoreRecycle(null);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot()
    {
        SaveSystem.Register(new Section());
    }
}
