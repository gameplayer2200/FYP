using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 档案面板：原实验楼「任务提示板」预制件的新功能。
/// 只做一件事——把玩家在层域里读过的残档/纸条按归档顺序列出来，供随时翻阅。
/// 不接任务、不记进度、不发奖励，也不耗电。
///
/// 操作：选中物品栏里的档案面板后按 F 展开/收起；W/S 或方向键选择，E / Enter 展开正文。
/// 正文复用 ArchiveReader（E/Esc 关闭后回到列表）；本组件只管列表与输入闸门。
/// </summary>
public class RecordPanelBrowser : MonoBehaviour
{
    private static RecordPanelBrowser instance;

    private bool open;
    private int selectedIndex;
    private bool hadLockBefore;

    public static bool IsOpen { get { return instance != null && instance.open; } }

    private static bool CanUse
    {
        get
        {
            return PlayerGear.IsHeld(PlayerGear.ItemKeyRecordPanel)
                && PlayerGear.SelectedGearKey == PlayerGear.ItemKeyRecordPanel;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        Ensure();
    }

    private static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("[RecordPanelBrowser]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<RecordPanelBrowser>();
    }

    private void OnEnable()
    {
        if (instance == null) instance = this;
    }

    private void OnDisable()
    {
        if ( instance == this) instance = null;
        if (!open) return;
        open = false;
        if (!ArchiveReader.IsOpen) PlayerInputGate.Set(hadLockBefore);
    }

    private void Update()
    {
        if (!open)
        {
            if (GamePause.Paused || ArchiveReader.IsOpen || !CanUse) return;
            if (!Input.GetKeyDown(KeyCode.F)) return;
            Open();
            PlayerInputGate.Set(true);
            return;
        }

        // 面板不在选中格、道具被丢下或游戏暂停：立刻收起并归还原输入闸门状态。
        if (!CanUse || GamePause.Paused)
        {
            ShutDown();
            return;
        }

        // 正文由 ArchiveReader 接管（E/Esc 关闭正文后自动回到本列表）。
        if (ArchiveReader.IsOpen) return;

        PlayerInputGate.Set(true);

        if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Escape))
        {
            ShutDown();
            return;
        }

        IReadOnlyList<ArchiveLog.Entry> entries = ArchiveLog.ReadEntries;
        int count = entries.Count;
        if (count <= 0) { selectedIndex = 0; return; }

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            selectedIndex = (selectedIndex - 1 + count) % count;
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            selectedIndex = (selectedIndex + 1) % count;
        selectedIndex = Mathf.Clamp(selectedIndex, 0, count - 1);

        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            ArchiveReader.Open(entries[selectedIndex]);
    }

    private void Open()
    {
        open = true;
        hadLockBefore = PlayerInputGate.Locked;
        int count = ArchiveLog.ReadEntries.Count;
        // 默认停在最近归档的一篇，省去从旧到新翻一遍。
        selectedIndex = count > 0 ? count - 1 : 0;
    }

    private void ShutDown()
    {
        if (!open) return;
        open = false;
        if (!ArchiveReader.IsOpen) PlayerInputGate.Set(hadLockBefore);
    }

    private static string Shorten(string text, int max)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= max) return text ?? "";
        return text.Substring(0, Mathf.Max(1, max - 1)) + "…";
    }

    private void OnGUI()
    {
        if (!open || ArchiveReader.IsOpen) return;

        float W = CrtTheme.Px(720f);
        float H = CrtTheme.Px(440f);
        var panel = new Rect((Screen.width - W) * 0.5f, (Screen.height - H) * 0.5f, W, H);

        var prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        CrtTheme.Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
        GUI.color = prev;

        CrtTheme.Panel(panel, "FYP // 档案面板");

        float pad = CrtTheme.Px(18f);
        float x = panel.x + pad;
        float y = panel.y + CrtTheme.Px(36f);
        float innerW = panel.width - pad * 2f;
        float footY = panel.y + panel.height - CrtTheme.Px(30f);
        float bodyH = footY - y - CrtTheme.Px(14f);
        float listW = CrtTheme.Px(225f);
        float gap = CrtTheme.Px(18f);
        float detailX = x + listW + gap;
        float detailW = innerW - listW - gap;

        IReadOnlyList<ArchiveLog.Entry> entries = ArchiveLog.ReadEntries;
        int count = entries.Count;
        selectedIndex = count > 0 ? Mathf.Clamp(selectedIndex, 0, count - 1) : 0;

        // 左栏：已归档的篇目（仅玩家实际读过并收进 ArchiveLog 的记录）。
        GUI.Label(new Rect(x, y, listW, CrtTheme.Px(22f)), "已归档记录", CrtTheme.Style(12, CrtTheme.Done, false));
        float listY = y + CrtTheme.Px(32f);
        float rowH = CrtTheme.Px(31f);
        int visibleRows = Mathf.Max(1, Mathf.FloorToInt((bodyH - CrtTheme.Px(32f)) / rowH));
        int first = Mathf.Clamp(selectedIndex - visibleRows + 1, 0, Mathf.Max(0, count - visibleRows));
        for (int i = first; i < count && i < first + visibleRows; i++)
        {
            var e = entries[i];
            bool sel = i == selectedIndex;
            float ry = listY + (i - first) * rowH;
            if (sel)
            {
                CrtTheme.Fill(new Rect(x, ry, listW, rowH - CrtTheme.Px(4f)),
                    new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.12f));
                CrtTheme.Fill(new Rect(x, ry, CrtTheme.Px(3f), rowH - CrtTheme.Px(4f)), CrtTheme.Done);
            }
            string title = Shorten(e != null ? e.title : "", 12);
            GUI.Label(new Rect(x + CrtTheme.Px(10f), ry, listW - CrtTheme.Px(14f), rowH),
                (sel ? "> " : "  ") + title,
                CrtTheme.Style(13, sel ? CrtTheme.Done : CrtTheme.InkDim, false));
        }

        float ruleX = x + listW + gap * 0.5f - CrtTheme.Px(0.5f);
        CrtTheme.Fill(new Rect(ruleX, y, Mathf.Max(1f, Mathf.Round(CrtTheme.Scale)), bodyH),
            new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.16f));

        // 右栏：所选篇目的抬头与正文预览；全文交给 ArchiveReader。
        if (count <= 0)
        {
            GUI.Label(new Rect(detailX, y, detailW, CrtTheme.Px(28f)), "尚无归档记录", CrtTheme.Style(16, CrtTheme.Ink, false));
            GUI.Label(new Rect(detailX, y + CrtTheme.Px(38f), detailW, CrtTheme.Px(110f)),
                "在层域里调查残档、纸条与操作记录后，读过的内容会收进这块面板。\n\n此后带上它并选中，按 F 即可随时翻阅。",
                CrtTheme.Style(13, CrtTheme.InkDim, true));
        }
        else
        {
            var e = entries[selectedIndex];
            GUI.Label(new Rect(detailX, y, detailW, CrtTheme.Px(28f)), e.title, CrtTheme.Style(17, CrtTheme.Ink, false));
            float metaY = y + CrtTheme.Px(28f);
            string meta = string.IsNullOrEmpty(e.signer) ? "来源未署名" : "— " + e.signer;
            if (!string.IsNullOrEmpty(e.world)) meta += "　／　" + e.world;
            GUI.Label(new Rect(detailX, metaY, detailW, CrtTheme.Px(20f)), meta, CrtTheme.Style(11, CrtTheme.InkFaint, false));
            float ruleY = metaY + CrtTheme.Px(24f);
            CrtTheme.Rule(new Rect(detailX, ruleY, detailW * 0.92f, Mathf.Max(1f, Mathf.Round(CrtTheme.Scale))),
                new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.24f));
            float bodyY = ruleY + CrtTheme.Px(14f);
            float bodyW = detailW;
            string preview = e.paragraphs == null ? "" : string.Join("\n", e.paragraphs);
            if (preview.Length > 170) preview = preview.Substring(0, 169) + "…";
            GUI.Label(new Rect(detailX, bodyY, bodyW, Mathf.Max(CrtTheme.Px(24f), footY - CrtTheme.Px(14f) - bodyY)),
                preview, CrtTheme.Style(13, CrtTheme.Ink, true));
        }

        string hint = count > 0
            ? "[W/S] 选择　　[E] 翻阅全文　　[F / Esc] 收起"
            : "[F / Esc] 收起";
        GUI.Label(new Rect(x, footY, innerW, CrtTheme.Px(20f)), hint, CrtTheme.Style(11, CrtTheme.InkDim, false));
    }
}
