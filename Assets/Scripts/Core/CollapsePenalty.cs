using System;
using UnityEngine;

/// <summary>
/// 瘫倒惩罚钩子（Core：BatterySystem 在重启完成时触发，Inventory 等背包侧订阅执行）。
/// Player 程序集不能反向依赖 Content，经此解耦。呼应提案：提前离场/瘫倒 = 损失部分收益。
///
/// 2026-12-16 第 2 批：照致命公司「死亡掉光随身物」——触发时附带倒地位置 dropPoint，
/// 背包侧把随身废料 / 异常物全部散落在那里（可回头再捡）。
/// </summary>
public static class CollapsePenalty
{
    /// <summary>瘫倒重启完成时触发一次。returnedHome：重启是否真的传送回了实验室（restartAnchor 有效）；dropPoint：倒地位置。</summary>
    public static event Action<bool, Vector3> OnCollapseRestart;

    public static void Notify(bool returnedHome, Vector3 dropPoint)
    {
        ContractSystem.NotifyCollapse();
        if (OnCollapseRestart != null) OnCollapseRestart(returnedHome, dropPoint);
    }
}
