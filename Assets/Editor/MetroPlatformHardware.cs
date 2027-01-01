using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Apply the platform hardware over the authored Metro scene. No menu or runtime imports.</summary>
public static partial class MetroPlatformHardware
{
    const string Source = "Library/MetroRetrofit/";
    const string Art = "Assets/Art/Props/MetroHardware/";
    const string GuideMesh = "PlatformGuide";
    const string GuidePrefix = "Cab_";

    // Rigid weighting lets the existing Idle/Talk clips move all 25 manufactured
    // pieces without 25 materials, extra tracks, or a second skeleton.
    static void RefitGuide(Transform guide, Material finish)
    {
        var model = guide.Find("Model");
        var joints = model.Find("MetroGuide_Rig").GetComponentsInChildren<Transform>()
            .ToDictionary(t => t.name);
        var bones = new List<Transform>();
        var bind = new List<Matrix4x4>();
        var weights = new List<BoneWeight>();
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var colours = new List<Color32>();
        var triangles = new List<int>();
        foreach (var path in Directory.GetFiles(Source, GuidePrefix + "*.bin").OrderBy(p => p, StringComparer.Ordinal))
        {
            string name = Path.GetFileNameWithoutExtension(path).Substring(GuidePrefix.Length);
            var joint = joints[name];
            var mesh = MetroHardwareImporter.LoadMesh(path, name, true);
            try
            {
                int offset = points.Count;
                var weight = new BoneWeight { boneIndex0 = bones.Count, weight0 = 1 };
                weights.AddRange(Enumerable.Repeat(weight, mesh.vertexCount));
                bones.Add(joint);
                bind.Add(joint.worldToLocalMatrix * model.localToWorldMatrix);
                points.AddRange(mesh.vertices);
                normals.AddRange(mesh.normals);
                colours.AddRange(mesh.colors32);
                triangles.AddRange(mesh.triangles.Select(index => index + offset));
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }
        if (bones.Count != 25) throw new InvalidDataException("Expected 25 attendant sections");
        var combined = MetroHardwareImporter.Target(GuideMesh, points.Count);
        combined.SetVertices(points);
        combined.SetNormals(normals);
        combined.SetColors(colours);
        combined.SetTriangles(triangles, 0);
        combined.bindposes = bind.ToArray();
        combined.boneWeights = weights.ToArray();
        AssetDatabase.SaveAssetIfDirty(combined);

        var host = Child(model, GuideMesh);
        foreach (var legacy in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (legacy.transform != host && legacy.enabled) Hide(legacy);
        var skin = Ensure<SkinnedMeshRenderer>(host);
        skin.sharedMesh = combined;
        skin.sharedMaterial = finish;
        skin.bones = bones.ToArray();
        skin.rootBone = joints["Root"];
        var bounds = combined.bounds;
        bounds.Expand(.18f);
        skin.localBounds = bounds;
        skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        skin.receiveShadows = false;
        var lamp = guide.Find("LanternLight");
        lamp.localPosition = new Vector3(-.42f, .79f, .27f);
        Record(lamp);
    }

    static void Record(UnityEngine.Object obj)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(obj))
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }

    static T Ensure<T>(Transform target) where T : Component =>
        target.TryGetComponent<T>(out var existing) ? existing : target.gameObject.AddComponent<T>();

    static Transform Child(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child) return child;
        child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.gameObject.layer = parent.gameObject.layer;
        return child;
    }

    static void Hide(Renderer renderer)
    {
        renderer.enabled = false;
        Record(renderer);
    }

    // The original wall damage atlas contains alpha, but its shared Standard
    // material is opaque and reflects a magenta rectangle across the tracks.
    // Restrict the cutout copy to Metro. Never edit the source package.
    static void RefitWallDecals(Scene scene)
    {
        var source = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Art/Worlds/Metro/Materials/PixelArt - EA01 Metro Alpha.mat");
        if (!source) throw new InvalidDataException("Metro Alpha");
        const string path = Art + "WallDamage.mat";
        var cutout = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!cutout)
        {
            cutout = new Material(source) { name = "WallDamage" };
            AssetDatabase.CreateAsset(cutout, path);
        }
        cutout.SetFloat("_Mode", 1);
        cutout.SetOverrideTag("RenderType", "TransparentCutout");
        cutout.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        cutout.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        cutout.SetInt("_ZWrite", 1);
        cutout.SetFloat("_Glossiness", .06f);
        cutout.SetFloat("_Metallic", 0);
        cutout.SetFloat("_SpecularHighlights", 0);
        cutout.SetFloat("_GlossyReflections", 0);
        cutout.color = new Color(.235f, .255f, .26f, 1f);
        cutout.DisableKeyword("_ALPHABLEND_ON");
        cutout.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        cutout.EnableKeyword("_ALPHATEST_ON");
        cutout.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        cutout.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
        cutout.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        EditorUtility.SetDirty(cutout);
        AssetDatabase.SaveAssetIfDirty(cutout);
        foreach (var go in scene.GetRootGameObjects())
        foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.sharedMaterial != source) continue;
            renderer.sharedMaterial = cutout;
            Record(renderer);
        }
    }

    public static string Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/Metro.unity"
            || scene.isDirty || SceneManager.sceneCount != 1)
            throw new InvalidOperationException("请只打开已保存的 Metro。");
        var root = scene.GetRootGameObjects().Single(o => o.name == "MetroGameplay").transform;
        var finish = PlatformFinish();
        var assets = new Dictionary<string, Mesh>();

        Mesh Load(string key)
        {
            if (assets.TryGetValue(key, out var found)) return found;
            var mesh = MetroHardwareImporter.LoadMesh(Source + key + ".bin", key);
            AssetDatabase.SaveAssetIfDirty(mesh);
            assets.Add(key, mesh);
            return mesh;
        }

        void Bind(Transform t, string key, bool keepMaterial = false)
        {
            var f = Ensure<MeshFilter>(t);
            f.sharedMesh = Load(key);
            Record(f);
            var r = Ensure<MeshRenderer>(t);
            if (!keepMaterial) r.sharedMaterials = new[] { finish };
            r.enabled = true;
            Record(r);
        }

        void Replace(string path, string key, params string[] keep)
        {
            var parent = root.Find(path);
            if (!parent) throw new InvalidOperationException(path);
            var target = Child(parent, key);
            foreach (Transform child in parent)
            {
                if (child == target || keep.Contains(child.name)) continue;
                if (child.TryGetComponent<Renderer>(out var r)) Hide(r);
            }
            Bind(target, key);
        }

        RefitGuide(root.Find("引导者/MetroGuide"), finish);
        const string arcade = "街机/MC_街机模型";
        const string signal = "MetroArcade_Body_MC_LampCyan";
        Replace(arcade, "ArcadeCabinet", "MetroArcade_Screen_MC_ArcadeScreen",
            "MetroArcade_Body_MC_ArcadeMarquee", signal);
        Bind(root.Find(arcade + "/" + signal), "ArcadeSignal", true);

        foreach (var name in new[] { "南口", "北口" })
        {
            string path = "站钟/站钟_" + name;
            Replace(path, "StationClockCase", "MetroStationClock_Body_MC_Clock");
            Replace(path + "/HourHand", "StationClockHour");
            Replace(path + "/MinuteHand", "StationClockMinute");
            root.Find(path).GetComponent<MetroStationClock>().StopHands();
        }

        const string room = "配电室/";
        Replace(room + "MC_配电柜模型", "PowerCabinet");
        Replace(room + "MC_主电闸模型", "PowerMain");
        Replace(room + "电闸/闸刀", "PowerHandle");
        Replace(room + "上层副闸/副闸_拉杆", "PowerHandle");
        Replace(room + "上层副闸/MC_副闸模型", "PowerAux", "MetroSubBreaker_Led_MC_LampAmber");
        foreach (string wire in new[] { "红线", "黄线", "蓝线" })
            Replace(room + "线_" + wire + "/MC_接线端子模型", "PowerTerminal",
                "MetroCableTerminal_Body_MC_Cable", "MetroCableTerminal_WireLed_MC_LampAmber");
        foreach (string side in new[] { "北段", "中段" })
        {
            string path = "信号继电柱/信号柱_" + side;
            root.Find(path + "/MC_继电柱体").gameObject.SetActive(false);
            Replace(path, "PowerRelay", "频闪灯头", "PowerRelaySignal");
            var relay = root.Find(path);
            var indicator = Child(relay, "PowerRelaySignal");
            indicator.localPosition = new Vector3(0, 1.12f, .259f);
            var led = Ensure<MeshRenderer>(indicator);
            led.sharedMaterial = relay.Find("频闪灯头").GetComponent<MeshRenderer>().sharedMaterial;
            Bind(indicator, "PowerRelaySignal", true);
            var settings = new SerializedObject(relay.GetComponent<MetroSignalRelay>());
            settings.FindProperty("ledRenderer").objectReferenceValue = led;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        const string charger = "Items/充电桩_Metro/MC_充电桩模型";
        Replace(charger, "Charger", "MetroChargeStation_StatusScreen_MC_Screen");
        // The cabinet and the live battery display share this floor datum.
        root.Find(charger).localPosition = new Vector3(0, -.189f, 0);
        Replace("Items/Specimen_软盘1/MC_软盘模型", "DiskBackup");
        Replace("Items/Specimen_软盘2/MC_软盘模型", "DiskLog");
        // Allow for the 15 mm offset on the original disk child.
        root.Find("Items/Specimen_软盘2").position = new Vector3(-42.1f, 95.147f, 178.4f);
        foreach (var position in new[] { "隧道中段", "上层L2" })
            Replace("相位残迹/相位残迹_" + position + "/相位干扰核心/MC_相位核心模型", "DiskPhase");

        var tester = scene.GetRootGameObjects().Single(o => o.name == "道具_万用表").transform;
        // HeldItem restores renderer.enabled on drop. Turn off only the legacy mesh nodes.
        foreach (Transform t in tester)
        {
            if (!t.GetComponent<Renderer>()) continue;
            t.gameObject.SetActive(false);
            Record(t.gameObject);
        }
        Bind(tester, "Tester");
        Replace("Items/Specimen_复读磁带", "TapeRecorder");
        Bind(root.Find("道具台面/箱子_复读磁带垫"), "TapeCase");
        // Keep the animation / interaction component and its collision shape
        // on the original pickup. Only visual children participate in LOD.
        void Lod(Transform parent, Transform near, Transform far, string key)
        {
            Bind(near, key);
            Bind(far, key + "Far");
            var group = Ensure<LODGroup>(parent);
            var low = far.GetComponent<MeshRenderer>();
            low.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            group.SetLODs(new[] {
                new LOD(.19f, new Renderer[]{near.GetComponent<MeshRenderer>()}),
                new LOD(0f, new Renderer[]{low})
            });
            group.RecalculateBounds();
            Record(group);
        }

        void Refit(string path, string original, string key)
        {
            var mount = root.Find("废料/废料_" + path);
            Lod(mount, mount, mount.Find("SurfaceLOD_" + original), key);
        }
        Refit("收音机_车厢内", "boombox", "ScrapRadio");
        Refit("灭火器_上层西", "korean_fire_extinguisher_01", "ScrapExtinguisher");
        Refit("防毒面具_隧道B", "old_gas_mask", "ScrapMask");
        Refit("喇叭_上层东", "Megaphone_01", "ScrapHorn");
        // The visible crate lid is 25 mm above the collision box.
        root.Find("废料/废料_收音机_车厢内").position = new Vector3(-40.9f, 94.958f, 176.8f);

        void ReplaceAssembly(string path, string key)
        {
            var mount = root.Find("废料/废料_" + path);
            foreach (Transform t in mount)
                if (t.name != key && t.name != key + "Far") t.gameObject.SetActive(false);
            Lod(mount, Child(mount, key), Child(mount, key + "Far"), key);
        }
        ReplaceAssembly("探头_上层L2西北", "ScrapCamera");
        ReplaceAssembly("挂钟_隧道A", "ScrapClock");

        const string reveal = "复明显形/";
        Replace(reveal + "废料_信号灯核心_站厅", "SalvageCore");
        Replace(reveal + "废料_绝缘子_隧道B", "SalvageFuse");

        void SetHeight(Transform target, float height)
        {
            Vector3 p = target.parent.position;
            target.position = new Vector3(p.x, height, p.z);
        }

        void Archive(string path, float surface, bool upright)
        {
            var mount = root.Find(path);
            Hide(mount.GetComponent<MeshRenderer>());
            // Existing props have a near renderer on the root, the last-train
            // log only has a single renderer. Leave both interaction roots intact.
            var old = mount.Find("SurfaceLOD_clipboard");
            if (old) old.gameObject.SetActive(false);
            var board = Child(mount, "DutyBoard");
            var distant = Child(mount, "DutyBoardFar");
            foreach (var t in new[] { board, distant })
            {
                SetHeight(t, surface + (upright ? .176f : .04f));
                t.localRotation = Quaternion.Euler(upright ? 14f : 0f, 0f, 0f);
            }
            Lod(mount, board, distant, path == "残档/残档_值班记录" ? "DutyLedger" : "DutyBoard");
            if (!upright) return;
            var stand = Child(mount, "DutyStand");
            SetHeight(stand, surface + .03f);
            Bind(stand, "DutyStand");
        }

        // Keep both loose sheets clear of the sloping track crossings.
        root.Find("残档/残档_末班残页").position = new Vector3(-55.34f, 94.0409f, 160);
        Archive("残档/残档_值班记录", 94.814f, false);
        Archive("残档/残档_配电纸条", 95.98f, false);
        Archive("残档/残档_夜班须知", 94.814f, true);
        // Reuse the original powered pickup roots so their reveal and collection
        // state follow them onto the new workbench on the west service path.
        Place(root.Find(reveal + "废料_绝缘子_隧道B"), new Vector3(-56.992f, 94.84f, 49.95f), Quaternion.Euler(0, 90, 0));
        Place(root.Find(reveal + "残档_末班记录"), new Vector3(-57.02f, 94.871f, 50.70f), Quaternion.Euler(0, 270, 0));
        Archive(reveal + "残档_末班记录", 94.841f, true);
        foreach (string path in new[] { "残档/残档_末班残页", reveal + "残档_站钟" })
        {
            Replace(path, "DutyLeaves");
            SetHeight(root.Find(path + "/DutyLeaves"), 94.033f);
        }

        InstallMap(scene, root, Bind);
        RefitWallDecals(scene);
        ExportLayout(scene, assets);
        EditorSceneManager.MarkSceneDirty(scene);
        return $"Metro · {assets.Count} 个静态网格与 1 个蒙皮网格已装配，检查后保存。";
    }
}
