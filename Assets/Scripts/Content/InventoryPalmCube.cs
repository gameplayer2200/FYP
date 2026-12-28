using System;
using UnityEngine;

/// <summary>复原后拾得的掌心魔方作为独立珍品进入物品栏；可交收容台作为高价异常珍品回收，瘫倒时不会丢失。</summary>
public partial class Inventory
{
    public bool HasPalmCube { get; private set; }
    public static event Action<bool> OnPalmCubeChanged;

    /// <summary>把掌心魔方收入物品栏（一格、不重复）。五格已满则失败。</summary>
    public bool AddPalmCube()
    {
        if (HasPalmCube) return true;
        if (SlotsFull) return false;
        HasPalmCube = true;
        if (OnPalmCubeChanged != null) OnPalmCubeChanged(true);
        return true;
    }

    /// <summary>掌心魔方作为异常珍品的回收价值：远高于普通废料默认5点。</summary>
    public const int PalmCubeRecycleValue = 300;
    /// <summary>已放入收容台暂存箱、尚未合盖结算的掌心魔方。</summary>
    public bool StagedPalmCube { get; private set; }
    public int StagedPalmCubeValue { get { return StagedPalmCube ? PalmCubeRecycleValue : 0; } }

    /// <summary>收容台第一段：把已入栏的掌心魔方从携带状态移入箱内暂存，此时还不给点数。</summary>
    public bool StagePalmCubeForRecycle()
    {
        if (!HasPalmCube || StagedPalmCube) return false;
        HasPalmCube = false; StagedPalmCube = true;
        if (OnPalmCubeChanged != null) OnPalmCubeChanged(false);
        return true;
    }

    /// <summary>收容台第二段：合盖结算后把掌心魔方的高价回收点数交给账本。返回本次结算点数。</summary>
    public int TakeStagedPalmCubeValue()
    {
        if (!StagedPalmCube) return 0;
        StagedPalmCube = false;
        return PalmCubeRecycleValue;
    }
}
