using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 2b）：阶段 7 —— 回收经济与五大新玩法的场景搭建
/// （副闸 + 电弧惩罚 / 废料与残档 / 归途敲击 / 末班撤离冲刺 / 轨道暗影）及其程序合成音效。
/// 从 MetroSceneDev.Stages.cs 按职责拆出（见 Docs/FILE-SIZE-AUDIT.md）。
/// </summary>
public static partial class MetroSceneDev
{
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
        // 走查 2026-12-20 第 17 条：复明级联（灯组从配电室往北依次点亮）的继电器合闸声，与主闸同一条 breaker_surge
        var blackout = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        if (blackout != null)
        {
            SetPrivate(blackout, "restoreCascadeClip", clipSurge);
            EditorUtility.SetDirty(blackout);
            sb.AppendLine("MetroBlackout wired -> restoreCascadeClip");
        }

        // 4) 6 处可回收废料（ScrapPickup，接入实验室 SalvageShop 经济闭环）
        var scrapsRoot = EnsureChild(root, "废料");
        var scrapSpecs = new (string goName, string model, string disp, string icon, int pts, Vector3 pos, float size, float yaw)[]
        {
            ("废料_灭火器_上层西", "Assets/Resources/Sourced/Models/korean_fire_extinguisher_01.fbx", "废旧灭火器", "extinguisher", 10, new Vector3(-15.0f, 108.83f, 157.5f), 0.52f, 35f),
            ("废料_喇叭_上层东",   "Assets/Resources/Sourced/Models/Megaphone_01.fbx", "损毁的站台喇叭", "scrap", 8, new Vector3(-5.5f, 109.05f, 175.0f), 0.38f, 145f),
            // 2026-12-19 总监：探头原在 L1 (−9,101,195)——L1 整层从 L2 走不下去（舱口被 Seal_Floor_Hall 盖死），从 v1 起就拿不到；
            // 挪到 L2 西北角（离楼梯 58m，比面具还深，实测 2m 内无遮挡）。挂钟原站在轨排 A 上，复电后踩轨才能拿，挪到安全岛上。
            ("废料_探头_上层L2西北", "Assets/Resources/Sourced/Models/security_camera_01.fbx", "坠落的监控探头", "scrap", 10, new Vector3(-21.0f, 108.83f, 194.0f), 0.36f, -60f),
            ("废料_挂钟_隧道A",    "Assets/Resources/Sourced/Models/wall_clock.fbx", "停摆的站台挂钟", "scrap", 12, new Vector3(-45.3f, 94.06f, 85.0f), 0.42f, 20f),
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
