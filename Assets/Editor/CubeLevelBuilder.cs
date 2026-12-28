using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 魔方关卡（cube）的确定性场景构建器。由自动化调用 CubeLevelBuilder.BuildAndSave()；
/// 不注册菜单、不改 Build Settings 和其它场景。
/// 构成：抬高后的巨魔方内腔、中心台与二维圆盘、掌心道具、玩家、腔内灯；
/// 归途传送门直接实例化项目现役 anywhere-door 预制件，并挂到 InnerTile_Bottom_01 上。
/// </summary>
public static class CubeLevelBuilder
{
    public const string ScenePath = "Assets/Scenes/cube.unity";
    public const string ConsolePrefabPath = "Assets/Prefab/CubeConsole.prefab";
    private const string MazeFbx = "Assets/Art/Props/VerificationWing/FYP_FreeTwistMaze.fbx";
    private const string ItemFbx = "Assets/Art/Props/VerificationWing/FYP_ObliqueCube_Item.fbx";
    private const string PlayerPrefab = "Assets/Prefab/player.prefab";
    /// <summary>放大后的巨魔方：根高按比例抬高使内腔底砖仍落 y=0；中心由实际26块包围盒复核。</summary>
    public const float RootElevation = 7.820f;
    public const float RootScale = 3.0f;
    /// <summary>独立圆盘保持原物理尺寸，不跟巨魔方一起放大；放在放大后巨魔方真实几何中心=根位置。</summary>
    public const float ConsoleScale = 2.1f;
    /// <summary>中心台保持在 FBX 原始本地 Z=0：Console 的枢轴就是巨魔方几何中心，不再为迁就站高而挪动它。</summary>
    public const float ConsoleLocalZ = 0f;
    /// <summary>透明活动舱：底板在盘面下方8cm，半径4.4m的方形舱体，四周与顶部同样透明且带碰撞。</summary>
    public const float GlassHalfExtent = 3.6f;
    public const float GlassThickness = 0.06f;
    public const float GlassHeight = 3.8f;
    public const float PlayerStandRadius = 2.85f;

    public static void BuildAndSave()
    {
        var mazeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MazeFbx);
        var itemAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ItemFbx);
        var playerAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        if (mazeAsset == null || itemAsset == null || playerAsset == null)
            throw new Exception("[CubeLevel] 缺少模型或玩家预制件，无法构建 " + ScenePath);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.042f, 0.054f, 0.074f, 1f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = 0.25f;
        RenderSettings.fog = false;

        var maze = (GameObject)PrefabUtility.InstantiatePrefab(mazeAsset);
        maze.name = "CUBE-03_内腔巨魔方";
        var mt = maze.transform;
        mt.position = new Vector3(0f, RootElevation, 0f);
        mt.rotation = Quaternion.Euler(-90f, 0f, 0f);
        mt.localScale = Vector3.one * RootScale;

        // 内腔底面是 InnerTile_Bottom_01 的真实上表面；玩家脚、隐形承载面、传送门底座都对齐到它。
        Transform tile = FindDeep(mt, "InnerTile_Bottom_01");
        Transform console = mt.Find("CenterConsole");
        if (tile == null || console == null) throw new Exception("[CubeLevel] 魔方模型缺少 InnerTile_Bottom_01 或 CenterConsole");
        Renderer tileRenderer = tile.GetComponent<Renderer>();
        if (tileRenderer == null) throw new Exception("[CubeLevel] InnerTile_Bottom_01 没有 Renderer");
        float floorY = tileRenderer.bounds.max.y;
        if (Mathf.Abs(floorY) > 0.12f) throw new Exception("[CubeLevel] 底面校准异常 floorY=" + floorY);

        // 官方圆盘是独立预制件：先从巨魔方导入实例拆出成根对象，保存专属 Prefab，再作为同级实例放回魔方中心。
        // 巨魔方场景实例此后不再含 CenterConsole；圆盘模型与预制件独立迭代，不再属于巨魔方的子集。
        foreach (string oldPart in new[] { "Portal_Frame", "Door_Return_Glow" })
        {
            Transform remnant = FindDeep(console, oldPart);
            if (remnant != null) UnityEngine.Object.DestroyImmediate(remnant.gameObject);
        }
        // FBX 预制体实例的子节点不能直接另存；先复制为游离对象，保留原世界姿态，再从巨魔方实例移除原节点。
        Vector3 consoleWorldPos = console.position;
        Quaternion consoleWorldRot = console.rotation;
        Vector3 consoleWorldScale = console.lossyScale;
        GameObject consoleClone = UnityEngine.Object.Instantiate(console.gameObject);
        consoleClone.transform.SetParent(null, true);
        consoleClone.transform.position = consoleWorldPos;
        consoleClone.transform.rotation = consoleWorldRot;
        consoleClone.transform.localScale = consoleWorldScale;
        UnityEngine.Object.DestroyImmediate(console.gameObject);
        consoleClone.name = "CUBE-03_独立圆盘制作源";
        var consoleAsset = PrefabUtility.SaveAsPrefabAsset(consoleClone, ConsolePrefabPath);
        if (consoleAsset == null) throw new Exception("[CubeLevel] 独立圆盘预制件保存失败：" + ConsolePrefabPath);
        UnityEngine.Object.DestroyImmediate(consoleClone);
        var consoleObject = (GameObject)PrefabUtility.InstantiatePrefab(consoleAsset);
        consoleObject.name = "CUBE-03_中心圆盘";
        consoleObject.transform.position = new Vector3(0f, RootElevation, 0f);
        consoleObject.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        consoleObject.transform.localScale = Vector3.one * ConsoleScale;
        Transform consoleInstance = consoleObject.transform;

        var item = (GameObject)PrefabUtility.InstantiatePrefab(itemAsset);
        item.name = "CUBE-03_掌心魔方";
        item.transform.position = new Vector3(0f, RootElevation, 0f);
        item.transform.rotation = mt.rotation;
        item.transform.localScale = Vector3.one;
        var controller = item.AddComponent<FreeTwistMazeController>();
        controller.mazeRoot = mt;
        controller.externalCube = null;
        controller.consoleRoot = consoleInstance;
        controller.scrambleSteps = 6; // 六次随机转层打乱（真实环-层映射）
        controller.placePlayerInside = true;
        controller.requirePortalEntry = false; // 玩家就在世界内部开场，不再搭腔外甲板
        controller.entranceRoot = null;
        controller.entranceThreshold = null;
        // 透明底板托住玩家：盘面下8cm；水平站在盘前3.45m，舱内仍留活动余量。
        float plateMinY = consoleInstance.Find("Console_DiscPlate").GetComponent<Renderer>().bounds.min.y;
        float glassFloorY = plateMinY - 0.08f;
        float glassCeilY = glassFloorY + GlassHeight;
        controller.insideLocalPosition = new Vector3(0f, -PlayerStandRadius / RootScale, (glassFloorY - RootElevation) / RootScale);
        controller.collapsedScale = 0.0015f;
        controller.collapseDuration = 1.15f;
        controller.interactionRange = 3.2f;
        controller.twistAngle = 90f;
        controller.twistDuration = 0.38f;

        // 传送门由关卡作者稍后自行摆放；当前场景不生成任何门，玩法闭环也不依赖门。
        controller.exitPortal = null;
        controller.portalLight = null;

        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerAsset);
        player.name = "player";
        player.transform.position = new Vector3(0f, glassFloorY, PlayerStandRadius);
        player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        BuildGlassEnclosure(glassFloorY, glassCeilY);

        var lighting = new GameObject("CubeLighting");
        CreatePoint(lighting.transform, "L_舱内主光_暖", new Vector3(0f, glassFloorY + 3.25f, 2.4f), new Color(1f, 0.88f, 0.76f), 1.25f, 26f, LightShadows.Soft);
        CreatePoint(lighting.transform, "L_舱内辅光_冷", new Vector3(0f, glassFloorY + 2.55f, -2.0f), new Color(0.56f, 0.80f, 1f), 0.80f, 23f, LightShadows.None);
        CreatePoint(lighting.transform, "L_台侧补光", new Vector3(3.1f, glassFloorY + 1.9f, 1.6f), new Color(0.68f, 0.82f, 1f), 0.40f, 12f, LightShadows.None);
        CreatePoint(lighting.transform, "L_色面补光", new Vector3(-3.4f, glassFloorY + 2.4f, 0.4f), new Color(0.88f, 0.64f, 1f), 0.55f, 16f, LightShadows.None);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("[CubeLevel] 场景保存失败：" + ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log(string.Format("[CubeLevel] 已重建 {0}：巨魔方 scale={1}、外包围约{2:F1}m；独立圆盘中心 y={3:F3}；透明舱底板 y={4:F3}；不含传送门。", ScenePath, RootScale, 38.948f * RootScale / 2.6f, RootElevation, glassFloorY));
    }

    private static Material GetOrCreateGlassMaterial()
    {
        const string matPath = "Assets/Material/LabCustom/WorldCubeGlass.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Shader sh = Shader.Find("Standard");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, matPath); }
        else { m.shader = sh; }
        m.name = "WorldCubeGlass";
        Color tint = new Color(0.46f, 0.86f, 1f, 0.10f);
        m.SetColor("_Color", tint);
        m.SetFloat("_Mode", 3f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.SetFloat("_Glossiness", 0.72f);
        m.SetFloat("_Metallic", 0.05f);
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_EMISSION");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>透明活动舱：底板/四壁/顶盖均为带碰撞的独立板件，厚度0.06m，fade透明可见边界又不会挡住观察。</summary>
    private static void BuildGlassEnclosure(float floorY, float ceilY)
    {
        Material glass = GetOrCreateGlassMaterial();
        var root = new GameObject("CUBE-03_透明活动舱");
        float e = GlassHalfExtent, th = GlassThickness, midY = (floorY + ceilY) * 0.5f, wallH = ceilY - floorY;
        AddGlassPanel(root.transform, "Glass_Floor", new Vector3(0f, floorY - th * 0.5f, 0f), new Vector3(e * 2f + th * 2f, th, e * 2f + th * 2f), glass);
        AddGlassPanel(root.transform, "Glass_Ceiling", new Vector3(0f, ceilY + th * 0.5f, 0f), new Vector3(e * 2f + th * 2f, th, e * 2f + th * 2f), glass);
        AddGlassPanel(root.transform, "Glass_Wall_South", new Vector3(0f, midY, e + th * 0.5f), new Vector3(e * 2f + th * 2f, wallH, th), glass);
        AddGlassPanel(root.transform, "Glass_Wall_North", new Vector3(0f, midY, -e - th * 0.5f), new Vector3(e * 2f + th * 2f, wallH, th), glass);
        AddGlassPanel(root.transform, "Glass_Wall_East", new Vector3(e + th * 0.5f, midY, 0f), new Vector3(th, wallH, e * 2f + th * 2f), glass);
        AddGlassPanel(root.transform, "Glass_Wall_West", new Vector3(-e - th * 0.5f, midY, 0f), new Vector3(th, wallH, e * 2f + th * 2f), glass);
    }

    private static void AddGlassPanel(Transform parent, string name, Vector3 worldCenter, Vector3 size, Material glass)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = worldCenter;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = size;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = glass;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.layer = 0;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    private static Light CreatePoint(Transform parent, string name, Vector3 position, Color color,
        float intensity, float range, LightShadows shadows)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = shadows;
        l.shadowStrength = shadows == LightShadows.None ? 0f : 0.82f;
        l.shadowBias = 0.05f;
        l.shadowNormalBias = 0.4f;
        l.renderMode = LightRenderMode.Auto;
        return l;
    }
}
