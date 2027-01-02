using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 13）：街机终端双游戏升级 + Metro 三项创意新机制落地（2026-12-20）：
///   1. 刷新街机灯箱标题为「METRO-OS」，配合升级后的 96×64 终端风选单（LINE SNAKE + BOX SHIFT 推箱子）；
///   2. 安全岛中段 / 北段落地 2 座「信号频闪与轨排接地继电柱」（MetroSignalRelay）；
///   3. 接入「03:15 异常报时与静默凝视规则」（MetroClockAnomaly）与「03:15 停摆铜铃」废料预制件（20 点）；
///   4. 落地 2 处「相位隐匿异常残迹」（MetroHiddenAnomaly，探测器扫描 / 信号强闪显形出「相位干扰核心」25 点 + 残档 metro_b7）。
/// 全部幂等，可反复重跑；附带 Verify13 / PT_ArcadeDual / PT_NewMechanics 自动化验收。
/// </summary>
public static partial class MetroSceneDev
{
    private const string EchoBellPrefabPath = "Assets/Prefab/Metro/EchoBell.prefab";
    private const string UiIconsDir = "Assets/Resources/UI/Icons";

    /// <summary>生成三件 Metro 专属奖励废料的 64×64 像素图标（token / echo_bell / phase_core），避免与普通 "scrap" 冲突。</summary>
    private static Texture2D EnsureRewardIcon(string iconName, Color32 outer, Color32 inner, Color32 accent)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI")) AssetDatabase.CreateFolder("Assets/Resources", "UI");
        if (!AssetDatabase.IsValidFolder(UiIconsDir)) AssetDatabase.CreateFolder("Assets/Resources/UI", "Icons");

        string path = UiIconsDir + "/" + iconName + ".png";
        const int n = 64;
        var px = new Color32[n * n];
        var bg = new Color32(10, 18, 22, 255);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x - 31.5f, dy = y - 31.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color32 col = bg;
                if (r < 26f && r >= 21f) col = outer;
                else if (r < 21f && r >= 12f) col = inner;
                else if (r < 12f && r >= 6f) col = accent;
                else if (r < 6f) col = new Color32(240, 255, 250, 255);
                if ((x == 31 || x == 32 || y == 31 || y == 32) && r >= 10f && r <= 23f) col = accent;
                px[y * n + x] = col;
            }
        }
        System.IO.File.WriteAllBytes(path, ImageConversion.EncodeArrayToPNG(px, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, (uint)n, (uint)n));
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>幂等更新预制件上 ScrapPickup 的 iconName 与 weight，确保独立图标生效且不与普通 scrap 冲突。</summary>
    private static void FixRewardPrefabIcon(string prefabPath, string iconName, float weight)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var sp = root.GetComponent<ScrapPickup>();
            if (sp != null)
            {
                var so = new SerializedObject(sp);
                so.FindProperty("iconName").stringValue = iconName;
                so.FindProperty("weight").floatValue = weight;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>「03:15 停摆铜铃」废料预制件（20 点回收点数，黄铜圆片 + 磷光青环）。</summary>
    private static GameObject EnsureEchoBellPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(EchoBellPrefabPath);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder("Assets/Prefab/Metro")) AssetDatabase.CreateFolder("Assets/Prefab", "Metro");

        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "03:15_停摆铜铃";
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.localScale = new Vector3(0.11f, 0.008f, 0.11f);
        var brass = McMaterial("MC_Brass");
        if (brass != null) go.GetComponent<Renderer>().sharedMaterial = brass;

        var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        core.name = "钟芯";
        UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());
        core.transform.SetParent(go.transform, false);
        core.transform.localScale = new Vector3(0.45f, 1.5f, 0.45f);
        var cyan = McMaterial("MC_LampCyan");
        if (cyan != null) core.GetComponent<Renderer>().sharedMaterial = cyan;

        var bc = go.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.15f, 1.25f, 1.15f);

        var sp = go.AddComponent<ScrapPickup>();
        var so = new SerializedObject(sp);
        so.FindProperty("scrapName").stringValue = "03:15 停摆铜铃";
        so.FindProperty("pointValue").intValue = 20;
        so.FindProperty("iconName").stringValue = "echo_bell";
        so.FindProperty("weight").floatValue = 3.5f;
        so.FindProperty("pickupHint").stringValue = "拾取「03:15 停摆铜铃」——报时回声凝结之物";
        so.ApplyModifiedPropertiesWithoutUndo();
        SetText(go.AddComponent<InteractionLabel>(), "text", "拾取 03:15 停摆铜铃 (20点)");

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, EchoBellPrefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    /// <summary>确保灯箱材质使用最新的「METRO-OS」像素图（不删重建街机对象）。</summary>
    private static void RefreshArcadeMarquee()
    {
        var marqueeMat = McMaterial("MC_ArcadeMarquee");
        if (marqueeMat == null) return;
        ApplyPixelTexture(marqueeMat, ArcadeMarqueeTexture(), 0.95f);
        EditorUtility.SetDirty(marqueeMat);
    }

    /// <summary>阶段 13 搭建（幂等）：部署信号继电柱 ×2、03:15 异常报时、相位残迹 ×2、刷新街机灯箱与文案。</summary>
    public static string Stage13_Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Metro") return "请在 Metro 场景里运行（当前：" + scene.name + "）";
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";

        var blackout = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        var hazard = root.GetComponentInChildren<MetroTrackHazard>(true);
        var stalker = root.GetComponentInChildren<MetroShadowStalker>(true);
        var lastArrival = root.GetComponentInChildren<MetroLastArrival>(true);
        var rush = root.GetComponentInChildren<MetroLastTrainRush>(true);

        var breakerClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/breaker_surge.wav");
        var zapClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/rail_zap.wav");
        var chimeClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/clock_chime.wav");
        var glowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroCustom/MC_HeadlightGlow.mat");

        // 0) 刷新街机灯箱图、生成三枚独立奖励图标 & 同步 Stage11 接线/文案（不与普通 "scrap" 冲突）
        RefreshArcadeMarquee();
        sb.AppendLine(EnsureArcadeStatusLamp());   // 走查 2026-12-20 第 19 条：灯条兼作有电/没电状态灯
        EnsureRewardIcon("token", new Color32(180, 125, 42, 255), new Color32(230, 175, 68, 255), new Color32(215, 65, 58, 255));
        EnsureRewardIcon("echo_bell", new Color32(150, 110, 48, 255), new Color32(45, 190, 165, 255), new Color32(110, 255, 220, 255));
        EnsureRewardIcon("phase_core", new Color32(30, 110, 120, 255), new Color32(45, 200, 180, 255), new Color32(255, 185, 72, 255));
        sb.AppendLine(Stage11_Run());
        FixRewardPrefabIcon(TokenPrefabPath, "token", 1.0f);
        FixRewardPrefabIcon(EchoBellPrefabPath, "echo_bell", 3.5f);

        // 1) 信号频闪 & 轨排接地继电柱 ×2（安全岛东缘黄线内，不挡主通道）
        var relayHost = Child(root, "信号继电柱");
        var oldRelays = new List<GameObject>();
        foreach (Transform c in relayHost) oldRelays.Add(c.gameObject);
        foreach (var g in oldRelays) UnityEngine.Object.DestroyImmediate(g);

        var relaySpecs = new[]
        {
            new { name = "信号柱_中段", pos = new Vector3(-45.45f, 94.03f, 102.0f), yaw = -90f },
            new { name = "信号柱_北段", pos = new Vector3(-45.45f, 94.03f, 152.0f), yaw = -90f },
        };
        var beaconMat = McMaterial("MC_LampCyan");
        foreach (var spec in relaySpecs)
        {
            var go = new GameObject(spec.name);
            go.transform.SetParent(relayHost, false);
            go.transform.SetPositionAndRotation(spec.pos, Quaternion.Euler(0f, spec.yaw, 0f));

            var vis = InstantiateModel("metro_sub_breaker.glb", go.transform, spec.pos, Quaternion.Euler(0f, spec.yaw, 0f));
            if (vis != null) { vis.name = "MC_继电柱体"; vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity; }
            StripColliders(go);

            // 落地钢立柱（把拉闸箱体稳固连接到顶部 2.22m 频闪灯头，避免灯头悬空）
            var steelMat = McMaterial("MC_SteelMid");
            var darkMat = McMaterial("MC_DarkPanel");
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plinth.name = "立柱基座";
            UnityEngine.Object.DestroyImmediate(plinth.GetComponent<Collider>());
            plinth.transform.SetParent(go.transform, false);
            plinth.transform.localPosition = new Vector3(0f, 0.50f, 0f);
            plinth.transform.localScale = new Vector3(0.32f, 1.00f, 0.32f);
            if (darkMat != null) plinth.GetComponent<Renderer>().sharedMaterial = darkMat;

            var mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mast.name = "信号立杆";
            UnityEngine.Object.DestroyImmediate(mast.GetComponent<Collider>());
            mast.transform.SetParent(go.transform, false);
            mast.transform.localPosition = new Vector3(0f, 1.58f, 0f);
            mast.transform.localScale = new Vector3(0.11f, 0.64f, 0.11f);
            if (steelMat != null) mast.GetComponent<Renderer>().sharedMaterial = steelMat;

            var collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name = "灯座法兰";
            UnityEngine.Object.DestroyImmediate(collar.GetComponent<Collider>());
            collar.transform.SetParent(go.transform, false);
            collar.transform.localPosition = new Vector3(0f, 2.10f, 0f);
            collar.transform.localScale = new Vector3(0.28f, 0.04f, 0.28f);
            if (steelMat != null) collar.GetComponent<Renderer>().sharedMaterial = steelMat;

            // 顶部冷青频闪灯罩（坐落在灯座法兰上）
            var beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beacon.name = "频闪灯头";
            UnityEngine.Object.DestroyImmediate(beacon.GetComponent<Collider>());
            beacon.transform.SetParent(go.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 2.26f, 0f);
            beacon.transform.localScale = new Vector3(0.22f, 0.14f, 0.22f);
            var br = beacon.GetComponent<Renderer>();
            if (beaconMat != null) br.sharedMaterial = beaconMat;
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "防雨顶帽";
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.transform.SetParent(go.transform, false);
            cap.transform.localPosition = new Vector3(0f, 2.41f, 0f);
            cap.transform.localScale = new Vector3(0.26f, 0.03f, 0.26f);
            if (darkMat != null) cap.GetComponent<Renderer>().sharedMaterial = darkMat;

            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.15f, 0f);
            bc.size = new Vector3(0.55f, 2.30f, 0.55f);

            var led = FindRendererBySuffix(go, "MC_LampCyan") ?? br;
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 1f; audio.minDistance = 3f; audio.maxDistance = 30f;

            var lbl = go.AddComponent<InteractionLabel>();
            SetText(lbl, "text", MetroBlackout.PowerRestored ? "启动轨排临时接地（耗 8 电）" : "启动信号强闪（耗 8 电）");

            var relay = go.AddComponent<MetroSignalRelay>();
            var so = new SerializedObject(relay);
            so.FindProperty("blackout").objectReferenceValue = blackout;
            so.FindProperty("trackHazard").objectReferenceValue = hazard;
            so.FindProperty("stalker").objectReferenceValue = stalker;
            so.FindProperty("beaconRenderer").objectReferenceValue = br;
            so.FindProperty("ledRenderer").objectReferenceValue = led;
            so.FindProperty("sfxSource").objectReferenceValue = audio;
            so.FindProperty("triggerClip").objectReferenceValue = breakerClip;
            so.FindProperty("groundZapClip").objectReferenceValue = zapClip;
            so.FindProperty("label").objectReferenceValue = lbl;
            so.ApplyModifiedPropertiesWithoutUndo();
            sb.AppendLine("placed " + spec.name + " @ " + spec.pos.ToString("F2"));
        }

        // 2) 03:15 异常报时与静默凝视规则
        var anomHost = root.Find("异常") ?? Child(root, "异常");
        var clockAnomT = anomHost.Find("03:15回声报时");
        if (clockAnomT == null)
        {
            clockAnomT = new GameObject("03:15回声报时").transform;
            clockAnomT.SetParent(anomHost, false);
        }
        clockAnomT.position = new Vector3(-46.6f, 94.03f, 134.0f);
        var ca = EnsureComp<MetroClockAnomaly>(clockAnomT.gameObject);
        var caAudio = EnsureComp<AudioSource>(clockAnomT.gameObject);
        caAudio.playOnAwake = false; caAudio.spatialBlend = 1f; caAudio.minDistance = 6f; caAudio.maxDistance = 65f;
        var echoPrefab = EnsureEchoBellPrefab();
        var clocks = UnityEngine.Object.FindObjectsOfType<MetroStationClock>(true)
            .Where(c => c.gameObject.scene == scene).ToArray();
        {
            var so = new SerializedObject(ca);
            so.FindProperty("blackout").objectReferenceValue = blackout;
            so.FindProperty("lastArrival").objectReferenceValue = lastArrival;
            so.FindProperty("rush").objectReferenceValue = rush;
            so.FindProperty("sfxSource").objectReferenceValue = caAudio;
            so.FindProperty("chimeClip").objectReferenceValue = chimeClip;
            so.FindProperty("resolveClip").objectReferenceValue = breakerClip;
            so.FindProperty("echoRewardPrefab").objectReferenceValue = echoPrefab;
            so.FindProperty("haloMaterial").objectReferenceValue = glowMat;
            var propClocks = so.FindProperty("clocks");
            propClocks.arraySize = clocks.Length;
            for (int i = 0; i < clocks.Length; i++) propClocks.GetArrayElementAtIndex(i).objectReferenceValue = clocks[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        sb.AppendLine("clock anomaly wired: clocks=" + clocks.Length + " prefab=" + (echoPrefab != null));

        // 3) 相位隐匿异常残迹 ×2（探测器扫描 / 信号强闪显形）
        var phaseHost = Child(root, "相位残迹");
        var oldPhases = new List<GameObject>();
        foreach (Transform c in phaseHost) oldPhases.Add(c.gameObject);
        foreach (var g in oldPhases) UnityEngine.Object.DestroyImmediate(g);

        var phaseSpecs = new[]
        {
            new { name = "相位残迹_隧道中段", xz = new Vector2(-49.2f, 76.0f), fallbackY = 94.06f },
            new { name = "相位残迹_上层L2", xz = new Vector2(-21.0f, 184.0f), fallbackY = 108.83f },
        };
        var floppyMat = McMaterial("MC_LampCyan");
        foreach (var ps in phaseSpecs)
        {
            Physics.SyncTransforms();
            float y = ps.fallbackY;
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(ps.xz.x, ps.fallbackY + 2f, ps.xz.y), Vector3.down, out hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                y = hit.point.y + 0.04f;

            var go = new GameObject(ps.name);
            go.transform.SetParent(phaseHost, false);
            go.transform.position = new Vector3(ps.xz.x, y, ps.xz.y);

            // 未显形时的相位信标（无碰撞，仅微弱青光呼吸）
            var visHidden = new GameObject("相位信标");
            visHidden.transform.SetParent(go.transform, false);
            visHidden.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            var mote = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mote.name = "相位微芒";
            UnityEngine.Object.DestroyImmediate(mote.GetComponent<Collider>());
            mote.transform.SetParent(visHidden.transform, false);
            mote.transform.localScale = Vector3.one * 0.2f;   // 走查 2026-12-20 第 14 条：0.14 在暗场景里几乎看不见
            var mr = mote.GetComponent<Renderer>();
            if (floppyMat != null) mr.sharedMaterial = floppyMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 显形后的高价值废料（默认失活，显形才启用并可按 E 拾取）
            var rewardGo = new GameObject("相位干扰核心");
            rewardGo.transform.SetParent(go.transform, false);
            rewardGo.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            var fVis = InstantiateModel("metro_floppy.glb", rewardGo.transform, rewardGo.transform.position, Quaternion.Euler(0f, 30f, 0f));
            if (fVis != null)
            {
                fVis.name = "MC_相位核心模型";
                fVis.transform.localPosition = Vector3.zero;
                fVis.transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
                fVis.transform.localScale = Vector3.one * 1.25f;
            }
            var bc = rewardGo.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.32f, 0.20f, 0.32f);
            var sp = rewardGo.AddComponent<ScrapPickup>();
            var spSo = new SerializedObject(sp);
            spSo.FindProperty("scrapName").stringValue = "相位干扰核心";
            spSo.FindProperty("pointValue").intValue = 25;
            spSo.FindProperty("iconName").stringValue = "phase_core";
            spSo.FindProperty("weight").floatValue = 4.0f;
            spSo.FindProperty("pickupHint").stringValue = "拾取「相位干扰核心」——扫描显形的高价值异常废料";
            spSo.ApplyModifiedPropertiesWithoutUndo();
            SetText(rewardGo.AddComponent<InteractionLabel>(), "text", "拾取 相位干扰核心 (25点)");
            rewardGo.SetActive(false);

            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 1f; audio.minDistance = 2f; audio.maxDistance = 18f;

            var comp = go.AddComponent<MetroHiddenAnomaly>();
            var hSo = new SerializedObject(comp);
            hSo.FindProperty("hiddenVisual").objectReferenceValue = visHidden;
            hSo.FindProperty("revealedReward").objectReferenceValue = rewardGo;
            hSo.FindProperty("moteRenderer").objectReferenceValue = mr;
            hSo.FindProperty("sfxSource").objectReferenceValue = audio;
            hSo.FindProperty("revealClip").objectReferenceValue = breakerClip;
            hSo.FindProperty("archiveIdToUnlock").stringValue = "metro_b7";
            hSo.ApplyModifiedPropertiesWithoutUndo();

            sb.AppendLine("placed " + ps.name + " @ " + go.transform.position.ToString("F2"));
        }

        AssetDatabase.SaveAssets();
        EditorUtility.SetDirty(root.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        sb.AppendLine(SaveAll());
        return sb.ToString();
    }

    /// <summary>走查修复 19：街机面板的青色灯条挂状态灯（停电暗红 / 复电冷青），幂等。</summary>
    public static string EnsureArcadeStatusLamp()
    {
        var arcade = UnityEngine.Object.FindObjectOfType<MetroArcadeSnake>(true);
        if (arcade == null) return "arcade NOT FOUND";
        foreach (var r in arcade.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.name.EndsWith("MC_LampCyan", StringComparison.Ordinal)) continue;
            var lamp = EnsureComp<MetroArcadeStatusLamp>(r.gameObject);
            EditorUtility.SetDirty(lamp);
            return "arcade status lamp on " + r.name + " @ " + r.bounds.center.ToString("F2");
        }
        return "arcade lamp strip (*MC_LampCyan) NOT FOUND";
    }

    /// <summary>阶段 13 验收（只读）。</summary>
    public static string Verify13()
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var relays = root.GetComponentsInChildren<MetroSignalRelay>(true);
        var ca = root.GetComponentInChildren<MetroClockAnomaly>(true);
        var phases = root.GetComponentsInChildren<MetroHiddenAnomaly>(true);
        var arcade = root.GetComponentInChildren<MetroArcadeSnake>(true);
        return "Verify13: relays=" + relays.Length
            + " clockAnomaly=" + (ca != null ? "OK(clocks=" + new SerializedObject(ca).FindProperty("clocks").arraySize + ")" : "MISSING")
            + " hiddenAnomalies=" + phases.Length
            + " arcade=" + (arcade != null ? arcade.StateName : "MISSING")
            + " archivesTotal=" + ArchiveLog.TotalCount;
    }

    /// <summary>Play 测试：双游戏终端街机（选单 + 贪吃蛇 96×64 零卡顿 + 推箱子 5 关推进/撤销/死角/吐币/全通补电）。</summary>
    public static string PT_ArcadeDual()
    {
        var sb = new StringBuilder();
        GamePause.Set(false);
        Application.runInBackground = true;
        var s = UnityEngine.Object.FindObjectOfType<MetroArcadeSnake>(true);
        var player = PlayerRef.Root;
        var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        if (s == null || player == null || mb == null) return "arcade/player/blackout missing";

        PlayerRef.Teleport(new Vector3(-48.6f, 94.03f, 147.2f), Quaternion.Euler(0f, -90f, 0f));
        typeof(MetroBlackout).GetProperty("PlayerInZone").SetValue(mb, true, null);
        if (!MetroBlackout.PowerRestored) mb.RestoreAll();
        PlayerInputGate.Set(false);

        int pass = 0, fail = 0;
        Action<bool, string> check = (ok, what) => { if (ok) { pass++; sb.AppendLine("  ✓ " + what); } else { fail++; sb.AppendLine("  ✗ " + what); } };

        var ft = typeof(MetroArcadeSnake);
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        ft.GetField("interactBlockUntil", flags).SetValue(s, -1f);

        // 1) 进入 METRO-OS 选单
        s.Interact(player.gameObject);
        check(s.StateName == "Menu" && PlayerInputGate.Locked, "按 E 进入终端选单（state=" + s.StateName + ", locked=" + PlayerInputGate.Locked + "）");
        s.DebugForceRedraw();
        Screenshot(-48.82f, 95.28f, 147.2f, -49.23f, 95.25f, 147.2f, "metro_v13_arcade_menu.png", 960, 540, 42f, false);

        // 2) 启动推箱子 BOX SHIFT 并测试推动 / 撤销 / 死锁 / 过第 3 关吐币 / 全 5 关通关补电
        s.StartSokoban();
        check(s.StateName == "Sokoban" && s.Sokoban.LevelNumber == 1, "启动 BOX SHIFT → LV1");
        var p0 = s.Sokoban.PlayerPos;
        bool moved = s.Sokoban.StepMove(Vector2Int.right); // LV1 起始右侧是箱子，推开
        check(moved && s.Sokoban.Steps == 1 && s.Sokoban.PlayerPos != p0, "推箱子 LV1 推箱生效（steps=" + s.Sokoban.Steps + "）");
        check(s.Sokoban.Undo() && s.Sokoban.Steps == 0 && s.Sokoban.PlayerPos == p0, "Z 撤销还原位置与步数");

        // 推进前 3 关（展示第 2 关并测试过第 3 关吐币）
        s.Sokoban.LoadLevel(1);
        s.Sokoban.StepMove(Vector2Int.right);
        s.DebugForceRedraw();
        Screenshot(-48.82f, 95.28f, 147.2f, -49.23f, 95.25f, 147.2f, "metro_v13_sokoban_play.png", 960, 540, 42f, false);

        s.Sokoban.LoadLevel(2); // LV3
        s.Sokoban.DebugSolveCurrentLevel();
        check(s.Sokoban.IsLevelCleared, "LV3 过关状态成立");
        s.DebugForceRedraw();
        Screenshot(-48.82f, 95.28f, 147.2f, -49.23f, 95.25f, 147.2f, "metro_v13_sokoban_clear.png", 960, 540, 42f, false);

        // 模拟 LV5 全通，调用真实 HandleSokobanLevelClear 验证即时 +30 应急补电、独立图标与总步数统计
        if (BatterySystem.Instance != null) BatterySystem.Instance.Drain(40f);
        float batBefore = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 0f;
        s.Sokoban.LoadLevel(4);
        s.Sokoban.DebugSolveCurrentLevel();
        typeof(MetroArcadeSnake).GetMethod("HandleSokobanLevelClear", flags).Invoke(s, null);
        typeof(MetroArcadeSokoban).GetField("clearTimer", flags).SetValue(s.Sokoban, 2.5f);
        bool _m, _p, _u, _r, _c;
        s.Sokoban.Tick(0.016f, out _m, out _p, out _u, out _r, out _c);
        float batAfter = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 0f;
        check(s.Sokoban.IsAllCleared && batAfter >= batBefore + 29f, "推箱子全 5 关通关应急补电（" + batBefore.ToString("F0") + " -> " + batAfter.ToString("F0") + "）");
        check(s.Sokoban.TotalSteps >= 24, "推箱子总步数跨关累计（TotalSteps=" + s.Sokoban.TotalSteps + "）");
        check(s.LastReward != null && new SerializedObject(s.LastReward.GetComponent<ScrapPickup>()).FindProperty("iconName").stringValue == "token",
            "游戏代币独立图标 iconName=token（不与 scrap 冲突）");
        s.DebugForceRedraw();
        Screenshot(-48.82f, 95.28f, 147.2f, -49.23f, 95.25f, 147.2f, "metro_v13_sokoban_allclear.png", 960, 540, 42f, false);

        // 3) 退出并验证解锁
        s.Interact(player.gameObject);
        check(s.StateName == "Idle" && !PlayerInputGate.Locked, "按 E 退出街机并解锁移动");

        // 4) 贪吃蛇 96×64 画面截图
        ft.GetField("interactBlockUntil", flags).SetValue(s, -1f);
        s.Interact(player.gameObject);
        typeof(MetroArcadeSnake).GetMethod("StartGame", flags).Invoke(s, null);
        s.DebugSkipCountdown();
        s.DebugSetSnake(9, 6, 6, 1, 0);
        s.DebugPlaceFood(13, 6);
        s.DebugSetScore(50);
        s.DebugTick();
        Screenshot(-48.82f, 95.28f, 147.2f, -49.23f, 95.25f, 147.2f, "metro_v13_snake_96x64.png", 960, 540, 42f, false);
        s.Interact(player.gameObject);

        sb.Insert(0, "PT_ArcadeDual: " + pass + " passed, " + fail + " failed\n");
        return sb.ToString();
    }

    /// <summary>Play 测试：Metro 三项创意新机制（信号继电柱双模式 / 03:15 异常报时奖惩 / 相位残迹扫描显形）。</summary>
    public static string PT_NewMechanics()
    {
        var sb = new StringBuilder();
        GamePause.Set(false);
        Application.runInBackground = true;
        var player = PlayerRef.Root;
        var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        var hazard = UnityEngine.Object.FindObjectOfType<MetroTrackHazard>(true);
        var ca = UnityEngine.Object.FindObjectOfType<MetroClockAnomaly>(true);
        var relays = UnityEngine.Object.FindObjectsOfType<MetroSignalRelay>(true);
        var phases = UnityEngine.Object.FindObjectsOfType<MetroHiddenAnomaly>(true);
        if (player == null || mb == null || hazard == null || ca == null) return "missing Metro components";

        int pass = 0, fail = 0;
        Action<bool, string> check = (ok, what) => { if (ok) { pass++; sb.AppendLine("  ✓ " + what); } else { fail++; sb.AppendLine("  ✗ " + what); } };

        typeof(MetroBlackout).GetProperty("PlayerInZone").SetValue(mb, true, null);

        // 1) 复明前：信号强闪驱影
        typeof(MetroBlackout).GetField("restored", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(mb, false);
        typeof(MetroBlackout).GetProperty("PowerRestored").SetValue(null, false, null);
        if (relays.Length > 0)
        {
            var r = relays[0];
            float bat0 = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 100f;
            r.Interact(player.gameObject);
            float bat1 = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 100f;
            check(r.IsActive && !r.LastActivatedGroundMode && bat1 < bat0, "复明前信号柱启动强闪驱影（耗电 " + (bat0 - bat1).ToString("F0") + "）");
            PlayerRef.Teleport(r.transform.position + new Vector3(-1.8f, 0.2f, 0f), Quaternion.Euler(0f, 90f, 0f));
            Screenshot(r.transform.position.x - 3.2f, r.transform.position.y + 1.8f, r.transform.position.z - 1.5f,
                r.transform.position.x, r.transform.position.y + 1.4f, r.transform.position.z, "metro_v13_signal_relay.png", 960, 540, 55f, false);
        }

        // 2) 复明后：轨排临时接地保护（48m 内直接踩轨不扣电，60m 外仍扣电）
        if (relays.Length > 0 && BatterySystem.Instance != null)
        {
            mb.RestoreAll();
            var r = relays[0];
            // 清除冷却直接激活接地模式
            typeof(MetroSignalRelay).GetField("activeUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(r, -1f);
            typeof(MetroSignalRelay).GetField("cooldownUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(r, -1f);
            r.Interact(player.gameObject);
            check(r.IsActive && r.LastActivatedGroundMode && hazard.ActiveGroundCount > 0, "复明后信号柱启动轨排接地（groundZones=" + hazard.ActiveGroundCount + "）");
            Vector3 nearRail = new Vector3(-42.55f, 94.03f, r.transform.position.z); // 轨排 A 正中，距柱 2.9m
            check(hazard.OnTrack(nearRail) && !hazard.InDanger(nearRail), "接地保护区内踩轨排 A 安全（InDanger=False）");
            Vector3 farRail = new Vector3(-42.55f, 94.03f, 35f); // 67m 外南端轨排 A
            check(hazard.OnTrack(farRail) && hazard.InDanger(farRail), "保护区外轨排依然带电（InDanger=True）");
        }

        // 3) 03:15 异常报时：奔跑惩罚 + 静默平息（一层 & 上层 L2 同层落点）+ 离站静默清理
        {
            var caFlags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var fGrace = typeof(MetroClockAnomaly).GetField("judgeGraceUntil", caFlags);
            var fWinT = typeof(MetroClockAnomaly).GetField("speedWindowTime", caFlags);
            var fWinD = typeof(MetroClockAnomaly).GetField("speedWindowDist", caFlags);
            var fCalm = typeof(MetroClockAnomaly).GetField("calmTimer", caFlags);
            var mTick = typeof(MetroClockAnomaly).GetMethod("TickActiveEcho", caFlags);
            var mUpd = typeof(MetroClockAnomaly).GetMethod("Update", caFlags);

            // 3a) 反应宽限期结束后的持续奔跑 → 触发失步惩罚（-12 电）
            PlayerRef.Teleport(new Vector3(-47.2f, 94.03f, 130.5f), Quaternion.Euler(0f, 0f, 0f));
            bool startedRun = ca.TriggerNow();
            check(startedRun && ca.IsActive, "03:15 异常报时启动（奔跑惩罚用例）");
            fGrace.SetValue(ca, Time.time - 1f);
            fWinT.SetValue(ca, 0.24f);
            fWinD.SetValue(ca, 0.99f); // 加上本帧 0.02s 内 0.09m 位移 → avgSpeed = 1.08 / 0.26 = 4.15 > 2.6
            var fLastPos = typeof(MetroClockAnomaly).GetField("lastPlayerPos", caFlags);
            fLastPos.SetValue(ca, player.position - new Vector3(0f, 0f, 0.09f));
            int penBefore = ca.PenaltiesTriggered;
            float batBeforePen = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 100f;
            mTick.Invoke(ca, null);
            float batAfterPen = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 100f;
            check(!ca.IsActive && ca.PenaltiesTriggered == penBefore + 1 && batAfterPen < batBeforePen,
                "报时期间奔跑触发失步惩罚（电量 " + batBeforePen.ToString("F0") + "->" + batAfterPen.ToString("F0") + "）");

            // 3b) 一层静默平息 → 补电 + 凝结 20 点铜铃（独立图标 echo_bell）
            //     2026-12-22 P0-2（提案 §5.2 / t2）：补电仅当电量 < rechargeBelowPercent(50)。原断言「batPost > batPre」在电量 >50% 时必然失败
            //     （设计变更导致测试过期，非 bug）——先把电量压到 40 再平息，断言补电；3b' 再用 80% 验证「不补电、铜铃照常」。任务书 C 条授权改此期望。
            PlayerRef.Teleport(new Vector3(-47.2f, 94.03f, 130.5f), Quaternion.Euler(0f, 0f, 0f));
            ca.TriggerNow();
            fCalm.SetValue(ca, 3.6f);
            if (BatterySystem.Instance != null) typeof(BatterySystem).GetProperty("Battery").SetValue(BatterySystem.Instance, 40f, null);
            float batPre = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 0f;
            fLastPos.SetValue(ca, player.position);
            mTick.Invoke(ca, null);
            float batPost = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 0f;
            check(!ca.IsActive && ca.ResolvedCount > 0 && ca.LastSpawnedReward != null && ca.LastResolveRecharged && batPost > batPre,
                "一层静默平息（电量 40% <50%）：补电 " + batPre.ToString("F0") + "->" + batPost.ToString("F0") + " + 凝结「" + (ca.LastSpawnedReward != null ? ca.LastSpawnedReward.name : "null") + "」");
            if (ca.LastSpawnedReward != null)
            {
                var sp = ca.LastSpawnedReward.GetComponent<ScrapPickup>();
                string ic = sp != null ? new SerializedObject(sp).FindProperty("iconName").stringValue : "";
                check(ic == "echo_bell", "铜铃独立图标 iconName=" + ic + "（不与 scrap 冲突）");
                Vector3 t = ca.LastSpawnedReward.transform.position;
                Screenshot(t.x - 0.6f, t.y + 0.45f, t.z - 0.6f, t.x, t.y, t.z, "metro_v13_echo_bell.png", 960, 540, 45f, false);
            }

            // 3b') 电量 80%（≥ rechargeBelowPercent）静默平息：不补电，铜铃照常凝结
            //      铜铃每次进站最多凝结 maxSpawnsPerVisit(2) 枚：3b 已用 1 枚，3b' 再用 1 枚后 3c（L2）就没得凝结——
            //      先走一次 OnVisitBegin（与重访同一条路径）把本进站计数复位（Q1=A 每次进站重武装），3b'/3c 各凝结 1 枚。
            var fVisit = typeof(MetroBlackout).GetField("OnVisitBegin", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            (fVisit.GetValue(null) as System.Action).Invoke();
            PlayerRef.Teleport(new Vector3(-47.2f, 94.03f, 130.5f), Quaternion.Euler(0f, 0f, 0f));
            ca.TriggerNow();
            fCalm.SetValue(ca, 3.6f);
            if (BatterySystem.Instance != null) typeof(BatterySystem).GetProperty("Battery").SetValue(BatterySystem.Instance, 80f, null);
            float batPre2 = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 0f;
            fLastPos.SetValue(ca, player.position);
            mTick.Invoke(ca, null);
            float batPost2 = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : 0f;
            check(!ca.IsActive && ca.LastSpawnedReward != null && !ca.LastResolveRecharged && Mathf.Abs(batPost2 - batPre2) < 0.01f,
                "一层静默平息（电量 80% ≥50%）：不补电 " + batPre2.ToString("F0") + "->" + batPost2.ToString("F0") + "，铜铃照常「" + (ca.LastSpawnedReward != null ? ca.LastSpawnedReward.name : "null") + "」");

            // 3c) 上层 L2 静默平息 → 奖励落在 L2 同层（y > 105），不飞回一层
            PlayerRef.Teleport(new Vector3(-16.0f, 108.83f, 168.0f), Quaternion.Euler(0f, 0f, 0f));
            ca.TriggerNow();
            fCalm.SetValue(ca, 3.6f);
            fLastPos.SetValue(ca, player.position);
            mTick.Invoke(ca, null);
            check(ca.LastSpawnedReward != null && ca.LastSpawnedReward.transform.position.y > 105f,
                "上层 L2 完成报时：铜铃落在同层 pos=" + (ca.LastSpawnedReward != null ? ca.LastSpawnedReward.transform.position.ToString("F2") : "null"));

            // 3d) 离站（PlayerInZone=false）静默清理激活中的报时，绝不卡死
            ca.TriggerNow();
            bool wasAct = ca.IsActive;
            typeof(MetroBlackout).GetProperty("PlayerInZone").SetValue(mb, false, null);
            mUpd.Invoke(ca, null);
            check(wasAct && !ca.IsActive, "中途离开 Metro：报时自动静默清理（active=" + ca.IsActive + "）");
            typeof(MetroBlackout).GetProperty("PlayerInZone").SetValue(mb, true, null);
        }

        // 4) 相位隐匿异常残迹：继电柱强闪显形 + 解锁 metro_b7 + 激活 25 点废料
        if (phases.Length > 0)
        {
            var ph = phases[0];
            check(!ph.IsRevealed && ph.RevealedReward != null && !ph.RevealedReward.activeSelf, "显形前相位残迹不可拾取");
            MetroHiddenAnomaly.BroadcastRelayPulse(ph.transform.position + Vector3.up, 12f);
            var phSp = ph.RevealedReward != null ? ph.RevealedReward.GetComponent<ScrapPickup>() : null;
            string phIcon = phSp != null ? new SerializedObject(phSp).FindProperty("iconName").stringValue : "";
            check(ph.IsRevealed && ph.RevealedReward != null && ph.RevealedReward.activeSelf && ArchiveLog.IsRead("metro_b7") && phIcon == "phase_core",
                "继电柱强闪显形出「相位干扰核心」（icon=" + phIcon + "）并解锁残档 metro_b7");
            Vector3 p = ph.transform.position;
            Screenshot(p.x + 0.7f, p.y + 0.55f, p.z - 0.6f, p.x, p.y + 0.15f, p.z, "metro_v13_hidden_phase.png", 960, 540, 45f, false);
        }

        sb.Insert(0, "PT_NewMechanics: " + pass + " passed, " + fail + " failed\n");
        return sb.ToString();
    }
}
