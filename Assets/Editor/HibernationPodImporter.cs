using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 立式休眠舱（AI 底模清理 + 自建舱盖门）导入工具：
/// 生成 Standard 材质（舱体 PBR / 舱门喷漆金属 / 透明观察窗玻璃）、
/// 绑定 HibernationPodDoor 交互与铰链关节，保存 Prefab 并在 VerificationWing 摆放关舱/开舱实例并截图。
/// </summary>
public static class HibernationPodImporter
{
    private const string GlbPath = "Assets/Art/Props/LabCustom/hibernation_pod.glb";
    private const string TexDir = "Assets/Art/Props/LabCustom/HibernationPod/";
    private const string MatDir = "Assets/Material/LabCustom";
    private const string PrefabPath = "Assets/Prefab/HibernationPod.prefab";
    private const string ScenePath = "Assets/Scenes/VerificationWing.unity";
    private const string ShotDir = "Screenshots";

    [MenuItem("FYP/Import Hibernation Pod (Build Prefab & Place in VerificationWing)")]
    public static string BuildAndPlace()
    {
        if (!AssetDatabase.IsValidFolder(MatDir))
            AssetDatabase.CreateFolder("Assets/Material", "LabCustom");

        // Remove superseded lossy JPEG normal map so only lossless PNG is used
        AssetDatabase.DeleteAsset(TexDir + "HibernationPod_Normal.jpg");
        ConfigureTexture(TexDir + "HibernationPod_BaseColor.jpg", false, false);
        ConfigureTexture(TexDir + "HibernationPod_MetallicSmoothness.png", false, true);
        ConfigureTexture(TexDir + "HibernationPod_Normal.png", true, true);

        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "HibernationPod_BaseColor.jpg");
        var msTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "HibernationPod_MetallicSmoothness.png");
        var nTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "HibernationPod_Normal.png");
        var std = Shader.Find("Standard");
        if (baseTex == null || msTex == null || nTex == null || std == null)
            return "FAIL: missing textures or Standard shader";

        var bodyMat = GetOrCreateMat(MatDir + "/HibernationPod_Metal.mat", std);
        bodyMat.SetTexture("_MainTex", baseTex);
        bodyMat.SetTexture("_MetallicGlossMap", msTex);
        bodyMat.EnableKeyword("_METALLICGLOSSMAP");
        bodyMat.SetFloat("_GlossMapScale", 1.0f);
        bodyMat.SetTexture("_BumpMap", nTex);
        bodyMat.EnableKeyword("_NORMALMAP");
        bodyMat.SetFloat("_BumpScale", 0.65f);
        EditorUtility.SetDirty(bodyMat);

        var doorMat = GetOrCreateMat(MatDir + "/HibernationPod_DoorMetal.mat", std);
        doorMat.SetTexture("_MainTex", baseTex);
        doorMat.SetTexture("_BumpMap", nTex);
        doorMat.EnableKeyword("_NORMALMAP");
        doorMat.SetFloat("_BumpScale", 0.5f);
        doorMat.SetFloat("_Metallic", 0.38f);
        doorMat.SetFloat("_Glossiness", 0.48f);
        doorMat.SetColor("_Color", new Color(0.92f, 0.93f, 0.95f, 1f));
        EditorUtility.SetDirty(doorMat);

        var gasketMat = GetOrCreateMat(MatDir + "/HibernationPod_Gasket.mat", std);
        gasketMat.SetTexture("_MainTex", null);
        gasketMat.SetTexture("_BumpMap", null);
        gasketMat.DisableKeyword("_NORMALMAP");
        gasketMat.SetColor("_Color", new Color(0.06f, 0.065f, 0.07f, 1f));
        gasketMat.SetFloat("_Metallic", 0.05f);
        gasketMat.SetFloat("_Glossiness", 0.28f);
        EditorUtility.SetDirty(gasketMat);

        var glassMat = GetOrCreateMat(MatDir + "/HibernationPod_DoorGlass.mat", std);
        glassMat.SetOverrideTag("RenderType", "Transparent");
        glassMat.SetInt("_Mode", 3);
        glassMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        glassMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        glassMat.SetInt("_ZWrite", 0);
        glassMat.DisableKeyword("_ALPHATEST_ON");
        glassMat.EnableKeyword("_ALPHABLEND_ON");
        glassMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        glassMat.renderQueue = 3000;
        glassMat.SetTexture("_MainTex", null);
        glassMat.SetColor("_Color", new Color(0.20f, 0.55f, 0.66f, 0.16f));
        glassMat.SetFloat("_Metallic", 0.1f);
        glassMat.SetFloat("_Glossiness", 0.92f);
        EditorUtility.SetDirty(glassMat);

        var glb = AssetDatabase.LoadAssetAtPath<GameObject>(GlbPath);
        if (glb == null) return "FAIL: GLB not found at " + GlbPath;

        var tmp = (GameObject)PrefabUtility.InstantiatePrefab(glb);
        PrefabUtility.UnpackPrefabInstance(tmp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        tmp.name = "HibernationPod";

        var bodyT = tmp.transform.Find("Pod_Body");
        var hingeT = tmp.transform.Find("Pod_Canopy_Hinge");
        var canopyT = hingeT.Find("Pod_Canopy");

        bodyT.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;
        var cMr = canopyT.GetComponent<MeshRenderer>();
        var origMats = cMr.sharedMaterials;
        var newMats = new Material[Mathf.Max(3, origMats != null ? origMats.Length : 0)];
        for (int i = 0; i < newMats.Length; i++)
        {
            string mn = (origMats != null && i < origMats.Length && origMats[i] != null) ? origMats[i].name : "";
            if (mn.Contains("Glass")) newMats[i] = glassMat;
            else if (mn.Contains("Gasket")) newMats[i] = gasketMat;
            else if (i == 1 && newMats[1] == null && origMats != null && origMats.Length == 2) newMats[i] = glassMat;
            else if (i == 2) newMats[i] = gasketMat;
            else newMats[i] = doorMat;
        }
        cMr.sharedMaterials = newMats;

        Vector3 hingeLocal = hingeT.localPosition;
        Vector3 closedCenterLocal = tmp.transform.InverseTransformPoint(cMr.bounds.center);
        float bestAngle = -105f, bestZ = -999f;
        foreach (float ang in new[] { -105f, 105f })
        {
            Vector3 rotatedOffset = Quaternion.Euler(0f, ang, 0f) * (closedCenterLocal - hingeLocal);
            float newZ = (hingeLocal + rotatedOffset).z;
            if (newZ > bestZ) { bestZ = newZ; bestAngle = ang; }
        }

        var ip = new GameObject("InteractionPoint");
        ip.transform.SetParent(tmp.transform, false);
        ip.transform.localPosition = new Vector3(0f, 1.2f, 0.55f);

        var cap = tmp.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 1.15f, 0f);
        cap.radius = 0.55f;
        cap.height = 2.3f;
        cap.direction = 1;

        tmp.AddComponent<InteractionLabel>();
        var doorComp = tmp.AddComponent<HibernationPodDoor>();
        var so = new SerializedObject(doorComp);
        so.FindProperty("hinge").objectReferenceValue = hingeT;
        so.FindProperty("interactionPoint").objectReferenceValue = ip.transform;
        so.FindProperty("openAngle").floatValue = bestAngle;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(tmp, PrefabPath);
        Object.DestroyImmediate(tmp);

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath);

        foreach (var old in Object.FindObjectsOfType<HibernationPodDoor>(true))
            Object.DestroyImmediate(old.gameObject);

        Vector3 cPos = FindClearFloor(new Vector3(1.6f, 0f, 2.0f));
        Vector3 oPos = FindClearFloor(new Vector3(-1.4f, 0f, 2.1f));
        // Keep separation so both pods and their swing radius don't collide
        Vector2 flatSep = new Vector2(cPos.x - oPos.x, cPos.z - oPos.z);
        if (flatSep.magnitude < 2.4f) cPos = new Vector3(oPos.x + 2.5f, oPos.y, oPos.z);
        cPos = ProjectGroundNear(cPos);
        oPos = ProjectGroundNear(oPos);

        var closedInst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        closedInst.name = "HibernationPod_Closed";
        closedInst.transform.position = cPos;
        closedInst.transform.rotation = Quaternion.Euler(0f, -18f, 0f);

        var openInst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        openInst.name = "HibernationPod_Open";
        openInst.transform.position = oPos;
        openInst.transform.rotation = Quaternion.Euler(0f, 22f, 0f);
        openInst.transform.Find("Pod_Canopy_Hinge").localEulerAngles = new Vector3(0f, bestAngle, 0f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (!Directory.Exists(ShotDir)) Directory.CreateDirectory(ShotDir);
        string p1 = RenderPair(closedInst, openInst, false, Path.GetFullPath(ShotDir + "/hibernation_pod_unity_pair.png"));
        string p2 = RenderPair(closedInst, openInst, true, Path.GetFullPath(ShotDir + "/hibernation_pod_unity_open.png"));

        var sv = SceneView.lastActiveSceneView;
        if (sv != null)
            sv.LookAt((cPos + oPos) * 0.5f + Vector3.up * 1.1f, Quaternion.Euler(14f, 0f, 0f), 3.4f);

        AssetDatabase.SaveAssets();
        return $"OK: prefab={PrefabPath}, bestAngle={bestAngle}, closed={cPos}, open={oPos}, shots={p1}, {p2}";
    }

    [MenuItem("FYP/Render Hibernation Pod Studio Shots")]
    public static string RenderCleanStudioShots()
    {
        var closedInst = GameObject.Find("HibernationPod_Closed");
        var openInst = GameObject.Find("HibernationPod_Open");
        if (closedInst == null || openInst == null) return "FAIL: placed pods not found in active scene";

        const int tempLayer = 30;
        var allRoots = new[] { closedInst, openInst };
        var saved = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<GameObject, int>>();
        foreach (var root in allRoots)
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                saved.Add(new System.Collections.Generic.KeyValuePair<GameObject, int>(t.gameObject, t.gameObject.layer));
                t.gameObject.layer = tempLayer;
            }

        // Verify prefab serialization of private refs
        var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var pd = prefabAsset.GetComponent<HibernationPodDoor>();
        var pso = new SerializedObject(pd);
        string hingeRefName = pso.FindProperty("hinge").objectReferenceValue != null ? pso.FindProperty("hinge").objectReferenceValue.name : "NULL";
        string ipRefName = pso.FindProperty("interactionPoint").objectReferenceValue != null ? pso.FindProperty("interactionPoint").objectReferenceValue.name : "NULL";

        if (!Directory.Exists(ShotDir)) Directory.CreateDirectory(ShotDir);
        string p1, p2, p3;
        try
        {
            p1 = StudioRender(closedInst, openInst, tempLayer, false, Path.GetFullPath(ShotDir + "/hibernation_pod_unity_pair.png"));
            p2 = StudioRender(closedInst, openInst, tempLayer, true, Path.GetFullPath(ShotDir + "/hibernation_pod_unity_open.png"));
            p3 = StudioRender(closedInst, openInst, tempLayer, false, Path.GetFullPath(ShotDir + "/hibernation_pod_unity_closed_detail.png"), true);
        }
        finally
        {
            foreach (var kv in saved) if (kv.Key != null) kv.Key.layer = kv.Value;
        }
        float openAngleVal = pso.FindProperty("openAngle").floatValue;
        return $"Studio shots done. Prefab serialized refs: hinge={hingeRefName}, interactionPoint={ipRefName}, openAngle={openAngleVal}. Files: {p1} | {p2} | {p3}";
    }

    private static string StudioRender(GameObject closedInst, GameObject openInst, int layer, bool focusOpen, string outPath, bool focusClosed = false)
    {
        var camGo = new GameObject("TMP_StudioCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.15f, 1f);
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.05f;
        cam.cullingMask = 1 << layer;

        var lights = new GameObject[3];
        float[] dirs = { 0f, 0f, 0f };
        Vector3 keyPos = closedInst.transform.position + new Vector3(-2.5f, 4f, 4.5f);
        for (int i = 0; i < 3; i++)
        {
            lights[i] = new GameObject("TMP_StudioLight" + i);
            var l = lights[i].AddComponent<Light>();
            l.cullingMask = 1 << layer;
            if (i == 0)
            {
                l.type = LightType.Directional;
                l.intensity = 1.4f;
                l.color = new Color(1f, 0.96f, 0.9f);
                lights[i].transform.rotation = Quaternion.Euler(38f, -30f, 0f);
            }
            else if (i == 1)
            {
                l.type = LightType.Directional;
                l.intensity = 0.7f;
                l.color = new Color(0.78f, 0.88f, 1f);
                lights[i].transform.rotation = Quaternion.Euler(25f, 155f, 0f);
            }
            else
            {
                l.type = LightType.Point;
                l.range = 10f;
                l.intensity = 1.5f;
            }
        }

        Vector3 focus;
        Vector3 offset;
        if (focusClosed)
        {
            focus = closedInst.transform.position + Vector3.up * 1.15f;
            Vector3 fwd = closedInst.transform.forward;
            Vector3 right = closedInst.transform.right;
            offset = fwd * 3.5f - right * 1.0f + Vector3.up * 0.3f;
            lights[2].transform.position = closedInst.transform.position + fwd * 2f + Vector3.up * 1.8f;
        }
        else if (focusOpen)
        {
            focus = openInst.transform.position + Vector3.up * 1.12f;
            Vector3 fwd = openInst.transform.forward;
            Vector3 right = openInst.transform.right;
            offset = fwd * 3.3f - right * 1.25f + Vector3.up * 0.3f;
            lights[2].transform.position = openInst.transform.position + fwd * 2f + Vector3.up * 1.8f;
        }
        else
        {
            focus = (closedInst.transform.position + openInst.transform.position) * 0.5f + Vector3.up * 1.08f;
            offset = new Vector3(0.2f, 0.42f, 4.9f);
            lights[2].transform.position = focus + new Vector3(0f, 1.5f, 3.5f);
        }

        camGo.transform.position = focus + offset;
        camGo.transform.rotation = Quaternion.LookRotation(focus - camGo.transform.position, Vector3.up);

        var rt = new RenderTexture(1600, 1150, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        foreach (var g in lights) Object.DestroyImmediate(g);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        return outPath;
    }

    private static void ConfigureTexture(string path, bool isNormal, bool linearData)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        if (isNormal) ti.textureType = TextureImporterType.NormalMap;
        else ti.textureType = TextureImporterType.Default;
        ti.maxTextureSize = 4096;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        if (linearData) ti.sRGBTexture = false;
        if (!isNormal) ti.alphaIsTransparency = false;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.SaveAndReimport();
    }

    private static Material GetOrCreateMat(string path, Shader shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        return m;
    }

    private static Vector3 ProjectFloor(Vector3 p)
    {
        return ProjectGroundNear(p);
    }

    private static Vector3 ProjectGroundNear(Vector3 p)
    {
        // Cast from y = 2.0 downward so we never land on high platforms/ceilings (player is at y~0)
        RaycastHit hit;
        if (Physics.Raycast(new Vector3(p.x, 2.0f, p.z), Vector3.down, out hit, 5f))
            return hit.point;
        return new Vector3(p.x, 0f, p.z);
    }

    private static Vector3 FindClearFloor(Vector3 preferred)
    {
        Vector3 best = ProjectGroundNear(preferred);
        for (float radius = 0f; radius <= 3.5f; radius += 0.5f)
        {
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI * 2f / 12f;
                Vector3 cand = ProjectGroundNear(preferred + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                if (cand.y > 1.2f) continue; // avoid standing on tables
                // Box bottom 0.12m above floor so floor collider itself never overlaps
                var hits = Physics.OverlapBox(cand + Vector3.up * 1.15f, new Vector3(0.52f, 1.03f, 0.52f), Quaternion.identity);
                bool clear = true;
                foreach (var h in hits)
                {
                    if (h.GetComponentInParent<HibernationPodDoor>() != null) { clear = false; break; }
                    if (h.GetComponentInParent<UnityEngine.CharacterController>() != null) { clear = false; break; }
                    if (h.gameObject.name.Contains("player")) { clear = false; break; }
                    // Walls/furniture in box -> not clear
                    if (h.bounds.min.y < cand.y + 1.5f) { clear = false; break; }
                }
                if (clear) return cand;
            }
        }
        return best;
    }

    private static string RenderPair(GameObject closedInst, GameObject openInst, bool focusOpen, string outPath)
    {
        var camGo = new GameObject("TMP_PodShotCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.16f, 0.18f, 1f);
        cam.fieldOfView = 42f;
        cam.nearClipPlane = 0.05f;

        var l1Go = new GameObject("TMP_PodKeyLight");
        var l1 = l1Go.AddComponent<Light>();
        l1.type = LightType.Directional;
        l1.color = new Color(1f, 0.97f, 0.92f);
        l1.intensity = 1.35f;
        l1Go.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

        var l2Go = new GameObject("TMP_PodFillLight");
        var l2 = l2Go.AddComponent<Light>();
        l2.type = LightType.Point;
        l2.range = 9f;
        l2.intensity = 1.3f;
        Vector3 focus = focusOpen ? openInst.transform.position : (closedInst.transform.position + openInst.transform.position) * 0.5f;
        l2Go.transform.position = focus + new Vector3(-0.8f, 2.4f, 2.4f);

        if (focusOpen)
        {
            // 3/4 view from front-left of the pod's front face so swung-out door leaf & interior are both visible
            Vector3 localFront = openInst.transform.forward;
            Vector3 localRight = openInst.transform.right;
            Vector3 target = openInst.transform.position + Vector3.up * 1.12f;
            camGo.transform.position = target + localFront * 2.65f - localRight * 1.15f + Vector3.up * 0.35f;
            camGo.transform.rotation = Quaternion.LookRotation(target - camGo.transform.position, Vector3.up);
        }
        else
        {
            Vector3 target = focus + Vector3.up * 1.10f;
            Vector3 fwd = (closedInst.transform.forward + openInst.transform.forward).normalized;
            camGo.transform.position = target + fwd * 3.9f + closedInst.transform.right * 1.4f + Vector3.up * 0.4f;
            camGo.transform.rotation = Quaternion.LookRotation(target - camGo.transform.position, Vector3.up);
        }

        var rt = new RenderTexture(1500, 1100, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(l1Go);
        Object.DestroyImmediate(l2Go);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        return outPath;
    }
}
