using UnityEngine;

/// <summary>
/// 装备组件对账：让玩家身上的道具组件与 <see cref="PlayerGear"/> 里的持有状态一致。
///
/// 为什么需要：手电筒 / 探测器 / 任务提示板 / 换班怀表的组件，都是"拾取那一刻"由拾取物挂到玩家身上的
/// （HeldItem.GrantEffect / ShiftWatchPickup）。读档还原的只是持有状态，没有拾取这一步——
/// 不补挂组件的话，道具栏里亮着手电筒、按 F 却没反应。
///
/// 只补不拆：玩家身上多出来的组件（场景里预挂的）归各自的逻辑管，这里不动。
/// </summary>
public static class GearComponents
{
    /// <summary>按持有状态补挂缺失的道具组件。玩家引用未就绪时什么都不做。</summary>
    public static void Sync()
    {
        var root = PlayerRef.Root;
        if (root == null) return;
        var go = root.gameObject;

        if (PlayerGear.IsHeld(PlayerGear.ItemKeyFlashlight) && go.GetComponentInChildren<Flashlight>(true) == null)
            go.AddComponent<Flashlight>();
        if (PlayerGear.IsHeld(PlayerGear.ItemKeyEmfDetector) && go.GetComponentInChildren<EmfDetector>(true) == null)
            go.AddComponent<EmfDetector>();
        if (PlayerGear.IsHeld(PlayerGear.ItemKeyOrderTerminal) && go.GetComponent<OrderTerminal>() == null)
            go.AddComponent<OrderTerminal>();
        if (PlayerGear.HasShiftWatch && go.GetComponentInChildren<ShiftWatch>(true) == null)
            go.AddComponent<ShiftWatch>();
        if (PlayerGear.HasLantern)
        {
            var carrier = go.GetComponent<PlayerCarriedLantern>();
            if (carrier == null) carrier = go.AddComponent<PlayerCarriedLantern>();
            carrier.EquipFromDefaults();
        }
    }
}
