using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>只重映射 XR17 的 FBX 材质，保留原网格、关节轴心和动画设置。</summary>
public static class XR17Materials
{
    const string Root = "Assets/Art/Props/FieldRepair";
    const string Model = Root + "/XR17_Service.fbx";
    const string Folder = Root + "/XR17Materials";

    // BlenderSource/RepairKit/xr17_parts.json 的 mats，底色为 sRGB。
    static readonly (string name, string hex, float metal, float rough, float emission)[] Finishes =
    {
        ("XR_Gunmetal",   "#445366", .88f, .316f, 0f),
        ("XR_Oxide",      "#28313e", .73f, .310f, 0f),
        ("XR_BlackPrint", "#10171d", .14f, .460f, 0f),
        ("XR_Rubber",     "#151d26", .05f, .570f, 0f),
        ("XR_Titanium",   "#92a1ac", .91f, .290f, 0f),
        ("XR_Nickel",     "#c9d1d2", .94f, .224f, 0f),
        ("XR_Copper",     "#b76536", .91f, .240f, 0f),
        ("XR_Alloy",      "#cf9b56", .88f, .281f, 0f),
        ("XR_Ceramic",    "#ccd1c6", .43f, .330f, 0f),
        ("XR_WarmGrey",   "#7e898c", .57f, .380f, 0f),
        ("XR_Stamp",      "#e3e6d7", .04f, .490f, 0f),
        ("XR_Rescue",     "#e55419", .43f, .296f, 0f),
        ("XR_Enamel",     "#145455", .46f, .350f, 0f),
        ("XR_Monitor",    "#3ce8ef", .12f, .210f, 3.10f),
        ("XR_Locator",    "#ffa242", .16f, .230f, 2.75f)
    };

    [MenuItem("FYP/维修组件/XR17 重建材质并验证")]
    static void ApplyFromMenu() => Debug.Log(Apply());

    public static string Apply()
    {
        var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
        var shader = Shader.Find("Standard");
        if (!importer || !shader)
            throw new InvalidOperationException("缺少 XR17_Service.fbx 或 Standard 着色器");

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder(Root, "XR17Materials");

        var previous = importer.GetExternalObjectMap();
        bool changed = false;
        foreach (var f in Finishes)
        {
            string path = Folder + "/" + f.name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = f.name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            if (!ColorUtility.TryParseHtmlString(f.hex, out var color))
                throw new InvalidOperationException(f.name + " 底色格式错误");
            mat.color = color;
            mat.SetFloat("_Metallic", f.metal);
            mat.SetFloat("_Glossiness", 1f - f.rough);
            var light = color.linear * f.emission;
            light.a = 1f;
            mat.SetColor("_EmissionColor", light);
            mat.globalIlluminationFlags = f.emission > 0f
                ? MaterialGlobalIlluminationFlags.None : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            // Standard 的自发光关键字必须在所有颜色赋值后设置。
            if (f.emission > 0f) mat.EnableKeyword("_EMISSION");
            else mat.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);

            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), f.name);
            if (previous.TryGetValue(id, out var current) && current == mat) continue;
            importer.AddRemap(id, mat);
            changed = true;
        }
        if (changed) importer.SaveAndReimport();
        return Verify();
    }

    static string Verify()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        if (!asset) throw new InvalidOperationException("无法加载 XR17 模型");
        var parts = asset.GetComponentsInChildren<Renderer>(true);
        var materials = new HashSet<Material>(parts.SelectMany(p => p.sharedMaterials));
        var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
        if (parts.Length != 27 || materials.Count != Finishes.Length || clips.Length != 1 ||
            Mathf.Abs(clips[0].length - 175f / 24f) > .001f)
            throw new InvalidOperationException($"XR17 导入异常，{parts.Length} 件 / {materials.Count} 种材质 / {clips.Length} 段动画");

        foreach (var f in Finishes)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/" + f.name + ".mat");
            if (!mat || !materials.Contains(mat) || mat.shader.name != "Standard" ||
                mat.shaderKeywords.Contains("_EMISSION") != (f.emission > 0f))
                throw new InvalidOperationException(f.name + " 的外部材质或发光关键字校验失败");
        }
        return $"XR17 验证通过，{parts.Length} 个部件 / {materials.Count} 种 Standard 材质 / " +
               $"2 种自发光 / {clips[0].name} {clips[0].length:F6} 秒" + ServiceTake(asset, parts, clips[0]);
    }


    // Preserve the FBX take. This optional clip only switches the monitor slot on each part.
    static string ServiceTake(GameObject asset, Renderer[] parts, AnimationClip imported)
    {
        string lampPath = Folder + "/XR_Monitor";
        var lit = AssetDatabase.LoadAssetAtPath<Material>(lampPath + ".mat");
        Material Lamp(string name, float intensity)
        {
            string path = lampPath + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) AssetDatabase.CreateAsset(m = new Material(lit), path);
            m.CopyPropertiesFromMaterial(lit);
            m.SetColor("_EmissionColor", lit.color.linear * intensity);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssetIfDirty(m);
            return m;
        }
        var idle = Lamp("_Idle", .16f);
        var pulse = Lamp("_Start", 7f);
        string takePath = Root + "/XR17_Sequence.anim";
        var take = AssetDatabase.LoadAssetAtPath<AnimationClip>(takePath);
        if (!take) AssetDatabase.CreateAsset(take = new AnimationClip(), takePath);
        EditorUtility.CopySerialized(imported, take);
        take.name = "XR17_Sequence";
        take.hideFlags = HideFlags.None;
        ObjectReferenceKeyframe Key(int frame, Material m) =>
            new ObjectReferenceKeyframe { time = (frame - 1) / 24f, value = m };
        int tracks = 0;
        foreach (var r in parts)
        {
            int slot = Array.IndexOf(r.sharedMaterials, lit);
            if (slot < 0) continue;
            string path = AnimationUtility.CalculateTransformPath(r.transform, asset.transform);
            int n = int.Parse(r.name.Substring(0, 2));
            int bank = n <= 5 ? 0 : n <= 8 ? 1 : n <= 10 ? 2 : 3;
            int onset = 156 + bank * 4;
            var binding = EditorCurveBinding.PPtrCurve(path, typeof(MeshRenderer), $"m_Materials.Array.data[{slot}]");
            AnimationUtility.SetObjectReferenceCurve(take, binding, new[] {
                Key(1, lit), Key(16 - bank * 2, idle), Key(onset, pulse), Key(onset + 5, lit)
            });
            tracks++;
        }
        EditorUtility.SetDirty(take);
        AssetDatabase.SaveAssetIfDirty(take);
        if (tracks == 0 || AnimationUtility.GetObjectReferenceCurveBindings(take).Length != tracks ||
            AnimationUtility.GetCurveBindings(take).Length != AnimationUtility.GetCurveBindings(imported).Length)
            throw new InvalidOperationException("XR17 机械动作或分组灯光曲线不完整。");
        return $"，另存通电序列，{tracks} 条灯光轨道";
    }
}
