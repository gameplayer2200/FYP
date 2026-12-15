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

    // ================= 阶段 7：Metro 全面升级（重构接线 + 五大新玩法 + 音效） =================

    /// <summary>合成阶段 7 所需的 7 条工业与心理恐怖音效 WAV。</summary>
    public static string Stage7_MakeUpgradeSfx()
    {
        const int sr = 44100;
        string dir = "Assets/Audio/Metro";
        if (!AssetDatabase.IsValidFolder("Assets/Audio")) AssetDatabase.CreateFolder("Assets", "Audio");
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Audio", "Metro");
        var rng = new System.Random(2026);

        // 1. 敲门声（低沉木/金属空腔冲击 0.28s）
        {
            int n = (int)(sr * 0.28f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 22f);
                float body = Mathf.Sin(2f * Mathf.PI * 105f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * 215f * t) * 0.3f;
                float thud = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 65f) * 0.45f;
                d[i] = Mathf.Clamp((body + thud) * env * 1.1f, -1f, 1f);
            }
            WriteWav(dir + "/door_knock.wav", d, sr);
        }

        // 2. 电弧反冲（高压噼啪+60Hz过载 0.75s）
        {
            int n = (int)(sr * 0.75f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 4.5f);
                float zap = Mathf.Sin(2f * Mathf.PI * (120f + Mathf.Sin(t * 95f) * 40f) * t) * 0.35f;
                float crackle = (rng.NextDouble() < 0.25 ? ((float)rng.NextDouble() * 2f - 1f) : 0f) * 0.85f;
                d[i] = Mathf.Clamp((zap + crackle) * env, -1f, 1f);
            }
            WriteWav(dir + "/arc_shock.wav", d, sr);
        }

        // 3. 副闸/合闸机械重击 + 电流涌动（1.2s）
        {
            int n = (int)(sr * 1.2f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float clunk = Mathf.Sin(2f * Mathf.PI * 160f * t) * Mathf.Exp(-t * 32f) * 0.75f;
                float hum = (Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.14f)
                    * Mathf.Clamp01((t - 0.06f) * 4f) * Mathf.Exp(-Mathf.Max(0f, t - 0.35f) * 2.2f);
                d[i] = Mathf.Clamp(clunk + hum, -1f, 1f);
            }
            WriteWav(dir + "/breaker_surge.wav", d, sr);
        }

        // 4. 末班车供电过载警报（双频工业警笛 3.2s）
        {
            int n = (int)(sr * 3.2f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float pulse = Mathf.Sin(2f * Mathf.PI * 1.25f * t) > -0.15f ? 1f : 0.12f;
                float freq = Mathf.Lerp(420f, 560f, 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2.5f * t));
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * freq * 0.5f * t) * 0.2f;
                float fade = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((3.2f - t) * 3f);
                d[i] = Mathf.Clamp(tone * pulse * fade, -1f, 1f);
            }
            WriteWav(dir + "/last_train_alarm.wav", d, sr);
        }

        // 5. 暗影移位（低沉金属拖擦 0.7s）
        {
            int n = (int)(sr * 0.7f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float raw = ((float)rng.NextDouble() * 2f - 1f);
                lp += (raw - lp) * 0.08f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.7f));
                float metal = Mathf.Sin(2f * Mathf.PI * (280f - t * 90f) * t) * 0.18f;
                d[i] = Mathf.Clamp((lp * 1.4f + metal) * env, -1f, 1f);
            }
            WriteWav(dir + "/shadow_shift.wav", d, sr);
        }

        // 6. 强光逼退（高频静电嘶响衰减 0.9s）
        {
            int n = (int)(sr * 0.9f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 3.8f);
                float hiss = ((float)rng.NextDouble() * 2f - 1f) * 0.45f;
                float whine = Mathf.Sin(2f * Mathf.PI * (1400f - t * 900f) * t) * 0.28f;
                d[i] = Mathf.Clamp((hiss + whine) * env, -1f, 1f);
            }
            WriteWav(dir + "/shadow_repel.wav", d, sr);
        }

        // 7. 暗影掠袭（重低音惊吓刺点 0.85s）
        {
            int n = (int)(sr * 0.85f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 4.2f);
                float sub = Mathf.Sin(2f * Mathf.PI * (90f - t * 45f) * t) * 0.65f;
                float sting = Mathf.Sin(2f * Mathf.PI * 690f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 735f * t) * 0.22f;
                float burst = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 14f) * 0.5f;
                d[i] = Mathf.Clamp((sub + sting + burst) * env, -1f, 1f);
            }
            WriteWav(dir + "/shadow_ambush.wav", d, sr);
        }

        AssetDatabase.Refresh();
        return "Stage7 SFX written (7 clips in Assets/Audio/Metro/)";
    }

    /// <summary>
    /// 阶段 7：幂等搭建与接线 Metro 全套升级——
    /// ① 修复 ExtractionTimer & MetroLightController；② 上层副闸 + 配电误接惩罚音效；
    /// ③ 6 处废料(ScrapPickup) + 3 份前人残档(ArchivePickup)；
    /// ④ 归途敲击异常 + 末班车撤离冲刺 + 黑暗畏光潜行存在（10 锚点）。
    /// </summary>
    public static string Stage7_Upgrade()
    {
        var sb = new StringBuilder();
        var root = GameRoot();

        // 1) MetroBlackout + MetroLightController
        var mb = Object.FindObjectOfType<MetroBlackout>(true);
        if (mb == null) return "ERROR: MetroBlackout not found";
        var ctrl = EnsureComp<MetroLightController>(mb.gameObject);
        var groupsProp = new SerializedObject(mb).FindProperty("groups");
        var groupArr = new Object[groupsProp.arraySize];
        for (int i = 0; i < groupsProp.arraySize; i++) groupArr[i] = groupsProp.GetArrayElementAtIndex(i).objectReferenceValue;
        SetPrivateArray(ctrl, "groups", groupArr);
        SetPrivate(mb, "lightController", ctrl);
        sb.AppendLine("MetroLightController wired (" + groupArr.Length + " groups)");

        // 2) 修复 ExtractionTimer.exitDoor（指向 anywhere-door-Metro-A/Cube）
        var doorGo = FindMetroDoor();
        var exitDoor = doorGo != null ? doorGo.GetComponentInChildren<AnywhereDoor>(true) : null;
        var extTimer = Object.FindObjectOfType<ExtractionTimer>(true);
        if (extTimer != null && exitDoor != null)
        {
            SetPrivate(extTimer, "blackout", mb);
            SetPrivate(extTimer, "exitDoor", exitDoor);
            sb.AppendLine("ExtractionTimer FIXED -> " + doorGo.name + "/" + exitDoor.name);
        }
        else sb.AppendLine("WARN: ExtractionTimer or exitDoor missing");

        // 加载阶段 7 音效
        var clipKnock = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/door_knock.wav");
        var clipArc = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/arc_shock.wav");
        var clipSurge = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/breaker_surge.wav");
        var clipAlarm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/last_train_alarm.wav");
        var clipShift = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/shadow_shift.wav");
        var clipRepel = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/shadow_repel.wav");
        var clipAmbush = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/shadow_ambush.wav");

        // 3) 上层大厅 L2 辅助副闸（紧邻万用表对面东墙电箱位）
        var puzzle = EnsureChild(root, "配电室");
        Transform subT = puzzle.Find("上层副闸");
        GameObject subGo;
        if (subT == null)
        {
            subGo = new GameObject("上层副闸");
            subGo.transform.SetParent(puzzle, false);
            subGo.transform.position = new Vector3(-6.4f, 109.8f, 160.2f);
            subGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            // 占位工业闸箱（阶段 3 将用 Blender 精模整体替换外形，保留脚本与锚点）
            var box = InstantiateModel("Assets/Resources/Sourced/Models/power_box_01.fbx", "副闸_箱体",
                subGo.transform.position, 0.72f, -90f);
            if (box != null)
            {
                box.transform.SetParent(subGo.transform, true);
                foreach (var c in box.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }
            var col = subGo.AddComponent<BoxCollider>();
            col.size = new Vector3(0.65f, 0.9f, 0.45f);

            var lever = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lever.name = "副闸_拉杆";
            lever.transform.SetParent(subGo.transform, false);
            lever.transform.localPosition = new Vector3(0.18f, 0.05f, 0.22f);
            lever.transform.localScale = new Vector3(0.06f, 0.34f, 0.06f);
            Object.DestroyImmediate(lever.GetComponent<Collider>());
            var lmat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroBreakerLever.mat");
            if (lmat != null) lever.GetComponent<Renderer>().sharedMaterial = lmat;

            var led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            led.name = "副闸_指示灯";
            led.transform.SetParent(subGo.transform, false);
            led.transform.localPosition = new Vector3(-0.14f, 0.26f, 0.22f);
            led.transform.localScale = Vector3.one * 0.09f;
            Object.DestroyImmediate(led.GetComponent<Collider>());
            var ledMat = LoadOrCreateEmissiveMat("Assets/Material/MetroStatusLed.mat", new Color(0.25f, 0.25f, 0.25f), new Color(1.1f, 0.14f, 0.08f));
            led.GetComponent<Renderer>().sharedMaterial = ledMat;

            var subSrc = subGo.AddComponent<AudioSource>();
            subSrc.playOnAwake = false; subSrc.spatialBlend = 1f; subSrc.maxDistance = 24f;

            var sub = subGo.AddComponent<MetroSubBreaker>();
            SetPrivate(sub, "lever", lever.transform);
            SetPrivate(sub, "statusLed", led.GetComponent<Renderer>());
            SetPrivate(sub, "sfxSource", subSrc);
            SetPrivate(sub, "switchClip", clipSurge);
            SetText(subGo.AddComponent<InteractionLabel>(), "text", "合上上层副闸");
            sb.AppendLine("上层副闸 created @ (-4.85, 109.95, 161.4)");
        }
        else subGo = subT.gameObject;

        // 接线主配电柜 → 副闸 + 电弧/合闸音效 + 三线状态灯珠
        var cab = Object.FindObjectOfType<PowerCabinet>(true);
        if (cab != null)
        {
            var cabSrc = EnsureComp<AudioSource>(cab.gameObject);
            cabSrc.playOnAwake = false; cabSrc.spatialBlend = 1f; cabSrc.maxDistance = 30f;
            SetPrivate(cab, "subBreaker", subGo.GetComponent<MetroSubBreaker>());
            SetPrivate(cab, "sfxSource", cabSrc);
            SetPrivate(cab, "arcShockClip", clipArc);
            SetPrivate(cab, "restoreClip", clipSurge);
            sb.AppendLine("PowerCabinet wired -> subBreaker + arc/surge SFX");
        }

        // 4) 6 处可回收废料（ScrapPickup，接入实验室 SalvageShop 经济闭环）
        var scrapsRoot = EnsureChild(root, "废料");
        var scrapSpecs = new (string goName, string model, string disp, string icon, int pts, Vector3 pos, float size, float yaw)[]
        {
            ("废料_灭火器_上层西", "Assets/Resources/Sourced/Models/korean_fire_extinguisher_01.fbx", "废旧灭火器", "extinguisher", 10, new Vector3(-15.0f, 108.83f, 157.5f), 0.52f, 35f),
            ("废料_喇叭_上层东",   "Assets/Resources/Sourced/Models/Megaphone_01.fbx", "损毁的站台喇叭", "scrap", 8, new Vector3(-5.5f, 109.05f, 175.0f), 0.38f, 145f),
            ("废料_探头_上层L1",   "Assets/Resources/Sourced/Models/security_camera_01.fbx", "坠落的监控探头", "scrap", 10, new Vector3(-9.0f, 101.02f, 195.0f), 0.36f, -60f),
            ("废料_挂钟_隧道A",    "Assets/Resources/Sourced/Models/wall_clock.fbx", "停摆的站台挂钟", "scrap", 12, new Vector3(-44.0f, 94.18f, 85.0f), 0.42f, 20f),
            ("废料_防毒面具_隧道B", "Assets/Resources/Sourced/Models/old_gas_mask.fbx", "废弃检修面具", "scrap", 12, new Vector3(-54.5f, 94.52f, 112.0f), 0.38f, 110f),
            ("废料_收音机_车厢内",  "Assets/Resources/Sourced/Models/boombox.fbx", "损坏的值班收音机", "scrap", 15, new Vector3(-40.9f, 95.06f, 176.8f), 0.50f, -25f),
        };
        int scrapCreated = 0;
        foreach (var s in scrapSpecs)
        {
            if (scrapsRoot.Find(s.goName) != null) continue;
            var go = InstantiateModel(s.model, s.goName, s.pos, s.size, s.yaw);
            if (go == null) { sb.AppendLine("WARN scrap model missing: " + s.model); continue; }
            go.transform.SetParent(scrapsRoot, true);
            if (go.GetComponentInChildren<Collider>(true) == null)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = Vector3.one * 0.4f;
            }
            var sp = go.AddComponent<ScrapPickup>();
            var so = new SerializedObject(sp);
            so.FindProperty("scrapName").stringValue = s.disp;
            so.FindProperty("pointValue").intValue = s.pts;
            so.FindProperty("iconName").stringValue = s.icon;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetText(go.AddComponent<InteractionLabel>(), "text", "拾取 " + s.disp);
            scrapCreated++;
        }
        sb.AppendLine("Scraps created: " + scrapCreated + "/6");

        // 5) 3 份地铁前人残档（ArchivePickup，直接复用 ArchiveLog 已有 metro_b1 / metro_b2 / metro_b3）
        var archRoot = EnsureChild(root, "残档");
        var archSpecs = new (string goName, string entryId, string model, Vector3 pos, float size, float yaw)[]
        {
            ("残档_值班记录", "metro_b1", "Assets/Resources/Sourced/Models/clipboard.fbx", new Vector3(-44.8f, 94.09f, 136.5f), 0.34f, 40f),
            ("残档_配电纸条", "metro_b2", "Assets/Resources/Sourced/Models/clipboard.fbx", new Vector3(-45.0f, 96.04f, 32.4f), 0.34f, -25f),
            ("残档_末班残页", "metro_b3", "Assets/Resources/Sourced/Models/office_notepads.fbx", new Vector3(-55.0f, 94.09f, 160.0f), 0.42f, 15f),
        };
        int archCreated = 0;
        foreach (var a in archSpecs)
        {
            if (archRoot.Find(a.goName) != null) continue;
            var go = InstantiateModel(a.model, a.goName, a.pos, a.size, a.yaw);
            if (go == null) { sb.AppendLine("WARN archive model missing: " + a.model); continue; }
            go.transform.SetParent(archRoot, true);
            if (go.GetComponentInChildren<Collider>(true) == null)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = Vector3.one * 0.4f;
            }
            var ap = go.AddComponent<ArchivePickup>();
            var so = new SerializedObject(ap);
            so.FindProperty("entryId").stringValue = a.entryId;
            so.FindProperty("interactionRange").floatValue = 2.0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetText(go.AddComponent<InteractionLabel>(), "text", "阅读前人残档");
            archCreated++;
        }
        sb.AppendLine("Archives created: " + archCreated + "/3");

        // 6) 异常「归途敲击」（MetroKnockAnomaly）
        var anom = EnsureChild(root, "异常");
        var knockT = anom.Find("归途敲击");
        GameObject knockGo = knockT != null ? knockT.gameObject : new GameObject("归途敲击");
        knockGo.transform.SetParent(anom, false);
        var knock = EnsureComp<MetroKnockAnomaly>(knockGo);
        var knockSrcT = knockGo.transform.Find("敲门声源");
        AudioSource knockSrc = knockSrcT != null ? knockSrcT.GetComponent<AudioSource>() : null;
        if (knockSrc == null)
        {
            var ks = new GameObject("敲门声源");
            ks.transform.SetParent(knockGo.transform, false);
            knockSrc = ks.AddComponent<AudioSource>();
            knockSrc.playOnAwake = false; knockSrc.spatialBlend = 1f; knockSrc.minDistance = 2f; knockSrc.maxDistance = 36f;
        }
        SetPrivate(knock, "blackout", mb);
        if (exitDoor != null) SetPrivate(knock, "targetDoor", exitDoor);
        SetPrivate(knock, "knockSource", knockSrc);
        SetPrivate(knock, "knockClip", clipKnock);
        sb.AppendLine("MetroKnockAnomaly wired");

        // 7) 复明后「末班车撤离冲刺」（MetroLastTrainRush）
        var rushT = anom.Find("末班撤离冲刺");
        GameObject rushGo = rushT != null ? rushT.gameObject : new GameObject("末班撤离冲刺");
        rushGo.transform.SetParent(anom, false);
        var rush = EnsureComp<MetroLastTrainRush>(rushGo);
        var alarmSrc = EnsureComp<AudioSource>(rushGo);
        alarmSrc.playOnAwake = false; alarmSrc.spatialBlend = 0f; alarmSrc.volume = 0.72f;
        var f2Go = EnsureChild(root, "Items").Find("Specimen_软盘2");
        SetPrivate(rush, "blackout", mb);
        if (extTimer != null) SetPrivate(rush, "extractionTimer", extTimer);
        if (f2Go != null) SetPrivate(rush, "carriageSpecimen", f2Go.gameObject);
        SetPrivate(rush, "alarmSource", alarmSrc);
        SetPrivate(rush, "alarmClip", clipAlarm);
        sb.AppendLine("MetroLastTrainRush wired (specimen=" + (f2Go != null ? f2Go.name : "NULL") + ")");

        // 8) 黑暗畏光潜行存在（MetroShadowStalker + 10 处实测地面锚点）
        var stalkerT = anom.Find("轨道暗影");
        GameObject stalkerGo = stalkerT != null ? stalkerT.gameObject : new GameObject("轨道暗影");
        stalkerGo.transform.SetParent(anom, false);
        var stalker = EnsureComp<MetroShadowStalker>(stalkerGo);
        var visT = stalkerGo.transform.Find("轮廓本体");
        GameObject visGo;
        if (visT == null)
        {
            visGo = new GameObject("轮廓本体");
            visGo.transform.SetParent(stalkerGo.transform, false);
            var mat = LoadOrCreateShadowMat();
            // 临时细长剪影占位（阶段 3 将用 Blender 雕刻铁道大衣剪影模型替换）
            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "躯干"; torso.transform.SetParent(visGo.transform, false);
            torso.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            torso.transform.localScale = new Vector3(0.46f, 1.05f, 0.34f);
            Object.DestroyImmediate(torso.GetComponent<Collider>());
            torso.GetComponent<Renderer>().sharedMaterial = mat;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "头部"; head.transform.SetParent(visGo.transform, false);
            head.transform.localPosition = new Vector3(0f, 2.38f, 0.04f);
            head.transform.localScale = new Vector3(0.28f, 0.34f, 0.28f);
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.GetComponent<Renderer>().sharedMaterial = mat;
        }
        else visGo = visT.gameObject;

        var anchorsRoot = EnsureChild(anom, "暗影锚点");
        Vector3[] anchorCoords =
        {
            new Vector3(-55.0f, 94.03f, 145.0f),
            new Vector3(-55.0f, 94.03f, 118.0f),
            new Vector3(-55.0f, 94.03f,  82.0f),
            new Vector3(-55.0f, 94.03f,  48.0f),
            new Vector3(-41.5f, 94.03f,  52.0f),
            new Vector3(-41.5f, 94.03f,  96.0f),
            new Vector3(-41.5f, 94.03f, 156.0f),
            new Vector3(-16.0f, 108.80f, 144.0f),
            new Vector3(-13.5f, 108.80f, 168.0f),
            new Vector3(-11.0f, 100.80f, 188.0f),
        };
        var anchorRefs = new Object[anchorCoords.Length];
        for (int i = 0; i < anchorCoords.Length; i++)
        {
            string aname = "Anchor_" + i;
            var at = anchorsRoot.Find(aname);
            if (at == null) { at = new GameObject(aname).transform; at.SetParent(anchorsRoot, false); }
            at.position = anchorCoords[i];
            anchorRefs[i] = at;
        }

        var stSrc = EnsureComp<AudioSource>(stalkerGo);
        stSrc.playOnAwake = false; stSrc.spatialBlend = 1f; stSrc.minDistance = 3f; stSrc.maxDistance = 38f;
        SetPrivate(stalker, "blackout", mb);
        SetPrivate(stalker, "lastTrainRush", rush);
        SetPrivate(stalker, "visualRoot", visGo);
        SetPrivateArray(stalker, "anchors", anchorRefs);
        SetPrivate(stalker, "fxSource", stSrc);
        SetPrivate(stalker, "shiftClip", clipShift);
        SetPrivate(stalker, "repelClip", clipRepel);
        SetPrivate(stalker, "ambushClip", clipAmbush);
        sb.AppendLine("MetroShadowStalker wired (10 anchors)");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    private static Material LoadOrCreateEmissiveMat(string path, Color baseCol, Color emCol)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            m.color = baseCol;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emCol);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    private static Material LoadOrCreateShadowMat()
    {
        const string path = "Assets/Material/MetroShadowEntity.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            m.color = new Color(0.02f, 0.03f, 0.035f, 1f);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }
}
