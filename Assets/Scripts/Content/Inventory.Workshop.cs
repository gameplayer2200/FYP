using UnityEngine;

public partial class Inventory
{
    // 检修台只借用源模型的可见网格。回收、掉落与同名判重仍由原来的背包队列负责。
    public bool TryReadCarried(int index, out SpecimenEntry entry, out GameObject source)
    {
        entry = default;
        source = null;
        if (index < 0 || index >= pending.Count) return false;
        entry = pending[index];
        if (index < pendingSources.Count) source = pendingSources[index];
        return true;
    }

    // 优先耗用低价值普通废料，排除有独立喷射功能的灭火器。确认页显示实际耗材。
    int WorkshopMaterialIndex()
    {
        int best = -1;
        for (int i=0; i<scrap.Count; i++)
        {
            if (scrap[i].icon == ExtinguisherIcon) continue;
            if (best < 0 || scrap[i].points < scrap[best].points) best=i;
        }
        return best;
    }

    public bool TryGetWorkshopMaterial(out ScrapEntry entry)
    {
        int i = WorkshopMaterialIndex();
        entry = i < 0 ? default : scrap[i];
        return i >= 0;
    }

    public bool SpendWorkshopMaterial(ScrapEntry quoted)
    {
        int i = WorkshopMaterialIndex();
        if (i < 0 || quoted.source != scrap[i].source || quoted.name != scrap[i].name ||
            quoted.points != scrap[i].points || quoted.icon != scrap[i].icon) return false;
        scrap.RemoveAt(i);
        OnScrapChanged?.Invoke(scrap.Count);
        return true;
    }
}
