using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

// 表世界离线搭建。只修改当前 Metro 的实例，第三方 FBX、共用材质、角色预制件不变。
// 生成顺序见 Docs/Metro/REVIEW.md。保存场景由调用者确认。
public static partial class MetroSceneDev
{
    public static string SurfaceBuild()
    {
        var root = SurfaceRoot();
        SurfaceStairs(root.Find("Sealing"));
        SurfacePowerRoom(root);
        // 旧左箭头与正前方的楼梯相矛盾，保留原实例供回退。
        root.Find("楼梯口牌/metro_sign").gameObject.SetActive(false);
        SurfacePropsLod(root);
        SurfaceGuide(root.Find("引导者"));
        SurfaceLighting(root.gameObject.scene.GetRootGameObjects());
        SurfaceSigns(root);
        foreach (string guid in AssetDatabase.FindAssets("", new[] { SurfaceArt.TrimEnd('/') }))
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            if (asset) AssetDatabase.SaveAssetIfDirty(asset);
        }
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        return "Metro 表世界已更新，等待检查与保存";
    }

    private static T SurfaceComponent<T>(GameObject go) where T : Component
    {
        var component = go.GetComponent<T>();
        return component ? component : go.AddComponent<T>();
    }

    private static Transform SurfaceChild(Transform parent, string key)
    {
        var t = parent.Find(key);
        if (t) return t;
        t = new GameObject(key).transform;
        t.SetParent(parent, false);
        return t;
    }

    private static void SurfaceStairs(Transform seal)
    {
        // 保留 z=138..197 全宽和两翼，z=134..138 只在楼梯面上让出开口。
        // 原有远厅舱口和 L1 整块地板不动。
        var floor = seal.Find("Seal_Floor_Hall");
        float y = floor.position.y;
        floor.position = new Vector3(-11f, y, 167.5f);
        floor.localScale = new Vector3(24f, .3f, 59f);
        void Wing(string key, float left, float right)
        {
            var part = seal.Find(key);
            if (!part)
            {
                part = UnityEngine.Object.Instantiate(floor, seal, false);
                part.name = key;
            }
            part.position = new Vector3((left + right) * .5f, y, 136f);
            part.localScale = new Vector3(right - left, .3f, 4f);
        }
        Wing("Seal_Hall_West", -23f, -8.28f);
        Wing("Seal_Hall_East", -3.16f, 1f);
    }

    private static void SurfacePropsLod(Transform root)
    {
        var cache = new Dictionary<Mesh, Mesh>();
        foreach (var source in SurfaceProps(root).ToArray())
        {
            var original = source.sharedMesh;
            if (!cache.TryGetValue(original, out var low))
            {
                low = ReadSurfaceMesh("LOD_" + original.name);
                if (original.subMeshCount != low.subMeshCount ||
                    (low.bounds.size - original.bounds.size).magnitude > original.bounds.size.magnitude * .2f)
                    throw new InvalidOperationException("远景尺寸或材质不匹配 " + original.name);
                cache.Add(original, low);
            }
            var child = SurfaceChild(source.transform, "SurfaceLOD_" + original.name);
            child.gameObject.layer = source.gameObject.layer;
            var near = source.GetComponent<MeshRenderer>();
            SurfaceComponent<MeshFilter>(child.gameObject).sharedMesh = low;
            var far = SurfaceComponent<MeshRenderer>(child.gameObject);
            far.sharedMaterials = near.sharedMaterials;
            far.shadowCastingMode = ShadowCastingMode.Off;
            var group = SurfaceComponent<LODGroup>(source.gameObject);
            group.SetLODs(new[] {
                new LOD(.19f, new Renderer[]{near}),
                new LOD(0f, new Renderer[]{far})
            });
            group.RecalculateBounds();
        }
    }

    private static void SurfaceGuide(Transform parent)
    {
        // The refitted cab uses one weighted mesh. Re-batching the legacy FBX would draw both bodies.
        if (parent.Find("MetroGuide/Model/PlatformGuide")) return;
        // 按材质合并，保留原骨架与 Animator。用根骨绑定矩阵把顶点变换到同一绑定空间。
        var parts = parent.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Where(r => !r.name.StartsWith("SurfaceSkin_")).ToArray();
        foreach (var batch in parts.GroupBy(r => r.sharedMaterial))
        {
            var first = batch.First();
            var bind = first.sharedMesh.bindposes;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var indices = new List<int>();
            Bounds extent = first.localBounds;
            foreach (var r in batch)
            {
                Mesh m = r.sharedMesh;
                if (!r.bones.SequenceEqual(first.bones) || r.rootBone != first.rootBone ||
                    m.blendShapeCount != 0 || m.subMeshCount != 1 || m.boneWeights.Length != m.vertexCount)
                    throw new InvalidOperationException("需要单独保留骨架 " + r.name);
                var x = bind[0].inverse * m.bindposes[0];
                var nx = x.inverse.transpose;
                int start = verts.Count;
                verts.AddRange(m.vertices.Select(x.MultiplyPoint3x4));
                normals.AddRange(m.normals.Select(n => nx.MultiplyVector(n).normalized));
                uvs.AddRange(m.uv);
                weights.AddRange(m.boneWeights);
                indices.AddRange(m.triangles.Select(i => start + i));
                extent.Encapsulate(r.localBounds);
            }
            string key = "SurfaceSkin_" + batch.Key.name;
            var mOut = new Mesh { name = key };
            mOut.SetVertices(verts);
            mOut.SetNormals(normals);
            mOut.SetUVs(0, uvs);
            mOut.SetTriangles(indices, 0);
            mOut.bindposes = bind;
            mOut.boneWeights = weights.ToArray();
            mOut.RecalculateTangents();
            var node = SurfaceChild(first.transform, key);
            node.gameObject.layer = first.gameObject.layer;
            var target = SurfaceComponent<SkinnedMeshRenderer>(node.gameObject);
            target.sharedMesh = SaveSurfaceAsset(mOut, SurfaceArt + key + ".asset");
            target.sharedMaterial = batch.Key;
            target.bones = first.bones;
            target.rootBone = first.rootBone;
            extent.Expand(.18f);
            target.localBounds = extent;
            target.shadowCastingMode = first.shadowCastingMode;
            target.receiveShadows = first.receiveShadows;
            foreach (var original in batch)
            {
                original.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(original);
            }
        }
    }

    private static void SurfacePowerRoom(Transform root)
    {
        // 原有南侧碎墙穿过配电柜前方和平台。把下两排退到机柜之后；
        // 使用固定坐标，重复构建不累加位移。上排、北梯、支撑碎石和交互位置不变。
        var art = root.gameObject.scene.GetRootGameObjects().Single(o => o.name.StartsWith("__EA_ART__"));
        var walls = art.GetComponentsInChildren<MeshRenderer>(false);
        void SetDepth(int index, float z)
        {
            string key = "PAEA01_GroundDecor_Wall_Exodus_broken_01a_PRE (" + index + ")";
            var t = walls.Single(r => r.name == key && r.transform.position.z < 31f).transform;
            var pos = t.position;
            t.position = new Vector3(pos.x, pos.y, z);
            if (PrefabUtility.IsPartOfPrefabInstance(t))
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        SetDepth(11, 23.29f);
        SetDepth(12, 22.46f);
        SetDepth(13, 22.16f);
        SetDepth(14, 21.33f);
    }

    private static void SurfaceLighting(GameObject[] roots)
    {
        var art = roots.Single(o => o.name.StartsWith("__EA_ART__"));
        foreach (var r in art.GetComponentsInChildren<MeshRenderer>(false))
        {
            if (r.GetComponentInParent<Animator>() || r.GetComponentInParent<Animation>() ||
                r.GetComponentInParent<Rigidbody>() || r.GetComponentInParent<LODGroup>()) continue;
            var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
            if ((flags & StaticEditorFlags.BatchingStatic) != 0) continue;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags | StaticEditorFlags.BatchingStatic);
            if (PrefabUtility.IsPartOfPrefabInstance(r))
                PrefabUtility.RecordPrefabInstancePropertyModifications(r.gameObject);
        }
        // 对轨道两侧成排的补光交错保留近处阴影，避免 32 盏实时点光都要渲染六个面。
        foreach (var light in art.GetComponentsInChildren<Light>(false))
        {
            bool west = light.name == "Point Light (9)";
            if ((!west && light.name != "Point Light (10)") || light.type != LightType.Point) continue;
            float z = light.transform.position.z;
            bool junction = Mathf.Abs(z - 139f) < 3 || Mathf.Abs(z - 169f) < 3 || Mathf.Abs(z - 31f) < 3;
            bool key = junction || (Mathf.RoundToInt(z / 10f) % 2 == (west ? 0 : 1));
            light.range = west ? 36f : 22f;
            light.shadows = key ? LightShadows.Soft : LightShadows.None;
            if (key && !junction) light.shadowResolution = LightShadowResolution.Low;
            if (PrefabUtility.IsPartOfPrefabInstance(light))
                PrefabUtility.RecordPrefabInstancePropertyModifications(light);
        }
    }

    private static void SurfaceSigns(Transform root)
    {
        var kit = SurfaceChild(root, "表世界_站务导视");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(SurfaceArt + "Enamel.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard")) { name = "Enamel" };
            AssetDatabase.CreateAsset(mat, SurfaceArt + "Enamel.mat");
        }
        foreach (string stem in new[] { "MetroSurface", "MetroSurfaceLight" })
        {
            string path = SurfaceArt + stem + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ ||
                importer.maxTextureSize != 4096 || !importer.mipmapEnabled ||
                importer.filterMode != FilterMode.Trilinear ||
                importer.wrapMode != TextureWrapMode.Clamp || importer.anisoLevel != 8)
            {
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.maxTextureSize = 4096;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            mat.SetTexture(stem == "MetroSurface" ? "_MainTex" : "_EmissionMap",
                AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        }
        mat.SetFloat("_Glossiness", .11f);
        mat.SetColor("_EmissionColor", Color.white * .87f);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(mat);
        var cache = new Dictionary<string, Mesh>();
        var groups = root.GetComponentsInChildren<LightGroup>(true);
        var additions = new Dictionary<Renderer, int>();
        void Place(string key, string part, float x, float y, float z, float yaw, int group)
        {
            var t = SurfaceChild(kit, key);
            t.SetPositionAndRotation(new Vector3(x,y,z), Quaternion.Euler(0,yaw,0));
            if (!cache.TryGetValue(part, out var mesh))
            {
                mesh = ReadSurfaceMesh(part);
                cache.Add(part, mesh);
            }
            SurfaceComponent<MeshFilter>(t.gameObject).sharedMesh = mesh;
            var renderer = SurfaceComponent<MeshRenderer>(t.gameObject);
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            additions.Add(renderer, group);
            void Box(string name, Vector3 center, Vector3 size)
            {
                var child = SurfaceChild(t, name);
                var box = SurfaceComponent<BoxCollider>(child.gameObject);
                box.center = center; box.size = size;
            }
            if (part.StartsWith("Gate"))
            {
                float half = part == "GateSouth" ? 2.67f : 2.45f;
                Box("左柱", new Vector3(-half,1.35f,0), new Vector3(.41f,2.7f,.54f));
                Box("右柱", new Vector3(half,1.35f,0), new Vector3(.41f,2.7f,.54f));
            }
            if (part == "IslandRoof" || part == "StairHeader")
            {
                float xOffset = part == "IslandRoof" ? 2.67f : 1.887f;
                float zOffset = part == "IslandRoof" ? 5.82f : 0f;
                float yOffset = part == "IslandRoof" ? 1.35f : -1.94f;
                var size = new Vector3(.29f, 2.7f, .37f);
                Box("左柱", new Vector3(-xOffset, yOffset, zOffset), size);
                Box("右柱", new Vector3(xOffset, yOffset, zOffset), size);
            }
            if (part.StartsWith("Bypass"))
                Box("警示栏", new Vector3(0,.53f,0), new Vector3(2.32f,1.06f,.16f));
            if (part == "FuseBank")
                Box("机柜", new Vector3(0,1.04f,-.05f), new Vector3(1.8f,2.08f,.73f));
        }

        Place("南行_入口", "GateSouth", -47.55f,94.031f,116.5f,180,5);
        Place("安全岛_顶棚", "IslandRoof", -47.55f,94.031f,116.5f,180,5);
        Place("楼梯踏灯", "StairRun", -5.93f,104.38f,132f,0,5);
        Place("南行_远段", "GateSouth", -47.55f,94.031f,68.6f,180,4);
        Place("检修楼梯", "StairHeader", -39.10f,97.32f,HallBridgeZ,90,5);
        Place("上层检修", "GateAux", -6.66f,108.817f,146.5f,0,2);
        Place("副闸_电柜", "FuseBank", -4.17f,108.817f,153.9f,90,2);
        Place("南行_绕行", "BypassSouth", -48.87f,94.03f,53.10f,180,4);
        Place("北行_绕行", "BypassNorth", -48.87f,94.03f,47.39f,0,4);
        Place("主闸框架", "MainSupply", -45.95f,95.98f,30.18f,180,4);
        // 无阴影局部照明，和导视共用门区灯组。
        var fills = new List<Light>();
        void Fill(string name, Vector3 pos, Color color, float reach, float strength)
        {
            var t = SurfaceChild(kit, name);
            t.position = pos;
            var light = SurfaceComponent<Light>(t.gameObject);
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.range = reach;
            light.intensity = strength;
            light.color = color;
            fills.Add(light);
        }
        Fill("安全岛_顶灯", new Vector3(-47.55f,97.46f,113.8f), new Color(.74f, .93f, 1f), 7.3f, 1.45f);
        Fill("检修入口_顶灯", new Vector3(-37.8f,96.68f,HallBridgeZ), new Color(.38f, .82f, 1f), 5.8f, 1.36f);
        Fill("检修转角_顶灯", new Vector3(-5.92f,109.51f,135.9f), new Color(.38f, .75f, 1f), 6.2f, 1.55f);
        foreach (var group in groups)
        {
            var so = new SerializedObject(group);
            var list = so.FindProperty("emissiveRenderers");
            var kept = new List<Renderer>();
            for (int i=0; i<list.arraySize; ++i)
            {
                var item = list.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                if (item && !additions.ContainsKey(item)) kept.Add(item);
            }
            kept.AddRange(additions.Where(kv => group.name.StartsWith("LG" + kv.Value + "_")).Select(kv => kv.Key));
            list.arraySize = kept.Count;
            for (int i=0; i<kept.Count; ++i) list.GetArrayElementAtIndex(i).objectReferenceValue = kept[i];
            if (group.name.StartsWith("LG5_"))
            {
                var bulbs = so.FindProperty("lights");
                var current = Enumerable.Range(0, bulbs.arraySize)
                    .Select(i => bulbs.GetArrayElementAtIndex(i).objectReferenceValue as Light).ToList();
                foreach (var fill in fills)
                {
                    if (current.Contains(fill)) continue;
                    int index = bulbs.arraySize++;
                    bulbs.GetArrayElementAtIndex(index).objectReferenceValue = fill;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
