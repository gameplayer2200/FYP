using UnityEngine;

/// <summary>
/// 换班怀表（工厂道具）：F（选中怀表格）或随时按 Q 强制昼夜互换。
///
/// 2026-12-10 改为泰坦陨落式：排班钟不再自动翻，怀表成为玩家主动的"时空腕带"。
/// Q 是专用切换键，边跑边切、空中切都可；F 仍保留给滚轮选中怀表格的旧操作。
/// 冷却 0.35s，只防连按，不影响连续穿越。
///
/// 与排班表锁定的分工：怀表绕过钟（随时可翻），排班表锁定直接停钟（解谜奖励）。
/// 已锁定时怀表失效——玩家的最终选择不该被一块表推翻。
/// </summary>
public class ShiftWatch : MonoBehaviour
{
    [SerializeField] private KeyCode useKey = KeyCode.F;
    [Tooltip("专用时空切换键：不受物品栏选中格影响，边跑边切")]
    [SerializeField] private KeyCode switchKey = KeyCode.Q;

    private void Update()
    {
        // 暂停时不许换班：那等于在冻结的世界里把玩家瞬移一次
        if (GamePause.Paused) return;
        if (Input.GetKeyDown(switchKey)) { Use(); return; }
        if (Input.GetKeyDown(useKey) && PlayerGear.SelectedGearKey == PlayerGear.ItemKeyShiftWatch) Use();
    }

    /// <summary>使用怀表（拾取后生效；测试可直接调用）。</summary>
    public void Use()
    {
        if (!PlayerGear.HasShiftWatch)
        {
            HintToast.Show("没有换班怀表——工厂值班室找找");
            return;
        }

        if (FactoryShift.LockedPhase.HasValue)
        {
            HintToast.Show("排班钟已停——已锁定的班次不能再翻");
            return;
        }

        if (FactoryShift.ClockReversing)
        {
            HintToast.Show("挂钟在倒着走——怀表拨不动，等钟停下", 2.5f);
            return;
        }

        if (FactoryShift.ManualFlipCooldownLeft > 0.05f)
        {
            HintToast.Show(string.Format("怀表还在回摆——{0:F0} 秒", Mathf.Ceil(FactoryShift.ManualFlipCooldownLeft)));
            return;
        }

        if (!FactoryShift.ForceFlip())
        {
            HintToast.Show("怀表没有反应……");
            return;
        }

        HintToast.Show(FactoryShift.Current == FactoryShift.Phase.Day
            ? "怀表一响——天亮了"
            : "怀表一响——入夜了");
    }
}
