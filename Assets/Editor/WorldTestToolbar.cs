using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 官方工具栏测试键：在 Unity 主工具栏右侧追加「单世界测试」。
/// 点击它 = 给本次 Play 写入一次性 WorldTestMode 请求并进入 Play；普通 Play 按钮不写请求，仍走正式加载。
/// 只扩展编辑器界面，不挂场景对象、不改 Build Settings / 存档。
/// </summary>
[InitializeOnLoad]
public static class WorldTestToolbar
{
    private const string ButtonName = "FYP.WorldTestButton";
    private const string ButtonText = "单世界测试";
    private const string MenuPath = "FYP/测试/单世界测试 Play（工具栏同款）";
    private static bool requestOnNextPlay;
    private static int pollTicks;

    static WorldTestToolbar()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.update += OnEditorUpdate;
        EditorApplication.delayCall += EnsureButton;
        EditorApplication.delayCall += CleanStaleRequest;
    }

    private static void CleanStaleRequest()
    {
        // 域重载/编辑器重启后尚未点任何按钮：清掉可能残留的上次请求，默认必须是正式加载。
        if (!EditorApplication.isPlaying && !requestOnNextPlay)
            SessionState.EraseBool(WorldTestMode.EditorSessionKey);
        EnsureButton();
    }

    private static void OnEditorUpdate()
    {
        // 工具栏可能因布局切换被重建：低频检查并在缺失时补回；不干扰 Editor 正常刷新。
        pollTicks++;
        if (pollTicks < 30) return;
        pollTicks = 0;
        EnsureButton();
    }

    private static void EnsureButton()
    {
        var toolbarType = typeof(Editor).Assembly.GetType("UnityEditor.Toolbar");
        if (toolbarType == null) return;
        var toolbars = Resources.FindObjectsOfTypeAll(toolbarType);
        if (toolbars == null || toolbars.Length == 0) return;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var root = toolbarType.GetField("m_Root", flags)?.GetValue(toolbars[0]) as VisualElement;
        if (root == null) return;
        var zone = root.Q<VisualElement>("ToolbarZoneRightAlign");
        if (zone == null) return;
        bool canTest = !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
        var existing = zone.Q<ToolbarButton>(ButtonName);
        if (existing != null)
        {
            existing.SetEnabled(canTest);
            existing.text = ButtonText;
            return;
        }
        var button = new ToolbarButton(StartSingleWorldTest)
        {
            name = ButtonName,
            text = ButtonText,
            tooltip = "FYP 官方测试键：只加载当前世界并立即 Play；普通 Play 仍按原正式流程加载。"
        };
        button.style.marginLeft = 4f;
        button.style.marginRight = 4f;
        button.style.paddingLeft = 8f;
        button.style.paddingRight = 8f;
        button.style.unityFontStyleAndWeight = FontStyle.Bold;
        button.SetEnabled(canTest);
        zone.Add(button);
    }

    [MenuItem(MenuPath, false, 0)]
    private static void StartSingleWorldTest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        requestOnNextPlay = true;
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            // 每次开始 Play 都覆盖：只有本次由测试键启动才写 true；普通 Play 明确写 false。
            SessionState.SetBool(WorldTestMode.EditorSessionKey, requestOnNextPlay);
            requestOnNextPlay = false;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            requestOnNextPlay = false;
            SessionState.EraseBool(WorldTestMode.EditorSessionKey);
            EditorApplication.delayCall += EnsureButton;
        }
        else if (state == PlayModeStateChange.EnteredPlayMode)
        {
            EditorApplication.delayCall += EnsureButton;
        }
    }
}
