using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 修复玩家角色 noname 材质：替换原先误挂的 glTF/PbrMetallicRoughness（无正常法线绑定、低粗糙度镜面发黑），
/// 改为符合设定卡「半哑光、全新干净、冷青镜头」的 Standard 材质，绑定无损外部 PNG 与镜头/关节自发光。
/// 同时写入 player.prefab、场景内 player 实例与 noname_autorig.fbx 材质重映射，并输出四视角验证截图。
/// </summary>
public static class NonameMaterialFix
{
    private const string TexDir = "Assets/Art/Characters/noname/Textures/";
    private const string MatPath = "Assets/Art/Characters/noname/Noname_Body_Standard.mat";
    private const string PrefabPath = "Assets/Prefab/player.prefab";
    private const string FbxPath = "Assets/Art/Characters/noname/noname_autorig.fbx";

    [MenuItem("FYP/Fix Player Material (Noname)")]
    public static string Fix()
    {
        AssetDatabase.DeleteAsset("Assets/Art/Characters/noname/Textures/_tmp_bc.jpg");
        ConfigureTex(TexDir + "Noname_BaseColor.png", false);
        ConfigureTex(TexDir + "Noname_Normal.png", true);
        ConfigureTex(TexDir + "Noname_Emission.png", false);
        ConfigureTex(TexDir + "Noname_MetallicSmoothness.png", false);

        var bc = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Noname_BaseColor.png");
        var nm = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Noname_Normal.png");
        var em = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Noname_Emission.png");
        var ms = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Noname_MetallicSmoothness.png");
        var std = Shader.Find("Standard");
        if (bc == null || nm == null || em == null || ms == null || std == null)
            return "FAIL: missing noname textures or Standard shader";

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(std);
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        mat.shader = std;
        mat.SetTexture("_MainTex", bc);
        mat.SetColor("_Color", Color.white);
        mat.SetTexture("_BumpMap", nm);
        mat.SetFloat("_BumpScale", 1.0f);
        mat.EnableKeyword("_NORMALMAP");
        // Cleaned semi-matte metallic/smoothness map (smoothed + remapped: armor matte, joints slightly glossier)
        mat.SetTexture("_MetallicGlossMap", ms);
        mat.EnableKeyword("_METALLICGLOSSMAP");
        mat.SetFloat("_GlossMapScale", 1.0f);
        mat.SetFloat("_Metallic", 0.15f);
        mat.SetFloat("_Glossiness", 0.45f);

        // Emission last (AGENTS.md §7: Standard SetColor after keyword strips _EMISSION on save)
        mat.SetTexture("_EmissionMap", em);
        mat.SetColor("_EmissionColor", new Color(1.7f, 1.8f, 1.9f, 1f));
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        mat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);

        // Remap FBX embedded material to this Standard material
        try
        {
            var mi = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (mi != null)
            {
                foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath).GetComponentsInChildren<Renderer>())
                {
                    foreach (var om in r.sharedMaterials)
                    {
                        if (om == null) continue;
                        var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), om.name);
                        mi.AddRemap(id, mat);
                    }
                }
                // Hard-surface mecha: recalculate normals with crisp crease split at 35 deg (fixes soft/blobby facets)
                mi.importNormals = ModelImporterNormals.Calculate;
                mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                var nso = new SerializedObject(mi);
                var saProp = nso.FindProperty("normalSmoothAngle");
                if (saProp != null) { saProp.floatValue = 35f; nso.ApplyModifiedPropertiesWithoutUndo(); }
                mi.SaveAndReimport();
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("FBX remap skipped: " + ex.Message);
        }

        // Update prefab asset via LoadPrefabContents / SaveAsPrefabAsset
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        int replacedCount = 0;
        foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.GetComponentInParent<YFPlayerBody>(true)) continue;
            var arr = smr.sharedMaterials;
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            smr.sharedMaterials = arr;
            replacedCount++;
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);

        // Update active scene player instance too (in case material override exists on instance)
        int sceneUpdated = 0;
        var scenePlayer = GameObject.Find("player");
        if (scenePlayer != null)
        {
            foreach (var smr in scenePlayer.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.GetComponentInParent<YFPlayerBody>(true)) continue;
                var arr = smr.sharedMaterials;
                for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                smr.sharedMaterials = arr;
                sceneUpdated++;
            }
            var sc = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
        }

        AssetDatabase.SaveAssets();
        // Verify keyword persisted after save
        mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        bool emissionOn = mat.IsKeywordEnabled("_EMISSION");

        // Render verification shots of updated prefab in Idle pose
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.transform.position = new Vector3(0f, 80f, 0f);
        inst.transform.rotation = Quaternion.identity;
        var ac = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Animators/PlayerAnimator.controller");
        AnimationClip idle = null;
        foreach (var st in ac.layers[0].stateMachine.states)
            if (st.state.name == "Idle" && st.state.motion is AnimationClip c) { idle = c; break; }
        if (idle != null) idle.SampleAnimation(inst, 0.5f);

        // Ensure renderer uses the saved material in the temp instance too
        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.GetComponentInParent<YFPlayerBody>(true)) continue;
            var arr = smr.sharedMaterials;
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            smr.sharedMaterials = arr;
        }

        string s1 = RenderView(inst, new Vector3(0f, 0.05f, 3.2f), "player_after_front.png");
        string s2 = RenderView(inst, new Vector3(2.3f, 0.35f, 2.3f), "player_after_iso.png");
        string s3 = RenderView(inst, new Vector3(0f, 0.05f, -3.2f), "player_after_back.png");
        Object.DestroyImmediate(inst);

        return $"OK: replaced {replacedCount} prefab SMRs, scene {sceneUpdated} SMRs, emissionKeywordOn={emissionOn}, shots={s1},{s2},{s3}";
    }

    private static void ConfigureTex(string path, bool normal)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        if (normal || path.Contains("MetallicSmoothness")) ti.sRGBTexture = false;
        ti.alphaIsTransparency = false;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.SaveAndReimport();
    }

    private static string RenderView(GameObject inst, Vector3 offset, string fileName)
    {
        var camGo = new GameObject("TMP_NonameCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.78f, 0.80f, 0.83f, 1f);
        cam.fieldOfView = 34f;
        cam.nearClipPlane = 0.05f;

        var lights = new GameObject[3];
        for (int i = 0; i < 3; i++)
        {
            lights[i] = new GameObject("TMP_NonameLight" + i);
            var l = lights[i].AddComponent<Light>();
            if (i == 0)
            {
                l.type = LightType.Directional; l.intensity = 1.35f;
                l.color = new Color(1f, 0.98f, 0.95f);
                lights[i].transform.rotation = Quaternion.Euler(32f, -28f, 0f);
            }
            else if (i == 1)
            {
                l.type = LightType.Directional; l.intensity = 0.75f;
                l.color = new Color(0.86f, 0.94f, 1f);
                lights[i].transform.rotation = Quaternion.Euler(24f, 150f, 0f);
            }
            else
            {
                l.type = LightType.Point; l.range = 10f; l.intensity = 1.2f;
                Vector3 c = inst.transform.position + Vector3.up * 1.2f + offset;
                lights[i].transform.position = c;
            }
        }

        Vector3 target = inst.transform.position + Vector3.up * 0.95f;
        camGo.transform.position = target + offset;
        camGo.transform.rotation = Quaternion.LookRotation(target - camGo.transform.position, Vector3.up);

        var rt = new RenderTexture(900, 1100, 24) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        string full = Path.GetFullPath("Screenshots/" + fileName);
        File.WriteAllBytes(full, tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        foreach (var g in lights) Object.DestroyImmediate(g);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        return full;
    }
}
