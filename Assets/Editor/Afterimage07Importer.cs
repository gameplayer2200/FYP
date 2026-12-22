using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// 电子幽灵 AFTERIMAGE-07 的 Unity 导入与装配工具（幂等）。
///
/// 输入：Assets/Art/Characters/Afterimage07/AFTERIMAGE07_GHOST.glb
///       （由 production/art/afterimage07/export_afterimage07_unity_glb.py 导出，
///        单条 192 帧 / 24fps 完整动画 AFTERIMAGE07_FULL）。
/// 产出：
///   - Assets/Animations/Afterimage07/A07_*.anim（6 段按状态切分的动画）
///   - Assets/Animations/Afterimage07/AFTERIMAGE07.controller（6 状态 Animator）
///   - Assets/Prefab/Enemy/AFTERIMAGE07_GHOST.prefab（挂 Animator + Afterimage07Ghost 的成品，无碰撞）
///   - Assets/Resources/Afterimage07Config.asset（只持有一条对成品 prefab 的引用，供自动常驻的 Director 加载）
///
/// 菜单：FYP / Afterimage07 / Import And Build
/// </summary>
public static class Afterimage07Importer
{
    private const string GlbPath = "Assets/Art/Characters/Afterimage07/AFTERIMAGE07_GHOST.glb";
    private const string AnimDir = "Assets/Animations/Afterimage07";
    private const string ControllerPath = AnimDir + "/AFTERIMAGE07.controller";
    private const string PrefabPath = "Assets/Prefab/Enemy/AFTERIMAGE07_GHOST.prefab";
    private const string ConfigPath = "Assets/Resources/Afterimage07Config.asset";
    private const float Fps = 24f;

    // 帧区间（闭区间；Blender 帧 1 = t 0，帧 192 = t 191/24，clip 总长 8s）
    private static readonly Segment[] Segments =
    {
        new Segment("A07_IDLE",     1,   24, true),
        new Segment("A07_LIMP",     25,  96, true),
        new Segment("A07_BURST",    97,  108, false),
        new Segment("A07_REAPPEAR", 109, 120, false),
        new Segment("A07_DRAIN",    121, 168, true),
        new Segment("A07_BANISH",   169, 192, false),
    };

    private struct Segment
    {
        public string name;
        public int firstFrame;
        public int lastFrame;
        public bool loop;
        public Segment(string n, int a, int b, bool l) { name = n; firstFrame = a; lastFrame = b; loop = l; }
    }

    [MenuItem("FYP/Afterimage07/Import And Build")]
    public static void Build()
    {
        if (!File.Exists(GlbPath))
        {
            Debug.LogError("[Afterimage07] 找不到 GLB：" + GlbPath);
            return;
        }
        AssetDatabase.ImportAsset(GlbPath, ImportAssetOptions.ForceUpdate);

        var all = AssetDatabase.LoadAllAssetsAtPath(GlbPath);
        AnimationClip source = null;
        foreach (var a in all)
            if (a is AnimationClip && (source == null || a.name == "AFTERIMAGE07_FULL")) source = (AnimationClip)a;
        if (source == null)
        {
            Debug.LogError("[Afterimage07] GLB 内找不到 AnimationClip，请检查 Blender 导出是否用 NLA_TRACKS 合并");
            return;
        }

        Directory.CreateDirectory(AnimDir);
        Directory.CreateDirectory("Assets/Prefab/Enemy");
        Directory.CreateDirectory("Assets/Resources");

        // 1) 切分 6 段动画
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var seg in Segments)
        {
            float t0 = (seg.firstFrame - 1) / Fps;
            float t1 = seg.lastFrame / Fps;
            var clip = Slice(source, t0, t1, seg.name);
            string path = AnimDir + "/" + seg.name + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clip, existing);
                Object.DestroyImmediate(clip);
                clip = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(clip, path);
            }
            clips[seg.name] = clip;
        }
        AssetDatabase.SaveAssets();

        // 2) AnimatorController（6 状态；循环段加 self-transition）
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller != null) AssetDatabase.DeleteAsset(ControllerPath);
        controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var sm = controller.layers[0].stateMachine;
        foreach (var seg in Segments)
        {
            var st = sm.AddState(seg.name, new Vector3(-600f + sm.states.Length * 180f, 0f, 0f));
            st.motion = clips[seg.name];
            st.speed = 1f;
            st.writeDefaultValues = false;
            if (seg.loop)
            {
                var self = st.AddTransition(st);
                self.hasExitTime = true;
                self.exitTime = 1f;
                self.duration = 0f;
                self.offset = 0f;
            }
        }
        EditorUtility.SetDirty(controller);

        // 3) 成品 prefab（实例化 GLB 主对象，保留全部子层级与材质引用）
        var glbRoot = AssetDatabase.LoadAssetAtPath<GameObject>(GlbPath);
        if (glbRoot == null)
        {
            Debug.LogError("[Afterimage07] GLB 主 prefab 加载失败");
            return;
        }
        var temp = Object.Instantiate(glbRoot);
        temp.name = "AFTERIMAGE07_GHOST";
        var anim = temp.GetComponent<Animator>();
        if (anim == null) anim = temp.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;           // 位移由 R1/R2 机制代码驱动
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var ghost = temp.GetComponent<Afterimage07Ghost>();
        if (ghost == null) ghost = temp.AddComponent<Afterimage07Ghost>();
        var so = new SerializedObject(ghost);
        so.FindProperty("animator").objectReferenceValue = anim;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath);
        Object.DestroyImmediate(temp);

        // 4) 资源配置：prefab 归位在 Assets/Prefab/Enemy/，由 Resources 下的配置资产持有直接引用
        var config = AssetDatabase.LoadAssetAtPath<Afterimage07Config>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<Afterimage07Config>();
            AssetDatabase.CreateAsset(config, ConfigPath);
        }
        config.EditorAssignPrefab(prefab);
        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Afterimage07] 导入完成：" + clips.Count + " 段动画 + " + ControllerPath
                  + " + " + PrefabPath + "（prefab=" + (prefab != null) + "） + " + ConfigPath);
    }

    /// <summary>按帧区间裁剪 AnimationClip：保留曲线插值，边界补采样，时间重映射到 [0, t1-t0]。</summary>
    private static AnimationClip Slice(AnimationClip src, float t0, float t1, string name)
    {
        var dst = new AnimationClip();
        dst.name = name;
        dst.frameRate = Fps;
        dst.wrapMode = WrapMode.Loop;

        var bindings = AnimationUtility.GetCurveBindings(src);
        for (int i = 0; i < bindings.Length; i++)
        {
            var b = bindings[i];
            var curve = AnimationUtility.GetEditorCurve(src, b);
            if (curve == null) continue;
            var srcKeys = curve.keys;
            var outKeys = new List<Keyframe>(srcKeys.Length);
            bool hasStart = false, hasEnd = false;

            for (int k = 0; k < srcKeys.Length; k++)
            {
                var key = srcKeys[k];
                if (key.time < t0 - 0.0005f || key.time > t1 + 0.0005f) continue;
                float t = Mathf.Clamp(key.time - t0, 0f, t1 - t0);
                key.time = t;
                if (t <= 0.0005f) hasStart = true;
                if (t >= t1 - t0 - 0.0005f) hasEnd = true;
                outKeys.Add(key);
            }

            if (!hasStart)
                outKeys.Insert(0, new Keyframe(0f, curve.Evaluate(t0)));
            if (!hasEnd)
                outKeys.Add(new Keyframe(t1 - t0, curve.Evaluate(t1)));

            outKeys.Sort((a, b2) => a.time.CompareTo(b2.time));
            var sliced = new AnimationCurve(outKeys.ToArray());
            AnimationUtility.SetEditorCurve(dst, b, sliced);
        }
        return dst;
    }
}
