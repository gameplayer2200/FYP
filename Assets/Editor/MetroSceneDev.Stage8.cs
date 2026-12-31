using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 4b）：阶段 8 —— 把 Blender 自制模型装进场景（替换灰盒，脚本宿主与碰撞体原地保留）
/// 以及阶段 8 的验收。材质/模型实例化工具见 MetroSceneDev.Models.cs。
/// </summary>
public static partial class MetroSceneDev
{
    // =====================================================================
    // 阶段 8：把自制模型装进场景（幂等：先删掉上一轮生成的 MC_* 物体）
    // =====================================================================

    public static string Stage8_Models()
    {
        var sb = new StringBuilder();
        var root = GameRoot();
        var pr = root.Find("配电室");
        var anom = root.Find("异常");
        var items = root.Find("Items");
        var car = root.Find("尾节车厢");
        if (pr == null || anom == null || items == null || car == null) return "scene layout unexpected";

        // 0) 清掉上一轮生成的物体（名字都以 MC_ 开头；只删最外层，子物体随之销毁）
        int removed = 0;
        var doomed = new List<GameObject>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == root || !t.name.StartsWith("MC_", StringComparison.Ordinal)) continue;
            bool nested = false;
            for (var a = t.parent; a != null && a != root; a = a.parent)
                if (a.name.StartsWith("MC_", StringComparison.Ordinal)) { nested = true; break; }
            if (!nested) doomed.Add(t.gameObject);
        }
        foreach (var go in doomed) UnityEngine.Object.DestroyImmediate(go);
        removed = doomed.Count;
        sb.AppendLine("removed old MC_ objects: " + removed);

        // 1) 尾节车厢 ---------------------------------------------------------
        {
            var hinge = car.Find("端门_铰链");
            // 门洞碰撞体对齐新模型的居中门洞（旧灰盒门洞偏西 0.2m）
            car.Find("门框_左柱").position = new Vector3(-42.55f, 95.5f, 170.0f);
            car.Find("门框_右柱").position = new Vector3(-40.45f, 95.5f, 170.0f);
            car.Find("门框_楣").position = new Vector3(-41.5f, 96.65f, 170.0f);
            hinge.position = new Vector3(-42.45f, 95.45f, 170.0f);
            var leaf = hinge.Find("端门_门板");
            if (leaf != null)
            {
                // 2026-12-16 修复“车厢有两扇门”：门板宿主是灰盒立方体，带着 (1.9, 2.5, 0.1) 的缩放，
                // 模型网格挂上去被拉成 3.6 × 5.4m 竖在车厢边上（就是截图里那个带窗的紫色大方块），
                // 而且它的渲染器之前没被关掉（Find 只找直接子物体）。现在：缩放归一、枢轴挪到铰链轴、
                // 碰撞体尺寸改写进 BoxCollider，再关掉灰盒渲染。
                var lbc = leaf.GetComponent<BoxCollider>();
                Vector3 sizeW = Vector3.Scale(leaf.lossyScale, lbc != null ? lbc.size : Vector3.one);
                Vector3 centerW = leaf.TransformPoint(lbc != null ? lbc.center : Vector3.zero);
                leaf.localScale = Vector3.one;
                leaf.position = hinge.position;
                leaf.rotation = hinge.rotation;
                if (lbc != null) { lbc.center = leaf.InverseTransformPoint(centerW); lbc.size = sizeW; }
                HideRenderers(leaf.gameObject);
            }
            foreach (var n in new[] { "车厢_地板", "车厢_左墙", "车厢_右墙", "车厢_顶", "车厢_尾墙", "门框_左柱", "门框_右柱",
                                      "门框_楣", "战利品_木箱1", "战利品_木箱2" })
            {
                var t = car.Find(n);
                if (t != null) HideRenderers(t.gameObject);
            }
            // 货箱碰撞体本来就是 0.75 / 0.55 的立方，和模型里的木箱对齐，无需改动

            var vis = InstantiateModel("metro_carriage.glb", car, new Vector3(-41.5f, 94.03f, 175f), Quaternion.identity);
            if (vis == null) { sb.AppendLine("ERROR: metro_carriage.glb missing"); }
            else
            {
                vis.name = "MC_车厢模型";
                vis.isStatic = false;
                // 门板网格挂到铰链下（PowerLockedDoor 旋转的是 端门_门板 的 localRotation）
                // 模型门板的节点原点就在铰链轴上（世界 -42.45, 95.45, 170），顶点相对于它，枢轴归位后直接挂
                if (leaf != null) AttachNodeMeshes(leaf, vis, "DoorLeaf", Vector3.zero, Quaternion.identity, "MC_门板");
                // 车厢灯的自发光灯管：复明后才亮
                var powered = car.GetComponentInChildren<PoweredLight>(true);
                var lampRenderer = FindRendererBySuffix(vis, "MC_LampWarm");
                if (powered != null && lampRenderer != null)
                {
                    var so = new SerializedObject(powered);
                    so.FindProperty("glowRenderer").objectReferenceValue = lampRenderer;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    sb.AppendLine("carriage lamp glow wired");
                }
                // 临时踏板 + 长椅碰撞体（视觉模型不带碰撞）
                AddBox("MC_踏板碰撞", car, new Vector3(-41.5f, 94.11f, 169.6f), new Vector3(1.9f, 0.16f, 0.70f), Quaternion.identity);
                AddBox("MC_长椅碰撞_西", car, new Vector3(-42.32f, 94.84f, 173.5f), new Vector3(0.60f, 0.98f, 3.6f), Quaternion.identity);
                AddBox("MC_长椅碰撞_东", car, new Vector3(-40.68f, 94.84f, 173.8f), new Vector3(0.60f, 0.98f, 4.2f), Quaternion.identity);
                sb.AppendLine("carriage model placed");
            }
            // 软盘 #2 挪到车尾木箱顶上（原先埋在木箱里看不见）
            var f2 = items.Find("Specimen_软盘2");
            if (f2 != null) f2.SetPositionAndRotation(new Vector3(-42.1f, 95.15f, 178.4f), Quaternion.Euler(0f, 40f, 0f));
        }

        // 2) 软盘 ×2 ------------------------------------------------------------
        foreach (var name in new[] { "Specimen_软盘1", "Specimen_软盘2" })
        {
            var host = items.Find(name);
            if (host == null) continue;
            HideRenderers(host.gameObject);
            var vis = InstantiateModel("metro_floppy.glb", host, host.position, host.rotation);
            if (vis != null)
            {
                vis.name = "MC_软盘模型";
                vis.transform.localPosition = new Vector3(0f, -0.015f, 0f);
                vis.transform.localRotation = Quaternion.identity;
                sb.AppendLine(name + " model placed");
            }
        }

        // 3) 充电桩（替换外星怪占位；只改 Metro 实例，不动预制件与实验室实例）--------------
        {
            var host = items.Find("充电桩_Metro");
            if (host != null)
            {
                foreach (var t in host.GetComponentsInChildren<Transform>(true))
                    if (t != host && (t.name.StartsWith("Alien", StringComparison.Ordinal)))
                    {
                        t.gameObject.SetActive(false);
                        foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
                    }
                foreach (var r in host.GetComponents<Renderer>()) r.enabled = false;
                var pad = root.Find("充电桩_底座");
                if (pad != null)
                {
                    foreach (var r in pad.GetComponents<Renderer>()) r.enabled = false;
                    foreach (var c in pad.GetComponents<Collider>()) c.enabled = false;
                }
                var vis = InstantiateModel("metro_charge_station.glb", host, host.position, host.rotation);
                if (vis != null)
                {
                    vis.name = "MC_充电桩模型";
                    vis.transform.localPosition = new Vector3(0f, -0.17f, 0f);   // 底座落到地面 94.03
                    vis.transform.localRotation = Quaternion.identity;
                    var screen = FindRendererBySuffix(vis, "MC_Screen");
                    var rp = host.GetComponent<RequiresPower>();
                    if (rp != null && screen != null)
                    {
                        var so = new SerializedObject(rp);
                        so.FindProperty("statusIndicator").objectReferenceValue = screen;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        sb.AppendLine("charger screen wired");
                    }
                    sb.AppendLine("charger model placed");
                }
            }
        }

        // 4) 检修平台 + 钢梯（东南角陡梯 7 级、每级 0.279m < stepOffset 0.30；实测只有平台
        //    东南侧的碎石是空的，平台其余三面都被原生碎石包住，玩家不用超级跳也能上）------
        {
            var deck = pr.Find("检修平台");
            if (deck != null) HideRenderers(deck.gameObject);
            foreach (var n in new[] { "平台支腿1", "平台支腿2" })
            {
                var leg = pr.Find(n);
                if (leg == null) continue;
                HideRenderers(leg.gameObject);
                foreach (var c in leg.GetComponents<Collider>()) c.enabled = false;
            }
            var vis = InstantiateModel("metro_service_platform.glb", pr, new Vector3(-45.8f, 95.98f, 31.5f), Quaternion.identity);
            if (vis != null)
            {
                vis.name = "MC_检修平台模型";
                var colRoot = Child(pr, "MC_钢梯碰撞");
                // 2026-12-16 实测修正：东南角那条陡梯所在的轨排便道被原生碎石悬檐挡死（z≈34 / z≈39），
                // 真正走得到的是西侧——安全岛 → 碎石堆顶（y 94.92）→ 北沿短梯 → 台面。
                // 两段梯的踏步与侧挡都按 build_p1._flight 的几何生成（最低一级在 +Z，往 -Z 升）。
                System.Action<string, float, float, float, int, float, float> flight = (prefix, sx, zFar, baseY, n, rise, tread) =>
                {
                    for (int i = 1; i <= n; i++)
                    {
                        float top = baseY + i * rise;
                        AddBox(prefix + "_踏步" + i, colRoot, new Vector3(sx, (top + baseY) * 0.5f, zFar - (i - 0.5f) * tread), new Vector3(0.9f, top - baseY, tread), Quaternion.identity);
                    }
                    float run = n * tread, drop = n * rise;
                    Quaternion slope = Quaternion.Euler(Mathf.Atan2(drop, run) * Mathf.Rad2Deg, 0f, 0f);   // 绕 X 转：+Z（远端）低
                    float len = Mathf.Sqrt(run * run + drop * drop);
                    foreach (int s in new[] { -1, 1 })
                        AddBox(prefix + "_梯侧挡" + (s < 0 ? "西" : "东"), colRoot,
                            new Vector3(sx + s * 0.47f, baseY + drop * 0.5f + 0.55f, zFar - run * 0.5f), new Vector3(0.05f, 0.80f, len + 0.10f), slope);
                };
                flight("MC_北梯", -46.1f, 34.4f, 94.92f, 5, 0.212f, 0.26f);     // 碎石堆顶 → 台面
                flight("MC_堆梯", -47.0f, 39.66f, 94.03f, 4, 0.2225f, 0.28f);   // 安全岛地面 → 碎石堆顶
                sb.AppendLine("platform model + stair colliders placed (north stair + mound stair)");
            }
        }

        // 5) 主配电柜 -----------------------------------------------------------
        {
            var cab = pr.Find("配电箱");
            if (cab != null) HideRenderers(cab.gameObject);
            var vis = InstantiateModel("metro_breaker_cabinet.glb", pr, new Vector3(-46.4f, 95.98f, 30.70f), Quaternion.identity);
            if (vis != null) { vis.name = "MC_配电柜模型"; sb.AppendLine("cabinet model placed"); }
        }

        // 6) 三色线接线端子 -----------------------------------------------------
        {
            var variants = new Dictionary<string, string> { { "线_红线", "MC_CableRed" }, { "线_黄线", "MC_CableYellow" }, { "线_蓝线", "MC_CableBlue" } };
            foreach (var kv in variants)
            {
                var host = pr.Find(kv.Key);
                if (host == null) continue;
                HideRenderers(host.gameObject);
                host.localScale = Vector3.one;                       // 旧灰盒用非均匀缩放撑出圆柱，归一后模型才不变形
                var cc = host.GetComponent<CapsuleCollider>();
                if (cc != null) { cc.center = Vector3.zero; cc.height = 0.6f; cc.radius = 0.02f; cc.direction = 1; }
                var vis = InstantiateModel("metro_cable_terminal.glb", host, host.position, Quaternion.identity);
                if (vis == null) continue;
                vis.name = "MC_接线端子模型";
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.identity;
                var cableMat = McMaterial(kv.Value);
                foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
                    if (cableMat != null && Array.Exists(r.sharedMaterials, m => m != null && m.name == "MC_Cable"))
                        r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => (m != null && m.name == "MC_Cable") ? cableMat : m);
                var led = FindRendererBySuffix(vis, "MC_LampAmber");
                var pw = host.GetComponent<PowerWire>();
                if (pw != null && led != null)
                {
                    var so = new SerializedObject(pw);
                    so.FindProperty("statusLed").objectReferenceValue = led;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                sb.AppendLine(kv.Key + " terminal placed");
            }
        }

        // 7) 主电闸：拉杆挂到 闸刀 下，随 BreakerSwitch 一起转 -------------------------
        {
            var host = pr.Find("电闸");
            if (host != null)
            {
                HideRenderers(host.gameObject);
                host.localScale = Vector3.one;
                var bc = host.GetComponent<BoxCollider>();
                if (bc != null) { bc.center = Vector3.zero; bc.size = new Vector3(0.3f, 0.42f, 0.16f); }
                var lever = host.Find("闸刀");
                var vis = InstantiateModel("metro_main_breaker.glb", pr, new Vector3(-45.2f, 96.65f, 31.10f), Quaternion.identity);
                if (vis != null)
                {
                    vis.name = "MC_主电闸模型";
                    if (lever != null)
                    {
                        HideRenderers(lever.gameObject);
                        lever.localScale = Vector3.one;
                        lever.localPosition = new Vector3(0f, 0.10f, 0.13f);
                        lever.localRotation = Quaternion.identity;
                        AttachNodeMeshes(lever, vis, "Lever", Vector3.zero, Quaternion.identity, "MC_拉杆");
                    }
                    sb.AppendLine("main breaker placed");
                }
            }
        }

        // 8) 上层副闸 -----------------------------------------------------------
        {
            var host = pr.Find("上层副闸");
            if (host != null)
            {
                foreach (var n in new[] { "副闸_箱体", "副闸_立柱", "副闸_指示灯" })
                {
                    var t = host.Find(n);
                    if (t == null) continue;
                    HideRenderers(t.gameObject);
                    foreach (var c in t.GetComponents<Collider>()) c.enabled = false;
                }
                var lever = host.Find("副闸_拉杆");
                var vis = InstantiateModel("metro_sub_breaker.glb", host, host.position, host.rotation);
                if (vis != null)
                {
                    vis.name = "MC_副闸模型";
                    vis.transform.localPosition = Vector3.zero;
                    vis.transform.localRotation = Quaternion.identity;
                    if (lever != null)
                    {
                        HideRenderers(lever.gameObject);
                        lever.localScale = Vector3.one;
                        lever.localPosition = new Vector3(-0.17f, 0.26f, 0.335f);
                        lever.localRotation = Quaternion.identity;
                        AttachNodeMeshes(lever, vis, "Lever", Vector3.zero, Quaternion.identity, "MC_副闸拉杆");
                    }
                    var led = FindRendererBySuffix(vis, "MC_LampAmber");
                    var sub = host.GetComponent<MetroSubBreaker>();
                    if (sub != null && led != null)
                    {
                        var so = new SerializedObject(sub);
                        so.FindProperty("statusLed").objectReferenceValue = led;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    sb.AppendLine("sub breaker placed");
                }
            }
        }

        // 9) 对面的灯：信号灯柱（隧道净高 17m，吊挂够不到顶，改成立柱式）------------------
        {
            var host = anom.Find("对面的灯");
            if (host != null)
            {
                foreach (var r in host.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                var vis = InstantiateModel("metro_cage_lamp.glb", host, host.position, Quaternion.identity);
                if (vis != null)
                {
                    vis.name = "MC_信号灯柱";
                    vis.transform.localPosition = Vector3.zero;
                    vis.transform.localRotation = Quaternion.identity;
                    var bulb = FindRendererBySuffix(vis, "MC_Bulb");
                    var anomScript = host.GetComponent<UnreachableLightAnomaly>();
                    if (anomScript != null && bulb != null)
                    {
                        var so = new SerializedObject(anomScript);
                        so.FindProperty("glowRenderer").objectReferenceValue = bulb;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    sb.AppendLine("signal lamp placed");
                }
            }
        }

        // 10) 轨道暗影剪影 ------------------------------------------------------
        {
            var body = anom.Find("轨道暗影")?.Find("轮廓本体");
            if (body != null)
            {
                HideRenderers(body.gameObject);
                var vis = InstantiateModel("metro_shadow_figure.glb", body, body.position, body.rotation);
                if (vis != null)
                {
                    vis.name = "MC_暗影剪影";
                    vis.transform.localPosition = Vector3.zero;
                    vis.transform.localRotation = Quaternion.identity;
                    sb.AppendLine("shadow figure placed");
                }
            }
        }

        // 11) 导视灯箱：归途门上方 EXIT 牌 + 隧道 A 两块「往南」箭头牌柱 ------------------
        {
            var signRoot = Child(root, "MC_导视");
            var door = GameObject.Find("anywhere-door-Metro-A");
            if (door != null)
            {
                bool first = true;
                Bounds b = default;
                foreach (var r in door.GetComponentsInChildren<Renderer>(true))
                {
                    if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                }
                if (!first)
                {
                    var vis = InstantiateModel("metro_sign.glb", signRoot, new Vector3(b.center.x, b.max.y + 0.32f, b.min.z - 0.12f), Quaternion.Euler(0f, 180f, 0f));
                    if (vis != null)
                    {
                        KeepOnlyNode(vis, "ExitBox");
                        vis.name = "MC_EXIT牌";
                        ApplyExitPlate(vis);   // 走查 2026-12-20 第 16 条：套件牌面带朝左箭头，换成无箭头牌面
                        sb.AppendLine("exit sign above door @ " + vis.transform.position.ToString("F2") + " (door top " + b.max.y.ToString("F2") + ")");
                    }
                }
            }
            foreach (float z in new[] { 108f, 64f })
            {
                RaycastHit hit;
                if (!Physics.Raycast(new Vector3(-41.5f, 95.6f, z), Vector3.right, out hit, 14f)) { sb.AppendLine("no east wall at z=" + z); continue; }
                float x = hit.point.x - 0.55f;
                var vis = InstantiateModel("metro_sign.glb", signRoot, new Vector3(x, 94.03f, z), Quaternion.Euler(0f, -90f, 0f));
                if (vis == null) continue;
                KeepOnlyNode(vis, "ChevPostL");          // 牌面朝 -X（西，对着走道），箭头指向玩家左手边 = 南（配电室）
                vis.name = "MC_箭头牌_z" + z;
                AddBox("MC_箭头牌柱碰撞_z" + z, signRoot, new Vector3(x, 95.0f, z), new Vector3(0.12f, 2.0f, 0.12f), Quaternion.identity);
                sb.AppendLine("chevron sign @ (" + x.ToString("F2") + ", z=" + z + ")");
            }
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // ---------- EXIT 牌面（走查 2026-12-20 第 16 条）----------

    private const string ExitPlateTexPath = "Assets/Art/Props/MetroCustom/metro_exit_plate.png";
    private const string ExitPlateMatPath = "Assets/Material/MetroCustom/MC_ExitPlate.mat";

    // 以原 119×61 牌面的比例定义四个 21×35 字框，按目标分辨率直接绘制笔画。
    // 连续的 X 斜笔在远处仍能相接。坐标原点与 Unity 贴图一致，在左下角。
    private static Color32[] DrawExitPlate(int w, int h)
    {
        var bg = Px("49582D"); var bgDark = Px("3C4A25"); var frame = Px("2E3820"); var ink = Px("E9E4DC");
        var px = new Color32[w * h];
        var rnd = new System.Random(20261220);
        const int grainW = 119 * 4, grainH = 61 * 4;
        var grain = new bool[grainW * grainH];
        for (int i = 0; i < grain.Length; i++) grain[i] = rnd.NextDouble() < .10;

        for (int y = 0; y < h; y++)
        {
            float v = (y + .5f) * 61f / h - 30.5f, ay = Math.Abs(v);
            for (int x = 0; x < w; x++)
            {
                float u = (x + .5f) * 119f / w;
                int i = y * w + x;
                if (u < 1f || u > 118f || ay > 29.5f) { px[i] = frame; continue; }
                var paint = grain[(y * grainH / h) * grainW + x * grainW / w] ? bgDark : bg;
                int letter = (int)((u - 7f) / 28f);
                float dx = u - (17.5f + letter * 28f), ax = Math.Abs(dx);
                float edge = Math.Min(10.5f - ax, 17.5f - ay);
                if (edge < -.1f) { px[i] = paint; continue; }

                // 到笔画边界的有符号距离，内侧为正。只在边缘留一像素抗锯齿。
                float stroke;
                switch (letter)
                {
                    case 0: stroke = Math.Max(Math.Max(ay - 10.5f, -3.5f - dx), Math.Min(3.25f - ay, 4.5f - dx)); break; // E
                    case 1: stroke = 3.5f - Math.Abs(ax - ay * .4f); break; // X
                    case 2: stroke = Math.Max(ay - 10.5f, 3.5f - ax); break; // I
                    default: stroke = Math.Max(v - 10.5f, 3.5f - ax); break; // T
                }
                float coverage = .5f + Math.Min(edge, stroke) * (w / 119f);
                px[i] = Color32.Lerp(paint, ink, coverage);
            }
        }
        return px;
    }

    private static Texture2D ExitPlateTexture()
    {
        const int w = 2048, h = 1024;
        var png = ImageConversion.EncodeArrayToPNG(DrawExitPlate(w, h),
            UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, w, h);
        System.IO.File.WriteAllBytes(ExitPlateTexPath, png);
        AssetDatabase.ImportAsset(ExitPlateTexPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ExitPlateTexPath);
        imp.maxTextureSize = w;
        imp.filterMode = FilterMode.Trilinear;
        imp.anisoLevel = 4;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = true;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ExitPlateTexPath);
    }

    /// <summary>从套件的 MC_ExitG 复制一份，换贴图，并把 _MainTex_ST 从图集子区改回整张（牌面网格 UV 本来就是 0~1）。</summary>
    private static Material EnsureExitPlateMaterial()
    {
        var tex = ExitPlateTexture();
        var m = AssetDatabase.LoadAssetAtPath<Material>(ExitPlateMatPath);
        if (m == null)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/MetroCustom/MC_ExitG.mat");
            m = src != null ? new Material(src) : new Material(Shader.Find("Standard"));
            m.name = "MC_ExitPlate";
            AssetDatabase.CreateAsset(m, ExitPlateMatPath);
        }
        m.SetTexture("_MainTex", tex);
        m.SetTextureScale("_MainTex", Vector2.one);
        m.SetTextureOffset("_MainTex", Vector2.zero);
        if (m.HasProperty("_EmissionMap"))
        {
            m.SetTexture("_EmissionMap", tex);
            m.SetTextureScale("_EmissionMap", Vector2.one);
            m.SetTextureOffset("_EmissionMap", Vector2.zero);
        }
        if (System.Array.IndexOf(m.shaderKeywords, "_EMISSION") < 0) m.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    private static void ApplyExitPlate(GameObject vis)
    {
        var mat = EnsureExitPlateMaterial();
        int n = 0;
        foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.name.EndsWith("MC_ExitG", StringComparison.Ordinal)) continue;
            r.sharedMaterial = mat;
            n++;
        }
        if (n == 0) Debug.LogWarning("MC_EXIT牌：没找到 *MC_ExitG 牌面渲染器");
    }

    /// <summary>走查修复 16：给场景里现成的 MC_EXIT牌 换无箭头牌面（幂等）。</summary>
    public static string FixExitPlate()
    {
        var go = GameObject.Find("MC_EXIT牌");
        if (go == null) return "MC_EXIT牌 NOT FOUND";
        ApplyExitPlate(go);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return "exit plate -> " + ExitPlateMatPath + " + " + ExitPlateTexPath;
    }

    /// <summary>一套 GLB 里含多个独立节点时，只留下指定节点的网格并把它们归到原点。</summary>
    private static void KeepOnlyNode(GameObject inst, string node)
    {
        var all = inst.GetComponentsInChildren<Transform>(true);
        foreach (var t in all)
        {
            if (t == inst.transform) continue;
            if (!t.name.Contains("_" + node + "_")) continue;
            t.localPosition = Vector3.zero;
        }
        foreach (var t in all)
        {
            if (t == null || t == inst.transform) continue;   // 已随父级销毁的跳过
            if (!t.name.Contains("_" + node + "_")) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }
    }

    public static string Stage8_Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine(Stage8_Materials());
        sb.AppendLine(Stage8_Models());
        SaveAll();
        return sb.ToString();
    }

    /// <summary>阶段 8 验收：模型三角面预算、关键接线、空引用，以及 gameplay 视角截图。</summary>
    public static string Verify8()
    {
        var sb = new StringBuilder();
        var root = GameRoot();
        int tris = 0, renderers = 0, missing = 0, emptyMat = 0;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.gameObject.activeInHierarchy) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled) continue;
            tris += mf.sharedMesh.triangles.Length / 3;
            renderers++;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) { missing++; continue; }
                if (m.shader.name.StartsWith("glTF", StringComparison.Ordinal)) emptyMat++;
            }
        }
        sb.AppendLine("MetroGameplay visible renderers=" + renderers + " tris=" + tris + " nullMats=" + missing + " gltfMatsLeft=" + emptyMat);

        var checks = new List<string>();
        var pr = root.Find("配电室");
        var rp = root.Find("Items").Find("充电桩_Metro").GetComponent<RequiresPower>();
        checks.Add("charger screen=" + (new SerializedObject(rp).FindProperty("statusIndicator").objectReferenceValue != null));
        foreach (var w in pr.GetComponentsInChildren<PowerWire>(true))
            checks.Add(w.name + " led=" + (new SerializedObject(w).FindProperty("statusLed").objectReferenceValue != null));
        var sub = pr.Find("上层副闸").GetComponent<MetroSubBreaker>();
        checks.Add("subbreaker led=" + (new SerializedObject(sub).FindProperty("statusLed").objectReferenceValue != null));
        var fl = root.Find("异常").Find("对面的灯").GetComponent<UnreachableLightAnomaly>();
        checks.Add("farlight glow=" + (new SerializedObject(fl).FindProperty("glowRenderer").objectReferenceValue != null));
        var pl = root.Find("尾节车厢").GetComponentInChildren<PoweredLight>(true);
        checks.Add("carriage lamp glow=" + (new SerializedObject(pl).FindProperty("glowRenderer").objectReferenceValue != null));
        var lever = pr.Find("电闸").Find("闸刀");
        var bs = pr.Find("电闸").GetComponent<BreakerSwitch>();
        checks.Add("main lever bound=" + (new SerializedObject(bs).FindProperty("lever").objectReferenceValue == lever) + " children=" + lever.childCount);
        var subLever = pr.Find("上层副闸").Find("副闸_拉杆");
        checks.Add("sub lever children=" + subLever.childCount);
        var leaf = root.Find("尾节车厢").Find("端门_铰链").Find("端门_门板");
        checks.Add("door leaf children=" + leaf.childCount + " rot=" + leaf.localEulerAngles.ToString("F1"));
        sb.AppendLine(string.Join(" | ", checks));

        sb.AppendLine(Screenshot(-41.5f, 95.65f, 163.0f, -41.6f, 95.6f, 172.0f, "metro_v5_carriage_front.png", 960, 540, 68f));
        sb.AppendLine(Screenshot(-38.2f, 95.7f, 167.6f, -41.6f, 95.6f, 174.5f, "metro_v5_carriage_angle.png", 960, 540, 66f));
        sb.AppendLine(Screenshot(-40.8f, 95.65f, 169.9f, -41.6f, 95.7f, 176.0f, "metro_v5_carriage_inside.png", 960, 540, 72f));
        sb.AppendLine(Screenshot(-42.6f, 95.55f, 133.0f, -39.2f, 95.1f, 131.0f, "metro_v5_charger.png", 960, 540, 64f));
        sb.AppendLine(Screenshot(-43.0f, 97.2f, 34.6f, -46.2f, 96.6f, 31.0f, "metro_v5_powerroom.png", 960, 540, 70f));
        sb.AppendLine(Screenshot(-42.3f, 96.3f, 29.4f, -45.6f, 96.2f, 31.4f, "metro_v5_powerroom_stairs.png", 960, 540, 66f));
        sb.AppendLine(Screenshot(-9.4f, 110.5f, 158.8f, -6.4f, 110.0f, 160.2f, "metro_v5_subbreaker.png", 960, 540, 62f));
        sb.AppendLine(Screenshot(-51.0f, 96.2f, 42.0f, -55.0f, 98.6f, 34.0f, "metro_v5_farlight.png", 960, 540, 58f));
        sb.AppendLine(Screenshot(-43.6f, 95.7f, 128.6f, -46.3f, 96.4f, 133.6f, "metro_v5_exit_sign.png", 960, 540, 64f));
        return sb.ToString();
    }
}
