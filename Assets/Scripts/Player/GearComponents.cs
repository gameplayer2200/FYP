using UnityEngine;

/// <summary>
/// 装备组件对账：让玩家身上的道具组件与 <see cref="PlayerGear"/> 里的持有状态一致。
///
/// 为什么需要：手电筒 / 扫描器 / 换班怀表 / 发条提灯的组件，都是"拾取那一刻"由拾取物挂到玩家身上的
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
        if (PlayerGear.HasShiftWatch && go.GetComponentInChildren<ShiftWatch>(true) == null)
            go.AddComponent<ShiftWatch>();
        if (PlayerGear.HasLantern)
        {
            var carrier = go.GetComponent<PlayerCarriedLantern>();
            if (carrier == null) carrier = go.AddComponent<PlayerCarriedLantern>();
            carrier.EquipFromDefaults();
        }

        // 改装可能在电量上限变化后买下：对齐当前上限。
        if (BatterySystem.Instance != null) BatterySystem.Instance.SyncUpgradeState();
    }

    /// <summary>
    /// 死亡全掉落：摘掉玩家身上被掉落的通用道具组件（手电筒 / 扫描器）。
    /// 换班怀表 / 发条提灯是有功能的异常物，瘫倒不丢，不在这里摘除。
    /// </summary>
    public static void StripAll()
    {
        var root = PlayerRef.Root;
        if (root == null) return;
        var go = root.gameObject;

        Strip<Flashlight>(go);
        Strip<EmfDetector>(go);
    }

    private static void Strip<T>(GameObject go) where T : Behaviour
    {
        T[] comps = go.GetComponentsInChildren<T>(true);
        for (int i = 0; i < comps.Length; i++)
        {
            if (comps[i] == null) continue;
            comps[i].enabled = false;
            Object.Destroy(comps[i]);
        }
    }
}
