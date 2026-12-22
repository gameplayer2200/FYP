using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 P0Wave）：2026-12-22 Metro 增补提案（augmentation-proposal-2026-12-22.md §4 / §10 波 B）
/// 场景侧坐标级改动，全部幂等（存在即摆位 / 存在即改值，可反复重跑；重跑不新建对象）。编辑模式下跑；只 MarkSceneDirty，存盘由集成任务统一做。
///   ① P0-5 充电桩 → (−49.2, 94.22, 144.5) yaw 90；碰撞由 2×2×2 胶囊改成视觉尺寸盒（脚印 ≤1.85×1.1），OverlapBox 两种脚印 0 命中
///   ② P0-6 关 4 盏 I≈0.01 立柱废灯的阴影（T1-tech §8「看不出」）
///   ③ P0-7 护栏 + 楼梯口牌：护栏沿**胶囊走出测试**定位的坠落口边线（见 P0Wave_WalkOff），3~4 立柱 + 横杆一节的构造沿整条边线重复；
///      牌复用 metro_sign.glb，立在斜板① 脚下 (−37.5, 地面, 129.8) 面朝西，柱顶 ≈96.6
///   ④ P0-1 场景挂 MetroThresholdPullback（新 GO MetroGameplay/异常/门阈回拉，显式拖 blackout / beacon 引用）
///   ⑤ Q3=B：MetroBlackout.baseDrain 0.2、darknessMultiplier 3.5
///   ⑥ P0-8：《值班记录》b1 挪位后脚下托面复检（挪位本身在 Stage12_Run）
/// 坐标全含 Metro 抬高 +93.9。不改 Assets/Material、Assets/Prefab、Assets/Art：材质只引用现有 MC_Hazard / MC_Yellow。
/// </summary>
public static partial class MetroSceneDev
{
    // ================= P0 波：常量（提案 §4 口径） =================

    private static readonly Vector3 ChargerPos = new Vector3(-49.2f, 94.22f, 144.5f);   // 充电桩宿主（y = 0.32 + 93.9，与旧位同高）
    private const float ChargerYaw = 90f;
    private static readonly Vector3 StairSignXZ = new Vector3(-37.5f, 0f, 129.8f);     // 楼梯口牌：x/z 按提案，y 由脚下射线定
    private static readonly Vector3 PullbackPos = new Vector3(-46.24f, 97.9f, 134.6f); // 门阈回拉 GO：挂在归途门信标处（位置无功能意义）

    /// <summary>
    /// 护栏立柱落点（x/z；y 由脚下射线定）。**不是**提案猜的「沿 x −8.2」，而是 P0Wave_WalkOff 胶囊走出测试实测的坠落口边线：
    /// 站厅上层楼梯井是一块 100 m 深的空腔（下方连站厅楼板都没有），可走面在它的南缘（Plane 坡道北沿 z 131.5）
    /// 与西缘（99.1 平台东沿 x −17.3 / 北沿 z 134.3）临空；斜板② 自身西沿 x −7.3 是套件大楼梯的侧墙（高出坡面 1.6~2.2 m），不是坠落口。
    /// 104.11 落台的北沿（x −11~−7.6, z 131.5）套件自带两道斜梁（底面离落台 0.6~1.0 m，站 / 蹲都钻不过去）——护栏到 x −11.3 止、与它相接，不重复设栏。
    /// 立柱一律放在可走面内侧 0.3 m，链式连成一条：99.1 平台北沿 → 东沿 → Plane 坡道北沿（随坡抬升）→ 落台西端。
    /// </summary>
    private static readonly Vector2[] RailingPostsXZ =
    {
        new Vector2(-26.0f, 134.0f), new Vector2(-23.0f, 134.0f), new Vector2(-20.0f, 134.0f), new Vector2(-17.6f, 134.0f),   // 99.1 平台北沿（z 134.3 临空）
        new Vector2(-17.6f, 132.6f), new Vector2(-17.6f, 131.2f),                                                           // 99.1 平台东沿（x −17.3 临空；可走面在西侧）
        new Vector2(-15.6f, 131.1f), new Vector2(-14.1f, 131.1f), new Vector2(-12.8f, 131.1f),                               // Plane 坡道北沿（z 131.5 临空，随坡 99→104）
        new Vector2(-11.3f, 131.2f),                                                                                         // 落台西端（往东 x −11~−7.6 由套件斜梁接着）
    };
    private const float RailingHeight = 1.0f;      // BoxCollider 高 1.0（任务书）
    private const float RailingPostSize = 0.08f;   // 立柱截面
    private const float BarWidth = 0.10f, BarHeight = 0.06f;

    // ================= 总入口 =================

    /// <summary>P0 波六项一次跑完（幂等）。每项独立返回一行报告，便于逐步复核。</summary>
    public static string P0Wave_Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Metro") return "请在 Metro 场景里运行（当前：" + scene.name + "）";
        var sb = new StringBuilder();
        sb.AppendLine("== P0Wave ① 充电桩 ==\n" + P0Wave_Charger());
        sb.AppendLine("== P0Wave ② 废灯阴影 ==\n" + P0Wave_DeadLamps());
        sb.AppendLine("== P0Wave ③ 护栏 + 楼梯口牌 ==\n" + P0Wave_Railing() + "\n" + P0Wave_StairSign());
        sb.AppendLine("== P0Wave ④ 门阈回拉组件 ==\n" + P0Wave_Pullback());
        sb.AppendLine("== P0Wave ⑤ Q3=B baseDrain/darkness ==\n" + P0Wave_Q3());
        sb.AppendLine("== P0Wave ⑥ b1 托面复检 ==\n" + P0Wave_CheckB1());
        EditorSceneManager.MarkSceneDirty(scene);
        return sb.ToString();
    }

    /// <summary>只读复核（不改场景）：六项的实际落点与数值，供验收逐条回报。</summary>
    public static string P0Wave_Verify()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[①] " + P0Wave_Charger(true));
        sb.AppendLine("[②] " + P0Wave_DeadLamps(true));
        sb.AppendLine("[③] " + P0Wave_Railing(true));
        sb.AppendLine("[③b] " + P0Wave_StairSign(true));
        sb.AppendLine("[④] " + P0Wave_Pullback(true));
        sb.AppendLine("[⑤] " + P0Wave_Q3(true));
        sb.AppendLine("[⑥] " + P0Wave_CheckB1());
        return sb.ToString();
    }

    // ================= ① P0-5 充电桩 =================

    /// <summary>
    /// 充电桩挪到安全岛西北 (−49.2, 94.22, 144.5) yaw 90，把宿主上 2×2×2 的 CapsuleCollider 换成按 MC_充电桩模型 可视包围盒算出的 BoxCollider
    /// （宿主局部坐标，重跑按当前模型重算）。只读模式只报告：位置 / 碰撞盒 / 三种脚印的 OverlapBox。
    /// </summary>
    public static string P0Wave_Charger(bool readOnly = false)
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var items = root.Find("Items");
        var host = items != null ? items.Find("充电桩_Metro") : null;
        if (host == null) return "WARN Items/充电桩_Metro NOT FOUND";
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        string before = host.position.ToString("F2") + " yaw " + host.eulerAngles.y.ToString("F0");
        if (!readOnly)
        {
            host.SetPositionAndRotation(ChargerPos, Quaternion.Euler(0f, ChargerYaw, 0f));
            var pad = root.Find("充电桩_底座");   // FixPass1 留下的隐形无碰撞底座（渲染 / 碰撞早已禁用），跟着挪，别在旧位留残骸
            if (pad != null) pad.position = new Vector3(ChargerPos.x, 94.06f, ChargerPos.z);
            sb.AppendLine("充电桩_Metro " + before + " -> " + host.position.ToString("F2") + " yaw " + ChargerYaw + (pad != null ? " ; 底座 -> " + pad.position.ToString("F2") : ""));
        }
        Physics.SyncTransforms();
        // 可视包围盒（MC_充电桩模型 子树，含禁用渲染体）→ 宿主局部
        var vis = host.Find("MC_充电桩模型");
        Bounds local = default; bool any = false;
        if (vis != null)
        {
            foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
            {
                var b = r.bounds;
                foreach (var corner in new[] { new Vector3(b.min.x, b.min.y, b.min.z), new Vector3(b.max.x, b.min.y, b.min.z), new Vector3(b.min.x, b.max.y, b.min.z), new Vector3(b.max.x, b.max.y, b.min.z), new Vector3(b.min.x, b.min.y, b.max.z), new Vector3(b.max.x, b.min.y, b.max.z), new Vector3(b.min.x, b.max.y, b.max.z), new Vector3(b.max.x, b.max.y, b.max.z) })
                {
                    Vector3 p = host.InverseTransformPoint(corner);
                    if (!any) { local = new Bounds(p, Vector3.zero); any = true; } else local.Encapsulate(p);
                }
            }
        }
        if (!any) return sb + "WARN MC_充电桩模型 NOT FOUND（先跑 Stage8）";
        // 旧胶囊 → 盒
        var cap = host.GetComponent<CapsuleCollider>();
        var box = host.GetComponent<BoxCollider>();
        Vector3 wantSize = local.size + Vector3.one * 0.02f;   // 各向留 1 cm，别卡视觉
        Vector3 wantCenter = local.center;
        if (!readOnly)
        {
            if (cap != null) UnityEngine.Object.DestroyImmediate(cap);
            if (box == null) box = host.gameObject.AddComponent<BoxCollider>();
            box.center = wantCenter; box.size = wantSize;
            EditorUtility.SetDirty(host.gameObject);
            sb.AppendLine("collider: 胶囊 2×2×2 -> Box local center=" + wantCenter.ToString("F3") + " size=" + wantSize.ToString("F3") + "（脚印 " + wantSize.x.ToString("F2") + "×" + wantSize.z.ToString("F2") + " ≤ 1.85×1.1）");
        }
        box = host.GetComponent<BoxCollider>();
        sb.Append("now: pos=" + host.position.ToString("F2") + " yaw=" + host.eulerAngles.y.ToString("F0") + " collider=" + (box != null ? "Box world center=" + box.bounds.center.ToString("F2") + " size=" + box.bounds.size.ToString("F2") : (cap != null ? "Capsule(size=" + cap.bounds.size.ToString("F2") + ")" : "NONE")) + " | capsule=" + (host.GetComponent<CapsuleCollider>() != null));
        // OverlapBox：排除自身子树与触发器。三种脚印：视觉盒 / 1.85×1.1（局部 x×z）/ 1.1×1.85
        Physics.SyncTransforms();
        var own = new HashSet<Collider>(host.GetComponentsInChildren<Collider>(true));
        System.Func<Vector3, string> overlap = half =>
        {
            var hits = Physics.OverlapBox(host.position + Vector3.up * (wantSize.y * 0.5f), half, host.rotation, ~0, QueryTriggerInteraction.Collide);
            var names = hits.Where(c => !own.Contains(c) && !c.isTrigger).Select(c => c.name.Trim('"')).ToList();
            return names.Count == 0 ? "0 命中" : names.Count + " 命中{" + string.Join(";", names.ToArray()) + "}";
        };
        sb.Append(" | OverlapBox 视觉脚印=" + overlap(wantSize * 0.5f) + " / 1.85×1.1=" + overlap(new Vector3(0.925f, wantSize.y * 0.5f, 0.55f)) + " / 1.1×1.85=" + overlap(new Vector3(0.55f, wantSize.y * 0.5f, 0.925f)));
        sb.Append(" | 黄线内: 西缘 x " + (host.position.x - wantSize.z * 0.5f).ToString("F2") + " ≥ −50.15 → " + (host.position.x - Mathf.Max(wantSize.x, wantSize.z) * 0.5f >= -50.15f));
        return sb.ToString();
    }

    // ================= ② P0-6 废灯阴影 =================

    /// <summary>Metro 场景里 4 盏 intensity≈0.01 的 Point 立柱废灯（T1-tech §2.3 口径）→ shadows=None。只读模式只数。</summary>
    public static string P0Wave_DeadLamps(bool readOnly = false)
    {
        var scene = SceneManager.GetActiveScene();
        int changed = 0, stillShadow = 0, total = 0;
        var list = new List<string>();
        int shadowLightsBefore = 0, shadowLightsAfter = 0;
        foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
        {
            if (l.gameObject.scene != scene) continue;
            if (l.shadows != LightShadows.None) shadowLightsBefore++;
            if (l.type != LightType.Point || Mathf.Abs(l.intensity - 0.01f) > 0.005f) continue;
            total++;
            if (l.shadows != LightShadows.None)
            {
                if (!readOnly) { l.shadows = LightShadows.None; EditorUtility.SetDirty(l); changed++; }
                else stillShadow++;
            }
            list.Add(l.transform.position.ToString("F1") + (l.shadows == LightShadows.None ? "" : "(still " + l.shadows + ")"));
        }
        foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true)) if (l.gameObject.scene == scene && l.shadows != LightShadows.None) shadowLightsAfter++;
        return "I≈0.01 Point 灯 " + total + " 盏 @" + string.Join(" ", list.ToArray()) + " | 本次关阴影 " + changed + "（只读模式仍开阴影 " + stillShadow + "）| 场景带阴影灯 " + shadowLightsBefore + " → " + shadowLightsAfter + "（期望 4 盏全 None、−4）";
    }

    // ================= ③ P0-7 护栏 =================

    /// <summary>
    /// 幂等：每个立柱 / 横杆按固定名「存在即摆位」，不删重建（重跑 fileID 不变）。立柱脚 y 由脚下射线（从 108.4 向下）定；
    /// 横杆连相邻柱顶（随坡抬升）。材质只引用现有 MC_Hazard（立柱）/ MC_Yellow（横杆），不新建。
    /// </summary>
    public static string P0Wave_Railing(bool readOnly = false)
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        Physics.SyncTransforms();
        var holder = Child(root, "护栏_楼梯井");
        var matPost = McMaterial("MC_Hazard");
        var matBar = McMaterial("MC_Yellow");
        if (!readOnly && (matPost == null || matBar == null)) return "WARN MC_Hazard / MC_Yellow 材质缺失（先跑 Stage8_Materials）";
        var sb = new StringBuilder();
        // 柱脚：从 108.4 向下（避开 108.5 的 L2 楼板）取所有命中里**最低且 ≥98.5** 的一条——平台上有管件 / 杂物（如 (−23,134) 处 101.22 的装饰），
        // 第一击会站到道具顶上；楼梯井下方是空腔（无站厅楼板），98.5 以下没有可走面，所以「最低命中」才是真正的平台 / 坡道 / 落台面。
        var feet = new List<Vector3>();
        foreach (var xz in RailingPostsXZ)
        {
            var hits = Physics.RaycastAll(new Vector3(xz.x, 108.4f, xz.y), Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !h.collider.isTrigger && h.point.y >= FloorY + 4.5f).OrderBy(h => h.point.y).ToArray();
            float y = hits.Length > 0 ? hits[0].point.y : float.NaN;
            feet.Add(new Vector3(xz.x, y, xz.y));
        }
        if (feet.Any(f => float.IsNaN(f.y))) return "WARN 护栏柱脚下找不到地面：" + string.Join(" ", feet.Where(f => float.IsNaN(f.y)).Select(f => f.x.ToString("F1") + "," + f.z.ToString("F1")).ToArray());
        int created = 0;
        for (int i = 0; i < feet.Count; i++)
        {
            Vector3 c = feet[i] + Vector3.up * (RailingHeight * 0.5f);
            if (EnsureP0Box(holder, "立柱_" + (i + 1), c, new Vector3(RailingPostSize, RailingHeight, RailingPostSize), Quaternion.identity, matPost, readOnly, ref created))
                sb.AppendLine("  立柱_" + (i + 1) + " 脚 " + feet[i].ToString("F2"));
            if (i == 0) continue;
            Vector3 a = feet[i - 1] + Vector3.up * (RailingHeight - BarHeight * 0.5f - 0.02f), b = feet[i] + Vector3.up * (RailingHeight - BarHeight * 0.5f - 0.02f);
            Vector3 mid = (a + b) * 0.5f, dir = b - a; float len = dir.magnitude;
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            EnsureP0Box(holder, "横杆_" + i, mid, new Vector3(BarWidth, BarHeight, len), rot, matBar, readOnly, ref created);
        }
        // 修剪：数组缩短后（如 2026-12-22 去掉落台段的 2 根）旧场景里多出来的编号柱 / 杆要删掉，否则会留成孤儿
        int pruned = 0;
        if (!readOnly)
            foreach (var t in holder.Cast<Transform>().ToList())
            {
                int k; if (t.name.StartsWith("立柱_") && int.TryParse(t.name.Substring(3), out k) && k > feet.Count) { UnityEngine.Object.DestroyImmediate(t.gameObject); pruned++; }
                else if (t.name.StartsWith("横杆_") && int.TryParse(t.name.Substring(3), out k) && k >= feet.Count) { UnityEngine.Object.DestroyImmediate(t.gameObject); pruned++; }
            }
        int posts = holder.Cast<Transform>().Count(t => t.name.StartsWith("立柱_")), bars = holder.Cast<Transform>().Count(t => t.name.StartsWith("横杆_"));
        var bc = holder.GetComponentsInChildren<BoxCollider>(true);
        sb.Append("护栏_楼梯井: 立柱 " + posts + " / 横杆 " + bars + " / BoxCollider " + bc.Length + "（柱高 " + RailingHeight + "）| 本次新建 " + created + " 修剪 " + pruned + " | 首柱 " + feet[0].ToString("F2") + " → 末柱 " + feet[feet.Count - 1].ToString("F2") + " | 材质 " + (matPost != null ? matPost.name : "null") + "/" + (matBar != null ? matBar.name : "null"));
        return sb.ToString();
    }

    private static bool EnsureP0Box(Transform parent, string name, Vector3 worldCenter, Vector3 size, Quaternion rot, Material mat, bool readOnly, ref int created)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            if (readOnly) return false;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);   // 自带 BoxCollider（size 1 随缩放）
            go.name = name;
            go.transform.SetParent(parent, true);
            go.isStatic = true;
            t = go.transform;
            created++;
        }
        else if (readOnly) return true;
        t.SetPositionAndRotation(worldCenter, rot);
        t.localScale = size;
        var r = t.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        var bc = t.GetComponent<BoxCollider>();
        if (bc != null) { bc.center = Vector3.zero; bc.size = Vector3.one; }
        return true;
    }

    // ================= ③b P0-7 楼梯口牌 =================

    /// <summary>
    /// 复用 metro_sign.glb 的单根导向立柱（ChevPostR；去掉另一根与脚下的 ExitBox），立在斜板① 脚下 (−37.5, 地面, 129.8)，板面朝西（局部 +Z → 世界 −X，yaw −90）。
    /// 幂等：楼梯口牌/metro_sign 存在即只摆位（多余的重复实例会被清掉）。柱顶 ≈ 地面 + 2.52 ≈ 96.6（提案 y 口径 = 柱顶 / 视觉中心）。
    /// </summary>
    public static string P0Wave_StairSign(bool readOnly = false)
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        Physics.SyncTransforms();
        var holder = Child(root, "楼梯口牌");
        // 脚下：排除本组自己的碰撞（MC_牌柱碰撞顶 96.55 比地面高，重跑时第一击会打到它，牌子就会站到自己柱顶上）；
        // 只认 FloorY+1.5 以下最高的那条（站厅地面 / 斜板① 脚），别穿到楼板下面的低层去。
        var own = new HashSet<Collider>(holder.GetComponentsInChildren<Collider>(true));
        RaycastHit g;
        var ghits = Physics.RaycastAll(new Vector3(StairSignXZ.x, FloorY + 5f, StairSignXZ.z), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => !h.collider.isTrigger && !own.Contains(h.collider) && h.point.y <= FloorY + 1.5f).OrderByDescending(h => h.point.y).ToArray();
        bool gfound = ghits.Length > 0;
        g = gfound ? ghits[0] : default(RaycastHit);
        float groundY = gfound ? g.point.y : FloorY;
        var sb = new StringBuilder();
        // 幂等：只认 楼梯口牌/metro_sign 这一份。首版按「直接子节点里找 ChevPostR」判存在，而那些节点在 metro_sign 之下，重跑会多造一份——顺手把多余的清掉。
        var dups = holder.Cast<Transform>().Where(t => t.name == "metro_sign").Skip(1).Select(t => t.gameObject).ToList();
        if (!readOnly && dups.Count > 0) { foreach (var d in dups) UnityEngine.Object.DestroyImmediate(d); sb.AppendLine("  清理重复 metro_sign ×" + dups.Count); }
        var sign = holder.Find("metro_sign");
        if (sign == null)
        {
            if (readOnly) return "楼梯口牌 MISSING（未创建）";
            var inst = InstantiateModel("metro_sign.glb", holder, StairSignXZ + Vector3.up * groundY, Quaternion.Euler(0f, -90f, 0f));
            if (inst == null) return "WARN metro_sign.glb missing";
            inst.name = "metro_sign";
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                if (t != inst.transform && !t.name.StartsWith("MetroSign_ChevPostR")) UnityEngine.Object.DestroyImmediate(t.gameObject);
            StripColliders(inst);
            // 把留下的立柱平移到根下（模型里它在局部 x=3）
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (t != inst.transform) t.localPosition = new Vector3(0f, t.localPosition.y, t.localPosition.z);
            var col = AddBox("MC_牌柱碰撞", inst.transform, inst.transform.position + Vector3.up * 1.26f, new Vector3(0.22f, 2.52f, 0.22f), Quaternion.identity);
            col.transform.SetSiblingIndex(0);
            EditorUtility.SetDirty(inst);
            sign = inst.transform;
            sb.AppendLine("  新建 1 根导向柱（ChevPostR，节点 " + (inst.GetComponentsInChildren<Transform>(true).Length - 2) + "）");
        }
        if (!readOnly)
        {
            sign.SetPositionAndRotation(StairSignXZ + Vector3.up * groundY, Quaternion.Euler(0f, -90f, 0f));
            var col = sign.Find("MC_牌柱碰撞");
            if (col != null) col.position = sign.position + Vector3.up * 1.26f;
        }
        Physics.SyncTransforms();
        Bounds b = default; bool f = true;
        foreach (var r in sign.GetComponentsInChildren<Renderer>(true)) { if (f) { b = r.bounds; f = false; } else b.Encapsulate(r.bounds); }
        Vector3 facing = sign.forward;   // 局部 +Z（板面法线一侧）→ 世界
        sb.Append("楼梯口牌 base " + sign.position.ToString("F2") + "（脚下 " + (g.collider != null ? g.collider.name.Trim('"') + "@" + g.point.y.ToString("F2") : "default FloorY") + "）yaw " + sign.eulerAngles.y.ToString("F0") + " 板面法线侧 → " + facing.ToString("F1") + "（朝西 = −X）| bounds x " + b.min.x.ToString("F2") + ".." + b.max.x.ToString("F2") + " y " + b.min.y.ToString("F2") + ".." + b.max.y.ToString("F2") + " z " + b.min.z.ToString("F2") + ".." + b.max.z.ToString("F2") + "（柱顶 ≈ " + b.max.y.ToString("F2") + "，提案 y 96.6）| collider=" + (sign.Find("MC_牌柱碰撞") != null));
        return sb.ToString();
    }

    // ================= ④ P0-1 门阈回拉组件 =================

    /// <summary>新 GO MetroGameplay/异常/门阈回拉 挂 MetroThresholdPullback；显式拖 blackout（渐熄中枢）与 beacon（DoorBeaconLight 的 Light）并写 worldName=Metro（留空也能按名自动找，显式更稳）。</summary>
    public static string P0Wave_Pullback(bool readOnly = false)
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var anom = Child(root, "异常");
        var t = anom.Find("门阈回拉");
        var sb = new StringBuilder();
        MetroThresholdPullback tp;
        if (t == null)
        {
            if (readOnly) return "异常/门阈回拉 MISSING（未挂载）";
            t = new GameObject("门阈回拉").transform;
            t.SetParent(anom, false);
            sb.AppendLine("  新建 GO MetroGameplay/异常/门阈回拉");
        }
        t.position = PullbackPos;
        tp = t.GetComponent<MetroThresholdPullback>();
        if (tp == null)
        {
            if (readOnly) return "异常/门阈回拉 存在但未挂 MetroThresholdPullback";
            tp = t.gameObject.AddComponent<MetroThresholdPullback>();
            sb.AppendLine("  挂 MetroThresholdPullback");
        }
        var blackout = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        var beaconT = root.Find("DoorBeaconLight");
        var beacon = beaconT != null ? beaconT.GetComponent<Light>() : null;
        if (!readOnly)
        {
            var so = new SerializedObject(tp);
            so.FindProperty("blackout").objectReferenceValue = blackout;
            so.FindProperty("beacon").objectReferenceValue = beacon;
            so.FindProperty("worldName").stringValue = "Metro";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tp);
        }
        var rso = new SerializedObject(tp);
        sb.Append("门阈回拉 @" + t.position.ToString("F2") + " comp=" + (tp != null) + " blackout=" + (rso.FindProperty("blackout").objectReferenceValue != null) + " beacon=" + (rso.FindProperty("beacon").objectReferenceValue != null ? ((Light)rso.FindProperty("beacon").objectReferenceValue).name : "null") + " worldName=" + rso.FindProperty("worldName").stringValue + " duration=" + rso.FindProperty("durationSeconds").floatValue + " hintDelay=" + rso.FindProperty("hintDelaySeconds").floatValue);
        return sb.ToString();
    }

    // ================= ⑤ Q3=B baseDrain × darknessMultiplier =================

    /// <summary>MetroBlackout 场景值：baseDrain 1 → 0.2，darknessMultiplier 1.5 → 3.5（Q3=B，2026-12-22 总监拍板；单改 0.2 不是选项）。</summary>
    public static string P0Wave_Q3(bool readOnly = false)
    {
        var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        if (mb == null) return "MetroBlackout NOT FOUND";
        var so = new SerializedObject(mb);
        float bd0 = so.FindProperty("baseDrain").floatValue, dm0 = so.FindProperty("darknessMultiplier").floatValue;
        if (!readOnly)
        {
            so.FindProperty("baseDrain").floatValue = 0.2f;
            so.FindProperty("darknessMultiplier").floatValue = 3.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mb);
        }
        var after = new SerializedObject(mb);
        return "MetroBlackout@" + mb.gameObject.name + " baseDrain " + bd0.ToString("F2") + " → " + after.FindProperty("baseDrain").floatValue.ToString("F2") + " darknessMultiplier " + dm0.ToString("F2") + " → " + after.FindProperty("darknessMultiplier").floatValue.ToString("F2") + (readOnly ? "（只读）" : "") + " segmentInterval=" + after.FindProperty("segmentInterval").floatValue.ToString("F0");
    }

    // ================= ⑥ P0-8 b1 托面复检 =================

    /// <summary>Verify12 式：《值班记录》b1 新位 (−45.8, 94.09, 136.5) 脚下 3m 内必须有托面且离地 ≤0.45m；顺带核对是否离开轨排 A 判定边。</summary>
    public static string P0Wave_CheckB1()
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        Physics.SyncTransforms();
        var b1 = root.Find("残档/残档_值班记录");
        if (b1 == null) return "残档/残档_值班记录 NOT FOUND";
        RaycastHit h;
        bool ground = Physics.Raycast(b1.position + Vector3.up * 0.02f, Vector3.down, out h, 3f, ~0, QueryTriggerInteraction.Ignore);
        float gap = ground ? b1.position.y - h.point.y : float.NaN;
        var hz = root.GetComponentInChildren<MetroTrackHazard>(true);
        bool onTrack = hz != null && hz.OnTrack(b1.position);
        return "残档_值班记录 @" + b1.position.ToString("F2") + " 脚下 " + (ground ? h.collider.name.Trim('"') + "@" + h.point.y.ToString("F2") + " gap=" + gap.ToString("F2") : "none") + (ground && gap <= 0.45f ? "✓" : "✗") + " | OnTrack=" + onTrack + "（expect False：离开轨排 A 判定边 x −44.80）| 距夜班须知 " + Vector3.Distance(b1.position, root.Find("残档/残档_夜班须知").position).ToString("F2") + "m";
    }

    // ================= 走出测试（只读，定位护栏边线用） =================

    /// <summary>
    /// 胶囊走出测试（只读）：按 CharacterController（高 2.0 / 半径 0.3）从可走面上的起点沿方向每 0.1m 一步，脚取胶囊前沿 0.3m 内最高地面（模拟控制器爬坡），
    /// 记录最后可站点与原因（DROP 落差 &gt;0.3 / VOID 下方无地 / WALL 胶囊被挡 / STEP-UP）。P0-7 护栏边线以此为准。
    /// </summary>
    public static string P0Wave_WalkOff()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        System.Func<Vector3, Vector3, string> walk = (start, dir) =>
        {
            Vector3 feet = start; float lastGround = feet.y;
            System.Func<Vector3, RaycastHit?> gHit = p => { RaycastHit g; return Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out g, 1.2f, ~0, QueryTriggerInteraction.Ignore) ? g : (RaycastHit?)null; };
            for (int i = 0; i < 160; i++)
            {
                Vector3 probe = feet + dir * 0.1f;
                var g1h = gHit(probe);
                if (g1h == null) { RaycastHit d; string to = Physics.Raycast(probe + Vector3.up * 0.6f, Vector3.down, out d, 100f, ~0, QueryTriggerInteraction.Ignore) ? d.collider.name.Trim('"') + "@" + d.point.y.ToString("F2") : "VOID(100m 内无地面)"; return "最后可站 (" + feet.x.ToString("F2") + "," + feet.z.ToString("F2") + ") y=" + lastGround.ToString("F2") + " → 再走一步失去地面，下方 " + to; }
                float g1 = g1h.Value.point.y; var g2h = gHit(probe + dir * 0.3f); float g2 = g2h != null ? g2h.Value.point.y : g1;
                float groundY = Mathf.Max(g1, g2);
                if (lastGround - g1 > 0.30f) { RaycastHit d; string to = Physics.Raycast(probe + Vector3.up * 0.6f, Vector3.down, out d, 100f, ~0, QueryTriggerInteraction.Ignore) ? d.collider.name.Trim('"') + "@" + d.point.y.ToString("F2") : "VOID"; return "最后可站 (" + feet.x.ToString("F2") + "," + feet.z.ToString("F2") + ") y=" + lastGround.ToString("F2") + " → DROP " + (lastGround - g1).ToString("F2") + "m to " + to; }
                if (groundY - lastGround > 0.30f) return "最后可站 (" + feet.x.ToString("F2") + "," + feet.z.ToString("F2") + ") y=" + lastGround.ToString("F2") + " → STEP-UP " + (groundY - lastGround).ToString("F2") + "m（不是坠落口）";
                Vector3 nf = new Vector3(probe.x, groundY, probe.z);
                // 阻挡判定排除脚下那块地面碰撞体本身（大楼梯是一整块 MeshCollider，不排除的话站在上面就算「被挡」）
                var hits = Physics.OverlapCapsule(nf + Vector3.up * 0.31f, nf + Vector3.up * 1.7f, 0.3f, ~0, QueryTriggerInteraction.Collide);
                string who = ""; foreach (var c in hits) { if (c.isTrigger || c == g1h.Value.collider) continue; if (c.bounds.max.y > nf.y + 0.5f && c.bounds.min.y < nf.y + 1.7f) { who = c.name.Trim('"').Replace("PAEA01_", ""); break; } }
                if (who != "") return "最后可站 (" + feet.x.ToString("F2") + "," + feet.z.ToString("F2") + ") y=" + lastGround.ToString("F2") + " → WALL " + who + (who.StartsWith("立柱") || who.StartsWith("横杆") ? "（= P0-7 护栏）" : "（套件自带，不是坠落口）");
                feet = nf; lastGround = groundY;
                if (Mathf.Abs(feet.x) > 32f || Mathf.Abs(feet.z - 134f) > 22f) break;
            }
            return "一直走到 (" + feet.x.ToString("F2") + "," + feet.z.ToString("F2") + ") y=" + lastGround.ToString("F2") + " 无边";
        };
        System.Func<float, float, Vector3> gAt = (x, z) => { RaycastHit h; return Physics.Raycast(new Vector3(x, 108.4f, z), Vector3.down, out h, 20f, ~0, QueryTriggerInteraction.Ignore) ? h.point : new Vector3(x, FloorY, z); };
        Vector3 N = Vector3.forward, E = Vector3.right, W = Vector3.left, S = Vector3.back;
        sb.AppendLine("斜板② 西侧（提案 x −8.2 / z 130~138）：");
        foreach (float z in new[] { 131.5f, 132f, 133f, 134f }) sb.AppendLine("  斜板② 上 (" + (-5.0f).ToString("F1") + "," + z.ToString("F1") + ") 向西: " + walk(gAt(-5f, z), W));
        // 落台北沿：套件斜梁与落台是同一块 MeshCollider，胶囊走出测试把脚下碰撞体整体排除、测不出它——改为直接量边沿处的梁底面
        foreach (float x in new[] { -10.5f, -9.5f, -8.6f })
        {
            RaycastHit u; float under = Physics.Raycast(new Vector3(x, 104.2f, 131.45f), Vector3.up, out u, 4f, ~0, QueryTriggerInteraction.Ignore) && !u.collider.name.StartsWith("立柱") && !u.collider.name.StartsWith("横杆") ? u.point.y : float.NaN;
            sb.AppendLine("  104.11 落台 (" + x.ToString("F1") + ",131.45) 向北: " + walk(new Vector3(x, 104.11f, 130.6f), N) + " | 套件斜梁底面 " + (float.IsNaN(under) ? "无" : under.ToString("F2") + "（胶囊顶 105.81 → " + (under <= 105.81f ? "挡住" : "可钻过") + "）"));
        }
        sb.AppendLine("楼梯井其余临空边（同一空腔）：");
        foreach (float x in new[] { -25f, -22f, -19f }) sb.AppendLine("  99.1 平台 (" + x.ToString("F0") + ",133.5) 向北: " + walk(gAt(x, 133.5f), N));
        foreach (float z in new[] { 132f, 133.5f }) sb.AppendLine("  99.1 平台 (-19," + z.ToString("F1") + ") 向东: " + walk(gAt(-19f, z), E));
        foreach (float x in new[] { -16.5f, -14.5f, -13f }) sb.AppendLine("  Plane 坡道 (" + x.ToString("F1") + ",130.5) 向北: " + walk(gAt(x, 130.5f), N));
        sb.AppendLine("斜板② 上坡（通 L2 的最后一截）：");
        sb.AppendLine("  斜板② (-5.7,131.6) 向北: " + walk(gAt(-5.72f, 131.6f), N) + "  ← Seal_Floor_Hall 楼板把坡顶盖住：z≈134.6 起净空 <2.0m（既有状况，本波不改）");
        return sb.ToString();
    }
}
