using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Local Windows checks. No global define, editor scene or player profile changes.</summary>
public static class MetroPlayerBuild
{
    [MenuItem("FYP/测试/构建 Windows 地铁双世界验收包")]
    public static void QueueReview() => Queue(true);

    public static string Queue(bool review)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling
            || BuildPipeline.isBuildingPlayer || EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            throw new InvalidOperationException("需要空闲的 Windows 64 位编辑环境");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("请先保存正在编辑的场景");
        var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (paths.Length < 3 || paths[0] != "Assets/Scenes/MainMenu.unity" ||
            !paths.Contains("Assets/Scenes/SpecimenLab.unity") || !paths.Contains("Assets/Scenes/Metro.unity") || !paths.Contains("Assets/Scenes/MetroReverse.unity")
            || paths.Any(p => !File.Exists(p)))
            throw new InvalidOperationException("Build Settings 中缺少入口或关卡");
        var folder = "Builds/" + (review ? "MetroCheck-" : "MetroDual-") + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        if (Directory.Exists(folder)) throw new IOException("输出目录已存在");
        Directory.CreateDirectory(folder);
        var opts = new BuildPlayerOptions {
            scenes = paths,
            target = BuildTarget.StandaloneWindows64,
            locationPathName = folder + "/" + (review ? "MetroCheck.exe" : "TheBeyond.exe"),
            options = BuildOptions.CompressWithLz4 | BuildOptions.DetailedBuildReport,
            extraScriptingDefines = review ? new [] { "FYP_METRO_CHECK" } : Array.Empty<string>()
        };
        // Build after the menu / MCP handler has returned. Leave a readable record if the editor reconnects.
        File.WriteAllLines(folder + "/scenes.txt", paths);
        EditorApplication.CallbackFunction start = null;
        start = () =>
        {
            EditorApplication.update -= start;
            Build(opts, folder);
        };
        EditorApplication.update += start;
        EditorApplication.QueuePlayerLoopUpdate();
        return folder;
    }

    static void Build(BuildPlayerOptions opts, string folder)
    {
        var log = folder + "/build.txt";
        try
        {
            File.WriteAllText(log, "Building " + opts.locationPathName + Environment.NewLine);
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            var summary = report.summary;
            var errors = report.steps.SelectMany(s => s.messages)
                .Where(m => m.type == LogType.Error || m.type == LogType.Exception)
                .Select(m => m.content).Take(40);
            var line = $"{summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} bytes={summary.totalSize} time={summary.totalTime}";
            File.AppendAllLines(log, new [] { line }.Concat(errors));
            Debug.Log("[MetroBuild] " + folder + " " + line);
        }
        catch (Exception e)
        {
            File.AppendAllText(log, "Failed " + e);
            Debug.LogException(e);
        }
    }
}
