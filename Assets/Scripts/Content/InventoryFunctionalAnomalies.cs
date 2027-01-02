using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 有功能的异常物（掌心魔方 / 发条提灯 / 换班怀表）：与普通异常物共用随身 / 收容台回收流程，
/// 占异常物格、按自身点数回收（均高于普通异常物 20~40 点），持有期间提供对应功能。
/// 回收后能力随持有状态失效（PlayerGear 的闸门由这里置位 / 释放）。
/// </summary>
public partial class Inventory
{
    public const string PalmCubeName = "掌心魔方";
    public const int PalmCubeRecycleValue = 80;
    public const string LanternName = "发条提灯";
    public const int LanternRecycleValue = 60;
    public const string ShiftWatchName = "换班怀表";
    public const int ShiftWatchRecycleValue = 60;

    private const string PalmCubeFlavor = "六面归一的异常物。握在掌心时，可把自己短暂摊成一张二维贴纸。";
    private const string LanternFlavor = "发条更夫留下的提灯。左手常亮，不耗电。";
    private const string ShiftWatchFlavor = "值班室落地钟的表芯。握住它，可以强行拨动工厂的班次。";

    /// <summary>随身是否持有掌心魔方。</summary>
    public bool HasPalmCube => HasSpecimenNamed(PalmCubeName);

    /// <summary>随身是否持有发条提灯。</summary>
    public bool HasLantern => HasSpecimenNamed(LanternName);

    /// <summary>随身是否持有换班怀表。</summary>
    public bool HasShiftWatch => HasSpecimenNamed(ShiftWatchName);

    /// <summary>把掌心魔方收入物品栏（一格、不重复）。五格已满则失败。</summary>
    public bool AddPalmCube()
    {
        if (HasPalmCube) return true;
        return AddSpecimen(new SpecimenEntry
        {
            name = PalmCubeName,
            flavor = PalmCubeFlavor,
            points = PalmCubeRecycleValue,
            icon = "palmcube"
        });
    }

    /// <summary>把发条提灯收入物品栏（一格、不重复）。五格已满则失败；成功后开启提灯能力闸门。</summary>
    public bool AddLantern()
    {
        if (HasLantern) return true;
        if (!AddSpecimen(new SpecimenEntry
        {
            name = LanternName,
            flavor = LanternFlavor,
            points = LanternRecycleValue,
            icon = "lantern"
        })) return false;
        PlayerGear.AcquireLantern();
        return true;
    }

    /// <summary>把换班怀表收入物品栏（一格、不重复）。五格已满则失败；成功后开启怀表能力闸门。</summary>
    public bool AddShiftWatch()
    {
        if (HasShiftWatch) return true;
        if (!AddSpecimen(new SpecimenEntry
        {
            name = ShiftWatchName,
            flavor = ShiftWatchFlavor,
            points = ShiftWatchRecycleValue,
            icon = "shiftwatch"
        })) return false;
        PlayerGear.AcquireShiftWatch();
        return true;
    }

    /// <summary>收容台结算后：被回收的功能异常物立刻关闭对应能力（组件据此卸下提灯 / 怀表）。</summary>
    private static void ReleaseFunctionalAnomalies(IReadOnlyList<string> names)
    {
        for (int i = 0; i < names.Count; i++)
        {
            if (names[i] == LanternName) PlayerGear.ReleaseLantern();
            else if (names[i] == ShiftWatchName) PlayerGear.ReleaseShiftWatch();
        }
    }
}
