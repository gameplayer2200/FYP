using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 监狱怪物（Slender）场景装配器：一键把 OfficePack 场景里的灯分成若干「灯区」，
/// 摆好怪物锚点，生成一个占位的西装无面男，并把 <see cref="PrisonSlender"/> 的全部引用接好。
///
/// <para>菜单：<b>Tools/监狱怪物/一键生成场景配置</b>。可重复执行（会先删掉上次生成的 Prison__Rig）。</para>
///
/// <para>命令行：<c>Unity.exe -projectPath "..." -executeMethod PrisonSlenderSetup.BuildScene</c></para>
/// </summary>
public static class PrisonSlenderSetup
{
    private const string ScenePath = "Assets/Scenes/OfficePack.unity";
    private const string RigName = "Prison__Rig";
    private const string MatFolder = "Assets/Material";

    [MenuItem("Tools/监狱怪物/一键生成场景配置", false, 10)]
    public static void BuildScene()
    {
        EditorSceneManager.SaveOpenScenes();

        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[PrisonSlender] 找不到场景 " + ScenePath);
                return;
            }
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        // ---------- 1. 收集灯 ----------
        Light[] allLights = Object.FindObjectsOfType<Light>(true);
        List<Light> pts = new List<Light>();
        for (int i = 0; i < allLights.Length; i++)
        {
            Light l = allLights[i];
            if (l == null) continue;
            if (l.type != LightType.Point && l.type != LightType.Spot) continue;
            pts.Add(l);
        }

        // ---------- 2. k-means 分成 3 个灯区 ----------
        const int k = 3;
        Vector3[] centers = new Vector3[k];
        int n = pts.Count;
        if (n == 0)
        {
            Debug.LogError("[PrisonSlender] 场景里没有点光源，先给监狱加灯。");
            return;
        }

        // 用最远点初始化，保证 3 个中心分散开
        centers[0] = pts[0].transform.position;
        for (int c = 1; c < k; c++)
        {
            float bestD = -1f;
            Vector3 bestP = centers[c - 1];
            for (int i = 0; i < n; i++)
            {
                Vector3 p = pts[i].transform.position;
                float d = float.MaxValue;
                for (int j = 0; j < c; j++) d = Mathf.Min(d, (Flat(p) - Flat(centers[j])).sqrMagnitude);
                if (d > bestD) { bestD = d; bestP = p; }
            }
            centers[c] = bestP;
        }

        int[] assign = new int[n];
        for (int iter = 0; iter < 30; iter++)
        {
            for (int i = 0; i < n; i++)
            {
                float best = float.MaxValue;
                int bi = 0;
                for (int c = 0; c < k; c++)
                {
                    float d = (Flat(pts[i].transform.position) - Flat(centers[c])).sqrMagnitude;
                    if (d < best) { best = d; bi = c; }
                }
                assign[i] = bi;
            }
            for (int c = 0; c < k; c++)
            {
                Vector3 sum = Vector3.zero;
                int cnt = 0;
                for (int i = 0; i < n; i++) if (assign[i] == c) { sum += pts[i].transform.position; cnt++; }
                if (cnt > 0) centers[c] = sum / cnt;
            }
        }

        // ---------- 3. 删掉上次的 Rig ----------
        GameObject old = GameObject.Find(RigName);
        if (old != null) Object.DestroyImmediate(old);

        GameObject rig = new GameObject(RigName);
        GameObject zonesRoot = new GameObject("Prison__Zones");
        GameObject anchorsRoot = new GameObject("Prison__Anchors");
        zonesRoot.transform.SetParent(rig.transform, false);
        anchorsRoot.transform.SetParent(rig.transform, false);

        // ---------- 4. 建灯区 ----------
        PrisonLightZone[] zones = new PrisonLightZone[k];
        List<Transform>[] zonePoints = new List<Transform>[k];
        for (int c = 0; c < k; c++)
        {
            zonePoints[c] = new List<Transform>();

            GameObject zoneGo = new GameObject("Prison_Zone_" + c);
            zoneGo.transform.SetParent(zonesRoot.transform, false);
            zoneGo.transform.position = DropToFloor(centers[c]);

            List<Light> zoneLights = new List<Light>();
            // 按离中心距离排序 = 从外圈往中心熄灭
            List<Light> bucket = new List<Light>();
            for (int i = 0; i < n; i++) if (assign[i] == c) bucket.Add(pts[i]);
            bucket.Sort(delegate (Light a, Light b)
            {
                float da = (a.transform.position - centers[c]).sqrMagnitude;
                float db = (b.transform.position - centers[c]).sqrMagnitude;
                return db.CompareTo(da);
            });
            zoneLights.AddRange(bucket);

            PrisonLightZone z = zoneGo.AddComponent<PrisonLightZone>();
            zones[c] = z;

            SerializedObject so = new SerializedObject(z);
            SerializedProperty lp = so.FindProperty("lights");
            lp.arraySize = zoneLights.Count;
            for (int i = 0; i < zoneLights.Count; i++)
                lp.GetArrayElementAtIndex(i).objectReferenceValue = zoneLights[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            Debug.Log("[PrisonSlender] 灯区 " + c + " → " + zoneLights.Count + " 盏灯，中心 " + centers[c]);
        }

        // ---------- 5. 建锚点（每个灯区 2 个，落在楼板上） ----------
        List<PrisonSlender.Anchor> anchorList = new List<PrisonSlender.Anchor>();
        int anchorIdx = 0;
        for (int c = 0; c < k; c++)
        {
            for (int s = 0; s < 2; s++)
            {
                Vector3 p = centers[c];
                if (s == 1)
                {
                    // 第二个点稍微偏离中心，避免两个锚点重叠
                    p += new Vector3(Mathf.Cos(c * 2.1f + s * 1.7f), 0f, Mathf.Sin(c * 2.1f + s * 1.7f)) * 6f;
                }

                Vector3 floor = DropToFloor(p);
                GameObject a = new GameObject("Anchor_" + anchorIdx + "_z" + c);
                a.transform.SetParent(anchorsRoot.transform, false);
                a.transform.position = floor;

                PrisonSlender.Anchor an = new PrisonSlender.Anchor();
                an.point = a.transform;
                an.zone = c;
                anchorList.Add(an);
                anchorIdx++;
            }
        }

        // ---------- 6. 占位模型：西装无面男 ----------
        GameObject body = BuildPlaceholder(rig.transform);

        // ---------- 7. 挂 PrisonSlender 并接线 ----------
        PrisonSlender sl = body.AddComponent<PrisonSlender>();

        Transform playerT = FindPlayer();
        Camera cam = Camera.main;
        if (cam == null) cam = Object.FindObjectOfType<Camera>();

        SerializedObject s2 = new SerializedObject(sl);

        SerializedProperty zp = s2.FindProperty("zones");
        zp.arraySize = zones.Length;
        for (int i = 0; i < zones.Length; i++)
            zp.GetArrayElementAtIndex(i).objectReferenceValue = zones[i];

        SerializedProperty ap = s2.FindProperty("anchors");
        ap.arraySize = anchorList.Count;
        for (int i = 0; i < anchorList.Count; i++)
        {
            SerializedProperty e = ap.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("point").objectReferenceValue = anchorList[i].point;
            e.FindPropertyRelative("zone").intValue = anchorList[i].zone;
        }

        s2.FindProperty("player").objectReferenceValue = playerT;
        s2.FindProperty("playerCamera").objectReferenceValue = cam;

        // 出生点：拿玩家当前位置；没有玩家就放一个在第一个锚点
        Transform spawn = null;
        GameObject spGo = GameObject.Find("Prison__Respawn");
        if (spGo == null)
        {
            spGo = new GameObject("Prison__Respawn");
            spGo.transform.SetParent(rig.transform, false);
            spGo.transform.position = playerT != null
                ? playerT.position
                : DropToFloor(centers[0]) + Vector3.up * 0.1f;
        }
        spawn = spGo.transform;
        s2.FindProperty("respawnPoint").objectReferenceValue = spawn;

        s2.ApplyModifiedPropertiesWithoutUndo();

        // 身体隐藏，由脚本控制出场
        Renderer[] rs = body.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rs.Length; i++) rs[i].enabled = false;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[PrisonSlender] 完成：3 个灯区 / " + anchorList.Count + " 个锚点 / player=" +
                  (playerT != null ? playerT.name : "未找到") + " / camera=" +
                  (cam != null ? cam.name : "未找到"));
    }

    // ---------------- 工具 ----------------

    private static GameObject BuildPlaceholder(Transform parent)
    {
        Material suit = GetOrCreateMat("Prison_SlenderSuit", new Color(0.035f, 0.035f, 0.045f), 0.18f);
        Material skin = GetOrCreateMat("Prison_SlenderSkin", new Color(0.78f, 0.76f, 0.74f), 0.35f);

        GameObject root = new GameObject("Slender_Placeholder");
        root.transform.SetParent(parent, false);

        // 躯干（细长）
        GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        torso.name = "Body";
        Object.DestroyImmediate(torso.GetComponent<Collider>());
        torso.transform.SetParent(root.transform, false);
        torso.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        torso.transform.localScale = new Vector3(0.42f, 1.15f, 0.42f);
        torso.GetComponent<Renderer>().sharedMaterial = suit;

        // 腿（更细）
        GameObject legs = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        legs.name = "Legs";
        Object.DestroyImmediate(legs.GetComponent<Collider>());
        legs.transform.SetParent(root.transform, false);
        legs.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        legs.transform.localScale = new Vector3(0.26f, 0.55f, 0.26f);
        legs.GetComponent<Renderer>().sharedMaterial = suit;

        // 头（无面——只有球体，没有五官）
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        Object.DestroyImmediate(head.GetComponent<Collider>());
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0f, 2.62f, 0f);
        head.transform.localScale = new Vector3(0.34f, 0.42f, 0.34f);
        head.GetComponent<Renderer>().sharedMaterial = skin;

        // 手臂（垂到膝盖，瘦长的标志）
        for (int i = 0; i < 2; i++)
        {
            GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            arm.name = i == 0 ? "Arm_L" : "Arm_R";
            Object.DestroyImmediate(arm.GetComponent<Collider>());
            arm.transform.SetParent(root.transform, false);
            arm.transform.localPosition = new Vector3(i == 0 ? -0.32f : 0.32f, 1.25f, 0f);
            arm.transform.localScale = new Vector3(0.11f, 0.85f, 0.11f);
            arm.GetComponent<Renderer>().sharedMaterial = suit;
        }

        // 音源
        AudioSource src = root.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 1f;
        src.minDistance = 3f;
        src.maxDistance = 40f;

        return root;
    }

    private static Material GetOrCreateMat(string name, Color color, float smoothness)
    {
        if (!Directory.Exists(MatFolder)) Directory.CreateDirectory(MatFolder);
        string path = MatFolder + "/" + name + ".mat";

        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }

        m.color = color;
        m.SetFloat("_Glossiness", smoothness);
        m.SetFloat("_Metallic", 0f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Vector3 DropToFloor(Vector3 p)
    {
        Ray ray = new Ray(p + Vector3.up * 6f, Vector3.down);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 40f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.05f;
        return new Vector3(p.x, 0f, p.z);
    }

    private static Transform FindPlayer()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) return p.transform;

        foreach (MonoBehaviour mb in Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            if (mb.GetType().Name == "PlayerMovement") return mb.transform;
        }
        return null;
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
