using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 1/3）：场景勘察、阶段 0~2 搭建与通用工具。
/// 按 FILE-SIZE-AUDIT.md 拆分为 MetroSceneDev / .Stages / .Tests 三份 partial，保留原 .meta GUID。
/// 术语遵守 GLOSSARY：世界/门/传送门/电量/异常/异常物。
/// </summary>
public static partial class MetroSceneDev
{
    /// <summary>查找 Metro 场景归途门（兼容 anywhere-door-Metro-A 与旧名 anywhere-door-Metro）。</summary>
    private static GameObject FindMetroDoor()
    {
        var go = GameObject.Find("anywhere-door-Metro-A");
        if (go != null) return go;
        return GameObject.Find("anywhere-door-Metro");
    }

    /// <summary>勘察报告：灯、雾、关键道具位置、整体包围盒、假人残留。</summary>
    public static string Report()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        sb.AppendLine("== SCENE " + scene.name + " ==");
        sb.AppendLine("Fog: " + RenderSettings.fog + " color=" + RenderSettings.fogColor
            + " mode=" + RenderSettings.fogMode + " start=" + RenderSettings.fogStartDistance
            + " end=" + RenderSettings.fogEndDistance);

        sb.AppendLine("== BOUNDS ==");
        bool first = true; Bounds total = default;
        int rendererCount = 0, colliderCount = 0;
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            if (first) { total = r.bounds; first = false; } else total.Encapsulate(r.bounds);
            rendererCount++;
        }
        foreach (var c in Object.FindObjectsOfType<Collider>(true)) colliderCount++;
        sb.AppendLine("renderers=" + rendererCount + " colliders=" + colliderCount
            + " total=" + total.min.ToString("F1") + " ~ " + total.max.ToString("F1"));

        sb.AppendLine("== DOOR ==");
        var door = FindMetroDoor();
        if (door != null)
        {
            sb.AppendLine(door.name + " pos=" + door.transform.position.ToString("F2")
                + " rot=" + door.transform.eulerAngles.ToString("F1")
                + " fwd=" + door.transform.forward.ToString("F2"));
        }
        return sb.ToString();
    }

    /// <summary>离屏渲染一张 PNG（写到 PortalDumps/ 避免进 Assets）。hotBg=true 用亮品红背景探缺口。</summary>
    public static string Screenshot(float px, float py, float pz, float lx, float ly, float lz, string fileName, int width = 960, int height = 540, float fov = 60f, bool hotBg = false)
    {
        var go = new GameObject("DevShotCam");
        var cam = go.AddComponent<Camera>();
        go.transform.position = new Vector3(px, py, pz);
        go.transform.LookAt(new Vector3(lx, ly, lz));
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 250f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = hotBg ? new Color(1f, 0f, 1f, 1f) : new Color(0.01f, 0.02f, 0.02f, 1f);
        var rt = new RenderTexture(width, height, 24);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        byte[] png = ImageConversion.EncodeToPNG(tex);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        string dir = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "PortalDumps");
        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
        string full = System.IO.Path.Combine(dir, fileName);
        System.IO.File.WriteAllBytes(full, png);
        return full;
    }

    /// <summary>玩法点验证截图（已适配抬高 +93.9 坐标）。</summary>
    public static string GameplayShots()
    {
        var sb = new StringBuilder();
        sb.AppendLine(Screenshot(-46.5f, 96.0f, 126.2f, -48.0f, 95.1f, 128.0f, "metro_v2_floppy1.png", 960, 540, 65f));
        sb.AppendLine(Screenshot(-42.5f, 95.8f, 132.8f, -39.2f, 95.1f, 131.0f, "metro_v2_charger.png", 960, 540, 65f));
        sb.AppendLine(Screenshot(-45.5f, 97.6f, 35.5f, -46.2f, 96.5f, 31.0f, "metro_v2_powerroom.png", 960, 540, 68f));
        sb.AppendLine(Screenshot(-41.5f, 95.8f, 165.0f, -41.5f, 95.6f, 173.0f, "metro_v2_carriage.png", 960, 540, 68f));
        sb.AppendLine(Screenshot(-51.5f, 98.2f, 41.0f, -55.0f, 99.5f, 34.0f, "metro_v2_farlight.png", 960, 540, 55f));
        sb.AppendLine(Screenshot(-8.5f, 110.6f, 159.5f, -4.85f, 109.95f, 161.4f, "metro_v2_subbreaker.png", 960, 540, 65f));
        return sb.ToString();
    }

    // ================= 阶段 0：环境整备 =================

    private static Transform GameRoot()
    {
        var root = GameObject.Find("MetroGameplay");
        if (root == null) root = new GameObject("MetroGameplay");
        return root.transform;
    }

    public static string Stage0_Env()
    {
        var sb = new StringBuilder();
        string[] disableNames = { "Player", "Player (#1)", "CameaHolder", "Camera", "Camera (#1)",
            "Metro_PRO_Information", "Showcase_DirectionalLight", "Showcase_DirectionalLight (#1)",
            "Global Volume", "Global Volume (#1)", "Volume (#1)" };
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            DisableByName(root.transform, disableNames, sb);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 15f;
        RenderSettings.fogEndDistance = 170f;
        RenderSettings.fogColor = new Color(0f, 0.42f, 0.33f, 1f);

        var rootT = GameRoot();
        if (rootT.Find("DoorBeaconLight") == null)
        {
            var bgo = new GameObject("DoorBeaconLight");
            bgo.transform.SetParent(rootT, false);
            bgo.transform.position = new Vector3(-47.9f, 97.3f, 132.7f);
            var bl = bgo.AddComponent<Light>();
            bl.type = LightType.Point; bl.range = 13f; bl.intensity = 1.3f;
            bl.color = new Color(1f, 0.85f, 0.6f);
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return sb.ToString() + "Stage0 ok";
    }

    private static void DisableByName(Transform t, string[] names, StringBuilder sb)
    {
        foreach (var n in names)
        {
            if (t.name == n && t.gameObject.activeSelf)
            {
                t.gameObject.SetActive(false);
                sb.AppendLine("disabled: " + n);
            }
        }
        for (int i = 0; i < t.childCount; i++) DisableByName(t.GetChild(i), names, sb);
    }

    public static string Stage0b_Seal()
    {
        var seal = EnsureChild(GameRoot(), "Sealing");
        var mat = GetSealMaterial();
        Vector3[] c = {
            new Vector3(-33f, 24f, 119f), new Vector3(-68.5f, 13f, 119f), new Vector3(2f, 13f, 119f),
            new Vector3(-33f, 13f, 19.5f), new Vector3(-33f, 13f, 218.5f)
        };
        Vector3[] s = {
            new Vector3(72f, 2f, 200f), new Vector3(1f, 26f, 200f), new Vector3(1f, 26f, 200f),
            new Vector3(72f, 26f, 1f), new Vector3(72f, 26f, 1f)
        };
        string[] names = { "Seal_Ceiling", "Seal_Wall_W", "Seal_Wall_E", "Seal_Wall_S", "Seal_Wall_N" };
        for (int i = 0; i < names.Length; i++)
        {
            if (seal.Find(names[i]) != null) continue;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = names[i]; go.transform.SetParent(seal, false);
            go.transform.position = c[i]; go.transform.localScale = s[i];
            go.GetComponent<Renderer>().sharedMaterial = mat; go.isStatic = true;
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "sealed";
    }

    public static string Stage0c_Floors()
    {
        var seal = EnsureChild(GameRoot(), "Sealing");
        var mat = GetSealMaterial();
        Vector3[] c = { new Vector3(-11f, 6.75f, 193f), new Vector3(-11f, 14.75f, 165.5f) };
        Vector3[] s = { new Vector3(24f, 0.3f, 38f), new Vector3(24f, 0.3f, 63f) };
        string[] names = { "Seal_Floor_L1", "Seal_Floor_Hall" };
        for (int i = 0; i < names.Length; i++)
        {
            if (seal.Find(names[i]) != null) continue;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = names[i]; go.transform.SetParent(seal, false);
            go.transform.position = c[i]; go.transform.localScale = s[i];
            go.GetComponent<Renderer>().sharedMaterial = mat; go.isStatic = true;
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "floors ok";
    }

    // ================= 通用工具（各分部共享） =================

    private static Transform EnsureChild(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t == null) t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    /// <summary>实例化一个模型并归一化到目标最大边长（米），返回根。</summary>
    private static GameObject InstantiateModel(string assetPath, string goName, Vector3 pos, float targetSize, float yaw)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (src == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        if (go == null) go = Object.Instantiate(src);
        go.name = goName;
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            bool first = true; Bounds b = default;
            foreach (var r in rends) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (maxDim > 0.001f) go.transform.localScale = go.transform.localScale * (targetSize / maxDim);
        }
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return go;
    }

    private static void SetPrivate(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) return;
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPrivateArray(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) return;
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetText(Object target, string field, string value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) return;
        prop.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetInt(Object target, string field, int value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) return;
        prop.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject BuildFloppy(string name, Vector3 pos, float yaw)
    {
        var root = new GameObject(name);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "盘体"; body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(0.32f, 0.03f, 0.32f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        var bm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroFloppy_Body.mat");
        if (bm != null) body.GetComponent<Renderer>().sharedMaterial = bm;
        return root;
    }

    private static Material sealMat;

    private static Material GetSealMaterial()
    {
        if (sealMat != null) return sealMat;
        const string path = "Assets/Material/MetroSeal.mat";
        sealMat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (sealMat == null)
        {
            sealMat = new Material(Shader.Find("Standard"));
            sealMat.color = new Color(0.05f, 0.06f, 0.07f);
            AssetDatabase.CreateAsset(sealMat, path);
        }
        return sealMat;
    }

    public static string SaveAll()
    {
        var scene = SceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene);
        return "saved: " + scene.name;
    }

    private static void WriteAscii(System.IO.BinaryWriter w, string s)
    {
        foreach (var c in s) w.Write((byte)c);
    }

    private static void WriteWav(string path, float[] data, int sampleRate)
    {
        int n = data.Length;
        var ms = new System.IO.MemoryStream(44 + n * 2);
        var w = new System.IO.BinaryWriter(ms);
        WriteAscii(w, "RIFF"); w.Write(36 + n * 2); WriteAscii(w, "WAVE");
        WriteAscii(w, "fmt "); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(sampleRate); w.Write(sampleRate * 2); w.Write((short)2); w.Write((short)16);
        WriteAscii(w, "data"); w.Write(n * 2);
        for (int i = 0; i < n; i++) w.Write((short)(Mathf.Clamp(data[i], -1f, 1f) * 32760f));
        w.Flush();
        System.IO.File.WriteAllBytes(path, ms.ToArray());
        w.Close();
    }
}
