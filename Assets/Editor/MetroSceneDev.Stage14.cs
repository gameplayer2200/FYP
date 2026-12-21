using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 14）：导入 Blender 制作的 Metro 非人拟人引导者「03:15 车头值班员」（2026-12-20）：
///   1. 配置 6 张贴图（Point 像素滤波）与 MetroGuide.fbx（Generic 骨架 + Idle / Talk 循环片段）；
///   2. 在 Assets/Material/MetroGuide/ 生成全套 Built-in Standard PBR + HDR 自发光材质并按槽位重映射；
///   3. 生成 Assets/Art/Characters/MetroGuide/MetroGuide.controller（Idle ⇄ Talk 极简两态状态机）；
///   4. 保存预制件 Assets/Prefab/Metro/MetroGuide.prefab，并落盘到 Metro.unity 安全岛西侧（与归途门/街机/站钟无干涉）；
///   5. 附带 Verify14 校验与 PT_MetroGuide Play 模式实测（含截图）。
/// </summary>
public static partial class MetroSceneDev
{
    private const string GuideDir = "Assets/Art/Characters/MetroGuide";
    private const string GuideTexDir = GuideDir + "/Textures";
    private const string GuideFbxPath = GuideDir + "/MetroGuide.fbx";
    private const string GuideCtrlPath = GuideDir + "/MetroGuide.controller";
    private const string GuideMatDir = "Assets/Material/MetroGuide";
    private const string GuidePrefabPath = "Assets/Prefab/Metro/MetroGuide.prefab";
    private static readonly Vector3 GuideWorldPos = new Vector3(-48.95f, 94.03f, 136.25f);
    private static readonly Vector3 GuideWorldEuler = new Vector3(0f, 126f, 0f);

    [MenuItem("FYP/Metro/阶段14_导入引导者并落盘")]
    public static void Stage14_Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Metro")
        {
            Debug.LogError("[MetroSceneDev] 请先打开 Assets/Scenes/Metro.unity 再运行阶段 14");
            return;
        }
        string msg = Stage14.ApplyAndPlace();
        Debug.Log("[MetroSceneDev] 阶段 14 完成：" + msg);
    }

    [MenuItem("FYP/Metro/校验14_引导者")]
    public static void Verify14()
    {
        var root = GameObject.Find("MetroGameplay");
        var host = root != null ? root.transform.Find("引导者") : null;
        var guide = host != null ? host.Find("MetroGuide") : null;
        if (guide == null)
        {
            Debug.LogError("[Verify14] 未找到 MetroGameplay/引导者/MetroGuide");
            return;
        }
        var ctrl = guide.GetComponent<MetroGuideController>();
        var anim = guide.GetComponentInChildren<Animator>(true);
        var col = guide.GetComponent<Collider>();
        var lbl = guide.GetComponent<InteractionLabel>();
        var rs = guide.GetComponentsInChildren<Renderer>(true);
        int nullMats = 0;
        foreach (var r in rs)
            foreach (var m in r.sharedMaterials)
                if (m == null) nullMats++;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuidePrefabPath);
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(GuideCtrlPath);
        Debug.Log("[Verify14] pos=" + guide.position.ToString("F2")
            + " rot=" + guide.eulerAngles.ToString("F1")
            + " ctrl=" + (ctrl != null)
            + " col=" + (col != null)
            + " lbl=" + (lbl != null)
            + " anim=" + (anim != null && anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "NULL")
            + " renderers=" + rs.Length
            + " nullMats=" + nullMats
            + " prefab=" + (prefab != null)
            + " controllerAsset=" + (controller != null)
            + " archivesTotal=" + ArchiveLog.TotalCount);
    }

    [MenuItem("FYP/Metro/Play测试14_引导者对话")]
    public static void PT_MetroGuide()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("[PT_MetroGuide] 请先进入 Play 模式再运行测试");
            return;
        }
        var sb = new StringBuilder();
        int pass = 0, fail = 0;
        Action<bool, string> check = (ok, label) =>
        {
            if (ok) { pass++; sb.AppendLine("PASS: " + label); }
            else { fail++; sb.AppendLine("FAIL: " + label); }
        };

        var go = GameObject.Find("MetroGuide");
        check(go != null, "场景中存在 MetroGuide 实例");
        if (go == null) { Debug.Log(sb.ToString()); return; }

        // 等开局部署等临时输入锁释放后再测交互锁（避免误判）
        PlayerInputGate.Set(false);

        var ctrl = go.GetComponent<MetroGuideController>();
        var anim = go.GetComponentInChildren<Animator>(true);
        check(ctrl != null && anim != null && anim.runtimeAnimatorController != null, "组件与 Animator 就绪");

        // 把玩家放到引导者正前方 2.35m 处面向引导者
        Vector3 standPos = go.transform.position + go.transform.forward * 2.35f;
        standPos.y = 94.03f;
        Quaternion lookRot = Quaternion.LookRotation((go.transform.position - standPos).normalized, Vector3.up);
        PlayerRef.Teleport(standPos, lookRot);

        // 确认初始为 Idle 且未锁输入
        check(!ctrl.IsTalking && !PlayerInputGate.Locked, "初始为非对话态且移动未锁定");
        check(ArchiveLog.TotalCount >= 9, "Metro 残档表已含 metro_b9（总数=" + ArchiveLog.TotalCount + "）");

        // 拍安全岛实机全景（站 arrival door 附近望向安全岛 + 街机 + 引导者）
        string shotTalk = "E:/Github/FYP/PortalDumps/metro_v14_guide_talk.png";
        string shotView = "E:/Github/FYP/PortalDumps/metro_v14_guide_scene.png";
        CaptureGuideShot(new Vector3(-46.8f, 95.65f, 132.6f), new Vector3(-48.4f, 95.35f, 136.6f), shotView, 1280, 720, 52f);

        // 触发对话并拍正面特写（同时用 ScreenCapture 截一张含 OnGUI 终端对话框的实机帧）
        ctrl.OpenDialogue();
        check(ctrl.IsTalking && PlayerInputGate.Locked, "OpenDialogue 打开对话并锁定移动");
        check(ctrl.PageCount >= 2 && !string.IsNullOrEmpty(ctrl.CurrentPageText), "生成站台对话页数=" + ctrl.PageCount);
        check(ArchiveLog.IsRead("metro_b9"), "首次对话自动收录残档 metro_b9");

        // 快进打字机到全文以便截图完整可读
        typeof(MetroGuideController).GetField("openedAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(ctrl, Time.unscaledTime - 10f);
        CaptureGuideShot(standPos + Vector3.up * 1.62f, go.transform.position + Vector3.up * 1.32f, shotTalk, 1280, 720, 48f);
        ScreenCapture.CaptureScreenshot("E:/Github/FYP/PortalDumps/metro_v14_guide_dialogue_ui.png");

        // 翻页并关闭对话
        ctrl.AdvancePage();
        check(ctrl.PageIndex == 1, "AdvancePage 翻至第 2 页");
        ctrl.CloseDialogue(false);
        check(!ctrl.IsTalking && !PlayerInputGate.Locked, "CloseDialogue 关闭对话并解锁移动");

        sb.AppendLine("SUMMARY: " + pass + "/" + (pass + fail) + " passed");
        if (fail == 0) Debug.Log("[PT_MetroGuide]\n" + sb);
        else Debug.LogError("[PT_MetroGuide]\n" + sb);
    }

    private static void CaptureGuideShot(Vector3 pos, Vector3 target, string path, int w, int h, float fov)
    {
        var camGo = new GameObject("__GuideShotCam");
        camGo.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 200f;
            camGo.transform.position = pos;
            camGo.transform.LookAt(target);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }

    private static class Stage14
    {
        public static string ApplyAndPlace()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art/Characters"))
                AssetDatabase.CreateFolder("Assets/Art", "Characters");
            if (!AssetDatabase.IsValidFolder(GuideMatDir))
                AssetDatabase.CreateFolder("Assets/Material", "MetroGuide");
            if (!AssetDatabase.IsValidFolder("Assets/Prefab/Metro"))
                AssetDatabase.CreateFolder("Assets/Prefab", "Metro");

            ConfigureTextures();
            ConfigureFbx();
            var mats = BuildMaterials();
            var ctrl = BuildAnimatorController();
            var prefab = BuildPrefab(mats, ctrl);
            string placed = PlaceInScene(prefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            return placed;
        }

        private static void ConfigureTextures()
        {
            if (!AssetDatabase.IsValidFolder(GuideTexDir)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { GuideTexDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Default;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureFbx()
        {
            var imp = AssetImporter.GetAtPath(GuideFbxPath) as ModelImporter;
            if (imp == null)
            {
                Debug.LogError("[Stage14] 缺少 FBX：" + GuideFbxPath);
                return;
            }
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.importNormals = ModelImporterNormals.Import;

            var defaults = imp.defaultClipAnimations;
            if (defaults != null && defaults.Length > 0)
            {
                var clips = new ModelImporterClipAnimation[defaults.Length];
                for (int i = 0; i < defaults.Length; i++)
                {
                    var c = defaults[i];
                    c.loopTime = true;
                    c.loopPose = true;
                    c.lockRootRotation = true;
                    c.lockRootHeightY = true;
                    c.lockRootPositionXZ = true;
                    clips[i] = c;
                    Debug.Log("[Stage14] FBX Clip[" + i + "]: " + c.name + " (" + c.firstFrame + ".." + c.lastFrame + ")");
                }
                imp.clipAnimations = clips;
            }
            imp.SaveAndReimport();
        }

        private static Material MakeStd(string name, Color color, float metallic, float smoothness,
            string texFile = null, Color? emission = null)
        {
            string path = GuideMatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            // Unity Built-in Standard 走线性色彩空间：传入 sRGB 时必须取 .linear，与 Metro 原生 MC_SteelMid/MC_Brass 亮度一致
            mat.color = color;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            if (!string.IsNullOrEmpty(texFile))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(GuideTexDir + "/" + texFile);
                if (tex != null) mat.mainTexture = tex;
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static System.Collections.Generic.Dictionary<string, Material> BuildMaterials()
        {
            Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c.linear; }
            var d = new System.Collections.Generic.Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

            // 工业金属与橡胶（与 MC_SteelMid / MC_Brass 统一哑光旧化金属质感）
            d["MG_HullSteel"]     = MakeStd("MG_HullSteel",     Hex("#36465A"), 0.55f, 0.44f);
            d["MG_DarkChassis"]   = MakeStd("MG_DarkChassis",   Hex("#1B222C"), 0.48f, 0.36f);
            d["MG_TrimSteel"]     = MakeStd("MG_TrimSteel",     Hex("#586B82"), 0.62f, 0.48f);
            d["MG_AgedBrass"]     = MakeStd("MG_AgedBrass",     Hex("#C8933A"), 0.78f, 0.56f);
            d["MG_DarkCopper"]    = MakeStd("MG_DarkCopper",    Hex("#8E5630"), 0.72f, 0.48f);
            d["MG_BellowsRubber"] = MakeStd("MG_BellowsRubber", Hex("#15191F"), 0.05f, 0.16f);
            d["MG_HazardYellow"]  = MakeStd("MG_HazardYellow",  Hex("#E5A424"), 0.16f, 0.40f);
            d["MG_ButtonRed"]     = MakeStd("MG_ButtonRed",     Hex("#C93028"), 0.15f, 0.45f);
            d["MG_ClockHand"]     = MakeStd("MG_ClockHand",     Hex("#10151A"), 0.30f, 0.50f);

            // 磷光与信号灯自发光（参考 MC_LampCyan 亮度，暗站醒目但不炸白）
            d["MG_GlowCyan"]      = MakeStd("MG_GlowCyan",      Hex("#39F2C8"), 0.05f, 0.65f, null, new Color(0.22f, 0.90f, 0.82f) * 1.45f);
            d["MG_GlowWindow"]    = MakeStd("MG_GlowWindow",    Hex("#2AD8BE"), 0.05f, 0.60f, null, new Color(0.16f, 0.78f, 0.70f) * 1.15f);
            d["MG_GlowAmber"]     = MakeStd("MG_GlowAmber",     Hex("#FFB347"), 0.05f, 0.65f, null, new Color(1.00f, 0.65f, 0.22f) * 1.55f);
            d["MG_GlowRed"]       = MakeStd("MG_GlowRed",       Hex("#FF3B30"), 0.05f, 0.65f, null, new Color(0.95f, 0.22f, 0.18f) * 1.45f);
            d["MG_GlowGreen"]     = MakeStd("MG_GlowGreen",     Hex("#3EE68A"), 0.05f, 0.60f, null, new Color(0.24f, 0.85f, 0.54f) * 1.35f);
            d["MG_GlowWhite"]     = MakeStd("MG_GlowWhite",     Hex("#E8FFF8"), 0.05f, 0.70f, null, new Color(0.85f, 0.98f, 0.94f) * 1.35f);

            // 贴图材质（表盘 / 路线图 / Metro 同源图集瓦片）
            d["MG_ClockDial"]     = MakeStd("MG_ClockDial",     Color.white,    0.05f, 0.28f, "MG_ClockDial.png",    new Color(0.58f, 0.55f, 0.46f));
            d["MG_RouteStrip"]    = MakeStd("MG_RouteStrip",    Color.white,    0.05f, 0.42f, "MG_RouteStrip.png",   new Color(0.45f, 0.65f, 0.60f));
            d["MG_AtlasExit"]     = MakeStd("MG_AtlasExit",     Color.white,    0.08f, 0.38f, "MG_AtlasExit.png",    new Color(0.38f, 0.56f, 0.35f));
            d["MG_AtlasVent"]     = MakeStd("MG_AtlasVent",     Color.white,    0.45f, 0.36f, "MG_AtlasVent.png");
            d["MG_AtlasNum1155"]  = MakeStd("MG_AtlasNum1155",  Color.white,    0.08f, 0.38f, "MG_AtlasNum1155.png", new Color(0.55f, 0.42f, 0.36f));
            d["MG_AtlasWarn"]     = MakeStd("MG_AtlasWarn",     Color.white,    0.18f, 0.36f, "MG_AtlasWarn.png",    new Color(0.10f, 0.08f, 0.04f));
            return d;
        }

        private static RuntimeAnimatorController BuildAnimatorController()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(GuideCtrlPath) != null)
                AssetDatabase.DeleteAsset(GuideCtrlPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(GuideCtrlPath);
            ctrl.AddParameter("Talking", AnimatorControllerParameterType.Bool);

            var subAssets = AssetDatabase.LoadAllAssetsAtPath(GuideFbxPath);
            AnimationClip idleClip = null, talkClip = null;
            foreach (var a in subAssets)
            {
                var clip = a as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__")) continue;
                if (clip.name.EndsWith("Idle", StringComparison.OrdinalIgnoreCase)) idleClip = clip;
                else if (clip.name.EndsWith("Talk", StringComparison.OrdinalIgnoreCase)) talkClip = clip;
            }

            var sm = ctrl.layers[0].stateMachine;
            var stIdle = sm.AddState("Idle");
            stIdle.motion = idleClip;
            sm.defaultState = stIdle;

            var stTalk = sm.AddState("Talk");
            stTalk.motion = talkClip != null ? talkClip : idleClip;

            var toTalk = stIdle.AddTransition(stTalk);
            toTalk.AddCondition(AnimatorConditionMode.If, 0f, "Talking");
            toTalk.hasExitTime = false;
            toTalk.duration = 0.2f;

            var toIdle = stTalk.AddTransition(stIdle);
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Talking");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.25f;

            EditorUtility.SetDirty(ctrl);
            Debug.Log("[Stage14] AnimatorController 已建：idle=" + (idleClip != null ? idleClip.name : "NULL")
                + " talk=" + (talkClip != null ? talkClip.name : "NULL"));
            return ctrl;
        }

        private static GameObject BuildPrefab(System.Collections.Generic.Dictionary<string, Material> mats, RuntimeAnimatorController ctrl)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(GuideFbxPath);
            if (fbx == null)
            {
                Debug.LogError("[Stage14] 无法加载 MetroGuide.fbx");
                return null;
            }

            var root = new GameObject("MetroGuide");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            // 按材质名前缀精准替换为项目 Built-in Standard 材质
            int replaced = 0;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string mname = src[i] != null ? src[i].name : "";
                    Material match = null;
                    foreach (var kv in mats)
                    {
                        if (mname.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            match = kv.Value;
                            replaced++;
                            break;
                        }
                    }
                    dst[i] = match != null ? match : src[i];
                }
                r.sharedMaterials = dst;
            }

            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.08f, 0f);
            col.radius = 0.42f;
            col.height = 2.15f;

            var lbl = root.AddComponent<InteractionLabel>();
            var soLbl = new SerializedObject(lbl);
            soLbl.FindProperty("text").stringValue = "按 E 与「03:15 车头值班员」对话";
            soLbl.ApplyModifiedPropertiesWithoutUndo();

            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0.85f;
            audio.minDistance = 1.2f;
            audio.maxDistance = 12f;
            audio.volume = 0.55f;

            // 左手信号提灯内嵌一盏克制的冷青微光（仅照亮提灯周边 2.5m，营造地铁站暗光氛围）
            var lightGo = new GameObject("LanternLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0.42f, 0.80f, 0.27f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.22f, 0.95f, 0.84f);
            pl.intensity = 1.1f;
            pl.range = 2.8f;
            pl.shadows = LightShadows.None;

            var guideCtrl = root.AddComponent<MetroGuideController>();
            var soCtrl = new SerializedObject(guideCtrl);
            soCtrl.FindProperty("animator").objectReferenceValue = anim;
            soCtrl.FindProperty("sfxSource").objectReferenceValue = audio;
            soCtrl.FindProperty("label").objectReferenceValue = lbl;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, GuidePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            Debug.Log("[Stage14] Prefab 已保存：" + GuidePrefabPath + "（重映射材质槽=" + replaced + "）");
            return prefab;
        }

        private static string PlaceInScene(GameObject prefab)
        {
            if (prefab == null) return "Prefab 为空，未放置";
            var mg = GameObject.Find("MetroGameplay");
            if (mg == null) return "未找到 MetroGameplay 根对象";

            var host = mg.transform.Find("引导者");
            if (host == null)
            {
                var hgo = new GameObject("引导者");
                hgo.transform.SetParent(mg.transform, false);
                host = hgo.transform;
            }

            var old = host.Find("MetroGuide");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = "MetroGuide";
            inst.transform.SetParent(host, false);
            inst.transform.position = GuideWorldPos;
            inst.transform.rotation = Quaternion.Euler(GuideWorldEuler);

            // 接线场景内 MetroBlackout 与 MetroClockAnomaly
            var blackout = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
            var clockAnom = UnityEngine.Object.FindObjectOfType<MetroClockAnomaly>(true);
            var guideCtrl = inst.GetComponent<MetroGuideController>();
            if (guideCtrl != null)
            {
                var so = new SerializedObject(guideCtrl);
                so.FindProperty("blackout").objectReferenceValue = blackout;
                so.FindProperty("clockAnomaly").objectReferenceValue = clockAnom;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return "已落盘 MetroGuide @ " + GuideWorldPos.ToString("F2") + " yaw=" + GuideWorldEuler.y
                + " blackout=" + (blackout != null) + " clockAnomaly=" + (clockAnom != null);
        }
    }
}
