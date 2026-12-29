using System;
using UnityEngine;

/// <summary>
/// 玩家随身装备登记表（静态，与 PlayerRef / InteractionRegistry 同构）：
/// 记录探索道具（万用表等）的持有状态。
/// 放在 Core：World（配电箱测线）与 Content（拾取物）都要读写，
/// 两者都已依赖 Core，且不引入对背包程序集（Content）的反向依赖。
/// </summary>
public static class PlayerGear
{
    /// <summary>是否持有万用表（电力检测仪）。</summary>
    public static bool HasMultimeter { get; private set; }

    /// <summary>是否持有手电筒（探索道具）。</summary>
    public static bool HasFlashlight { get; private set; }

    /// <summary>手电筒是否开着（世界规则据它判定"照明中"，如黑暗加成失效）。</summary>
    public static bool FlashlightOn { get; private set; }

    /// <summary>是否持有探测器（探索道具，非接触式把异常扫显形）。</summary>
    public static bool HasEmfDetector { get; private set; }

    /// <summary>获得万用表时触发一次（UI / 演出订阅）。重复获得不触发。</summary>
    public static event Action OnMultimeterAcquired;

    /// <summary>手电筒开关切换时触发。</summary>
    public static event Action OnFlashlightChanged;

    /// <summary>获得探测器时触发一次（UI / 演出订阅）。重复获得不触发。</summary>
    public static event Action OnEmfDetectorAcquired;

    public static void AcquireMultimeter()
    {
        if (HasMultimeter) return;
        HasMultimeter = true;
        if (OnMultimeterAcquired != null) OnMultimeterAcquired();
    }

    public static void AcquireFlashlight()
    {
        if (HasFlashlight) return;
        HasFlashlight = true;
    }

    public static void AcquireEmfDetector()
    {
        if (HasEmfDetector) return;
        HasEmfDetector = true;
        if (OnEmfDetectorAcquired != null) OnEmfDetectorAcquired();
    }

    public static void SetFlashlight(bool on)
    {
        if (!HasFlashlight || FlashlightOn == on) return;
        FlashlightOn = on;
        if (OnFlashlightChanged != null) OnFlashlightChanged();
    }

    /// <summary>
    /// 是否持有任务提示板（AI 数据扫描仪）。
    ///
    /// 它和手电筒/万用表/探测器一样只是"道具栏里的一格"，不等于"一直在看"：
    /// 持有只代表能选中它，真正打开右上角订单信息要靠 OrderTerminalOn（按 F 开、持续耗电）。
    /// </summary>
    public static bool HasOrderTerminal { get; private set; }

    /// <summary>
    /// 任务提示板是否正在使用（右上角订单 HUD 的唯一开关）。
    ///
    /// 为什么不做成"拿到就永久显示"：任务提示板最初是常驻屏幕的，等于玩家一进实验室
    /// 就有块面板挂在右上角——那是 UI 而不是道具。改成手持终端后，玩家要主动掏出来看、
    /// 而且要付电费，这块信息才重新变成"代价"。
    /// </summary>
    public static bool OrderTerminalOn { get; private set; }

    /// <summary>获得任务提示板时触发一次（道具栏图标据此点亮）。重复获得不触发。</summary>
    public static event Action OnOrderTerminalAcquired;

    /// <summary>任务提示板开关切换时触发。</summary>
    public static event Action OnOrderTerminalChanged;

    public static void AcquireOrderTerminal()
    {
        if (HasOrderTerminal) return;
        HasOrderTerminal = true;
        if (OnOrderTerminalAcquired != null) OnOrderTerminalAcquired();
    }

    public static void SetOrderTerminal(bool on)
    {
        if (!HasOrderTerminal || OrderTerminalOn == on) return;
        OrderTerminalOn = on;
        if (OnOrderTerminalChanged != null) OnOrderTerminalChanged();
    }

    /// <summary>调试用：读档/重开时清空持有状态（正常游玩不调用）。</summary>
    public static void ResetOrderTerminal()
    {
        HasOrderTerminal = false;
        OrderTerminalOn = false;
    }

    /// <summary>是否持有换班怀表（工厂道具：按 F 强制昼夜互换）。</summary>
    public static bool HasShiftWatch { get; private set; }

    public static event Action OnShiftWatchAcquired;

    public static void AcquireShiftWatch()
    {
        if (HasShiftWatch) return;
        HasShiftWatch = true;
        if (OnShiftWatchAcquired != null) OnShiftWatchAcquired();
    }

    /// <summary>是否持有发条提灯（击倒发条更夫后取走：左手常亮、不耗电）。</summary>
    public static bool HasLantern { get; private set; }

    public static event Action OnLanternAcquired;

    public static void AcquireLantern()
    {
        if (HasLantern) return;
        HasLantern = true;
        if (OnLanternAcquired != null) OnLanternAcquired();
    }

    // ─────────────────────────────────────────────────────────────
    // 机体改装（实验室回收商店的永久项目）：不占物品栏格、瘫倒不丢，随存档保存。
    // 数值读取分在 Player 层：备用电芯 → BatterySystem、聚光环 → Flashlight、
    // 回波腔 → EmfDetector。Core 只记「装过没有」，不反向依赖上层。
    // ─────────────────────────────────────────────────────────────

    public const int UpgradeKeyReserveCell = 1;
    public const int UpgradeKeyFocusLens = 2;
    public const int UpgradeKeyEchoChamber = 3;

    public static bool HasReserveCell { get; private set; }
    public static bool HasFocusLens { get; private set; }
    public static bool HasEchoChamber { get; private set; }

    /// <summary>按改装键查询是否已装配。</summary>
    public static bool HasUpgrade(int upgradeKey)
    {
        switch (upgradeKey)
        {
            case UpgradeKeyReserveCell: return HasReserveCell;
            case UpgradeKeyFocusLens: return HasFocusLens;
            case UpgradeKeyEchoChamber: return HasEchoChamber;
            default: return false;
        }
    }

    /// <summary>装配一项机体改装。已拥有或键无效返回 false，不重复发事件。</summary>
    public static bool AcquireUpgrade(int upgradeKey)
    {
        switch (upgradeKey)
        {
            case UpgradeKeyReserveCell:
                if (HasReserveCell) return false;
                HasReserveCell = true;
                return true;
            case UpgradeKeyFocusLens:
                if (HasFocusLens) return false;
                HasFocusLens = true;
                return true;
            case UpgradeKeyEchoChamber:
                if (HasEchoChamber) return false;
                HasEchoChamber = true;
                return true;
            default:
                return false;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 应急电芯（回收商店的可重复消耗品，随存档保存）：
    // 电量归零时自动顶上——不瘫倒，直接回到能行动的电量（数值读在 BatterySystem）。
    // 上限 SpareCellMax 枚，可以反复购买；属于机体物资，瘫倒不掉落。
    // ─────────────────────────────────────────────────────────────

    public const int SpareCellMax = 3;
    public static int SpareCells { get; private set; }

    /// <summary>补一枚应急电芯；已带满返回 false。</summary>
    public static bool AddSpareCell()
    {
        if (SpareCells >= SpareCellMax) return false;
        SpareCells++;
        return true;
    }

    /// <summary>电量归零时尝试消耗一枚；没有返回 false。</summary>
    public static bool TryConsumeSpareCell()
    {
        if (SpareCells <= 0) return false;
        SpareCells--;
        return true;
    }

    /// <summary>
    /// 是否解锁了超级跳（蓄力跳）。
    ///
    /// 【当前验证期：默认解锁】解锁条件（Metro 复明 + 工厂解谜）的规划推后，
    /// 先让蓄力跳随时可用。要恢复门禁：把下面的 = true 删掉即可，
    /// AbilityUnlockGate 仍在工厂场景里收事件，一行都不用改。
    /// </summary>
    public static bool HasSuperJump { get; private set; } = true;

    /// <summary>解锁超级跳时触发一次（HUD 图标点亮等）。</summary>
    public static event Action OnSuperJumpAcquired;

    public static void AcquireSuperJump()
    {
        if (HasSuperJump) return;
        HasSuperJump = true;
        if (OnSuperJumpAcquired != null) OnSuperJumpAcquired();
    }

    // ─────────────────────────────────────────────────────────────
    // 「此刻拿在手上」的持有登记（道具栏图标 + 玩法守卫的唯一真值）
    //
    // 与 Has* 的区别（两者必须并存，不要合并）：
    //   Has*    = 拿到过（永久，关掉游戏重开也不回滚）。任务提示板装备清单、
    //             FactoryTimeSwap 的「怀表已经拿到了」都读它，回滚会破坏玩法。
    //   IsHeld  = 此刻是否在身上。丢下即 false，图标随之熄灭、对应能力随之失效。
    //
    // 为什么按类型计数而不是单一 bool：场景里存在重复同类道具（实测工厂
    // 2 手电筒 / 2 探测器 / 2 提示板）。用 bool 会出现「捡 A、捡 B、丢 A →
    // 图标灭了但 B 还在手上」。计数法让丢其中一件不影响另一件。
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// 道具类型键。数值与 <c>HeldItem.ItemEffect</c> 枚举一致，也与 4 个 prefab
    /// 的序列化 effect 值一致（手电筒=1 探测器=2 提示板=3 万用表=4）。
    /// 这里重复定义常量而不是引用枚举，是因为 FYP.Content（道具栏 UI）
    /// 不引用 FYP.Player，只能依赖 Core（ADR-0004 分层）。
    /// </summary>
    public const int ItemKeyFlashlight = 1;
    public const int ItemKeyEmfDetector = 2;
    public const int ItemKeyOrderTerminal = 3;
    public const int ItemKeyMultimeter = 4;
    /// <summary>换班怀表：没有持有计数（拿到即永久占有），占格与判重走 HasShiftWatch。</summary>
    public const int ItemKeyShiftWatch = 5;
    /// <summary>发条提灯：没有持有计数（拿到即永久占有），占格与判重走 HasLantern。</summary>
    public const int ItemKeyLantern = 6;

    private static readonly System.Collections.Generic.Dictionary<int, int> heldCount
        = new System.Collections.Generic.Dictionary<int, int>();

    /// <summary>登记一件道具被拿起（同类计数 +1）。由 HeldItem.PickUp 调用。</summary>
    public static void AddHeld(int itemKey)
    {
        heldCount[itemKey] = GetHeldCount(itemKey) + 1;
    }

    /// <summary>登记一件道具被丢下（同类计数 -1，下限 0）。由 HeldItem.Drop / OnDisable 调用。</summary>
    public static void RemoveHeld(int itemKey)
    {
        int n = GetHeldCount(itemKey) - 1;
        heldCount[itemKey] = n > 0 ? n : 0;
    }

    /// <summary>此刻是否拿在手上（该类道具计数 &gt; 0）。道具栏图标与玩法守卫都读它。</summary>
    public static bool IsHeld(int itemKey) { return GetHeldCount(itemKey) > 0; }

    private static int GetHeldCount(int itemKey)
    {
        int n;
        return heldCount.TryGetValue(itemKey, out n) ? n : 0;
    }

    // 域重载 / 重新进 Play 前清空：静态字典不会自动重置，否则计数会跨局累积。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetHeldStatic() { heldCount.Clear(); }

    /// <summary>换班怀表所在的格位（原本是空位）。</summary>
    public const int ShiftWatchSlot = 4;

    /// <summary>道具格总数（手电筒 / 万用表 / 探测器 / 任务提示板 / 备用空位）。</summary>
    public const int SlotCount = 5;

    /// <summary>任务提示板所在的格位。</summary>
    public const int OrderTerminalSlot = 3;

    /// <summary>当前选中的道具格（0..4，五格循环，滚轮切换）。</summary>
    public static int SelectedIndex { get; private set; }

    /// <summary>选中格变化时触发（UI 高亮用；UI 也可以直接轮询 SelectedIndex）。</summary>
    public static event Action OnSelectionChanged;

    /// <summary>滚轮切换选中格：dir&gt;0 下一个 / dir&lt;0 上一个；SlotCount 格循环。</summary>
    public static void CycleSelection(int dir)
    {
        if (dir == 0) return;
        // 双手件不阻止切格：滚轮切到双手件后若锁死选格，玩家会被卡在桶上切不回道具
        // （2026-12-19 实测缺陷）。双手件只保留「选中时不能捡东西」。
        int n = Mathf.Max(1, SlotCount);
        int next = ((SelectedIndex + (dir > 0 ? 1 : -1)) % n + n) % n;
        if (next == SelectedIndex) return;
        SelectedIndex = next;
        // 换格**不**关闭已开的道具：手电筒与任务提示板都是"开关式"设备，
        // 开一次就一直开着（各自再按一次 F 才关），换格只是换 F 键归谁。
        // 若在这里强制关机，玩家换个格子看背包就会把灯关掉，是很反直觉的惩罚。
        if (OnSelectionChanged != null) OnSelectionChanged();
    }

    // ─────────────────────────────────────────────────────────────
    // 道具目录（单一真值）：顺序 = 物品栏里的占格顺序，icon = Resources/UI/Icons 下的文件名。
    //
    // 新增探索道具只改这里（加一条 GearDef）+ 在对应拾取物里登记持有，
    // InventoryUI 会自动按图标键加载图标；不再需要去 InventoryUI.Build 手写 slotIcons 列表。
    // ─────────────────────────────────────────────────────────────

    /// <summary>一件探索道具的登记：类型键 / 物品栏图标键（Resources/UI/Icons/&lt;icon&gt;.png）/ 显示名。</summary>
    public struct GearDef
    {
        public int key;
        public string icon;
        public string displayName;
    }

    private static readonly GearDef[] gearDefs =
    {
        new GearDef { key = ItemKeyFlashlight,   icon = "flashlight",   displayName = "手电筒" },
        new GearDef { key = ItemKeyMultimeter,   icon = "multimeter",   displayName = "万用表" },
        new GearDef { key = ItemKeyEmfDetector,  icon = "emf",          displayName = "探测器" },
        new GearDef { key = ItemKeyOrderTerminal,icon = "orderterminal",displayName = "任务提示板" },
        new GearDef { key = ItemKeyShiftWatch,   icon = "shiftwatch",   displayName = "换班怀表" },
        new GearDef { key = ItemKeyLantern,      icon = "lantern",      displayName = "发条提灯" },
    };

    /// <summary>全部探索道具定义（物品栏自动加载图标、审计/工具读取都靠它）。</summary>
    public static System.Collections.Generic.IReadOnlyList<GearDef> GearDefinitions { get { return gearDefs; } }

    /// <summary>按类型键查道具定义；未登记返回 false。</summary>
    public static bool TryGetGearDef(int itemKey, out GearDef def)
    {
        for (int i = 0; i < gearDefs.Length; i++)
        {
            if (gearDefs[i].key != itemKey) continue;
            def = gearDefs[i];
            return true;
        }
        def = default(GearDef);
        return false;
    }

    /// <summary>该类道具此刻是否在身上（占格）。怀表/提灯没有持有计数，读 Has*。</summary>
    public static bool IsGearHeld(int itemKey)
    {
        if (itemKey == ItemKeyShiftWatch) return HasShiftWatch;
        if (itemKey == ItemKeyLantern) return HasLantern;
        return IsHeld(itemKey);
    }

    /// <summary>此刻占着格子的道具数量（物品栏 = 道具 + 废料 + 异常物，合计 ≤ SlotCount）。</summary>
    public static int HeldGearCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < gearDefs.Length; i++)
                if (IsGearHeld(gearDefs[i].key)) n++;
            return n;
        }
    }

    /// <summary>第 slot 个道具格里的道具键（按 gearDefs 顺序数，只数在身上的）；不是道具或没东西则 0。</summary>
    public static int GearKeyAt(int slot)
    {
        if (slot < 0) return 0;
        int n = 0;
        for (int i = 0; i < gearDefs.Length; i++)
        {
            int key = gearDefs[i].key;
            if (!IsGearHeld(key)) continue;
            if (n == slot) return key;
            n++;
        }
        return 0;
    }

    /// <summary>
    /// F 键当前归哪件道具用 = 滚轮选中的那一格里装的如果是道具，就是它；否则 0（不归任何道具）。
    ///
    /// 全项目只有 F 一个"使用道具"键，而一次按键只准触发一件道具，
    /// 所以这条规则必须只有一处真值：三件道具各自先问这里"F 是不是我的"，
    /// 免得出现一次 F 同时开灯又扫描。
    /// 手里没有那一件时不做回落——由各自组件给提示（"没有手电筒……"）。
    /// </summary>
    public static int SelectedGearKey { get { return GearKeyAt(SelectedIndex); } }

    /// <summary>
    /// 把选中格切到某件已在身上的道具上。
    /// 拾取 / 商店刚发下来的道具会直接落到选中格，玩家按 F（或 Q）就能马上试，不必先滚轮找格子。
    /// 道具不在身上或不在前五格内返回 false，不改当前选中格。
    /// </summary>
    public static bool SelectGear(int itemKey)
    {
        int at = 0;
        for (int i = 0; i < gearDefs.Length; i++)
        {
            int key = gearDefs[i].key;
            if (!IsGearHeld(key)) continue;
            if (key == itemKey)
            {
                if (at >= SlotCount) return false;
                if (SelectedIndex != at)
                {
                    SelectedIndex = at;
                    if (OnSelectionChanged != null) OnSelectionChanged();
                }
                return true;
            }
            at++;
        }
        return false;
    }

    // ─────────────────────────────────────────────────────────────
    // 存档接口（SaveSystem 的 Core 分节调用）
    //
    // Has* 是私有 setter、heldCount 是私有字典，分节代码拿不到，所以由本类自己打包 / 还原。
    // 超级跳不进存档：验证期默认解锁（见 HasSuperJump），存不存都一样。
    // ─────────────────────────────────────────────────────────────

    [Serializable]
    public class Snapshot
    {
        public bool multimeter, flashlight, emfDetector, orderTerminal, shiftWatch, lantern;
        public bool reserveCell, focusLens, echoChamber;
        public int spareCells;
        public int selected;
        public int[] heldKeys;      // 与 heldCounts 一一对应
        public int[] heldCounts;
    }

    /// <summary>取出当前装备状态（供存档）。</summary>
    public static Snapshot Capture()
    {
        var s = new Snapshot
        {
            multimeter = HasMultimeter,
            flashlight = HasFlashlight,
            emfDetector = HasEmfDetector,
            orderTerminal = HasOrderTerminal,
            shiftWatch = HasShiftWatch,
            lantern = HasLantern,
            reserveCell = HasReserveCell,
            focusLens = HasFocusLens,
            echoChamber = HasEchoChamber,
            spareCells = SpareCells,
            selected = SelectedIndex,
            heldKeys = new int[heldCount.Count],
            heldCounts = new int[heldCount.Count]
        };
        int i = 0;
        foreach (var kv in heldCount)
        {
            s.heldKeys[i] = kv.Key;
            s.heldCounts[i] = kv.Value;
            i++;
        }
        return s;
    }

    /// <summary>
    /// 还原装备状态（读档）。开关式道具一律还原为关：读档回到实验室，灯和终端从关开始——
    /// 组件要靠 GearComponents.Sync 补挂，这里只管数据。
    /// </summary>
    public static void Restore(Snapshot s)
    {
        ResetAll();
        if (s == null) return;

        HasMultimeter = s.multimeter;
        HasFlashlight = s.flashlight;
        HasEmfDetector = s.emfDetector;
        HasOrderTerminal = s.orderTerminal;
        HasShiftWatch = s.shiftWatch;
        HasLantern = s.lantern;
        HasReserveCell = s.reserveCell;
        HasFocusLens = s.focusLens;
        HasEchoChamber = s.echoChamber;
        SpareCells = Mathf.Clamp(s.spareCells, 0, SpareCellMax);
        SelectedIndex = Mathf.Clamp(s.selected, 0, SlotCount - 1);
        if (s.heldKeys == null || s.heldCounts == null) return;
        for (int i = 0; i < s.heldKeys.Length && i < s.heldCounts.Length; i++)
            heldCount[s.heldKeys[i]] = Mathf.Max(0, s.heldCounts[i]);
    }

    /// <summary>清回开局状态（新游戏）。不动事件订阅——界面在场景装载后已经订阅好了。</summary>
    public static void ResetAll()
    {
        ResetHeldGear();
        HasReserveCell = false;
        HasFocusLens = false;
        HasEchoChamber = false;
        SpareCells = 0;
    }

    /// <summary>
    /// 只清「此刻随身」的装备（瘫倒全掉落用）：道具、开关状态与选中格归零，
    /// 机体改装留在机体上，不会因为一次瘫倒被剥掉。
    /// </summary>
    public static void ResetHeldGear()
    {
        HasMultimeter = false;
        HasFlashlight = false;
        HasEmfDetector = false;
        HasOrderTerminal = false;
        HasShiftWatch = false;
        HasLantern = false;
        FlashlightOn = false;
        OrderTerminalOn = false;
        SelectedIndex = 0;
        heldCount.Clear();
    }
}
