using UnityEngine;

/// <summary>
/// Content 程序集的存档分节：收容数据库（图鉴）。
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
            return inv == null ? null : JsonUtility.ToJson(inv.CaptureArchive());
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
            var s = new Inventory.ArchiveSnapshot();
            JsonUtility.FromJsonOverwrite(json, s);
            inv.RestoreArchive(s);
        }

        public void Reset()
        {
            var inv = Inventory.Instance;
            if (inv != null) inv.RestoreArchive(null);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot()
    {
        SaveSystem.Register(new Section());
    }
}
