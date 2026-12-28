using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 复核翼白盒场景生成器：仅批处理调用
/// -executeMethod VerificationWingBuilder.BuildAndSave（不挂编辑器菜单）。
/// 只新增 Assets/Scenes/VerificationWing.unity 与 Assets/Material/VerificationWing/，
/// 不改 Build Settings 与任何既有场景。
/// </summary>
public static class VerificationWingBuilder
{
    private const string ScenePath = "Assets/Scenes/VerificationWing.unity";
    private const string MatDir = "Assets/Material/VerificationWing";
    private const string PlayerPrefab = "Assets/Prefab/player.prefab";

    public static void BuildAndSave()
    {
        var errors = VerificationMazeBuilder.Validate();
        if (errors.Count > 0)
            throw new Exception("[复核翼] 结构自检失败：\n" + string.Join("\n", errors));

        EnsureFolder("Assets/Material");
        EnsureFolder(MatDir);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("[VerificationWingBuild]");
        var builder = root.AddComponent<VerificationMazeBuilder>();
        builder.EnsureMaterials();

        PersistMaterials(builder);

        var dir = builder.Build(true);
        if (dir == null) throw new Exception("[复核翼] 构建未返回规则引擎");

        // 玩家预制件（项目统一的 noname 第一人称机体）
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        if (prefab == null)
            throw new Exception("[复核翼] 找不到玩家预制件 " + PlayerPrefab);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.name = "player";
        player.transform.position = dir.spawnPoint;
        player.transform.rotation = Quaternion.Euler(0f, dir.spawnYaw, 0f);

        PersistMergedMeshes();
        UnityEngine.Object.DestroyImmediate(root);

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new Exception("[复核翼] 场景保存失败：" + ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        int goCount = scene.GetRootGameObjects().Length;
        int all = UnityEngine.Object.FindObjectsOfType<GameObject>().Length;
        int interactables = UnityEngine.Object.FindObjectsOfType<VerificationMazeInteractable>().Length;
        Debug.Log(string.Format("[复核翼] 已生成 {0}：根节点 {1} / 全部对象 {2} / 交互物 {3} / 房间 {4} / 开口 {5}",
            ScenePath, goCount, all, interactables, VerificationMazeBuilder.Rooms.Length, VerificationMazeBuilder.Openings.Length));
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static void PersistMergedMeshes()
    {
        // 合并后的建筑根是独立 GameObject，不在临时构建器下，所以扫描全场景
        foreach (var mf in UnityEngine.Object.FindObjectsOfType<MeshFilter>())
        {
            var mesh = mf.sharedMesh;
            if (mesh == null || !mesh.name.StartsWith("VW_Mesh_")) continue;
            string path = MatDir + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                mf.sharedMesh = existing;
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
        }
    }

    private static void PersistMaterials(VerificationMazeBuilder builder)
    {
        var fields = typeof(VerificationMazeBuilder)
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => f.FieldType == typeof(Material));

        foreach (var f in fields)
        {
            var m = f.GetValue(builder) as Material;
            if (m == null) continue;
            string path = MatDir + "/" + m.name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                f.SetValue(builder, existing);
                UnityEngine.Object.DestroyImmediate(m);
            }
            else
            {
                AssetDatabase.CreateAsset(m, path);
            }
        }

    }
}
