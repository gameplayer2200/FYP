using UnityEngine;

/// <summary>
/// 换班怀表（工厂有功能的异常物）：随身持有期间按 Q 强制昼夜互换，回收后失效。
///
/// 2026-12-10 改为泰坦陨落式：排班钟不再自动翻，怀表成为玩家主动的"时空腕带"。
/// Q 是专用切换键，边跑边切、空中切都可；冷却 0.35s，只防连按，不影响连续穿越。
///
/// 与排班表锁定的分工：怀表绕过钟（随时可翻），排班表锁定直接停钟（解谜奖励）。
/// 已锁定时怀表失效——玩家的最终选择不该被一块表推翻。
/// </summary>
public class ShiftWatch : MonoBehaviour
{
    [Tooltip("专用时空切换键：不受物品栏选中格影响，边跑边切")]
    [SerializeField] private KeyCode switchKey = KeyCode.Q;

    private void OnEnable() { PlayerGear.OnShiftWatchReleased += HandleReleased; }
    private void OnDisable() { PlayerGear.OnShiftWatchReleased -= HandleReleased; }

    private void HandleReleased()
    {
        if (this != null) Destroy(this);
    }

    private void Update()
    {
        // 暂停时不许换班：那等于在冻结的世界里把玩家瞬移一次
        if (GamePause.Paused) return;
        if (Input.GetKeyDown(switchKey)) Use();
    }

    /// <summary>使用怀表（拾取后生效；测试可直接调用）。</summary>
    public void Use()
    {
        if (!PlayerGear.HasShiftWatch)
        {
            HintToast.Show("未持有怀表");
            return;
        }

        if (FactoryShift.LockedPhase.HasValue)
        {
            HintToast.Show("怀表已停");
            return;
        }

        if (FactoryShift.ClockReversing)
        {
            HintToast.Show("怀表无响应", 2.5f);
            return;
        }

        if (FactoryShift.ManualFlipCooldownLeft > 0.05f)
        {
            HintToast.Show("怀表回摆中");
            return;
        }

        if (!FactoryShift.ForceFlip())
        {
            HintToast.Show("拨表失败");
            return;
        }

        HintToast.Show(FactoryShift.Current == FactoryShift.Phase.Day
            ? "班次切换：白班"
            : "班次切换：夜班");
    }
}
