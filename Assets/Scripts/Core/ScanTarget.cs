using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 电磁信号源标记：挂在异常物 / 隐藏异常 / 异常残档等「会被扫描器读到」的物体上。
/// 扫描器（EmfDetector）按与这些标记的距离换算读数；标记本身不改变外观或显隐。
/// 放在 Core：World（异常）与 Content（异常物）都会挂它，两者都已依赖 Core。
/// </summary>
[DisallowMultipleComponent]
public class ScanTarget : MonoBehaviour
{
    /// <summary>当前已加载世界里所有生效的信号源（OnEnable 登记 / OnDisable 注销）。</summary>
    public static readonly List<ScanTarget> All = new List<ScanTarget>();

    private void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() { All.Clear(); }
}
