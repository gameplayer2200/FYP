using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 门配对相关的编辑器小工具（只读）。
///
/// 历史上这里还有一个一次性的门配对修复工具（给链条门挂显式 WorldLink 资产、
/// 把世界侧门改名）。门配对改为"门名即目标世界"的拓扑推导 + 一键配对写入显式配对后，
/// 显式 WorldLink 资产已彻底删除，那个工具也随之移除。
/// 现只保留"量开门方向（只读）"诊断菜单。
/// </summary>
public static class DoorPairFixer
{
    /// <summary>
    /// 只读量测：每扇门的**门板**开门后停在门根的哪一侧。
    ///
    /// 干什么用：判断"开门方向"是否符合直觉——玩家永远沿门的 +forward 方向穿行，
    /// 门板应该摆向玩家要去的世界那一侧（+forward，推门），而不是摆回玩家来的那一侧。
    /// 同一对门（世界侧主门 `door-X` ↔ 接应门 `door-X-A`）相差 mapYaw180 时，
    /// 同一个 openAngle 在各自本地系里会摆向相反的世界方向——这正是"从这边看向左开、
    /// 从对面看却向右开"的由来。
    ///
    /// 不改任何东西，只开场景读数据，读完把本工具打开的场景关掉。
    /// </summary>
    [MenuItem("FYP/门配对/量开门方向（只读）", false, 20)]
    public static void MeasureSwing()
    {
        var opened = new Dictionary<string, Scene>();
        var originallyOpen = new HashSet<string>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
            originallyOpen.Add(SceneManager.GetSceneAt(i).name);

        var report = new StringBuilder();
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (!s.enabled) continue;
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(s.path);
            var sc = OpenScene(sceneName, opened);
            if (!sc.IsValid()) continue;

            foreach (var root in sc.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("anywhere-door")) continue;
                    var aw = t.GetComponentInChildren<AnywhereDoor>(true);
                    if (aw == null) continue;                       // 门根 = 带 AnywhereDoor 子节点的那层

                    Transform panel = aw.transform;                  // 门板
                    Transform par = panel.parent;
                    var mr = panel.GetComponent<Renderer>();
                    if (mr == null) { report.AppendLine("  " + sc.name + "/" + t.name + "：门板没有 Renderer"); continue; }

                    Quaternion rotOpen = par.rotation * (panel.localRotation * Quaternion.Euler(0f, 0f, aw.OpenAngle));
                    Vector3 cLocal = mr.localBounds.center;
                    Vector3 cOpen = panel.position + rotOpen * Vector3.Scale(cLocal, panel.lossyScale);
                    Vector3 cClosed = panel.TransformPoint(cLocal);
                    Vector3 lo = t.InverseTransformPoint(cOpen);      // 开态板心→门根本地系
                    Vector3 lc = t.InverseTransformPoint(cClosed);

                    Vector3 axR = rotOpen * Vector3.right, axU = rotOpen * Vector3.up, axF = rotOpen * Vector3.forward;
                    report.AppendLine("· " + sc.name + "/" + t.name + "  openAngle=" + aw.OpenAngle
                                      + "  门根 pos=" + t.position.ToString("F2") + " fwd=" + t.forward.ToString("F2"));
                    report.AppendLine("    板心本地 关=" + lc.ToString("F2") + " → 开=" + lo.ToString("F2")
                                      + "   （门根本地系：x=门右、y=上、z=门法线/穿行方向）");
                    report.AppendLine("    开启态门板本地轴→世界：x=" + axR.ToString("F2") + " y=" + axU.ToString("F2") + " z=" + axF.ToString("F2")
                                      + "   竖轴=" + (Mathf.Abs(axR.y) > 0.7f ? "本地x" : (Mathf.Abs(axU.y) > 0.7f ? "本地y" : (Mathf.Abs(axF.y) > 0.7f ? "本地z" : "?"))));
                }
            }
        }

        foreach (var kv in opened)
            if (!originallyOpen.Contains(kv.Key) && kv.Value.IsValid())
                EditorSceneManager.CloseScene(kv.Value, true);

        Debug.Log("[开门方向量测]\n" + report);
    }

    // ───────────── 小工具 ─────────────
    private static Scene OpenScene(string sceneName, Dictionary<string, Scene> opened)
    {
        Scene cached;
        if (opened.TryGetValue(sceneName, out cached) && cached.IsValid()) return cached;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s.name == sceneName && s.isLoaded) { opened[sceneName] = s; return s; }
        }
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (!s.enabled) continue;
            if (System.IO.Path.GetFileNameWithoutExtension(s.path) != sceneName) continue;
            var sc = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);
            opened[sceneName] = sc;
            return sc;
        }
        return default(Scene);
    }
}
