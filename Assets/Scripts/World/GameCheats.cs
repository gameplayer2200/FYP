#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary>
/// 官方修改器（仅编辑器与开发构建）。Play 中按 <c>F1</c> 呼出屏上作弊面板。
///
/// 为什么是自动挂载而不是场景物体：这是调试工具，不该污染任何场景文件。
/// <see cref="Bootstrap"/> 在每次场景装载后自建一个 <c>DontDestroyOnLoad</c> 实例（单例守卫）。
///
/// 为什么整体裹在 <c>#if</c> 里：正式包编译时整份文件被剔除，不留任何运行时痕迹与引用。
///
/// 所有动作都直接调既有系统的公开 API（<see cref="BatterySystem"/> / <see cref="FactoryShift"/> /
/// <see cref="FactoryTimeSwap"/> / <see cref="PlayerRef"/> / <see cref="PlayerGear"/>），
/// 不新增任何游戏逻辑，也不硬编码关卡数值——修改器只负责"按按钮"，数值真相仍在各自系统里。
/// </summary>
public class GameCheats : MonoBehaviour
{
    private const float PanelWidth = 372f;
    private const float PanelHeight = 596f;
    private const string FireAnchorName = "FanHazard";
    private const string DoorAnchorName = "anywhere-door-Flooded-Grounds";

    private static GameCheats instance;

    private bool open;
    private bool invincible;
    private float frozenSeconds;          // 冻结排班钟前的班次秒数，用来还原
    private bool frozen;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool hasSpawn;
    private string lastMessage = "F1 呼出 / 收起";
    private GUIStyle buttonStyle;
    private GUIStyle labelStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("GameCheats");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameCheats>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void Update()
    {
        // 作弊键不受 GamePause 影响：暂停中也应该能按出来（只影响面板自己的开关）。
        if (Input.GetKeyDown(KeyCode.F1)) SetOpen(!open);

        // 记录一次出生点（第一次能拿到玩家时），「回出生点」用它。
        if (!hasSpawn && PlayerRef.IsReady)
        {
            spawnPosition = PlayerRef.Root.position;
            spawnRotation = PlayerRef.Root.rotation;
            hasSpawn = true;
        }

        if (invincible)
        {
            var battery = BatterySystem.Instance;
            if (battery != null && !battery.IsDead) battery.Restore(battery.MaxBattery);
        }
    }

    private void SetOpen(bool next)
    {
        open = next;
        if (open && PlayerRef.IsReady && !hasSpawn)
        {
            spawnPosition = PlayerRef.Root.position;
            spawnRotation = PlayerRef.Root.rotation;
            hasSpawn = true;
        }

        // 指针归 UiCursorGate 管：面板展开就锁住给鼠标用，收起就还给玩家。
        if (open) UiCursorGate.Acquire();
        else UiCursorGate.Release();
    }

    private void OnDisable()
    {
        if (open) UiCursorGate.Release();
    }

    private void OnGUI()
    {
        if (!open) return;

        EnsureStyles();

        var panel = new Rect(24f, 24f, PanelWidth, PanelHeight);
        CrtTheme.Panel(panel, "官方修改器");

        GUILayout.BeginArea(new Rect(panel.x + 18f, panel.y + 54f, panel.width - 36f, panel.height - 82f));

        GUILayout.Label(Status(), labelStyle);

        Section("电量");
        GUILayout.BeginHorizontal();
        if (Button("满电")) DoFullBattery();
        if (Button("清空")) DoEmptyBattery();
        if (Button(invincible ? "无敌：开" : "无敌：关")) ToggleInvincible();
        GUILayout.EndHorizontal();

        Section("班次");
        GUILayout.BeginHorizontal();
        if (Button("立刻换班")) DoFlip();
        if (Button("强制白班")) DoRestorePhase(FactoryShift.Phase.Day);
        if (Button("强制夜班")) DoRestorePhase(FactoryShift.Phase.Night);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (Button("锁白班")) DoLock(FactoryShift.Phase.Day);
        if (Button("锁夜班")) DoLock(FactoryShift.Phase.Night);
        if (Button(frozen ? "解冻排班钟" : "冻结排班钟")) ToggleFreeze();
        GUILayout.EndHorizontal();

        Section("传送（XZ 定位，Y 跟随当前层）");
        GUILayout.BeginHorizontal();
        if (Button("火海边缘")) DoTeleportToFire();
        if (Button("传送门前")) DoTeleportToDoor();
        if (Button("回出生点")) DoTeleportSpawn();
        GUILayout.EndHorizontal();

        Section("谜题");
        GUILayout.BeginHorizontal();
        if (Button("显示顺序")) DoPeekOrder();
        if (Button("按序解谜")) DoSolvePuzzle();
        if (Button("重置谜题")) DoResetPuzzle();
        GUILayout.EndHorizontal();

        Section("装备");
        GUILayout.BeginHorizontal();
        if (Button("全给")) DoGrantAllGear();
        GUILayout.EndHorizontal();

        GUILayout.FlexibleSpace();
        GUILayout.Label(lastMessage, labelStyle);
        GUILayout.EndArea();
    }

    // ── 布局小件 ──

    private void EnsureStyles()
    {
        if (buttonStyle != null) return;

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = CrtTheme.S(13),
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
        };
        buttonStyle.normal.textColor = CrtTheme.Ink;
        buttonStyle.hover.textColor = CrtTheme.Done;
        buttonStyle.active.textColor = CrtTheme.Warn;

        labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = CrtTheme.S(11),
            wordWrap = true,
        };
        labelStyle.normal.textColor = CrtTheme.InkDim;
    }

    private static void Section(string title)
    {
        GUILayout.Space(6f);
        GUILayout.Label(title, GUI.skin.label);
    }

    private static bool Button(string text)
    {
        return GUILayout.Button(text, GUILayout.Height(30f), GUILayout.MinWidth(86f));
    }

    private string Status()
    {
        var scrap = "";
        var battery = BatterySystem.Instance;
        if (battery != null) scrap += "电量 " + Mathf.RoundToInt(battery.Battery) + "/" + Mathf.RoundToInt(battery.MaxBattery);
        else scrap += "电量 —";
        scrap += " · 班次 " + (FactoryShift.Current == FactoryShift.Phase.Day ? "白班" : "夜班");
        scrap += " · 剩余 " + Mathf.CeilToInt(FactoryShift.TimeLeft) + "s";
        if (FactoryShift.LockedPhase.HasValue)
            scrap += " · 已锁" + (FactoryShift.LockedPhase.Value == FactoryShift.Phase.Day ? "白班" : "夜班");
        return scrap;
    }

    // ── 动作 ──

    private void DoFullBattery()
    {
        var battery = BatterySystem.Instance;
        if (battery == null) { Say("没有 BatterySystem"); return; }
        battery.Restore(battery.MaxBattery);
        Say("电量已拉满");
    }

    private void DoEmptyBattery()
    {
        var battery = BatterySystem.Instance;
        if (battery == null) { Say("没有 BatterySystem"); return; }
        battery.Drain(battery.Battery);
        Say("电量已清空");
    }

    private void ToggleInvincible()
    {
        invincible = !invincible;
        Say(invincible ? "无敌已开（电量每帧回满）" : "无敌已关");
    }

    private void DoFlip()
    {
        var swap = FactoryTimeSwap.Instance;
        if (swap == null) { Say("没有 FactoryTimeSwap（不在工厂场景？）"); return; }
        var target = FactoryShift.Current == FactoryShift.Phase.Day
            ? FactoryShift.Phase.Night
            : FactoryShift.Phase.Day;
        bool ok = swap.ForceSwapTo(target);
        Say(ok ? "已换到" + (target == FactoryShift.Phase.Day ? "白班" : "夜班") : "换班失败（看控制台）");
    }

    private void DoRestorePhase(FactoryShift.Phase phase)
    {
        FactoryShift.RestorePhase(phase);
        Say("已强制到" + (phase == FactoryShift.Phase.Day ? "白班" : "夜班") + "（未移动玩家）");
    }

    private void DoLock(FactoryShift.Phase phase)
    {
        bool ok = FactoryShift.SetLock(phase);
        Say(ok ? "已锁" + (phase == FactoryShift.Phase.Day ? "白班" : "夜班") : "锁定失败（可能未解谜）");
    }

    private void ToggleFreeze()
    {
        if (!frozen)
        {
            frozenSeconds = Mathf.Max(1f, FactoryShift.ShiftSeconds);
            FactoryShift.Configure(999999f);
            frozen = true;
            Say("排班钟已冻结");
        }
        else
        {
            FactoryShift.Configure(frozenSeconds);
            frozen = false;
            Say("排班钟已解冻");
        }
    }

    private void DoTeleportToFire()
    {
        var anchor = GameObject.Find(FireAnchorName);
        if (anchor == null || !PlayerRef.IsReady) { Say("找不到火海锚点或玩家"); return; }
        var p = PlayerRef.Root.position;
        // Y 跟随玩家当前层：夜层落在火边，白班落在同 XZ 的空走廊上——两种都有用。
        var target = new Vector3(anchor.transform.position.x, p.y, anchor.transform.position.z + 3f);
        PlayerRef.Teleport(target, PlayerRef.Root.rotation);
        Say("已传到火海边缘");
    }

    private void DoTeleportToDoor()
    {
        var anchor = GameObject.Find(DoorAnchorName);
        if (anchor == null || !PlayerRef.IsReady) { Say("找不到传送门或玩家"); return; }
        var p = PlayerRef.Root.position;
        var target = new Vector3(anchor.transform.position.x, p.y, anchor.transform.position.z + 1.5f);
        PlayerRef.Teleport(target, PlayerRef.Root.rotation);
        Say("已传到传送门前");
    }

    private void DoTeleportSpawn()
    {
        if (!hasSpawn || !PlayerRef.IsReady) { Say("还没记录到出生点"); return; }
        PlayerRef.Teleport(spawnPosition, spawnRotation);
        Say("已回出生点");
    }

    private void DoPeekOrder()
    {
        var order = FactoryShift.PeekOrder();
        if (order == null || order.Length == 0) { Say("排班顺序为空"); return; }
        Say("排班顺序：" + string.Join(" → ", order));
    }

    private void DoSolvePuzzle()
    {
        var order = FactoryShift.PeekOrder();
        if (order == null || order.Length == 0) { Say("排班顺序为空"); return; }
        for (int i = 0; i < order.Length; i++) FactoryShift.TryStart(order[i]);
        Say("已按序解谜：" + string.Join(" → ", order) + "（" + FactoryShift.StartedMachines + "/" + FactoryShift.MachineCount + "）");
    }

    private void DoResetPuzzle()
    {
        FactoryShift.ResetProgress();
        Say("谜题已重置");
    }

    private void DoGrantAllGear()
    {
        PlayerGear.AcquireFlashlight();
        PlayerGear.AcquireMultimeter();
        PlayerGear.AcquireEmfDetector();
        Say("手电筒 / 万用表 / 探测器已发放");
    }

    private void Say(string message)
    {
        lastMessage = message;
        HintToast.Show("[修改器] " + message, 2f);
        Debug.Log("[GameCheats] " + message);
    }
}
#endif
