using System.Collections.Generic;
using UnityEngine;

/// <summary>各世界发布随身异常物读数。背包只负责显示，读数不写入图鉴或存档。</summary>
public static class SpecimenSignal
{
    internal readonly struct Reading
    {
        public readonly string mark;
        public readonly int stage;
        public readonly float amount;

        public Reading(string mark, int stage, float amount)
        {
            this.mark = mark;
            this.stage = Mathf.Clamp(stage, 0, 3);
            this.amount = Mathf.Clamp01(amount);
        }
    }

    // 背包中同名异常物最多一件。原始图标仍用 floppy，单字标识与图标一起移动。
    public static void Set(string name, int stage, float amount)
    {
        var bag = Inventory.Instance;
        if (!bag || !bag.HasSpecimenNamed(name)) return;
        string mark = name switch
        {
            "零点回程票" => "票",
            "空席来电" => "话",
            "逆走电表" => "表",
            "复读磁带" => "带",
            "逆雨红伞" => "伞",
            _ => null
        };
        if (mark != null) bag.signals[name] = new Reading(mark, stage, amount);
    }

    public static void Clear()
    {
        if (Inventory.Instance) Inventory.Instance.signals.Clear();
    }
}

public partial class Inventory
{
    // 由当前玩家持有，换局、读档和瘫倒都不会留下静态读数。
    internal readonly Dictionary<string, SpecimenSignal.Reading> signals =
        new Dictionary<string, SpecimenSignal.Reading>(PlayerGear.SlotCount);

    // 真实栏位按探索道具、掌心魔方、废料、异常物排序。故障错位只影响图标显示。
    int SelectedCargoIndex => PlayerGear.SelectedIndex - PlayerGear.HeldGearCount - (HasPalmCube ? 1 : 0);

    public bool TryReadSelectedSpecimen(out SpecimenArch entry, out GameObject source) =>
        TryReadCarried(SelectedCargoIndex - scrap.Count, out entry, out source);

    internal SpecimenSignal.Reading ReadSignal(int index)
    {
        var name = pending[index].name;
        return name != null && signals.TryGetValue(name, out var reading) ? reading : default;
    }
}
