using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 官方单世界测试模式（只由编辑器主工具栏的 FYP 测试键显式授权，一次性、不写盘）。
///
/// · 点工具栏「单世界测试」→ 编辑器写入一次性 SessionState 请求并开始 Play：
///   只运行当前世界；不创建 StartupDeployment、不预载/激活/登记其他世界。
/// · 普通 Play 按钮（即使直接 Play 某个世界）或从 MainMenu 启动 → 无请求标记：
///   完全走原有正式加载：开局部署、主菜单后台预载、链式常驻与按需世界流送。
///
/// 这是全项目统一的测试入口，不是魔方关卡特例；Release 构建不读取编辑器请求，永远按正式流程。
/// </summary>
public static class WorldTestMode
{
    public const string FormalBootScene = "MainMenu";
    /// <summary>编辑器 WorldTestToolbar 在 ExitingEditMode 写入的一次性请求键；运行时只读。</summary>
    public const string EditorSessionKey = "FYP.WorldTestMode.SingleTestRequest";
    private static bool decided;
    private static bool singleWorldTest;
    private static string originScene;

    /// <summary>true = 本次 Play 是由主工具栏测试键启动的单世界测试会话。</summary>
    public static bool IsActive
    {
        get { EnsureDecided(); return singleWorldTest; }
    }

    /// <summary>true = 本次 Play 没有测试键授权，按原有正式流程加载。</summary>
    public static bool IsFormalSession
    {
        get { EnsureDecided(); return !singleWorldTest; }
    }

    public static string OriginSceneName
    {
        get { EnsureDecided(); return originScene; }
    }

    private static void EnsureDecided()
    {
        if (decided) return;
        decided = true;
        var scene = SceneManager.GetActiveScene();
        originScene = scene.IsValid() ? scene.name : string.Empty;
#if UNITY_EDITOR
        // 只认工具栏按钮留下的一次性请求。普通 Play、从 MainMenu Play、重新编译后的普通 Play 都没有这个标记。
        singleWorldTest = UnityEditor.SessionState.GetBool(EditorSessionKey, false);
#else
        singleWorldTest = false; // 打包版不存在编辑器测试入口，始终正式加载。
#endif
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Announce()
    {
        if (!IsActive) return;
        Debug.Log("[WorldTestMode] 工具栏授权的单世界测试会话：当前世界=" + originScene
            + "；只加载当前世界，不预载其他世界。普通 Play 仍为正式加载。");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // Enter Play Mode 关闭域重载时重新读取本次启动请求；请求本身由编辑器在每次 ExitingEditMode 覆盖。
        decided = false;
        singleWorldTest = false;
        originScene = null;
    }
}
