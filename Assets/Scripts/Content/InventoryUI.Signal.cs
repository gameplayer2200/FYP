using UnityEngine;
using UnityEngine.UI;

public partial class InventoryUI
{
    // 在现有 ItemSlot 内按需挂一次灯组。灯的数量和颜色都表示等级，底边表示连续读数。
    sealed class SignalLamp
    {
        readonly GameObject root;
        readonly Image[] bars = new Image[4];
        readonly Text mark;
        readonly RectTransform fill;
        static readonly Color Off = new Color(.19f, .25f, .28f, 1f);

        public SignalLamp(RectTransform slot, Sprite plate)
        {
            var baseImage = InventoryArt.MakeImage(slot, "SpecimenSignal", plate);
            root = baseImage.gameObject;
            var rect = baseImage.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(-3, 3);
            rect.sizeDelta = new Vector2(18, 52);
            for (int i = 0; i < bars.Length; i++)
                bars[i] = Strip(rect, "Level" + (i + 1), 6 - i, 19 + i * 8, 6 + 2 * i, 5);

            var label = new GameObject("Mark", typeof(RectTransform));
            label.transform.SetParent(rect, false);
            mark = label.AddComponent<Text>();
            mark.font = CrtTheme.Cjk;
            mark.fontSize = 13;
            mark.fontStyle = FontStyle.Bold;
            mark.alignment = TextAnchor.MiddleCenter;
            mark.color = CrtTheme.Ink;
            mark.raycastTarget = false;
            var rt = mark.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(-1, 0);
            rt.sizeDelta = new Vector2(20, 19);

            var gauge = Strip(rect, "Reading", -40, 1, 38, 3);
            gauge.color = Off;
            fill = Strip(gauge.rectTransform, "Fill", 0, 0, 0, 3).rectTransform;
        }

        static Image Strip(RectTransform parent, string name, int x, int y, int w, int h)
        {
            var image = InventoryArt.MakeImage(parent, name, null);
            image.type = Image.Type.Simple;
            image.color = CrtTheme.Ink;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            return image;
        }

        public void Show(SpecimenSignal.Reading reading)
        {
            bool visible = reading.mark != null;
            if (root.activeSelf != visible) root.SetActive(visible);
            if (!visible) return;

            mark.text = reading.mark;
            Color tint = reading.stage switch
            {
                0 => CrtTheme.Done,
                1 => CrtTheme.Ink,
                2 => CrtTheme.Warn,
                _ => Color.Lerp(CrtTheme.Danger, CrtTheme.Ink, .12f + .12f * Mathf.Sin(Time.time * 6f))
            };
            for (int i = 0; i < bars.Length; i++)
                bars[i].color = i <= reading.stage ? tint : Off;
            fill.sizeDelta = new Vector2(Mathf.Round(38 * reading.amount), 3);
        }
    }

    void SetSignal(ItemSlot slot, SpecimenSignal.Reading reading)
    {
        if (reading.mark != null && slot.lamp == null)
            slot.lamp = new SignalLamp(slot.root, spKeycap);
        slot.lamp?.Show(reading);
    }
}
