using System;
using UnityEngine;

/// <summary>
/// 扫描脉冲总线（Core 静态桥）。
///
/// 谁发：EmfDetector.StartScan（Player 程序集）——扫描波发出的一瞬间，带上原点与半径。
/// 谁听：MetroHiddenAnomaly（World 程序集）——扫描波覆盖即显形锁定。
/// 为什么走 Core：Player 与 World 互不可见，两边都只依赖 Core（同 NoiseBus / FireBus）。
/// </summary>
public static class ScanPulse
{
    /// <summary>一次扫描脉冲：origin = 发射原点（玩家眼睛），radius = 本次扫描半径。</summary>
    public static event Action<Vector3, float> OnPulse;

    public static void Pulse(Vector3 origin, float radius)
    {
        Action<Vector3, float> handler = OnPulse;
        if (handler != null) handler(origin, radius);
    }
}
