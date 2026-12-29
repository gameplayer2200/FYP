using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 12）：2026-12-19 总监布置修正——浮空拾取物落台面、复读磁带垫箱子、两件废料挪位。
/// 幂等：全部是「存在即挪位」，可反复重跑。过轨板 / 警示牌 / 站钟柱 / 街机不在这里，分别在 Stage9 / Stage10。
/// 每条改动的原坐标、新坐标、原因登记在 production/levels/metro/scene-change-log.md。
/// </summary>
public static partial class MetroSceneDev
{
    // ================= 阶段 12：总监布置修正（2026-12-19） =================

    public static string Stage12_Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Metro") return "请在 Metro 场景里运行（当前：" + scene.name + "）";
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var items = root.Find("Items");
        var scraps = root.Find("废料");
        var archs = root.Find("残档");
        Physics.SyncTransforms();

        Action<Transform, Vector3, string> place = (t, p, label) =>
        {
            if (t == null) { sb.AppendLine("WARN missing: " + label); return; }
            sb.AppendLine(label + " " + t.position.ToString("F2") + " -> " + p.ToString("F2"));
            t.position = p;
        };
        // 手电筒 / 万用表历史上落在场景根（不在 Items 下），两处都找
        System.Func<string, Transform> find = n => items.Find(n) ?? (GameObject.Find(n) != null ? GameObject.Find(n).transform : null);

        // 1) 浮空拾取物落到台面（勘察实测离地：手电筒 0.80m / 万用表 0.75m / 夜班须知下沉 13cm 卡进托盘）
        //    手电筒 → 软盘 #1 那个 Props_Box_T2 箱顶（y 94.95），同一张「值班桌面」
        place(find("道具_手电筒_Metro"), new Vector3(-47.4f, 94.96f, 128.5f), "手电筒");
        //    万用表 → L2 碎墙台 Wall_broken_01c 顶面（y 109.32），距副闸 3.3m 仍能同时看见
        place(find("道具_万用表"), new Vector3(-9.7f, 109.34f, 160.3f), "万用表");
        //    夜班须知 → 门前托盘面（y 94.44）
        place(archs.Find("残档_夜班须知"), new Vector3(-47.4f, 94.46f, 137.6f), "夜班须知");
        //    2026-12-22 P0-8（提案 §4）：《值班记录》b1 原在 (−44.8, 94.09, 136.5)，骑在轨排 A 判定边 x −44.80 上——
        //    与同一张「值班桌面」的夜班须知分家。挪 1 m 到托盘旁（−45.8, 94.09, 136.5）：离开轨排、仍在站厅、不出黄线；
        //    y 不变（94.09 = 地面 94.03 + 拾取物离地 6 cm，脚下托面 = 地面）。t5 复检见 P0Wave ⑥ / Verify12。
        place(archs.Find("残档_值班记录"), new Vector3(-45.8f, 94.09f, 136.5f), "值班记录");

        // 2) 复读磁带：原悬在西轨正上方 1.3m。站厅东北角垫一个原生 Props_Box_T2（复制软盘 #1 那个），和北口站钟成组
        var tape = items.Find("Specimen_复读磁带");
        var surfaces = Child(root, "道具台面");
        var crate = surfaces.Find("箱子_复读磁带垫");
        if (crate == null)
        {
            GameObject src = null;
            GameObject art = null;
            foreach (var r in scene.GetRootGameObjects()) if (r.name.StartsWith("__EA_ART__")) art = r;
            if (art != null)
                foreach (var r in art.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.name.StartsWith("PAEA01_GroundDecor_Props_Box_T2_01a_PRE")) continue;
                    // 取西走道那只最小的（1.1m 宽，顶面 94.97）；软盘 #1 脚下那只是 2.3m 的大货箱，太占道
                    if (r.bounds.Contains(new Vector3(-56.7f, 94.8f, 144.7f))) { src = r.gameObject; break; }
                }
            if (src == null) sb.AppendLine("WARN crate source (Props_Box_T2 (5) at west walkway z144) not found");
            else
            {
                crate = UnityEngine.Object.Instantiate(src, surfaces).transform;
                crate.name = "箱子_复读磁带垫";
                sb.AppendLine("crate duplicated from " + src.name);
            }
        }
        if (crate != null)
        {
            // 实例的轴心在箱底。按站台地面放置，顶面约 94.79，磁带交互点约 94.96。
            // InteractionRunner 从玩家脚下量 1.5m，原交互点 95.65 站立时无法触及。
            crate.position = new Vector3(-45.75f, 94.03f, 141.5f);
            crate.localScale = Vector3.one * 0.43f;
            crate.rotation = Quaternion.Euler(0f, 15f, 0f);
            Physics.SyncTransforms();
            var rr = crate.GetComponentsInChildren<Renderer>(true);
            Bounds bb = rr[0].bounds;
            foreach (var r in rr) bb.Encapsulate(r.bounds);
            sb.AppendLine("crate @ " + crate.position.ToString("F2") + " top=" + bb.max.y.ToString("F2") + " x=" + bb.min.x.ToString("F2") + ".." + bb.max.x.ToString("F2"));
            if (tape != null)
            {
                tape.position = new Vector3(crate.position.x, bb.max.y, crate.position.z);
                Physics.SyncTransforms();
                var tr = tape.GetComponentsInChildren<Renderer>(true);
                Bounds tb = tr[0].bounds; foreach (var r in tr) tb.Encapsulate(r.bounds);
                tape.position += Vector3.up * (bb.max.y + 0.01f - tb.min.y);   // 包围盒底面坐在箱顶上
                sb.AppendLine("复读磁带 " + tape.position.ToString("F2") + " (on crate, bottom=" + (bb.max.y + 0.01f).ToString("F2") + ")");
            }
            else sb.AppendLine("WARN missing: 复读磁带");
        }

        // 3) 两件废料：探头原在封死的 L1 → L2 西北角（改名，Stage7 表同步）；挂钟原站在轨排 A 上 → 安全岛
        var cam = scraps.Find("废料_探头_上层L1");
        if (cam != null) { cam.name = "废料_探头_上层L2西北"; sb.AppendLine("renamed 废料_探头_上层L1 -> 废料_探头_上层L2西北"); }
        place(scraps.Find("废料_探头_上层L2西北"), new Vector3(-21.0f, 108.83f, 194.0f), "探头");
        place(scraps.Find("废料_挂钟_隧道A"), new Vector3(-45.3f, 94.06f, 85.0f), "挂钟");

        EditorSceneManager.MarkSceneDirty(scene);
        sb.AppendLine(SaveAll());
        return sb.ToString();
    }

    /// <summary>阶段 12 验收（编辑模式，只读）：每件东西脚下 0.4m 内必须有托面。</summary>
    public static string Verify12()
    {
        var sb = new StringBuilder();
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        Physics.SyncTransforms();
        System.Func<string, Transform> find = n => root.Find(n) ?? (GameObject.Find(n) != null ? GameObject.Find(n).transform : null);
        string[] paths =
        {
            "道具_手电筒_Metro", "道具_万用表", "Items/Specimen_复读磁带", "残档/残档_夜班须知", "残档/残档_值班记录",
            "废料/废料_探头_上层L2西北", "废料/废料_挂钟_隧道A", "街机/MC_街机模型",
        };
        foreach (var p in paths)
        {
            var t = find(p);
            if (t == null) { sb.Append(p + "=MISSING | "); continue; }
            RaycastHit h;
            bool ground = Physics.Raycast(t.position + Vector3.up * 0.02f, Vector3.down, out h, 3f);
            float gap = ground ? t.position.y - h.point.y : float.NaN;
            sb.Append(p.Substring(p.LastIndexOf('/') + 1) + "@" + t.position.ToString("F2") + " gap=" + (ground ? gap.ToString("F2") + "(" + h.collider.name + ")" : "none") + (ground && gap <= 0.45f ? "✓" : "✗") + " | ");
        }
        // 托面正确不代表能拿到。用北口南侧通道中可站立的实测脚点检查首次交互距离。
        var tape = find("Items/Specimen_复读磁带");
        var pickup = tape != null ? tape.GetComponent<SpecimenPickup>() : null;
        if (pickup != null)
        {
            float d = Vector3.Distance(new Vector3(-45.75f, 94.11f, 140.42f), pickup.GetInteractionPoint().position);
            sb.Append("磁带站立拾取距离=" + d.ToString("F2") + "m " + (d <= pickup.InteractionRange ? "✓" : "✗"));
        }
        else sb.Append("磁带交互组件缺失 ✗");
        return sb.ToString();
    }
}
