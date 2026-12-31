using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Editor only. Regenerating clips and rebuilding the rig are explicit operations.
// The runtime and the asset database need neither the work folder nor Blender.
public static class YFPlayerBuilder
{
    const string Art = "Assets/Art/Characters/YF";
    const string BodyPath = "Assets/Resources/Player/YFBody.prefab";
    const string PlayerPath = "Assets/Prefab/player.prefab";
    const string PlayerGuid = "f5de6f986113deb4ab8d9779de8ee2f9";

    static Transform Child(Transform parent, string name)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        var rig = YFMeshImporter.GetRig();
        var displays = AssetDatabase.LoadAllAssetsAtPath(YFMeshImporter.Model).OfType<Material>().ToDictionary(m => m.name);
        var faces = Enumerable.Range(1, 18).Select(i => displays[$"Face{i:00}"]).ToArray();
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Art + "/YFPlayerShell.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Check YFPlayerShell shader.");
        const string matPath = Art + "/YFShell.mat";
        var paint = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!paint)
        {
            paint = new Material(shader) { name = "YFShell", enableInstancing = true };
            AssetDatabase.CreateAsset(paint, matPath);
        }
        if (paint.shader != shader) throw new InvalidOperationException("Unexpected player material.");
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("YFBody");
            SceneManager.MoveGameObjectToScene(root, scene);
            var motor = root.AddComponent<Animator>();
            motor.applyRootMotion = false;
            motor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var body = root.AddComponent<YFPlayerBody>();
            var bones = new Transform[rig.Length];
            for (int i = 0; i < rig.Length; i++)
            {
                var bone = rig[i];
                var t = Child(bone.parent < 0 ? root.transform : bones[bone.parent], bone.name);
                t.localPosition = bone.local;
                bones[i] = t;
            }
            body.head = bones.Single(t => t.name == "Head");
            var shell = Child(root.transform, "Shell").gameObject.AddComponent<SkinnedMeshRenderer>();
            shell.sharedMesh = (Mesh)AssetDatabase.LoadMainAssetAtPath(YFMeshImporter.Model);
            shell.sharedMaterials = new[] {paint, faces[0]};
            shell.bones = bones;
            shell.rootBone = bones[0];
            shell.localBounds = new Bounds(new Vector3(.04f, 1f, .06f), new Vector3(1.8f, 2.4f, 2.8f));
            shell.quality = SkinQuality.Bone2;
            shell.shadowCastingMode = ShadowCastingMode.On;
            body.shell = shell;
            var clips = YFMotionImporter.LoadClips();
            var controller = YFControllerFactory.Build(Art + "/YFPlayer.controller", clips);
            motor.runtimeAnimatorController = controller;
            if (controller.animationClips.Distinct().Count() != 23)
                throw new InvalidDataException("Player must have 23 distinct clips.");
            PrefabUtility.SaveAsPrefabAsset(root, BodyPath, out bool ok);
            if (!ok) throw new IOException("Failed to save YFBody.");
            return $"{bones.Length} joints, {faces.Length} expressions, {clips.Count} clips, {shell.sharedMesh.vertexCount} vertices";
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    public static string InstallPlayer()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.AssetPathToGUID(PlayerPath) != PlayerGuid)
            throw new InvalidOperationException("Check project and player prefab.");
        var template = AssetDatabase.LoadAssetAtPath<GameObject>(BodyPath);
        if (!template || !template.GetComponent<YFPlayerBody>()) throw new InvalidOperationException("Build YFBody first.");
        var p = PrefabUtility.LoadPrefabContents(PlayerPath);
        try
        {
            var player = p.transform;
            var oldRig = player.Find("noname_body_rig");
            if (p.name != "player" || !p.GetComponent<PlayerMovement>() || !oldRig || !p.GetComponent<Animator>())
                throw new InvalidOperationException("Unexpected player hierarchy.");
            var model = p.GetComponentInChildren<YFPlayerBody>(true);
            if (!model)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(template, player);
                model = go.GetComponent<YFPlayerBody>();
                go.transform.SetAsFirstSibling();
            }
            if (model.transform.parent != player || PrefabUtility.GetCorrespondingObjectFromSource(model.gameObject) != template)
                throw new InvalidOperationException("Unexpected nested model.");
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * YFPlayerBody.PlayerScale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            foreach (var r in oldRig.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = false;
                if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            p.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.SaveAsPrefabAsset(p, PlayerPath, out bool ok);
            if (!ok) throw new IOException("Failed to save player.");
            return PlayerPath;
        }
        finally { PrefabUtility.UnloadPrefabContents(p); }
    }
}
