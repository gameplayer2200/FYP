using System;
using UnityEngine;

/// <summary>
/// 轻量 NPC 对话框：屏幕底部的终端风格文字窗，按 E / 空格 / 回车逐行推进。
/// 打开期间锁住 PlayerInputGate（不能移动、不能交互），因此 InteractionRunner 不会再被 E 重复触发；
/// 关闭时恢复打开前的锁状态。退出暂停菜单回来时对话框还在，不会丢。
/// </summary>
public class NpcDialogueBox : MonoBehaviour
{
    private static NpcDialogueBox instance;

    private static bool open;
    private static string speaker = "";
    private static string[] lines;
    private static int index;
    private static Action onFinished;
    private static bool hadLockBefore;
    private static int openedFrame;

    /// <summary>当前是否有对话框打开。</summary>
    public static bool IsOpen { get { return open; } }

    /// <summary>打开一段对话。onFinished 在最后一行被确认后调用一次。</summary>
    public static void Show(string speakerName, string[] textLines, Action finished = null)
    {
        if (textLines == null || textLines.Length == 0)
        {
            if (finished != null) finished();
            return;
        }

        Ensure();
        if (!open) hadLockBefore = PlayerInputGate.Locked;
        open = true;
        speaker = string.IsNullOrEmpty(speakerName) ? "……" : speakerName;
        lines = textLines;
        index = 0;
        onFinished = finished;
        openedFrame = Time.frameCount;
        PlayerInputGate.Set(true);
    }

    private static void Ensure()
    {
        if (instance != null) return;
        GameObject go = new GameObject("NpcDialogueBox");
        instance = go.AddComponent<NpcDialogueBox>();
        DontDestroyOnLoad(go);
    }

    private void Update()
    {
        if (!open) return;
        if (Time.frameCount == openedFrame) return;      // 打开的这一帧不要被同一个 E 直接推进
        if (GamePause.Paused) return;

        bool next = Input.GetKeyDown(KeyCode.E)
                 || Input.GetKeyDown(KeyCode.Space)
                 || Input.GetKeyDown(KeyCode.Return);
        if (!next) return;

        if (index < lines.Length - 1)
        {
            index++;
            return;
        }
        Close();
    }

    private static void Close()
    {
        if (!open) return;

        Action finished = onFinished;
        open = false;
        speaker = "";
        lines = null;
        onFinished = null;
        PlayerInputGate.Set(hadLockBefore);
        if (finished != null) finished();
    }

    private void OnGUI()
    {
        if (!open || GamePause.Paused || lines == null) return;

        float w = Mathf.Min(Screen.width * 0.78f, CrtTheme.Px(940f));
        float h = CrtTheme.Px(158f);
        Rect r = new Rect(Mathf.Round((Screen.width - w) * 0.5f),
            Mathf.Round(Screen.height - h - CrtTheme.Px(110f)), w, h);

        CrtTheme.Panel(r, null, 0.93f);

        var nameStyle = CrtTheme.Style(15, CrtTheme.Done, false, false, TextAnchor.UpperLeft, false, true);
        GUI.Label(new Rect(r.x + CrtTheme.Px(26f), r.y + CrtTheme.Px(20f),
            w - CrtTheme.Px(52f), CrtTheme.Px(26f)), speaker, nameStyle);

        CrtTheme.Rule(new Rect(r.x + CrtTheme.Px(26f), r.y + CrtTheme.Px(50f),
            w - CrtTheme.Px(52f), CrtTheme.Px(1f)), new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.28f));

        var bodyStyle = CrtTheme.Style(20, CrtTheme.Ink);
        GUI.Label(new Rect(r.x + CrtTheme.Px(26f), r.y + CrtTheme.Px(62f),
            w - CrtTheme.Px(52f), h - CrtTheme.Px(100f)), lines[index], bodyStyle);

        var hintStyle = CrtTheme.Style(12, CrtTheme.InkDim, false, false, TextAnchor.LowerRight);
        string hint = index < lines.Length - 1 ? "[E] 继续" : "[E] 结束";
        GUI.Label(new Rect(r.x, r.yMax - CrtTheme.Px(32f), w - CrtTheme.Px(22f), CrtTheme.Px(20f)), hint, hintStyle);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (open)
        {
            open = false;
            PlayerInputGate.Set(hadLockBefore);
        }
    }
}
