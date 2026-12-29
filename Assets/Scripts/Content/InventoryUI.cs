using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 物品栏（屏幕底部中央）：**永远五格，全域共用、一格一件**（照致命公司 Item Bar）。
/// 道具（手电筒 / 万用表 / 探测器 / 任务提示板 / 换班怀表）按 PlayerGear 的固定顺序排在最前；
/// 废料、异常物一件占一格接在后面。**不合并数量（没有 ×N、没有 +N）**，
/// 总格数 = PlayerGear.SlotCount（5），放满就捡不了。
/// 没拾取东西时五格全空；拾取后对应格才有图标；丢下后图标立刻消失。
/// 鼠标滚轮 = 切换选中格（五格循环），选中格亮选中环 + 弹跳反馈。
/// F = 只用选中格里那件道具（见 PlayerGear.SelectedGearKey），一次按键只触发一件道具。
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
        public SignalLamp lamp;
        public Text count;      // 物料同类数量（道具格不显示）
        public GameObject keycap; // F 键帽（只亮在选中且有货的那一格上）
        public float pop;       // 弹跳动画剩余进度（1→0）
    }

    private ItemSlot[] slots;

    // 五格视图：每格最多一件（道具 / 废料 / 异常物）。逐帧重建（最多 5 条，开销可忽略）。
    private struct SlotView
    {
        public bool filled;
        public Sprite icon;
        public SpecimenSignal.Reading signal;
        public bool warm;    // 道具开机中（手电筒/提示板）
        public bool gear;    // 这格是道具（F 键帽只亮在道具格）
    }

    private readonly SlotView[] view = new SlotView[SlotCount];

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
        // 常驻世界也有开发玩家。它们的 OnEnable 可能早于各自的双玩家守卫，
        // 此时重建公共 Canvas 会销毁正式玩家正在更新的五格。
        // 若本玩家还未登记，交给首次 Update 在 Awake 全部完成后构建。
        if (PlayerRef.Root != transform) return;
        if (!built) Build();
        // 首帧就把状态推一遍（域重载后也靠它补正）
        lastHas = new bool[SlotCount];
        lastSelected = -1;
    }

    private void Update()
    {
        if (PlayerRef.Root != transform) return;
        // 整条 ItemBar 被移除时，数组仍在，实际槽位已经销毁。
        if (!built || !canvas || slots == null || slots.Length != SlotCount
            || slots[0] == null || !slots[0].root)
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

        RebuildView();

        // 逐格差分：新获得的那一格弹一下
        for (int i = 0; i < SlotCount; i++)
        {
            bool has = view[DisplayIndex(i)].filled;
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
    /// 把「此刻带着什么」铺进五格：道具（按 PlayerGear 顺序）最前 → 废料一件一格 → 异常物一件一格。
    /// 只取在身上的（IsHeld / 丢下即灭），不读 Has* 的「曾经拿到过」。
    /// </summary>
    private void RebuildView()
    {
        for (int i = 0; i < SlotCount; i++) view[i] = default(SlotView);

        int at = 0;
        int gears = PlayerGear.HeldGearCount;
        for (int g = 0; g < gears && at < SlotCount; g++)
        {
            int key = PlayerGear.GearKeyAt(g);
            if (key == 0) continue;
            view[at] = new SlotView
            {
                filled = true,
                icon = GearIcon(key),
                warm = IsGearWarm(key),
                gear = true,
            };
            at++;
        }

        var inv = Inventory.Instance;
        if (inv == null) return;

        if (inv.HasPalmCube && at < SlotCount)
        {
            view[at++] = new SlotView { filled = true, icon = LoadIconOrFallback("palmcube", "掌心魔方") };
        }

        var scrap = inv.Scraps;
        for (int i = 0; i < scrap.Count && at < SlotCount; i++, at++)
        {
            string icon = string.IsNullOrEmpty(scrap[i].icon) ? "scrap" : scrap[i].icon;
            view[at] = new SlotView { filled = true, icon = LoadIconOrFallback(icon, "废料") };
        }

        int specs = inv.SpecimenCount;
        for (int i = 0; i < specs && at < SlotCount; i++, at++)
        {
            view[at] = new SlotView { filled = true, icon = LoadIconOrFallback("floppy", "异常物"), signal = inv.ReadSignal(i) };
        }
    }

    /// <summary>加载物品栏图标；万一图标资源缺失也回退到默认废料图标（并报错），保证拾取物永远不是空白格。</summary>
    private static Sprite LoadIconOrFallback(string iconKey, string itemName)
    {
        Sprite s = InventoryArt.LoadIcon(iconKey);
        if (s != null) return s;
        Debug.LogError("[InventoryUI] 缺少物品栏图标 UI/Icons/" + iconKey + ".png（" + itemName + "）——已用默认图标兜底");
        return InventoryArt.LoadIcon("scrap");
    }

    private Sprite GearIcon(int key)
    {
        if (slotIcons == null || key < 0 || key >= slotIcons.Length) return null;
        Sprite s = slotIcons[key];
        return s != null ? s : InventoryArt.LoadIcon("scrap");
    }

    private static bool IsGearWarm(int key)
    {
        if (key == PlayerGear.ItemKeyFlashlight) return PlayerGear.FlashlightOn;
        if (key == PlayerGear.ItemKeyOrderTerminal) return PlayerGear.OrderTerminalOn;
        return false;
    }

    // ─────────────────────────────────────────────────────────────
    // 外观刷新
    // ─────────────────────────────────────────────────────────────

    private void RefreshAppearance()
    {
        int selected = PlayerGear.SelectedIndex;

        for (int i = 0; i < SlotCount; i++)
        {
            var s = slots[i];
            if (s == null) continue;

            var v = view[DisplayIndex(i)];
            bool filled = v.filled;
            bool warm = filled && v.warm;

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

            SetIcon(s, filled ? v.icon : null, warm ? InventoryArt.IconWarm : Color.white);
            // 一格一件：数量角标不再使用（旧存档/旧布局的 ×N 一并收起）
            if (s.count != null && s.count.enabled) s.count.enabled = false;

            // F 键帽跟着选中格走：只有选中格里是道具时才亮键帽
            SetKeycap(s, v.gear && selected == i);
            SetSignal(s, v.signal);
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
