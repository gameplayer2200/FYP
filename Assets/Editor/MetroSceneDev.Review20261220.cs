using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 走查修复（2026-12-20，`production/levels/metro/player-review-2026-12-20.md` 第一、二组）：一键、幂等。
/// 生成器层面的修正（Stage8 EXIT 牌面 / Stage9 站钟朝向、指示灯网格、头灯材质 / Stage13 状态灯、微芒尺寸）
/// 写在各自阶段文件里，重跑阶段脚本不会把它们改回去；这里把它们和两条纯场景数值（9 站钟转向、10 门区紫光）串成菜单。
/// </summary>
public static partial class MetroSceneDev
{
    private const string ReviewMenu = "FYP/Metro/走查修复(2026-12-20)/";

    private static void RunReviewFix(string no, System.Func<string> fix)
    {
        var msg = "[走查修复 " + no + "] " + fix();
        Debug.Log(msg);
    }

    [MenuItem(ReviewMenu + "3 头灯光斑材质（自发光 + 柔边）")]
    public static void RF03_HeadlightGlow() { RunReviewFix("3", FixHeadlightGlow); }

    [MenuItem(ReviewMenu + "4 重烘轨排带电指示灯网格")]
    public static void RF04_RailIndicators() { RunReviewFix("4", RebakeRailIndicators); }

    [MenuItem(ReviewMenu + "9 两座站钟转向门区")]
    public static void RF09_Clocks() { RunReviewFix("9", RotateClocksToDoor); }

    [MenuItem(ReviewMenu + "10 门区紫光 / 粉光降强度换冷白")]
    public static void RF10_DoorSpot() { RunReviewFix("10", TuneDoorSpotLight); }

    [MenuItem(ReviewMenu + "16 EXIT 牌换无箭头牌面")]
    public static void RF16_ExitPlate() { RunReviewFix("16", FixExitPlate); }

    [MenuItem(ReviewMenu + "19 街机状态灯")]
    public static void RF19_ArcadeLamp() { RunReviewFix("19", EnsureArcadeStatusLamp); }

    [MenuItem(ReviewMenu + "11 三色线缆同色自发光")]
    public static void RF11_WireCables() { RunReviewFix("11", FixWireCableEmission); }

    [MenuItem(ReviewMenu + "11 玩家手电参数同步到类默认值（在 SpecimenLab 场景执行）")]
    public static void RF11_FlashlightDefaults() { RunReviewFix("11", FixFlashlightDefaults); }

    [MenuItem(ReviewMenu + "17 复明级联音效接线")]
    public static void RF17_CascadeClip() { RunReviewFix("17", WireRestoreCascadeClip); }

    [MenuItem(ReviewMenu + "全部执行（3/4/9/10/16/19/11/17）")]
    public static void RF_All()
    {
        RF03_HeadlightGlow();
        RF04_RailIndicators();
        RF09_Clocks();
        RF10_DoorSpot();
        RF16_ExitPlate();
        RF19_ArcadeLamp();
        RF11_WireCables();
        RF17_CascadeClip();
    }

    /// <summary>走查第 17 条：给场景里的 MetroBlackout 接上复明级联的继电器合闸声（与主闸同一条 breaker_surge.wav）。</summary>
    public static string WireRestoreCascadeClip()
    {
        var bo = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        if (bo == null) return "MetroBlackout NOT FOUND";
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/breaker_surge.wav");
        SetPrivate(bo, "restoreCascadeClip", clip);
        EditorUtility.SetDirty(bo);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "MetroBlackout.restoreCascadeClip = " + (clip != null ? clip.name + " (" + clip.length.ToString("F2") + "s)" : "null");
    }

    /// <summary>走查修复 9：两座落地站钟各转 180°，钟盘从「各朝来路」改成都朝门区——出生点第一眼看得到钟盘，03:15 倒转也看得见。</summary>
    public static string RotateClocksToDoor()
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var clocks = root.Find("站钟");
        if (clocks == null) return "站钟 NOT FOUND";
        var want = new System.Collections.Generic.Dictionary<string, float> { { "站钟_南口", 0f }, { "站钟_北口", 180f } };
        int n = 0;
        foreach (Transform c in clocks)
        {
            float yaw;
            if (!want.TryGetValue(c.name, out yaw)) continue;
            var e = c.eulerAngles;
            c.eulerAngles = new Vector3(e.x, yaw, e.z);
            n++;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "clocks rotated: " + n + "（南口 yaw 0 / 北口 yaw 180 → 钟盘都朝门区）";
    }

    /// <summary>
    /// 走查修复 10：门区那组套件广角射灯（父节点 Spot Light (#17)）：两盏纯紫 A000FF 强度 8（−43.4 与 −36.6）
    /// 改成中性冷白 1.5，一盏粉红 FF0049 强度 7（−23.0）降到 2.5——过轨板 / 街机 / 归途门不再被照成艳粉。
    /// 走查文档只标了 Spot Light (9)；实机枚举发现同组的 Spot Light (4)（−36.6，离门更近）也是紫色、才是主凶。
    /// 套件里灯名大量重名，所以按位置取、不按名字取。
    /// </summary>
    public static string TuneDoorSpotLight()
    {
        var sb = new System.Text.StringBuilder();
        int n = 0;
        var scene = SceneManager.GetActiveScene();
        foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>())
        {
            if (l.gameObject.scene != scene || l.type != LightType.Spot) continue;
            if (l.transform.parent == null || l.transform.parent.name != "Spot Light (#17)") continue;
            var p = l.transform.position;
            bool purple = (p - new Vector3(-43.4f, 106.0f, 129.5f)).sqrMagnitude < 4f
                       || (p - new Vector3(-36.6f, 105.8f, 129.5f)).sqrMagnitude < 4f;
            bool pink = (p - new Vector3(-23.0f, 108.8f, 129.4f)).sqrMagnitude < 4f;
            if (purple) { l.color = new Color(0.78f, 0.84f, 1f); l.intensity = 1.5f; sb.Append(" " + l.name + "@" + p.x.ToString("F1") + "→冷白 1.5"); }
            else if (pink) { l.intensity = 2.5f; sb.Append(" " + l.name + "@" + p.x.ToString("F1") + "→强度 2.5（色不变）"); }
            else continue;
            EditorUtility.SetDirty(l);
            n++;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(scene);
        return "door-area kit spots tuned: " + n + sb;
    }

    /// <summary>
    /// 走查第 11 条：Flashlight 的开角 / 强度 / 近身补光改在类默认值里，但 SpecimenLab 的 player 上有一个
    /// 场景级新增的 Flashlight 组件序列化着旧值（36 / 3.6 / 0.7）——改类默认值对它无效。
    /// 把当前打开场景里所有 Flashlight 组件的这三项同步成类默认值（幂等；在 SpecimenLab 场景执行）。
    /// </summary>
    public static string FixFlashlightDefaults()
    {
        var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        // 别用 new Flashlight()：Unity 会报「You are trying to create a MonoBehaviour using the 'new' keyword」
        var tmp = new GameObject("__flashlight_defaults");
        var defaults = tmp.AddComponent<Flashlight>();
        float angle = (float)typeof(Flashlight).GetField("spotAngle", F).GetValue(defaults);
        float inten = (float)typeof(Flashlight).GetField("intensity", F).GetValue(defaults);
        float fill = (float)typeof(Flashlight).GetField("fillIntensity", F).GetValue(defaults);
        UnityEngine.Object.DestroyImmediate(tmp);
        int n = 0;
        foreach (var fl in UnityEngine.Object.FindObjectsOfType<Flashlight>(true))
        {
            var so = new SerializedObject(fl);
            so.FindProperty("spotAngle").floatValue = angle;
            so.FindProperty("intensity").floatValue = inten;
            so.FindProperty("fillIntensity").floatValue = fill;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fl);
            n++;
        }
        if (n > 0) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "flashlight comps synced to class defaults (" + angle + "° / " + inten + " / fill " + fill + "): " + n + " in " + SceneManager.GetActiveScene().name;
    }
}
