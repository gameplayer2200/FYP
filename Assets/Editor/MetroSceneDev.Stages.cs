using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 2/3）：阶段 3~7 场景搭建、视觉修正与程序音效合成。
/// </summary>
public static partial class MetroSceneDev
{
    private static T EnsureComp<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    // ================= 阶段 3：尾节车厢 + 氛围 =================

    /// <summary>阶段3：隧道A 塌方前拼装尾节车厢（战利品区，复明解锁）+ 环境音频。</summary>
    public static string Stage3_Carriage()
    {
        var sb = new StringBuilder();
        var car = EnsureChild(GameRoot(), "尾节车厢");
        var mat = GetSealMaterial();

        System.Action<string, Vector3, Vector3> mk = (string n, Vector3 c, Vector3 s) =>
        {
            if (car.Find(n) != null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(car, false);
            go.transform.position = c;
            go.transform.localScale = s;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
        };
        mk("车厢_地板", new Vector3(-41.5f, 0.3f, 175f), new Vector3(2.7f, 0.3f, 10f));
        mk("车厢_左墙", new Vector3(-42.75f, 1.75f, 175f), new Vector3(0.15f, 2.6f, 10f));
        mk("车厢_右墙", new Vector3(-40.25f, 1.75f, 175f), new Vector3(0.15f, 2.6f, 10f));
        mk("车厢_顶", new Vector3(-41.5f, 3.1f, 175f), new Vector3(2.9f, 0.18f, 10f));
        mk("车厢_尾墙", new Vector3(-41.5f, 1.75f, 180f), new Vector3(2.7f, 2.6f, 0.15f));
        mk("门框_左柱", new Vector3(-42.75f, 1.6f, 170f), new Vector3(0.2f, 2.6f, 0.2f));
        mk("门框_右柱", new Vector3(-40.65f, 1.6f, 170f), new Vector3(0.2f, 2.6f, 0.2f));
        mk("门框_楣", new Vector3(-41.7f, 2.75f, 170f), new Vector3(2.3f, 0.3f, 0.2f));

        var hingeT = car.Find("端门_铰链");
        if (hingeT == null)
        {
            var hinge = new GameObject("端门_铰链");
            hinge.transform.SetParent(car, false);
            hinge.transform.position = new Vector3(-42.65f, 1.55f, 170f);
            var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "端门_门板";
            leaf.transform.SetParent(hinge.transform, false);
            leaf.transform.localPosition = new Vector3(0.95f, 0f, 0f);
            leaf.transform.localScale = new Vector3(1.9f, 2.5f, 0.1f);
            leaf.GetComponent<Renderer>().sharedMaterial = mat;
            var door = hinge.AddComponent<PowerLockedDoor>();
            SetPrivate(door, "doorLeaf", leaf.transform);
            SetPrivate(door, "blockingCollider", leaf.GetComponent<Collider>());
            SetText(hinge.AddComponent<InteractionLabel>(), "text", "车厢门");
            sb.AppendLine("door ok");
        }

        if (car.Find("车厢灯") == null)
        {
            var lg = new GameObject("车厢灯");
            lg.transform.SetParent(car, false);
            lg.transform.position = new Vector3(-41.5f, 2.85f, 175f);
            var pl = lg.AddComponent<Light>();
            pl.type = LightType.Point; pl.range = 6f; pl.intensity = 1.1f;
            pl.color = new Color(1f, 0.9f, 0.7f);
            var powered = lg.AddComponent<PoweredLight>();
            SetPrivate(powered, "lamp", pl);
            sb.AppendLine("light ok");
        }

        var items = EnsureChild(GameRoot(), "Items");
        if (items.Find("Specimen_软盘2") == null)
        {
            var f2 = BuildFloppy("Specimen_软盘2", new Vector3(-41.9f, 0.95f, 178.5f), 40f);
            f2.transform.SetParent(items, true);
            f2.AddComponent<SpecimenPickup>();
            SetText(f2.AddComponent<InteractionLabel>(), "text", "回收异常物·软盘");
            sb.AppendLine("floppy2 ok(procedural)");
        }
        mk("战利品_木箱1", new Vector3(-42.1f, 0.85f, 178.4f), new Vector3(0.75f, 0.75f, 0.75f));
        mk("战利品_木箱2", new Vector3(-40.9f, 0.7f, 176.8f), new Vector3(0.55f, 0.55f, 0.55f));

        sb.AppendLine(PlaceAudio("3D_DeepRattle", new Vector3(-55f, 2.5f, 90f)));
        sb.AppendLine(PlaceAudio("3D_WindHowl", new Vector3(-41f, 3f, 50f)));
        sb.AppendLine(PlaceAudio("3D_Taps", new Vector3(-12f, 16f, 180f)));

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return sb.ToString();
    }

    private static string PlaceAudio(string prefabName, Vector3 pos)
    {
        var guids = AssetDatabase.FindAssets(prefabName + " t:Prefab");
        if (guids.Length == 0) return prefabName + " NOT FOUND";
        var path = AssetDatabase.GUIDToAssetPath(guids[0]);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (src == null) return prefabName + " LOAD FAIL";
        var audio = EnsureChild(GameRoot(), "音频");
        if (audio.Find(prefabName) != null) return prefabName + " exists";
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = prefabName;
        go.transform.SetParent(audio, false);
        go.transform.position = pos;
        return prefabName + " ok @" + path;
    }

    // ================= 视觉修正批次 1~2 =================

    public static string FixPass1()
    {
        var sb = new StringBuilder();
        var items = EnsureChild(GameRoot(), "Items");

        var f1 = items.Find("Specimen_软盘1");
        if (f1 != null) { f1.position = new Vector3(-48f, 1.22f, 128f); sb.AppendLine("floppy1 moved"); }
        var bodyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroFloppy_Body.mat");
        if (bodyMat != null) bodyMat.SetColor("_EmissionColor", new Color(0.12f, 0.35f, 0.55f));

        var cs = items.Find("充电桩_Metro");
        if (cs != null)
        {
            cs.position = new Vector3(-39.2f, 0.32f, 131f);
            cs.rotation = Quaternion.Euler(0f, -90f, 0f);
            if (items.parent.Find("充电桩_底座") == null)
            {
                var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baseGo.name = "充电桩_底座";
                baseGo.transform.SetParent(GameRoot(), false);
                baseGo.transform.position = new Vector3(-39.2f, 0.16f, 131f);
                baseGo.transform.localScale = new Vector3(1f, 0.32f, 1f);
                baseGo.GetComponent<Renderer>().sharedMaterial = GetSealMaterial();
            }
            sb.AppendLine("charger moved");
        }

        var puzzle = EnsureChild(GameRoot(), "配电室");
        if (puzzle.Find("配电室工作灯") == null)
        {
            var wl = new GameObject("配电室工作灯").AddComponent<Light>();
            wl.transform.SetParent(puzzle, false);
            wl.transform.position = new Vector3(-46.2f, 3.7f, 31.8f);
            wl.type = LightType.Point; wl.range = 6.5f; wl.intensity = 1.2f;
            wl.color = new Color(1f, 0.8f, 0.55f);
        }
        if (puzzle.Find("平台支腿1") == null)
        {
            for (int i = 0; i < 2; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "平台支腿" + (i + 1);
                leg.transform.SetParent(puzzle, false);
                leg.transform.position = new Vector3(-47.2f + i * 2.6f, 0.95f, 32.9f);
                leg.transform.localScale = new Vector3(0.22f, 1.9f, 0.22f);
                leg.GetComponent<Renderer>().sharedMaterial = GetSealMaterial();
            }
        }
        Color[] wc = { new Color(0.9f, 0.15f, 0.1f), new Color(0.95f, 0.8f, 0.1f), new Color(0.2f, 0.45f, 1f) };
        for (int i = 0; i < 3; i++)
        {
            var wm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroWire_" + i + ".mat");
            if (wm != null) wm.SetColor("_EmissionColor", wc[i] * 0.85f);
        }
        sb.AppendLine("cabinet lit");

        var far = EnsureChild(GameRoot(), "异常").Find("对面的灯");
        if (far != null)
        {
            far.Find("灯珠").localScale = Vector3.one * 0.38f;
            var lamp = far.GetComponent<Light>();
            if (lamp != null) { lamp.intensity = 2.2f; lamp.range = 12f; }
            if (far.Find("灯罩") == null)
            {
                var hood = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hood.name = "灯罩";
                hood.transform.SetParent(far, false);
                hood.transform.localPosition = new Vector3(0f, 0.32f, 0f);
                hood.transform.localScale = new Vector3(0.55f, 0.2f, 0.55f);
                hood.GetComponent<Renderer>().sharedMaterial = GetSealMaterial();
                Object.DestroyImmediate(hood.GetComponent<Collider>());
            }
            var fm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroFarLight.mat");
            if (fm != null) fm.SetColor("_EmissionColor", new Color(1.1f, 1.6f, 1.6f));
            sb.AppendLine("far light boosted");
        }

        var meter = items.Find("道具_万用表");
        if (meter != null)
        {
            meter.localScale = meter.localScale * 1.6f;
            meter.position = new Vector3(-8f, 15.65f, 160.5f);
            if (meter.Find("指示灯") == null)
            {
                var bl = new GameObject("指示灯").AddComponent<Light>();
                bl.transform.SetParent(meter, false);
                bl.type = LightType.Point; bl.range = 2.6f; bl.intensity = 0.55f;
                bl.color = new Color(0.4f, 1f, 1f);
            }
            sb.AppendLine("meter boosted");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    public static string FixPass2()
    {
        var sb = new StringBuilder();
        var puzzle = EnsureChild(GameRoot(), "配电室");
        var wl = puzzle.Find("配电室工作灯");
        if (wl != null)
        {
            wl.position = new Vector3(-46.2f, 4.2f, 31.6f);
            var l = wl.GetComponent<Light>();
            if (l != null) { l.intensity = 2.2f; l.range = 9f; }
        }
        Color[] wc = { new Color(0.9f, 0.15f, 0.1f), new Color(0.95f, 0.8f, 0.1f), new Color(0.2f, 0.45f, 1f) };
        for (int i = 0; i < 3; i++)
        {
            var wm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroWire_" + i + ".mat");
            if (wm != null) wm.SetColor("_EmissionColor", wc[i] * 1.6f);
        }

        var far = EnsureChild(GameRoot(), "异常").Find("对面的灯");
        if (far != null)
        {
            far.Find("灯珠").localScale = Vector3.one * 0.7f;
            var lamp = far.GetComponent<Light>();
            if (lamp != null) { lamp.intensity = 3f; lamp.range = 14f; }
            var hood = far.Find("灯罩");
            if (hood != null)
            {
                hood.localPosition = new Vector3(0f, 0.55f, 0f);
                hood.localScale = new Vector3(0.95f, 0.25f, 0.95f);
            }
            var fm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroFarLight.mat");
            if (fm != null) fm.SetColor("_EmissionColor", new Color(1.4f, 2f, 2f));
            sb.AppendLine("farlight x2");
        }

        var items = EnsureChild(GameRoot(), "Items");
        var meter = items.Find("道具_万用表");
        if (meter != null)
        {
            var bl = meter.Find("指示灯");
            if (bl != null)
            {
                var bll = bl.GetComponent<Light>();
                if (bll != null) { bll.intensity = 1.2f; bll.range = 3.5f; }
            }
            if (meter.Find("屏幕") == null)
            {
                var scr = GameObject.CreatePrimitive(PrimitiveType.Cube);
                scr.name = "屏幕";
                scr.transform.SetParent(meter, false);
                scr.transform.localPosition = new Vector3(0f, 0.09f, 0.02f);
                scr.transform.localScale = new Vector3(0.12f, 0.07f, 0.015f);
                var smat = new Material(Shader.Find("Standard"));
                smat.color = new Color(0.1f, 0.3f, 0.3f);
                smat.EnableKeyword("_EMISSION");
                smat.SetColor("_EmissionColor", new Color(0.2f, 0.9f, 0.9f));
                AssetDatabase.CreateAsset(smat, "Assets/Material/MetroMeterScreen.mat");
                scr.GetComponent<Renderer>().sharedMaterial = smat;
                Object.DestroyImmediate(scr.GetComponent<Collider>());
            }
            sb.AppendLine("meter screen");
        }

        var car = EnsureChild(GameRoot(), "尾节车厢");
        if (car.Find("车厢门头灯") == null)
        {
            var hl = new GameObject("车厢门头灯").AddComponent<Light>();
            hl.transform.SetParent(car, false);
            hl.transform.position = new Vector3(-41.5f, 3.3f, 170.4f);
            hl.type = LightType.Point; hl.range = 5.5f; hl.intensity = 0.7f;
            hl.color = new Color(0.5f, 0.7f, 1f);
            sb.AppendLine("carriage headlight");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // ================= 阶段 4~6（历史保留） =================

    public static string Stage4_Fixes()
    {
        var mb = Object.FindObjectsOfType<MetroBlackout>(true);
        if (mb.Length == 0) return "no blackout";
        var so = new SerializedObject(mb[0]);
        so.FindProperty("zoneCenter").vector3Value = new Vector3(-34f, 104.9f, 125.75f);
        so.FindProperty("zoneSize").vector3Value = new Vector3(72f, 56f, 192.5f);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "zone fixed: y∈[76.9,132.9]";
    }

    public static string Stage4_Orders()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SpecimenLab.unity", OpenSceneMode.Additive);
        var wm = GameObject.Find("WorldManager");
        if (wm == null) { EditorSceneManager.CloseScene(scene, true); return "no WorldManager"; }
        var hud = wm.GetComponent<SpecimenHud>();
        if (hud != null) { hud.enabled = false; sb.AppendLine("SpecimenHud disabled"); }
        if (wm.GetComponent<OrderBoard>() == null) { wm.AddComponent<OrderBoard>(); sb.AppendLine("OrderBoard added (Lab)"); }
        EditorSceneManager.SaveScene(scene);
        EditorSceneManager.CloseScene(scene, true);

        var mg = GameObject.Find("MetroGameplay");
        if (mg != null && mg.GetComponent<OrderBoard>() == null)
        {
            mg.AddComponent<OrderBoard>();
            sb.AppendLine("OrderBoard added (Metro)");
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        return sb.ToString();
    }

    public static string Stage4_Anomalies()
    {
        var sb = new StringBuilder();
        var anom = EnsureChild(GameRoot(), "异常");
        var mb = Object.FindObjectsOfType<MetroBlackout>(true);
        var groups = Object.FindObjectsOfType<LightGroup>(true);
        if (mb.Length == 0 || groups.Length == 0) return "blackout/groups missing";
        Object[] groupObjs = groups;

        var stormGo = anom.Find("电磁风暴") != null ? anom.Find("电磁风暴").gameObject : new GameObject("电磁风暴");
        stormGo.transform.SetParent(anom, false);
        var storm = EnsureComp<EmfStormAnomaly>(stormGo);
        SetPrivate(storm, "blackout", mb[0]);
        SetPrivateArray(storm, "groups", groupObjs);
        sb.AppendLine("storm wired (" + groups.Length + " 组)");

        var ghostGo = anom.Find("幽灵进站") != null ? anom.Find("幽灵进站").gameObject : new GameObject("幽灵进站");
        ghostGo.transform.SetParent(anom, false);
        var ghost = EnsureComp<GhostArrivalEvent>(ghostGo);
        SetPrivate(ghost, "blackout", mb[0]);
        SetPrivateArray(ghost, "groups", groupObjs);

        var roarT = ghostGo.transform.Find("风压声");
        AudioSource roar = roarT != null ? roarT.GetComponent<AudioSource>() : null;
        if (roar == null)
        {
            var roarGo = new GameObject("风压声");
            roarGo.transform.SetParent(ghostGo.transform, false);
            roarGo.transform.localPosition = new Vector3(-41f, 1.6f, 55f);
            roar = roarGo.AddComponent<AudioSource>();
            roar.loop = true; roar.playOnAwake = false; roar.spatialBlend = 1f;
            roar.minDistance = 8f; roar.maxDistance = 90f; roar.rolloffMode = AudioRolloffMode.Linear; roar.volume = 0f;
        }
        SetPrivate(ghost, "roar", roar);
        sb.AppendLine("ghost wired");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return sb.ToString();
    }

    public static string Stage4_StormSfx(string clipPath)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        if (clip == null) return "clip NOT FOUND: " + clipPath;
        var stormGo = EnsureChild(GameRoot(), "异常").Find("电磁风暴");
        if (stormGo == null) return "电磁风暴 GO missing";
        var sfxT = stormGo.transform.Find("干扰声");
        AudioSource src = sfxT != null ? sfxT.GetComponent<AudioSource>() : null;
        if (src == null)
        {
            var go = new GameObject("干扰声");
            go.transform.SetParent(stormGo, false);
            src = go.AddComponent<AudioSource>();
            src.loop = true; src.playOnAwake = false; src.spatialBlend = 0f; src.volume = 0.55f;
        }
        src.clip = clip;
        SetPrivate(stormGo.GetComponent<EmfStormAnomaly>(), "sfx", src);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "storm sfx wired: " + clipPath;
    }

    public static string Stage4_MakeSfx()
    {
        const int sr = 44100;
        string dir = "Assets/Audio/Metro";
        if (!AssetDatabase.IsValidFolder("Assets/Audio")) AssetDatabase.CreateFolder("Assets", "Audio");
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Audio", "Metro");

        int n1 = sr * 10;
        var d1 = new float[n1];
        var rng = new System.Random(42);
        float spike = 0f; int spikeLeft = 0;
        for (int i = 0; i < n1; i++)
        {
            float t = i / (float)sr;
            float buzz = Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.16f + Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.06f;
            float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.16f;
            if (spikeLeft <= 0 && rng.NextDouble() < 0.0015) { spikeLeft = (int)(sr * rng.Next(3, 15) / 100f) + 40; spike = 1f; }
            if (spikeLeft > 0) { spike *= 0.86f; spikeLeft--; }
            d1[i] = Mathf.Clamp(buzz + noise + spike * ((float)rng.NextDouble() * 2f - 1f) * 0.7f, -1f, 1f);
        }
        WriteWav(dir + "/emf_storm.wav", d1, sr);

        int n2 = sr * 20;
        var d2 = new float[n2];
        float brown = 0f, lp = 0f;
        for (int i = 0; i < n2; i++)
        {
            float t = i / (float)sr;
            brown = Mathf.Clamp(brown + ((float)rng.NextDouble() * 2f - 1f) * 0.02f, -0.6f, 0.6f);
            lp += (brown - lp) * 0.045f;
            float pulse = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.37f * t);
            d2[i] = Mathf.Clamp(lp * 1.9f * pulse, -1f, 1f);
        }
        WriteWav(dir + "/arrival_pressure.wav", d2, sr);

        AssetDatabase.Refresh();
        return "sfx written: emf_storm.wav + arrival_pressure.wav";
    }

    public static string Stage4_RoarSfx()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/arrival_pressure.wav");
        if (clip == null) return "arrival_pressure.wav NOT FOUND";
        var roarT = EnsureChild(GameRoot(), "异常").Find("幽灵进站");
        if (roarT == null) return "幽灵进站 GO missing";
        var src = roarT.Find("风压声");
        if (src == null) return "风压声 source missing";
        src.GetComponent<AudioSource>().clip = clip;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "roar = arrival_pressure";
    }

    public static string Stage5_Wiring()
    {
        var sb = new StringBuilder();
        var root = GameRoot();
        var mb = Object.FindObjectsOfType<MetroBlackout>(true);
        var groups = Object.FindObjectsOfType<LightGroup>(true);
        Object[] groupObjs = groups;
        var doorGo = FindMetroDoor();
        var exitDoor = doorGo != null ? doorGo.GetComponentInChildren<AnywhereDoor>(true) : null;
        if (mb.Length == 0 || exitDoor == null) return "blackout/exitDoor missing";

        var timerT = root.Find("撤离计时器");
        GameObject timerGo = timerT != null ? timerT.gameObject : new GameObject("撤离计时器");
        timerGo.transform.SetParent(root, false);
        var timer = EnsureComp<ExtractionTimer>(timerGo);
        SetPrivate(timer, "blackout", mb[0]);
        SetPrivate(timer, "exitDoor", exitDoor);
        sb.AppendLine("timer wired -> " + doorGo.name);

        var items = EnsureChild(root, "Items");
        if (GameObject.Find("道具_手电筒_Metro") == null && items.Find("道具_手电筒_Metro") == null)
        {
            var fl = InstantiateModel("Assets/Art/Props/Exploration/Flashlight/Flashlight.fbx", "道具_手电筒_Metro",
                new Vector3(-46.2f, 94.85f, 130.6f), 0.3f, 120f);
            if (fl != null)
            {
                fl.transform.SetParent(items, true);
                fl.AddComponent<FlashlightPickup>();
                SetText(fl.AddComponent<InteractionLabel>(), "text", "拾取手电筒");
                sb.AppendLine("flashlight(Metro) ok");
            }
        }

        var anom = EnsureChild(root, "异常");
        var chalkT = anom.Find("粉笔箭头");
        GameObject chalkGo = chalkT != null ? chalkT.gameObject : new GameObject("粉笔箭头");
        chalkGo.transform.SetParent(anom, false);
        chalkGo.transform.position = new Vector3(-41.5f, 94.12f, 125f);
        var chalk = EnsureComp<ChalkTrail>(chalkGo);
        var so = new SerializedObject(chalk);
        var pts = so.FindProperty("localPoints");
        pts.arraySize = 6;
        for (int i = 0; i < 6; i++)
            pts.GetArrayElementAtIndex(i).vector3Value = new Vector3((i % 2 == 0 ? -0.6f : 0.6f), 0f, -12f - i * 14f);
        so.FindProperty("scareCenter").vector3Value = new Vector3(0f, 2f, 50f);
        so.FindProperty("scareSize").vector3Value = new Vector3(8f, 5f, 14f);
        so.ApplyModifiedPropertiesWithoutUndo();
        SetPrivate(chalk, "blackout", mb[0]);
        SetPrivateArray(chalk, "groups", groupObjs);
        sb.AppendLine("chalk wired");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return sb.ToString();
    }

    public static string Stage6_Hud()
    {
        var sb = new StringBuilder();
        var mg = GameObject.Find("MetroGameplay");
        if (mg != null)
        {
            if (mg.GetComponent<DutyBriefing>() == null) mg.AddComponent<DutyBriefing>();
            sb.AppendLine("Briefing@Metro");
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        return sb.ToString();
    }

    public static string Stage6_MetroArchive()
    {
        var sb = new StringBuilder();
        var items = EnsureChild(GameRoot(), "Items");
        var f1 = items.Find("Specimen_软盘1");
        if (f1 != null)
        {
            var so = new SerializedObject(f1.GetComponent<SpecimenPickup>());
            so.FindProperty("specimenName").stringValue = "值班员的备份";
            so.FindProperty("flavor").stringValue = "标签写着\"别再弄丢了\"，可谁会弄丢一块绑在钥匙上的软盘";
            so.ApplyModifiedPropertiesWithoutUndo();
            sb.AppendLine("软盘1 档案 ok");
        }
        var f2 = items.Find("Specimen_软盘2");
        if (f2 != null)
        {
            var so = new SerializedObject(f2.GetComponent<SpecimenPickup>());
            so.FindProperty("specimenName").stringValue = "末班车的行车记录";
            so.FindProperty("flavor").stringValue = "最后一班的司机日志——到站时间是明天";
            so.ApplyModifiedPropertiesWithoutUndo();
            sb.AppendLine("软盘2 档案 ok");
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return sb.ToString();
    }
}
