using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// <see cref="InventoryUI"/> 的运行期自建 UI 的那一半：查找或创建画布、起五个格子、造计数标签与键帽。
/// 拆到独立文件只为守住仓库规矩（pre-commit 拦 >20 KB 的 .cs）：partial 拆分，
/// 类型名、文件主名、GUID 都没变，场景与预制体引用不受影响。
/// </summary>
public partial class InventoryUI : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // 构建（运行时自建 UI）
    // ─────────────────────────────────────────────────────────────

    private void Build()
    {
        var canvasGO = GameObject.Find("InventoryCanvas");
        if (canvasGO != null && canvasGO.GetComponent<Canvas>() != null)
        {
            canvas = canvasGO.GetComponent<Canvas>();
        }
        else
        {
            canvasGO = new GameObject("InventoryCanvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            canvasGO.AddComponent<CanvasScaler>();   // 参数统一在下面归一化
            canvasGO.AddComponent<GraphicRaycaster>();
        }
        canvas.pixelPerfect = true;

        // 幂等：清掉旧结构与旧版 Slots（连线在场景里的老槽位）
        var oldBar = canvas.transform.Find("ItemBar");
        if (oldBar != null) Destroy(oldBar.gameObject);
        var oldSlots = canvas.transform.Find("Slots");
        if (oldSlots != null) Destroy(oldSlots.gameObject);

        // 统一画布缩放策略：与 IMGUI 侧共用 CrtTheme.Scale（720p 基准整数倍）。
        // 用 ConstantPixelSize 而不是 ScaleWithScreenSize——缩放比直接等于屏幕倍率，
        // 字形按设备像素渲染后整体放大，1080p/4K 下不会出现半像素发虚（"分辨率低"的根因）。
        canvasScaler = canvas.GetComponent<CanvasScaler>();
        if (canvasScaler == null) canvasScaler = canvas.gameObject.AddComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        canvasScaler.scaleFactor = CrtTheme.Scale;
        canvasScaler.referencePixelsPerUnit = 100f;
        scaledForHeight = Screen.height;

        // 程序化 Sprite（直角九宫格 —— 终端不用圆角；无美术资产依赖）
        spPanel = InventoryArt.Sharp(InventoryArt.PanelFill, InventoryArt.PanelLine);
        spSlotIdle = InventoryArt.Sharp(InventoryArt.SlotFill, InventoryArt.SlotLine);
        spSlotActive = InventoryArt.Sharp(InventoryArt.SlotActiveFill, InventoryArt.SlotActiveLine);
        spSlotWarm = InventoryArt.Sharp(InventoryArt.SlotWarmFill, InventoryArt.SlotWarmLine);
        spFocus = InventoryArt.Sharp(InventoryArt.FocusFill, InventoryArt.FocusLine);
        spKeycap = InventoryArt.Sharp(new Color(0.08f, 0.10f, 0.14f, 0.95f), new Color(0.282f, 0.788f, 0.890f, 0.65f));
        spScan = InventoryArt.ScanStrip();
        // 图标从 PlayerGear.GearDefinitions 自动加载（单一目录）：新增道具只登记一条 GearDef，
        // 这里不用再手写列表；缺图标文件时用默认废料图标兜底并报错留痕，绝不让格子空白。
        var gearDefs = PlayerGear.GearDefinitions;
        int maxKey = 0;
        for (int i = 0; i < gearDefs.Count; i++) maxKey = Mathf.Max(maxKey, gearDefs[i].key);
        slotIcons = new Sprite[maxKey + 1];
        for (int i = 0; i < gearDefs.Count; i++)
        {
            var def = gearDefs[i];
            Sprite icon = InventoryArt.LoadIcon(def.icon);
            if (icon == null)
            {
                Debug.LogError("[InventoryUI] 缺少道具图标 UI/Icons/" + def.icon + ".png（道具「" + def.displayName
                    + "」key=" + def.key + "）——已用默认图标兜底，请补图标文件");
                icon = InventoryArt.LoadIcon("scrap");
            }
            slotIcons[def.key] = icon;
        }
        font = InventoryArt.GetFont();

        // 条体（屏幕正下方居中：不挡视线，也不与左上角电量/右上角终端抢位置）
        var barGO = new GameObject("ItemBar", typeof(RectTransform));
        barGO.transform.SetParent(canvas.transform, false);
        var barRT = (RectTransform)barGO.transform;
        barRT.anchorMin = new Vector2(0.5f, 0f);
        barRT.anchorMax = new Vector2(0.5f, 0f);
        barRT.pivot = new Vector2(0.5f, 0f);
        barRT.anchoredPosition = new Vector2(0f, BarMargin);
        // 永远是五格：拾取物只填进空着的格子，不额外长格子（2026-12-10 用户要求）
        float width = PadX * 2f + SlotSize * SlotCount + SlotGap * (SlotCount - 1);
        float height = PadY * 2f + SlotSize;
        barRT.sizeDelta = new Vector2(width, height);

        var panel = InventoryArt.MakeImage(barGO.transform, "Panel", spPanel);
        InventoryArt.Stretch(panel.rectTransform);

        // 扫描线层（终端质感）：1×3 条纹平铺，压在面板之上、槽位之下
        var scan = InventoryArt.MakeImage(barGO.transform, "ScanLines", spScan);
        scan.rectTransform.SetSiblingIndex(1);
        var srt = scan.rectTransform;
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.pivot = new Vector2(0.5f, 0.5f);
        srt.offsetMin = new Vector2(2f, 2f);
        srt.offsetMax = new Vector2(-2f, -2f);
        scan.type = Image.Type.Tiled;
        scan.pixelsPerUnitMultiplier = 100f;
        scan.enabled = false;   // 保持背景通透锐利，不叠暗纹

        slots = new ItemSlot[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            slots[i] = MakeSlot(barRT, i);
            // F 键帽：全项目只有 F 一个"使用道具"键，哪一格当前归它用就亮在哪一格
            // （见 PlayerGear.SelectedGearKey：选中格里是哪件道具就归哪件）
            slots[i].keycap = MakeKeycap(slots[i].root, "F");
            slots[i].keycap.SetActive(false);
        }

        built = true;
        RefreshAppearance();
    }

    private ItemSlot MakeSlot(RectTransform parent, int index)
    {
        var slot = new ItemSlot();
        var go = new GameObject("Slot" + (index + 1), typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(SlotSize, SlotSize);
        // 居中排布：索引 0..N-1 → 偏移 -(N-1)/2 .. +(N-1)/2 格
        rt.anchoredPosition = new Vector2((index - (SlotCount - 1) * 0.5f) * (SlotSize + SlotGap), 0f);
        slot.root = rt;

        // 选中环（比槽位大一圈，垫在底层）
        slot.focus = InventoryArt.MakeImage(go.transform, "Focus", spFocus);
        var frt = slot.focus.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.pivot = new Vector2(0.5f, 0.5f);
        frt.offsetMin = new Vector2(-5f, -5f);
        frt.offsetMax = new Vector2(5f, 5f);
        slot.focus.enabled = false;

        slot.frame = InventoryArt.MakeImage(go.transform, "Frame", spSlotIdle);
        InventoryArt.Stretch(slot.frame.rectTransform);

        slot.icon = InventoryArt.MakeImage(go.transform, "Icon", null);
        var iconRT = slot.icon.rectTransform;
        iconRT.anchorMin = iconRT.anchorMax = new Vector2(0.5f, 0.5f);
        iconRT.pivot = new Vector2(0.5f, 0.5f);
        iconRT.sizeDelta = new Vector2(IconInner, IconInner);
        iconRT.anchoredPosition = Vector2.zero;
        slot.icon.preserveAspect = true;

        slot.count = MakeCountLabel(go.transform);
        return slot;
    }

    /// <summary>格位右下角的同类数量（×N）；道具格与空格默认隐藏。</summary>
    private Text MakeCountLabel(Transform parent)
    {
        var go = new GameObject("Count", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(30f, 15f);
        rt.anchoredPosition = new Vector2(-3f, 2f);

        var text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = 13;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.LowerRight;
        text.color = new Color(0.55f, 1f, 0.80f, 0.95f);
        text.raycastTarget = false;
        text.enabled = false;
        return text;
    }

    private GameObject MakeKeycap(RectTransform slot, string label)
    {
        var go = new GameObject("Keycap", typeof(RectTransform));
        go.transform.SetParent(slot, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.sizeDelta = new Vector2(20f, 18f);
        rt.anchoredPosition = new Vector2(-3f, 3f);

        var img = InventoryArt.MakeImage(go.transform, "Bg", spKeycap);
        InventoryArt.Stretch(img.rectTransform);

        if (font != null)
        {
            var textGO = new GameObject("Label", typeof(RectTransform));
            textGO.transform.SetParent(go.transform, false);
            var text = textGO.AddComponent<Text>();
            text.font = font;
            text.text = label;
            text.fontSize = 12;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.55f, 1f, 0.80f, 0.95f);
            text.raycastTarget = false;
            InventoryArt.Stretch((RectTransform)textGO.transform);
        }
        return go;
    }

    // 绘制工具与配色已拆到 InventoryArt（单文件上限 20 KB，见 .git/hooks/pre-commit）。
}
