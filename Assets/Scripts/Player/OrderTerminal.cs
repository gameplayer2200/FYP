using UnityEngine;

/// <summary>
/// 任务提示板（AI 数据扫描仪）：F 开关右上角委托 HUD，开着持续耗电。
///
/// 为什么是"道具 + 电费"而不是"常驻 UI"：委托信息（目标进度、收容进度、撤离倒计时）
/// 是玩家判断下一步该往哪走的唯一依据，白给等于把探索压力拿掉。做成手持终端后，
/// 想看得先把 F 按下去、并且每秒付电费——和手电筒"照亮但费电"是同一套代价逻辑。
/// 组件由 OrderTerminalPickup 在拾取时挂到玩家根上，无需场景预摆。
///
/// F 是全项目统一的"使用道具"键，一次只触发一件：
/// 只有滚轮选中的格里装的是任务提示板时 F 才归它（见 PlayerGear.SelectedGearKey）。
/// </summary>
[DisallowMultipleComponent]
public class OrderTerminal : MonoBehaviour
{
    [SerializeField] private KeyCode useKey = KeyCode.F;
    [Tooltip("开机时每秒耗电")]
    [SerializeField] private float drainPerSecond = 1.2f;

    private void Update()
    {
        if (GamePause.Paused) return;   // 暂停时 F 归暂停菜单
        if (!Input.GetKeyDown(useKey)) return;
        if (PlayerGear.SelectedGearKey != PlayerGear.ItemKeyOrderTerminal) return;
        Toggle();
    }

    /// <summary>开关任务提示板（拾取后生效；测试可直接调用）。</summary>
    public void Toggle()
    {
        // 电子幽灵 R3 吸取期间：电量道具无法接通，开着则强制收起 HUD
        if (Afterimage07State.PowerDisabled)
        {
            ForceOff();
            HintToast.Show(Afterimage07State.DisabledHint);
            return;
        }

        // 读「此刻在身上」而不是「拿到过」：丢下提示板后不能还能开机
        if (!PlayerGear.IsHeld(PlayerGear.ItemKeyOrderTerminal))
        {
            HintToast.Show("没有任务提示板——实验室出发前记得带上");
            return;
        }

        // 开机才要电：电量已经见底时不给开，否则玩家会以为按键坏了
        if (!PlayerGear.OrderTerminalOn)
        {
            var battery = BatterySystem.Instance;
            if (battery == null || battery.IsDead)
            {
                HintToast.Show("电量耗尽——任务提示板开不了机");
                return;
            }
        }

        PlayerGear.SetOrderTerminal(!PlayerGear.OrderTerminalOn);
        ApplyState();
    }

    private void ApplyState()
    {
        if (BatterySystem.Instance != null)
            BatterySystem.Instance.SetTerminalDrain(PlayerGear.OrderTerminalOn ? drainPerSecond : 0f);

        HintToast.Show(PlayerGear.OrderTerminalOn
            ? "任务提示板：开（右上角显示委托，耗电中）"
            : "任务提示板：关");
    }

    /// <summary>外部强制收起（电子幽灵进入吸取半径时调用），不弹正常关机提示。</summary>
    public void ForceOff()
    {
        if (!PlayerGear.OrderTerminalOn) return;
        PlayerGear.SetOrderTerminal(false);
        if (BatterySystem.Instance != null) BatterySystem.Instance.SetTerminalDrain(0f);
    }

    private void OnDisable()
    {
        // 玩家被禁用（双玩家守卫）或组件下线时，停掉耗电通道并收起 HUD
        if (BatterySystem.Instance != null) BatterySystem.Instance.SetTerminalDrain(0f);
        if (PlayerGear.OrderTerminalOn) PlayerGear.SetOrderTerminal(false);
    }
}
