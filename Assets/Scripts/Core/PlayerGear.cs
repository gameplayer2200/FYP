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

    /// <summary>是否持有扫描器（电磁场探测仪：靠近异常源时读数升高）。</summary>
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
    /// 是否持有档案面板（随身记录翻阅终端）。
    ///
    /// 它和手电筒/万用表/探测器一样占道具栏一格。选中后按 F 展开记录列表，
    /// 只翻阅已归档的残档/笔记，不产生任务、进度或奖励；瘫倒会与其他随身装备一起掉落。
    /// </summary>
    public static bool HasRecordPanel { get; private set; }

    /// <summary>获得档案面板时触发一次（道具栏图标据此点亮）。重复获得不触发。</summary>
    public static event Action OnRecordPanelAcquired;

    public static void AcquireRecordPanel()
    {
        if (HasRecordPanel) return;
        HasRecordPanel = true;
        if (OnRecordPanelAcquired != null) OnRecordPanelAcquired();
    }

    // ─────────────────────────────────────────────────────────────
    // 有功能的异常物（换班怀表 / 发条提灯）：占异常物格、由 Content 的 Inventory 持有与回收；
    // 这里只保留能力闸门，供 Player / World 程序集读取（两者都不能反向引用 Content）。
    // ─────────────────────────────────────────────────────────────

    /// <summary>是否持有换班怀表（工厂：按 Q 强制昼夜互换；回收后失效）。</summary>
    public static bool HasShiftWatch { get; private set; }

    public static event Action OnShiftWatchAcquired;
    public static event Action OnShiftWatchReleased;

    public static void AcquireShiftWatch()
    {
        if (HasShiftWatch) return;
        HasShiftWatch = true;
        if (OnShiftWatchAcquired != null) OnShiftWatchAcquired();
    }

    public static void ReleaseShiftWatch()
    {
        if (!HasShiftWatch) return;
        HasShiftWatch = false;
        if (OnShiftWatchReleased != null) OnShiftWatchReleased();
    }

    /// <summary>是否持有发条提灯（左手常亮、不耗电；回收后失效）。</summary>
    public static bool HasLantern { get; private set; }

    public static event Action OnLanternAcquired;
    public static event Action OnLanternReleased;

    public static void AcquireLantern()
    {
        if (HasLantern) return;
        HasLantern = true;
        if (OnLanternAcquired != null) OnLanternAcquired();
    }

    public static void ReleaseLantern()
    {
        if (!HasLantern) return;
        HasLantern = false;
        if (OnLanternReleased != null) OnLanternReleased();
    }

    // ─────────────────────────────────────────────────────────────
    // 机体改装（实验室回收商店的永久项目）：不占物品栏格、瘫倒不丢，随存档保存。
    // 数值读取分在 Player 层：备用电芯 → BatterySystem。Core 只记「装过没有」，不反向依赖上层。
    // ─────────────────────────────────────────────────────────────

    public const int UpgradeKeyReserveCell = 1;

    public static bool HasReserveCell { get; private set; }

    /// <summary>按改装键查询是否已装配。</summary>
    public static bool HasUpgrade(int upgradeKey)
    {
        return upgradeKey == UpgradeKeyReserveCell && HasReserveCell;
    }

    /// <summary>装配一项机体改装。已拥有或键无效返回 false，不重复发事件。</summary>
    public static bool AcquireUpgrade(int upgradeKey)
    {
        if (upgradeKey != UpgradeKeyReserveCell || HasReserveCell) return false;
        HasReserveCell = true;
        return true;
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

    // ─────────────────────────────────────────────────────────────
    // 「此刻拿在手上」的持有登记（道具栏图标 + 玩法守卫的唯一真值）
    //
    // 与 Has* 的区别（两者必须并存，不要合并）：
    //   Has*    = 拿到过（永久，关掉游戏重开也不回滚）。档案面板等随身装备清单、
    //             FactoryTimeSwap 的「怀表已经拿到了」都读它，回滚会破坏玩法。
    //   IsHeld  = 此刻是否在身上。丢下即 false，图标随之熄灭、对应能力随之失效。
    //
    // 为什么按类型计数而不是单一 bool：场景里存在重复同类道具（实测工厂
    // 2 手电筒 / 2 探测器）。用 bool 会出现「捡 A、捡 B、丢 A →
    // 图标灭了但 B 还在手上」。计数法让丢其中一件不影响另一件。
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// 道具类型键。1/2/3/4 与 <c>HeldItem.ItemEffect</c> 的旧序列化值保持一致
    /// （手电筒=1 探测器=2 档案面板=3 万用表=4）。3 沿用原任务提示板预制件的 effect 值：
    /// 原道具的功能已改成通用的「档案面板」，外观仍是同一块手持数据面板。
    /// 这里重复定义常量而不是引用枚举，是因为 FYP.Content（道具栏 UI）
    /// 不引用 FYP.Player，只能依赖 Core（ADR-0004 分层）。
    /// </summary>
    public const int ItemKeyFlashlight = 1;
    public const int ItemKeyEmfDetector = 2;
    public const int ItemKeyRecordPanel = 3;
    public const int ItemKeyMultimeter = 4;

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

    /// <summary>道具格总数（五格：通用道具与拾取回收物共用，固定不变）。</summary>
    public const int SlotCount = 5;

    /// <summary>档案面板所在的格位。</summary>
    public const int RecordPanelSlot = 3;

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
        // 换格**不**关闭已开的道具：手电筒这类"开关式"设备，开一次就一直开着
        // （再按一次 F 才关），换格只是换 F 键归谁。若在这里强制关机，玩家换个
        // 格子看背包就会把灯关掉，是很反直觉的惩罚。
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
        new GearDef { key = ItemKeyEmfDetector,  icon = "emf",          displayName = "扫描器" },
        new GearDef { key = ItemKeyRecordPanel,   icon = "recordpanel", displayName = "档案面板" },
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

    /// <summary>该类道具此刻是否在身上（占格）。</summary>
    public static bool IsGearHeld(int itemKey)
    {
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
    // ─────────────────────────────────────────────────────────────

    [Serializable]
    public class Snapshot
    {
        public bool multimeter, flashlight, emfDetector, recordPanel;
        // 旧版任务提示板的存档字段。同名预制件现在承担档案面板的功能，旧档的持有状态直接沿用。
        public bool orderTerminal;
        // 中间测试版曾用过的字段名；如已有临时存档，也一并迁移为档案面板。
        public bool bufferCapacitor;
        public bool reserveCell;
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
            recordPanel = HasRecordPanel,
            reserveCell = HasReserveCell,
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
    /// 还原装备状态（读档）。开关式道具一律还原为关：读档回到实验室，手电从关开始——
    /// 组件要靠 GearComponents.Sync 补挂，这里只管数据。
    /// </summary>
    public static void Restore(Snapshot s)
    {
        ResetAll();
        if (s == null) return;

        HasMultimeter = s.multimeter;
        HasFlashlight = s.flashlight;
        HasEmfDetector = s.emfDetector;
        HasRecordPanel = s.recordPanel || s.orderTerminal || s.bufferCapacitor;
        HasReserveCell = s.reserveCell;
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
        HasShiftWatch = false;
        HasLantern = false;
        HasReserveCell = false;
        SpareCells = 0;
    }

    /// <summary>
    /// 只清「此刻随身」的通用装备（瘫倒全掉落用）：道具、开关状态与选中格归零，
    /// 机体改装与有功能的异常物（怀表 / 提灯）留在身上，不会因为一次瘫倒被剥掉。
    /// </summary>
    public static void ResetHeldGear()
    {
        HasMultimeter = false;
        HasFlashlight = false;
        HasEmfDetector = false;
        HasRecordPanel = false;
        FlashlightOn = false;
        SelectedIndex = 0;
        heldCount.Clear();
    }
}
