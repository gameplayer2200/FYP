using UnityEngine;

/// <summary>
/// 复核翼守则阅读窗（World 层，避免 World → Content 反向依赖）。
/// 沿用项目统一的 CrtTheme 终端外观：按 E 打开，E/Esc 关闭，打字未完时先补全全文。
/// 直接接收 Core 层的 ArchiveLog.Entry 结构，不写入原图鉴。
/// </summary>
public class VerificationRuleReader : MonoBehaviour
{
    private static VerificationRuleReader instance;
    private ArchiveLog.Entry entry;
    private float openedAt;
    private bool hadLockBefore;

    public static bool IsOpen { get { return instance != null && instance.entry != null; } }

    public static void Open(ArchiveLog.Entry e)
    {
        if (e == null) return;
        Ensure();
        if (instance.entry == null) instance.hadLockBefore = PlayerInputGate.Locked;
        instance.entry = e;
        instance.openedAt = Time.unscaledTime;
    }

    private static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("[VerificationRuleReader]");
        instance = go.AddComponent<VerificationRuleReader>();
        DontDestroyOnLoad(go);
    }

    private void ShutDown()
    {
        if (entry == null) return;
        entry = null;
        PlayerInputGate.Set(hadLockBefore);
    }

    private void OnDisable()
    {
        PlayerInputGate.Set(hadLockBefore);
    }

    private void Update()
    {
        if (entry == null) return;
        float typingDuration = Mathf.Max(0.8f, entry.paragraphs.Length * 0.42f);
        bool typing = (Time.unscaledTime - openedAt) < typingDuration;
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
        {
            if (typing) openedAt = Time.unscaledTime - typingDuration;
            else ShutDown();
            return;
        }
        PlayerInputGate.Set(true);
    }

    private void OnGUI()
    {
        if (entry == null) return;
        float w = CrtTheme.Px(720f);
        float h = CrtTheme.Px(430f);
        var rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        CrtTheme.Panel(rect, null, 0.90f);

        float pad = CrtTheme.Px(26f);
        var titleStyle = CrtTheme.Style(16, CrtTheme.Ink, false, false);
        var bodyStyle = CrtTheme.Style(13, CrtTheme.Ink, true);
        var dimStyle = CrtTheme.Style(11, CrtTheme.InkDim, false);

        GUI.Label(new Rect(rect.x + pad, rect.y + pad, w - pad * 2, CrtTheme.Px(26f)), entry.title, titleStyle);
        GUI.Label(new Rect(rect.x + pad, rect.y + pad + CrtTheme.Px(26f), w - pad * 2, CrtTheme.Px(18f)),
            "— " + entry.signer + "　／　" + entry.world, dimStyle);

        float ty = rect.y + pad + CrtTheme.Px(62f);
        float lineH = CrtTheme.Px(28f);
        int shown = Mathf.FloorToInt((Time.unscaledTime - openedAt) * 24f);
        int budget = shown;
        for (int i = 0; i < entry.paragraphs.Length && budget >= 0; i++)
        {
            string text = entry.paragraphs[i];
            string visible = budget < text.Length ? text.Substring(0, budget) : text;
            float line = bodyStyle.CalcHeight(new GUIContent(visible), w - pad * 2);
            GUI.Label(new Rect(rect.x + pad, ty, w - pad * 2, line + CrtTheme.Px(8f)), visible, bodyStyle);
            ty += line + CrtTheme.Px(10f);
            budget -= text.Length;
        }
        GUI.Label(new Rect(rect.x + pad, rect.yMax - CrtTheme.Px(28f), w - pad * 2, CrtTheme.Px(20f)),
            "E / ESC 关闭", dimStyle);
    }
}
