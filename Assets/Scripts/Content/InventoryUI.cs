using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 物品栏（屏幕底部中央）：**永远五格**。道具按固定格位显示（0 手电筒 / 1 万用表 /
/// 2 探测器 / 3 任务提示板 / 4 换班怀表）；空着的格子按顺序显示随身物料
/// （废料、灭火器、异常物，同类合并 ×N）——**不额外生成格子**（2026-12-10 用户要求）。
/// 没拾取东西时五格全空；拾取后对应格才有图标；丢下道具后图标立刻消失。
/// 物料多于空位时，最后一格显示“+N”提示还有多少类没显示。
/// 鼠标滚轮 = 切换选中格（五格循环），选中格亮选中环 + 弹跳反馈。
/// F = 只用选中格那一件（见 PlayerGear.UseKeyOwner），一次按键只触发一件道具。
///
/// 运行时自建：优先复用场景里的 InventoryCanvas（清掉旧 Slots），没有就自建——不依赖场景接线。
/// 图标：Assets/Resources/UI/Icons/（ItemIconBaker 烘焙；缺图时静默降级只显框）。
/// 状态来源：PlayerGear（Core）+ Inventory（本程序集），逐帧轮询差分刷新（对域重载最稳）。
/// </summary>
public partial class InventoryUI : MonoBehaviour
{
    // 尺寸（画布单位；整体大小调这里——1280×720 参考分辨率）
    private const float SlotSize = 68f;
    private const float SlotGap = 8f;
    private const float PadX = 12f;
    private const float PadY = 10f;
    private const float BarMargin = 22f;   // 屏幕正下方外边距
    private const float IconInner = 50f;
    // 格数直接跟 Core 的 PlayerGear 走，避免两处各写一个数字而漂移。
    private const int SlotCount = PlayerGear.SlotCount;

    // CRT 终端配色与绘制工具见 InventoryArt（同目录）。

    private class ItemSlot
    {
        public RectTransform root;
        public Image focus;     // 选中环（最底层）
        public Image frame;
        public Image icon;
        public Text count;      // 物料同类数量（道具格不显示）
        public GameObject keycap; // F 键帽（只亮在选中且有货的那一格上）
        public float pop;       // 弹跳动画剩余进度（1→0）
    }

    private ItemSlot[] slots;

    // 随身物料（废料/异常物）：**只占用五格里空着的格子**，不额外生成格子。
    // 缓存按图标合并后的种类与数量，签名不变时不重建列表。
    private readonly List<string> matIcons = new List<string>();
    private readonly List<int> matCounts = new List<int>();
    private int matSig = int.MinValue;

    private bool built;
    private Sprite spPanel, spSlotIdle, spSlotActive, spSlotWarm, spKeycap, spFocus, spScan;
    private Sprite[] slotIcons;
    private Font font;
    private Canvas canvas;
    private CanvasScaler canvasScaler;

    private bool[] lastHas;
    private int lastSelected = -1;
    private int scaledForHeight = -1;   // 画布缩放比的生效屏幕高度（分辨率变化时重设 scaleFactor）

    private void OnEnable()
    {
        if (!built) Build();
        // 首帧就把状态推一遍（域重载后也靠它补正）
        lastHas = new bool[SlotCount];
        lastSelected = -1;
    }

    private void Update()
    {
        // 自愈：域重载/重建中断等边缘情况丢了引用时，整体重建而不是空引用报错
        if (!built || slots == null || slots.Length != SlotCount)
        {
            built = false;
            Build();
            if (!built) return;
            // 重建后下一帧全量刷新（状态一次推齐）
            lastHas = new bool[SlotCount];
            lastSelected = -1;
        }

        // 分辨率/窗口大小变化时同步画布缩放比（与 IMGUI 侧 CrtTheme.Scale 保持同一倍率）
        if (Screen.height != scaledForHeight)
        {
            scaledForHeight = Screen.height;
            if (canvasScaler != null) canvasScaler.scaleFactor = CrtTheme.Scale;
        }

        // 鼠标滚轮：切换选中格（快速栏循环；上滚=上一个，下滚=下一个）。
        // 滚轮被世界交互（转阀门）占用、或游戏暂停时，不切格。
        float scroll = (UiCursorGate.ScrollCaptured || GamePause.Paused) ? 0f : Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f) PlayerGear.CycleSelection(scroll > 0f ? -1 : 1);

        int selectedIndex = PlayerGear.SelectedIndex;

        // 逐格差分：新获得的那一格弹一下
        for (int i = 0; i < SlotCount; i++)
        {
            bool has = HasItem(DisplayIndex(i));
            if (has == lastHas[i]) continue;
            lastHas[i] = has;
            if (has && slots[i] != null) slots[i].pop = 1f;
        }
        if (selectedIndex != lastSelected)
        {
            if (selectedIndex >= 0 && selectedIndex < SlotCount) slots[selectedIndex].pop = 1f;
            lastSelected = selectedIndex;
        }

        RefreshAppearance();
        for (int i = 0; i < SlotCount; i++) Animate(slots[i]);
    }

    /// <summary>
    /// 视觉格位 → 真实格位的映射。正常时恒等；<see cref="GlitchState.Kind.InventorySort"/>
    /// 发作期间整体错位 <see cref="GlitchState.SlotOffset"/> 格。
    /// 只错位"显示"，真实持有与选中仍是 <see cref="PlayerGear"/> 里的那一件——
    /// 玩家看到第 2 格是手电筒、按 F 却掏出万用表，游戏不解释（这就是故障）。
    /// </summary>
    private static int DisplayIndex(int visualIndex)
    {
        if (GlitchState.Active != GlitchState.Kind.InventorySort) return visualIndex;
        int n = SlotCount;
        int src = (visualIndex + GlitchState.SlotOffset) % n;
        if (src < 0) src += n;
        return src;
    }

    /// <summary>
    /// 该格此刻是否拿着道具（图标亮 = 现在在身上，不是「曾经拿到过」）。
    ///
    /// 语义变更（2026-11）：早先读 PlayerGear.Has*（永久能力位），于是长按右键把道具
    /// 丢到地上后图标依然亮着——玩家看到的是「明明丢了怎么还在」。
    /// 改成读 IsHeld：丢下即灭、捡回即亮，和手上的东西保持一致。
    ///
    /// PlayerGear.Has* 仍然保留原语义，订单板装备清单和 FactoryTimeSwap 都还要用它
    /// （「怀表已经拿到了」不能因为丢下就回滚）。两者并存，别合并。
    /// </summary>
    private static bool HasItem(int index)
    {
        switch (index)
        {
            case 0: return PlayerGear.IsHeld(PlayerGear.ItemKeyFlashlight);
            case 1: return PlayerGear.IsHeld(PlayerGear.ItemKeyMultimeter);
            case 2: return PlayerGear.IsHeld(PlayerGear.ItemKeyEmfDetector);
            case PlayerGear.OrderTerminalSlot: return PlayerGear.IsHeld(PlayerGear.ItemKeyOrderTerminal);
            // 换班怀表（2026-11 接通）：这一格以前是恒 false 的备用空位，
            // 于是怀表拿了也永远不显示——图标管线本身是好的，卡在持有判定上。
            // 怀表走独立的 ShiftWatchPickup（不是 HeldItem），没有「拿在手上」概念，
            // 语义仍是「拿到过」，故保持读 Has*。
            case PlayerGear.ShiftWatchSlot: return PlayerGear.HasShiftWatch;
            default: return false;
        }
    }

    /// <summary>该格是否有"开机中"的暖色状态（手电筒开灯 / 提示板开机）。</summary>
    private static bool IsWarm(int index)
    {
        int real = DisplayIndex(index);
        if (real == 0) return PlayerGear.FlashlightOn;
        if (real == PlayerGear.OrderTerminalSlot) return PlayerGear.OrderTerminalOn;
        return false;
    }

    // ─────────────────────────────────────────────────────────────
    // 外观刷新
    // ─────────────────────────────────────────────────────────────

    private void RefreshAppearance()
    {
        RefreshMaterialGroups();

        int selected = PlayerGear.SelectedIndex;
        int owner = PlayerGear.UseKeyOwner;
        int mat = 0;               // 已经填进空格的物料种类
        int lastMatSlot = -1;

        for (int i = 0; i < SlotCount; i++)
        {
            var s = slots[i];
            if (s == null) continue;

            int real = DisplayIndex(i);
            bool hasGear = HasItem(real);
            bool warm = hasGear && IsWarm(i);
            bool filled = hasGear;
            Sprite icon = hasGear ? slotIcons[real] : null;
            int count = 0;

            // 道具格优先；空着的格子按顺序显示随身物料（废料/异常物），不另开格子
            if (!hasGear && mat < matIcons.Count)
            {
                icon = InventoryArt.LoadIcon(matIcons[mat]);
                count = matCounts[mat];
                mat++;
                filled = true;
                lastMatSlot = i;
            }

            SetFocus(s, selected == i);

            if (s.frame != null)
            {
                // 三态：空=暗、持有未用=绿框、使用中=暖色实底 + 呼吸。
                // "使用中"必须一眼看出来——玩家按了 F 之后要能确认道具真的在工作，
                // 否则会反复按 F（开了又关）以为没生效。
                s.frame.sprite = !filled ? spSlotIdle : (warm ? spSlotWarm : spSlotActive);
                var c = Color.white;
                if (warm)
                {
                    // 开机中：呼吸描边（手电筒与提示板共用同一套"正在耗电"的视觉语言）
                    float breathe = 0.82f + 0.18f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3.4f));
                    c = new Color(1f, 1f, 1f, breathe);
                }
                s.frame.color = c;
            }

            SetIcon(s, icon, warm ? InventoryArt.IconWarm : Color.white);
            SetCount(s, count);

            // F 键帽跟着选中格走：只有"按 F 真的有反应"的那一格才亮键帽
            SetKeycap(s, hasGear && owner == real);
        }

        // 物料种类比空位多：最后一格显示剩余种类数，保证信息不丢
        if (lastMatSlot >= 0 && mat < matIcons.Count && slots[lastMatSlot] != null)
        {
            var label = slots[lastMatSlot].count;
            if (label != null)
            {
                label.text = "+" + (matIcons.Count - mat);
                label.enabled = true;
            }
        }
    }

    /// <summary>把随身物料按图标合并成「种类 + 数量」列表；签名不变时不重建。</summary>
    private void RefreshMaterialGroups()
    {
        var inv = Inventory.Instance;
        int sig = 17;
        if (inv != null)
        {
            if (inv.SpecimenCount > 0) sig = sig * 31 + 7;
            var scraps = inv.Scraps;
            for (int i = 0; i < scraps.Count; i++)
            {
                string icon = scraps[i].icon;
                sig = sig * 31 + (string.IsNullOrEmpty(icon) ? 0 : icon.GetHashCode());
            }
        }
        if (sig == matSig) return;

        matSig = sig;
        matIcons.Clear();
        matCounts.Clear();
        if (inv == null) return;

        if (inv.SpecimenCount > 0)
        {
            matIcons.Add("floppy");
            matCounts.Add(inv.SpecimenCount);
        }
        var scrap = inv.Scraps;
        for (int i = 0; i < scrap.Count; i++)
        {
            string icon = string.IsNullOrEmpty(scrap[i].icon) ? "scrap" : scrap[i].icon;
            int at = matIcons.IndexOf(icon);
            if (at >= 0) matCounts[at] = matCounts[at] + 1;
            else { matIcons.Add(icon); matCounts.Add(1); }
        }
    }

    private static void SetCount(ItemSlot s, int count)
    {
        if (s.count == null) return;
        if (count > 1)
        {
            s.count.text = "×" + count;
            s.count.enabled = true;
        }
        else if (s.count.enabled)
        {
            s.count.enabled = false;
        }
    }

    private static void SetKeycap(ItemSlot s, bool on)
    {
        if (s.keycap != null && s.keycap.activeSelf != on) s.keycap.SetActive(on);
    }

    /// <summary>sprite 为空 = 还没获得：不画图标（槽位留空）。</summary>
    private static void SetIcon(ItemSlot s, Sprite sprite, Color color)
    {
        if (s.icon == null) return;
        if (s.icon.sprite != sprite) s.icon.sprite = sprite;
        s.icon.color = sprite != null ? color : new Color(1f, 1f, 1f, 0f);
    }

    private static void SetFocus(ItemSlot s, bool on)
    {
        if (s.focus != null && s.focus.enabled != on) s.focus.enabled = on;
    }

    private ItemSlot SlotAt(int index)
    {
        if (slots == null || index < 0 || index >= slots.Length) return null;
        return slots[index];
    }

    private static void Animate(ItemSlot s)
    {
        if (s == null || s.root == null) return;
        if (s.pop <= 0f)
        {
            if (s.root.localScale != Vector3.one) s.root.localScale = Vector3.one;
            return;
        }
        s.pop = Mathf.Max(0f, s.pop - Time.unscaledDeltaTime / 0.42f);
        float t = 1f - s.pop;
        float k = 1f + 0.20f * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.55f);
        s.root.localScale = new Vector3(k, k, 1f);
    }
}
