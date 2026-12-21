using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

/// <summary>
/// Metro 异世界开发工具（分部 4/4）：阶段 8 —— 用 Blender 自制模型（Assets/Art/Props/MetroCustom/*.glb）
/// 替换场景里的灰盒占位，脚本宿主与碰撞体原地保留。
/// 模型材质与场景同源：直接采样 PixelDrift Metro 像素图集（metro_materials.json 由 Blender 端导出）。
/// </summary>
public static partial class MetroSceneDev
{
    private const string ModelDir = "Assets/Art/Props/MetroCustom";
    private const string MatDir = "Assets/Material/MetroCustom";
    private const string AtlasPath = "Assets/Art/Worlds/Metro/Textures/PixelArt---EA01-Metro_Diff_clean.png";

    [Serializable]
    private class McMat
    {
        public string name, color, emit, atlas, mode;
        public float metallic, roughness, strength;
        public int[] tile;
    }

    [Serializable]
    private class McMatList { public McMat[] items; }

    private static readonly Dictionary<string, Material> mcMatCache = new Dictionary<string, Material>();

    // =====================================================================
    // 材质：读 metro_materials.json → Assets/Material/MetroCustom/*.mat
    // =====================================================================

    private static Color ParseHex(string hex)
    {
        Color c;
        if (string.IsNullOrEmpty(hex) || !ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out c)) c = Color.white;
        return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
    }

    private static Material McMaterial(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        Material m;
        if (mcMatCache.TryGetValue(name, out m)) return m;
        m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
        if (m != null) mcMatCache[name] = m;
        return m;
    }

    private static Material CreateFlatMat(string name, string hex, float metallic, float gloss)
    {
        string path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = ParseHex(hex);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", gloss);
        mat.mainTexture = null;
        mat.mainTextureScale = Vector2.one;
        mat.mainTextureOffset = Vector2.zero;
        mat.DisableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.black);
        mat.SetTexture("_EmissionMap", null);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(mat);
        mcMatCache[name] = mat;
        return mat;
    }

    /// <summary>按 Blender 端导出的 metro_materials.json 生成/刷新全部 Standard 材质（图集瓦片走 _MainTex_ST）。</summary>
    public static string Stage8_Materials()
    {
        var sb = new StringBuilder();
        if (!AssetDatabase.IsValidFolder("Assets/Material/MetroCustom")) AssetDatabase.CreateFolder("Assets/Material", "MetroCustom");
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
        if (atlas == null) return "ATLAS NOT FOUND: " + AtlasPath;
        string jsonPath = ModelDir + "/metro_materials.json";
        var text = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
        if (text == null) return "JSON NOT FOUND: " + jsonPath;
        var list = JsonUtility.FromJson<McMatList>("{\"items\":" + text.text + "}");
        if (list == null || list.items == null) return "JSON PARSE FAILED";
        int n = 0;
        foreach (var m in list.items)
        {
            if (m == null || string.IsNullOrEmpty(m.name)) continue;
            string path = MatDir + "/" + m.name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = ParseHex(m.color);
            mat.SetFloat("_Metallic", m.metallic);
            mat.SetFloat("_Glossiness", 1f - m.roughness);
            bool tiled = !string.IsNullOrEmpty(m.atlas) && m.tile != null && m.tile.Length == 4;
            if (tiled)
            {
                // 与 Blender 端 Mat.st() 同式：瓦片矩形内缩半个纹素，避免 Point 采样在瓦片边缘串到邻块
                float su = (m.tile[2] - 1) / 2048f, sv = (m.tile[3] - 1) / 2048f;
                float ou = (m.tile[0] + 0.5f) / 2048f, ov = 1f - (m.tile[1] + m.tile[3] - 0.5f) / 2048f;
                mat.mainTexture = atlas;
                mat.mainTextureScale = new Vector2(su, sv);
                mat.mainTextureOffset = new Vector2(ou, ov);
            }
            else
            {
                mat.mainTexture = null;
                mat.mainTextureScale = Vector2.one;
                mat.mainTextureOffset = Vector2.zero;
            }
            bool emissive = !string.IsNullOrEmpty(m.emit);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                Color ec = m.emit == "tex" ? Color.white * Mathf.Max(0.05f, m.strength) : ParseHex(m.emit) * Mathf.Max(0.05f, m.strength);
                mat.SetColor("_EmissionColor", ec);
                if (m.emit == "tex")
                {
                    mat.SetTexture("_EmissionMap", atlas);
                    mat.SetTextureScale("_EmissionMap", mat.mainTextureScale);
                    mat.SetTextureOffset("_EmissionMap", mat.mainTextureOffset);
                }
                else mat.SetTexture("_EmissionMap", null);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                mat.renderQueue = (int)RenderQueue.Geometry;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.SetTexture("_EmissionMap", null);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                mat.renderQueue = (int)RenderQueue.Geometry;
            }
            EditorUtility.SetDirty(mat);
            n++;
        }
        // 三色线缆的实例变体（同一个 GLB，按线色换材质）
        CreateFlatMat("MC_CableRed", "B3261E", 0.05f, 0.4f);
        CreateFlatMat("MC_CableYellow", "D6A412", 0.05f, 0.4f);
        CreateFlatMat("MC_CableBlue", "1F4FA8", 0.05f, 0.4f);
        // 走查 2026-12-20 第 11 条：三色线在手电下分不出颜色——给线缆一点同色自发光
        FixWireCableEmission();
        AssetDatabase.SaveAssets();
        sb.AppendLine("materials synced: " + n + " -> " + MatDir);
        return sb.ToString();
    }

    /// <summary>三色线缆同色自发光（走查 2026-12-20 第 11 条）。关键字放最后开：Standard 材质 SetColor 后存盘会剥掉 _EMISSION（AGENTS.md §7 #21）。</summary>
    public static string FixWireCableEmission()
    {
        var sb = new StringBuilder();
        foreach (var name in new[] { "MC_CableRed", "MC_CableYellow", "MC_CableBlue" })
        {
            var mat = McMaterial(name);
            if (mat == null) { sb.Append(name + "=MISSING "); continue; }
            mat.SetColor("_EmissionColor", mat.color * 0.55f);
            if (Array.IndexOf(mat.shaderKeywords, "_EMISSION") < 0) mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            sb.Append(name + "=" + mat.GetColor("_EmissionColor").ToString("F2") + " ");
        }
        AssetDatabase.SaveAssets();
        return sb.ToString().Trim();
    }

    // =====================================================================
    // 模型实例化工具
    // =====================================================================

    /// <summary>实例化 GLB 资产，解包成普通层级，并把 glTFast 生成的材质换成我们的图集 Standard 材质。</summary>
    private static GameObject InstantiateModel(string file, Transform parent, Vector3 worldPos, Quaternion worldRot)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/" + file);
        if (src == null) return null;
        var inst = PrefabUtility.InstantiatePrefab(src) as GameObject;
        if (inst == null) inst = UnityEngine.Object.Instantiate(src);
        if (PrefabUtility.IsPartOfPrefabInstance(inst))
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        ApplyMcMaterials(inst);
        inst.transform.SetParent(parent, true);
        inst.transform.SetPositionAndRotation(worldPos, worldRot);
        return inst;
    }

    private static void ApplyMcMaterials(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var src = r.sharedMaterials;
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                dst[i] = src[i];
                var repl = src[i] != null ? McMaterial(src[i].name) : null;
                if (repl != null) dst[i] = repl;
            }
            r.sharedMaterials = dst;
        }
    }

    private static List<Transform> FindNodes(GameObject inst, string node)
    {
        var list = new List<Transform>();
        string token = "_" + node + "_";
        foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            if (t != inst.transform && t.name.Contains(token)) list.Add(t);
        return list;
    }

    /// <summary>把模型里某个独立节点（门板 / 拉杆 / 屏幕）的网格挂到场景宿主下面：顶点本来就在该节点的局部坐标里。</summary>
    private static void AttachNodeMeshes(Transform host, GameObject inst, string node, Vector3 localPos, Quaternion localRot, string childPrefix)
    {
        foreach (var t in FindNodes(inst, node))
        {
            var mf = t.GetComponent<MeshFilter>();
            var mr = t.GetComponent<MeshRenderer>();
            if (mf == null || mf.sharedMesh == null) continue;
            var go = new GameObject(childPrefix + "_" + node + "_" + mf.sharedMesh.name.Substring(mf.sharedMesh.name.LastIndexOf("MC_", StringComparison.Ordinal)));
            go.transform.SetParent(host, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mr != null ? mr.sharedMaterials : new Material[0];
            UnityEngine.Object.DestroyImmediate(t.gameObject);
        }
    }

    private static void HideRenderers(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
    }

    private static BoxCollider AddBox(string name, Transform parent, Vector3 worldCenter, Vector3 size, Quaternion rot)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(worldCenter, rot);
        var bc = go.AddComponent<BoxCollider>();
        bc.size = size;
        bc.center = Vector3.zero;
        return bc;
    }

    private static Transform Child(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        return t;
    }

    private static Renderer FindRendererBySuffix(GameObject inst, string suffix)
    {
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            if (r.name.EndsWith(suffix, StringComparison.Ordinal)) return r;
        return null;
    }
}
