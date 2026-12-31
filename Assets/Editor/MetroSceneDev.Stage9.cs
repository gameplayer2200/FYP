using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 5）：阶段 9 —— v2「轨道规则三段式」
/// （黄线规则 / 复电轨排 / 暗影堵路 / 末班进站 / 复明显形）的场景搭建、程序合成音效、验收与 Play 测试。
/// 设计稿：production/levels/metro/gameplay-v2.md。全部幂等，可反复重跑。
/// </summary>
public static partial class MetroSceneDev
{
    // ================= 阶段 9：轨道规则三段式 =================

    internal const float HallBridgeZ = 130.6f, SouthBridgeZ = 55.65f;

    internal static void ConfigureCrossings(MetroTrackHazard hz)
    {
        hz.pads = new[]
        {
            Z("过轨板N", -45.17f, -43.53f, 167.6f, 171.6f),
            Z("门前地垫", -43.6f, -41.0f, 166.2f, 169.9f),
            // 上车踏步、门槛和尾节地板本身绝缘。和地垫、车厢接缝处留重叠。
            Z("登车踏步", -42.53f, -40.47f, 169.2f, 170.16f),
            Z("尾节车厢", -42.85f, -40.15f, 169.92f, 180.06f),
            Z("平台东沿", -44.8f, -44.0f, 29.9f, 33.1f),
            Z("过轨板_站厅", -45.0f, -40.1f, HallBridgeZ - 2, HallBridgeZ + 2),
            Z("过轨板_西走道南段", -55.0f, -50.1f, SouthBridgeZ - 2, SouthBridgeZ + 2),
            Z("过轨板_西走道北段", -55.0f, -50.1f, 158.0f, 162.0f),
        };
        // Older scenes have serialized penalties and numeric messages that
        // override new field defaults. Migrate both when rebuilding the platform.
        var rules = new SerializedObject(hz);
        rules.FindProperty("railDrain").floatValue = 8f;
        rules.FindProperty("surgeDrain").floatValue = 12f;
        rules.FindProperty("railText").stringValue = "轨排带电！请走过轨板。";
        rules.FindProperty("surgeText").stringValue = "末班车进站！退回黄线内或走过轨板。";
        rules.FindProperty("railLiveText").stringValue = "两侧轨排已通电。沿黄线内侧行走，横穿请走过轨板。";
        rules.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(hz);
    }

    // —— 区域数据（2026-12-16 贴地探针实测：钢轨 x −44.5~−44.2 / −40.9~−40.6 与 −54.5~−54.2 / −50.9~−50.6，z 25~195）——
    private const float RailAxMin = -44.8f, RailAxMax = -40.3f;
    private const float RailBxMin = -54.8f, RailBxMax = -50.3f;
    private const float RailsZMin = 25f, RailsZMax = 195f;
    private const float FloorY = 94.03f;

    private static MetroTrackHazard.Zone Z(string name, float x0, float x1, float z0, float z1, float safeLeft = 0f, float safeRight = 0f)
    {
        return new MetroTrackHazard.Zone { name = name, xMin = x0, xMax = x1, zMin = z0, zMax = z1, safeXLeft = safeLeft, safeXRight = safeRight };
    }

    /// <summary>合成阶段 9 的三条音效：鬼鸣 / 轨排电击 / 站钟。</summary>
    public static string Stage9_MakeSfx()
    {
        const int sr = 44100;
        const string dir = "Assets/Audio/Metro";
        if (!AssetDatabase.IsValidFolder("Assets/Audio")) AssetDatabase.CreateFolder("Assets", "Audio");
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Audio", dir);
        var rng = new System.Random(20261216);

        // 1. 鬼鸣（6s）：三路轻微失谐的长音 + 慢颤 + 气声，音高一路微降，像有什么东西擦着过去
        {
            int n = (int)(sr * 6f);
            var d = new float[n];
            double p1 = 0, p2 = 0, p3 = 0, ps = 0, nz = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float drift = 1f - 0.045f * (t / 6f);
                float vib = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 0.6f * t);
                double f = 392.0 * drift * vib;
                p1 += 2 * Math.PI * f / sr;
                p2 += 2 * Math.PI * f * 1.0075 / sr;
                p3 += 2 * Math.PI * f * 0.9965 / sr;
                ps += 2 * Math.PI * 98.0 * drift / sr;
                nz += (rng.NextDouble() * 2 - 1) * 0.35;
                nz *= 0.985;
                double s = Math.Sin(p1) + 0.6 * Math.Sin(p2) + 0.6 * Math.Sin(p3) + 0.5 * Math.Sin(ps) + nz * 0.8;
                float env = Mathf.Clamp01(t / 0.9f) * Mathf.Clamp01((6f - t) / 2.2f);
                float trem = 1f - 0.25f * Mathf.Clamp01(1f - Mathf.Abs(t - 4.0f) / 0.35f);   // 4 秒处换一口气
                d[i] = (float)(s / 2.9 * 0.8 * env * trem);
            }
            WriteWav(dir + "/ghost_whistle.wav", d, sr);
        }
        // 2. 轨排电击（0.45s）：电源嗡鸣 + 噪声爆 + 一记脆响
        {
            int n = (int)(sr * 0.45f);
            var d = new float[n];
            double ph = 0, nz = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                ph += 2 * Math.PI * 118.0 / sr;
                double sq = Math.Sign(Math.Sin(ph)) * 0.5;
                nz = nz * 0.6 + (rng.NextDouble() * 2 - 1) * 0.7;
                float env = Mathf.Exp(-t * 11f) * (t < 0.012f ? t / 0.012f : 1f);
                float crack = (rng.NextDouble() < 0.02 ? 1.5f : 0f) * Mathf.Exp(-t * 6f);
                d[i] = (float)((sq + nz * 0.9) * env * 0.7 + crack * 0.5);
            }
            WriteWav(dir + "/rail_zap.wav", d, sr);
        }
        // 3. 站钟（2.4s）：钟的非谐分音各自衰减
        {
            int n = (int)(sr * 2.4f);
            var d = new float[n];
            double[] ratio = { 1.0, 2.76, 5.40, 8.93 };
            double[] amp = { 1.0, 0.55, 0.3, 0.15 };
            double[] dec = { 1.6, 2.6, 4.0, 6.0 };
            var ph = new double[4];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                double s = 0;
                for (int k = 0; k < 4; k++)
                {
                    ph[k] += 2 * Math.PI * 523.25 * ratio[k] / sr;
                    s += Math.Sin(ph[k]) * amp[k] * Math.Exp(-t * dec[k]);
                }
                d[i] = (float)(s * 0.35 * Mathf.Clamp01(t / 0.004f));
            }
            WriteWav(dir + "/clock_chime.wav", d, sr);
        }
        foreach (var f in new[] { "ghost_whistle", "rail_zap", "clock_chime" })
            AssetDatabase.ImportAsset(dir + "/" + f + ".wav");
        AssetDatabase.SaveAssets();
        return "stage9 sfx written: ghost_whistle / rail_zap / clock_chime -> " + dir;
    }

    /// <summary>阶段 9 搭建（幂等）。</summary>
    public static string Stage9_Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Metro") return "请在 Metro 场景里运行（当前：" + scene.name + "）";
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var blackout = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        var ghost = root.GetComponentInChildren<GhostArrivalEvent>(true);
        var rush = root.GetComponentInChildren<MetroLastTrainRush>(true);
        var stalker = root.GetComponentInChildren<MetroShadowStalker>(true);
        if (blackout == null || ghost == null || rush == null || stalker == null) return "缺blackout/ghost/rush/stalker";

        // 同步材质表（v2 新增 MC_Clock）与音效
        sb.AppendLine(Stage8_Materials());
        if (AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/ghost_whistle.wav") == null)
            sb.AppendLine(Stage9_MakeSfx());
        Func<string, AudioClip> clip = n => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/" + n + ".wav");

        // 0) 清掉上一轮阶段 9 的产物（名字固定的顶层组直接删重建）
        foreach (var n in new[] { "轨道规则", "过轨板", "高压警示牌", "黄线与地胶", "站钟", "复明显形", "末班进站" })
        {
            var old = root.Find(n);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }

        // 1) 轨道规则（纯数据组件：轨排区段 + 过轨板 / 绝缘检修区）
        var rules = Child(root, "轨道规则");
        rules.position = new Vector3(-42.55f, FloorY, 110f);
        var hz = EnsureComp<MetroTrackHazard>(rules.gameObject);
        hz.tracks = new[]
        {
            Z("轨排A", RailAxMin, RailAxMax, RailsZMin, RailsZMax, -47.5f, -39.0f),
            Z("轨排B", RailBxMin, RailBxMax, RailsZMin, RailsZMax, -56.0f, -47.5f),
        };
        ConfigureCrossings(hz);
        SetPrivate(hz, "blackout", blackout);
        SetPrivate(hz, "ghost", ghost);
        var zapSrc = EnsureComp<AudioSource>(rules.gameObject);
        zapSrc.playOnAwake = false; zapSrc.spatialBlend = 0f; zapSrc.volume = 1f;
        SetPrivate(hz, "sfxSource", zapSrc);
        SetPrivate(hz, "zapClip", clip("rail_zap"));
        EditorUtility.SetDirty(hz);
        sb.AppendLine("track hazard: tracks=" + hz.tracks.Length + " pads=" + hz.pads.Length);

        // 2) 过轨板：车厢过轨口——跨轨的是带坡道的小平台（台面 0.44m，盖住 0.37m 高的钢轨，坡度约 41°），
        //    门前那块是不跨轨的平垫。网格自带碰撞（静态 MeshCollider）。
        //    （南端不需要过轨板。沿安全岛经转折平台和两段钢梯到主配电室，全程不踩轨排。）
        var plates = Child(root, "过轨板");
        Action<string, string, Vector3, float, float> plate = (n, file, c, sx, sz) =>
        {
            var inst = InstantiateModel(file, plates, c, Quaternion.identity);
            if (inst == null) { sb.AppendLine("WARN plate model missing"); return; }
            inst.name = n;
            inst.transform.localScale = new Vector3(sx / 1.6f, 1f, sz / 2.8f);
            StripColliders(inst);
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        };
        plate("过轨板N", "metro_crossing_plate.glb", new Vector3(-44.35f, FloorY, 169.6f), 1.6f, 4.0f);
        // 车厢门朝南开在 z≈170 的端墙上（门洞 x -42.45 ~ -40.55）：地垫铺在门正南，西沿接到过轨板东坡道脚
        plate("门前地垫", "metro_rubber_mat.glb", new Vector3(-42.3f, FloorY, 168.05f), 2.6f, 3.7f);
        // 2026-12-19 总监：同一块模型 x 向拉 3 倍（4.8m）跨整条轨排。站厅那块正对充电桩 (−39.2,131) / 楼梯口 (−36,128~134) /
        // 复明显形物 (−38.1,128.6)(−38.8,127.6)；西走道两块分别给绝缘子 (−56.3,50) / 末班记录 (−56,50.7) 和末班残页 (−55,160)。
        // 白盒阶段先用缩放，纹素会被横向拉伸；定稿后 build_p3.py 加一个 width 参数重导。
        plate("过轨板_站厅", "metro_crossing_plate.glb", new Vector3(-42.55f, FloorY, HallBridgeZ), 4.8f, 4.0f);
        // 西南过轨板避开斜墙与南行绕行警示栏。
        plate("过轨板_西走道南段", "metro_crossing_plate.glb", new Vector3(-52.55f, FloorY, SouthBridgeZ), 4.8f, 4.0f);
        plate("过轨板_西走道北段", "metro_crossing_plate.glb", new Vector3(-52.55f, FloorY, 160.0f), 4.8f, 4.0f);
        sb.AppendLine("plates placed: 5");

        // 3) 黄线（站台两缘 + 安全岛两缘）：黄线之内是安全的
        var marks = Child(root, "黄线与地胶");
        var matHaz = McMaterial("MC_Hazard");
        var matYel = McMaterial("MC_Yellow");
        Slab("黄线_站台东缘", marks, new Vector3(-44.95f, FloorY + 0.006f, 133f), new Vector3(0.15f, 0.012f, 24f), matYel);
        Slab("黄线_站台西缘", marks, new Vector3(-50.15f, FloorY + 0.006f, 133f), new Vector3(0.15f, 0.012f, 24f), matYel);
        Slab("黄线_安全岛东_南", marks, new Vector3(-44.95f, FloorY + 0.006f, 80f), new Vector3(0.15f, 0.012f, 80f), matYel);
        Slab("黄线_安全岛西_南", marks, new Vector3(-50.15f, FloorY + 0.006f, 80f), new Vector3(0.15f, 0.012f, 80f), matYel);
        Slab("黄线_安全岛东_北", marks, new Vector3(-44.95f, FloorY + 0.006f, 168f), new Vector3(0.15f, 0.012f, 46f), matYel);
        Slab("黄线_安全岛西_北", marks, new Vector3(-50.15f, FloorY + 0.006f, 168f), new Vector3(0.15f, 0.012f, 46f), matYel);
        sb.AppendLine("yellow lines: 6");

        // 4) 高压警示牌
        var signs = Child(root, "高压警示牌");
        Action<string, Vector3, float> sign = (n, c, yaw) =>
        {
            var inst = InstantiateModel("metro_rail_sign.glb", signs, c, Quaternion.Euler(0f, yaw, 0f));
            if (inst == null) { sb.AppendLine("WARN rail sign model missing"); return; }
            inst.name = n;
            StripColliders(inst);
            AddBox("MC_牌柱碰撞", inst.transform, c + Vector3.up * 0.875f, new Vector3(0.12f, 1.75f, 0.12f), Quaternion.identity);
        };
        sign("高压警示牌_车厢过轨口", new Vector3(-45.1f, FloorY, 173.2f), 0f);
        sign("高压警示牌_配电平台", new Vector3(-44.4f, 95.98f, 32.9f), 180f);
        // 2026-12-19 总监：新板子各立一块，站在门口 / 从隧道南下就能看见——1:00 踩板上楼时就埋下「轨排会带电」
        sign("高压警示牌_站厅过轨口", new Vector3(-45.4f, FloorY, HallBridgeZ - 2.7f), 180f);
        sign("高压警示牌_西走道南段", new Vector3(-49.9f, FloorY, SouthBridgeZ + 2.7f), 180f);
        sb.AppendLine("rail signs placed: 4");

        // 5) 站钟 ×2（站厅南北口）。2026-12-20 走查第 9 条：原「各朝来路」让两面钟盘都背对归途门，
        //    出生点第一眼只看到北口钟的空白背面、03:15 倒转也看不见——改为都朝门区（南口 yaw 0 / 北口 yaw 180）。
        //    2026-12-22 P0-2（提案 §4 / L1 候选 3）：两钟原同在 x −46.6 轴线上，南面回程时南钟背板挡住北钟钟面——
        //    南口错位到 (−48.9, 94.03, 129.0)（钟柱落点；钟头仍在 97.75），与软盘箱 (−48, 95.12, 128) 相距 0.5 m（t5 跑 Verify12 式胶囊复核）。
        var clocksRoot = Child(root, "站钟");
        var clockA = PlaceClock("站钟_南口", clocksRoot, new Vector3(-48.9f, FloorY, 129.0f), 0f);   // (−48.9, 94.03, 129.0)
        var clockB = PlaceClock("站钟_北口", clocksRoot, new Vector3(-46.6f, FloorY, 140.2f), 180f);
        sb.AppendLine("station clocks placed: 2");

        // 5b) 归途信标挪门楣（2026-12-22 P0-2 半，提案 §4 / L1 候选 7）：门根 (−46.244, 94.031, 133.874) yaw 180，玩家从北侧 (z≈137) 回程，
        //     信标原在门后 (−47.9, 97.3, 132.7)、照的是门背——挪到门楣前上方 (−46.24, 97.9, 134.6)，南面 60～100 m 读成「门上方一团暖光」。
        //     DoorBeaconLight 由 Stage0_Env 创建（MetroSceneDev.cs，存在即跳过），改那里的默认坐标挪不动已有实例——所以在这里按名找出来直接摆位（幂等：每轮写同一值）。
        var beacon = root.Find("DoorBeaconLight");
        if (beacon != null)
        {
            beacon.position = new Vector3(-46.24f, 97.9f, 134.6f);
            sb.AppendLine("door beacon moved to lintel (-46.24, 97.9, 134.6)");
        }
        else sb.AppendLine("WARN DoorBeaconLight NOT FOUND (run Stage0_Env first)");

        // 6) 复明显形：带电指示灯 + 3 处补给（复电后才出现）
        var reveal = Child(root, "复明显形");
        var indicator = Child(reveal, "轨排带电指示");
        indicator.gameObject.AddComponent<MeshFilter>().sharedMesh = BuildRailIndicatorMesh(indicator);
        indicator.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
            LoadOrCreateEmissiveMat("Assets/Material/MetroCustom/MC_RailLive.mat", new Color(0.02f, 0.05f, 0.06f), new Color(0.62f, 0.95f, 1f) * 1.5f);
        var revealTargets = new List<GameObject> { indicator.gameObject };
        var core = InstantiateModel("metro_cage_lamp.glb", reveal, new Vector3(-38.1f, FloorY + 0.492f, 128.6f), Quaternion.Euler(0f, 30f, 0f));
        if (core != null)
        {
            core.name = "废料_信号灯核心_站厅";
            core.transform.localScale = Vector3.one * 0.09f;
            StripColliders(core);
            FitBoxCollider(core, 0.4f);
            MakeScrap(core, "信号灯核心", 25);
            revealTargets.Add(core);
        }
        else sb.AppendLine("WARN cage lamp model missing");
        var insulator = InstantiateModel("metro_cable_terminal.glb", reveal, new Vector3(-56.3f, FloorY, 50.0f), Quaternion.Euler(0f, 70f, 0f));
        if (insulator != null)
        {
            insulator.name = "废料_绝缘子_隧道B";
            KeepOnlyNode(insulator, "MetroCableTerminal_Body");
            insulator.transform.localScale = Vector3.one * 0.45f;
            StripColliders(insulator);
            FitBoxCollider(insulator, 0.4f);
            MakeScrap(insulator, "接触网绝缘子", 15);
            revealTargets.Add(insulator);
        }
        else sb.AppendLine("WARN cable terminal model missing");
        revealTargets.Add(MakeArchive("残档_站钟", reveal, "metro_b5", "Assets/Resources/Sourced/Models/office_notepads.fbx", new Vector3(-38.8f, FloorY + 0.03f, 127.6f), 0.36f, 15f));
        revealTargets.Add(MakeArchive("残档_末班记录", reveal, "metro_b6", "Assets/Resources/Sourced/Models/clipboard.fbx", new Vector3(-56.0f, FloorY + 0.03f, 50.7f), 0.34f, -20f));
        var rv = EnsureComp<MetroPoweredReveal>(reveal.gameObject);
        SetPrivateArray(rv, "targets", revealTargets.Cast<UnityEngine.Object>().ToArray());
        EditorUtility.SetDirty(rv);
        foreach (var t in revealTargets) if (t != null) t.SetActive(false);
        sb.AppendLine("powered reveal targets: " + revealTargets.Count(t => t != null));

        // 7) 教规则的明放残档 + 高价值废料下沉到上层深处
        var archRoot = root.Find("残档");
        if (archRoot != null)
        {
            var b4 = archRoot.Find("残档_夜班须知");
            if (b4 == null) MakeArchive("残档_夜班须知", archRoot, "metro_b4", "Assets/Resources/Sourced/Models/clipboard.fbx", new Vector3(-47.4f, 94.47f, 137.6f), 0.34f, 20f);
            else FitBoxCollider(b4.gameObject, 0.4f);   // 早期版本把 0.4 写在了缩放前的局部单位里，变成了 40m 的大方块
        }
        var mask = root.Find("废料") != null ? root.Find("废料").Find("废料_防毒面具_隧道B") : null;
        if (mask != null) mask.position = new Vector3(-16.5f, 108.9f, 168.0f);

        // 8) 末班进站（无车体）
        var laGo = Child(root, "末班进站");
        laGo.position = new Vector3(-42.55f, 95.7f, 160f);
        var la = EnsureComp<MetroLastArrival>(laGo.gameObject);
        SetPrivate(la, "blackout", blackout);
        SetPrivate(la, "rush", rush);
        SetPrivate(la, "hazard", hz);
        SetPrivateArray(la, "clocks", new UnityEngine.Object[] { clockA, clockB });
        var windGo = Child(laGo, "风压");
        windGo.position = new Vector3(-42.55f, 95.5f, 196f);
        var wind = EnsureComp<AudioSource>(windGo.gameObject);
        wind.playOnAwake = false; wind.loop = true; wind.spatialBlend = 1f; wind.minDistance = 8f; wind.maxDistance = 130f; wind.volume = 0f;
        wind.clip = clip("arrival_pressure");
        var sfxGo = Child(laGo, "音效");
        sfxGo.position = new Vector3(-42.55f, 95.7f, 195f);
        var sfx = EnsureComp<AudioSource>(sfxGo.gameObject);
        sfx.playOnAwake = false; sfx.spatialBlend = 1f; sfx.minDistance = 10f; sfx.maxDistance = 120f;
        SetPrivate(la, "windSource", wind);
        SetPrivate(la, "sfxSource", sfx);
        SetPrivate(la, "whistleClip", clip("ghost_whistle"));
        SetPrivate(la, "chimeClip", clip("clock_chime"));
        SetPrivate(la, "sparkClip", clip("emf_storm"));
        SetPrivate(la, "glowMaterial", HeadlightGlowMaterial());
        EditorUtility.SetDirty(la);
        sb.AppendLine("last arrival wired (no train body)");

        // 9) 暗影堵路锚点
        var anchorsRoot = root.Find("异常") != null ? root.Find("异常").Find("暗影锚点") : null;
        if (anchorsRoot != null)
        {
            var blocks = new List<UnityEngine.Object>();
            Vector3[] bc = { new Vector3(-47.5f, FloorY, 96f), new Vector3(-47.5f, FloorY, 60f), new Vector3(-47.0f, FloorY, 41.5f) };
            for (int i = 0; i < bc.Length; i++)
            {
                var at = anchorsRoot.Find("Block_" + i);
                if (at == null) { at = new GameObject("Block_" + i).transform; at.SetParent(anchorsRoot, false); }
                at.position = bc[i];
                blocks.Add(at);
            }
            SetPrivateArray(stalker, "blockingAnchors", blocks.ToArray());
            EditorUtility.SetDirty(stalker);
            sb.AppendLine("stalker blocking anchors: " + blocks.Count);
        }
        else sb.AppendLine("WARN 暗影锚点 root missing");

        // 10) 粉笔箭头改画在安全岛上（主道不再踩轨排）
        var chalk = root.GetComponentInChildren<ChalkTrail>(true);
        if (chalk != null)
        {
            chalk.transform.position = new Vector3(-47.5f, 94.12f, 125f);
            EditorUtility.SetDirty(chalk);
            sb.AppendLine("chalk moved to island x=-47.5");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        sb.AppendLine(SaveAll());
        return sb.ToString();
    }

    // ---------- 阶段 9 小工具 ----------

    /// <summary>
    /// 2026-12-22 P0 波 · 坐标级改动（幂等；只挪现有对象、不重建任何东西；编辑模式下跑，t5 集成用）：
    ///   · P0-2 站钟_南口 → 落点 (−48.9, 94.03, 129.0)（钟头 97.75，钟柱碰撞随动）；DoorBeaconLight → (−46.24, 97.9, 134.6)
    ///   · 西南过轨板、绝缘区与警示牌一并定位。
    /// ⚠️ P0-3 前提：先在 Play 用 CheckCapsule 判定现板净空 &lt;2.0 m 才挪（skipPlate=false）；通畅就传 skipPlate=true 跳过本项。
    /// 与 Stage9_Run 里的常量是同一组值——全量重跑 Stage9_Run 会得到同样的结果。本函数只 MarkSceneDirty，不存场景（存盘由集成任务统一做）。
    /// </summary>
    public static string Stage9_P0Wave(bool skipPlate = false)
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Metro") return "请在 Metro 场景里运行（当前：" + scene.name + "）";
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";

        // P0-2：站钟南口错位 + 信标挪门楣
        var south = root.Find("站钟/站钟_南口");
        if (south != null)
        {
            Vector3 want = new Vector3(-48.9f, FloorY + ClockHeadHeight, 129.0f);
            sb.AppendLine("站钟_南口 " + south.position.ToString("F2") + " -> " + want.ToString("F2") + (south.position == want ? " (unchanged)" : ""));
            south.position = want;   // MC_钟柱碰撞是其子节点，随动
        }
        else sb.AppendLine("WARN 站钟/站钟_南口 NOT FOUND");
        var beacon = root.Find("DoorBeaconLight");
        if (beacon != null)
        {
            Vector3 want = new Vector3(-46.24f, 97.9f, 134.6f);
            sb.AppendLine("DoorBeaconLight " + beacon.position.ToString("F2") + " -> " + want.ToString("F2") + (beacon.position == want ? " (unchanged)" : ""));
            beacon.position = want;
        }
        else sb.AppendLine("WARN DoorBeaconLight NOT FOUND (run Stage0_Env first)");

        // P0-3：南板北移（板 + pads + 警示牌三件同步 +4.5）
        if (skipPlate) sb.AppendLine("P0-3 skipped（skipPlate=true：现板净空通畅，不挪）");
        else
        {
            var plate = root.Find("过轨板/过轨板_西走道南段");
            if (plate != null) { plate.position = new Vector3(-52.55f, FloorY, SouthBridgeZ); sb.AppendLine("过轨板_西走道南段 -> " + plate.position.ToString("F2")); }
            else sb.AppendLine("WARN 过轨板/过轨板_西走道南段 NOT FOUND");
            var signT = root.Find("高压警示牌/高压警示牌_西走道南段");
            if (signT != null) { signT.position = new Vector3(-49.9f, FloorY, SouthBridgeZ + 2.7f); sb.AppendLine("高压警示牌_西走道南段 -> " + signT.position.ToString("F2")); }
            else sb.AppendLine("WARN 高压警示牌/高压警示牌_西走道南段 NOT FOUND");
            var hz = root.GetComponentInChildren<MetroTrackHazard>(true);
            bool padOk = false;
            if (hz != null && hz.pads != null)
            {
                for (int i = 0; i < hz.pads.Length; i++)
                {
                    if (hz.pads[i] == null || hz.pads[i].name != "过轨板_西走道南段") continue;
                    hz.pads[i].zMin = SouthBridgeZ - 2;
                    hz.pads[i].zMax = SouthBridgeZ + 2;
                    padOk = true;
                }
            }
            if (padOk) { EditorUtility.SetDirty(hz); sb.AppendLine("pads 过轨板_西走道南段 -> z 53.65~57.65"); }
            else sb.AppendLine("WARN pads 过轨板_西走道南段 NOT FOUND（区域数据由 Stage9_Run 写入）");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return sb.ToString();
    }

    private static readonly Color HeadlightColor = new Color(0.81f, 0.91f, 1f);

    /// <summary>头灯光斑材质：黑底 + 柔边径向渐变自发光贴图（贴图是程序生成的 64² 小图）。</summary>
    private static Material HeadlightGlowMaterial()
    {
        const string texPath = "Assets/Art/Props/MetroCustom/metro_glow_soft.png";
        // 走查 2026-12-20 第 3 条：材质的 _EMISSION 关键字丢了（Opaque 黑方块）。所以这里每次都把贴图、
        // 关键字、混合模式重新贴一遍，幂等重跑顺手治好。03:15 回声光环（MetroClockAnomaly）共用这份材质，
        // 两处都用属性块写 _EmissionColor 调亮暗，所以必须留在 Standard 上（不能换成 Unlit 加色）。
        const int n = 64;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                byte v = (byte)Mathf.RoundToInt(d * d * 255f);
                px[y * n + x] = new Color32(v, v, v, v);   // A 跟 RGB 一起柔边：Fade 模式靠 _MainTex.a 过渡
            }
        System.IO.File.WriteAllBytes(texPath, ImageConversion.EncodeArrayToPNG(px, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, 64, 64));
        AssetDatabase.ImportAsset(texPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        var m = LoadOrCreateEmissiveMat("Assets/Material/MetroCustom/MC_HeadlightGlow.mat", Color.black, HeadlightColor * 3f);
        bool dirty = false;
        if (m.GetTexture("_MainTex") != tex) { m.SetTexture("_MainTex", tex); dirty = true; }
        if (m.GetTexture("_EmissionMap") != tex) { m.SetTexture("_EmissionMap", tex); dirty = true; }
        if (m.HasProperty("_Mode") && Mathf.RoundToInt(m.GetFloat("_Mode")) != 2)
        {
            // Standard 的 Fade（alpha 混合）= _Mode 2：SrcAlpha / OneMinusSrcAlpha、不写深度、透明队列；光斑不反光
            m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetFloat("_Glossiness", 0f);
            m.SetFloat("_Metallic", 0f);
            dirty = true;
        }
        // ⚠️ 关键字必须放在所有 SetTexture 之后：实测 Standard 材质一调 SetTexture 就会把 _EMISSION 剥掉——
        //    这正是走查第 3 条「头灯是黑方块」的根因（创建时开了关键字，随后 SetTexture(_EmissionMap) 又抹了）。
        //    判断看材质自己的关键字列表，别用 IsKeywordEnabled（它连全局 Shader.EnableKeyword 的状态一起算，会误判成"已开"）。
        if (Array.IndexOf(m.shaderKeywords, "_ALPHATEST_ON") >= 0) { m.DisableKeyword("_ALPHATEST_ON"); dirty = true; }
        if (Array.IndexOf(m.shaderKeywords, "_ALPHAPREMULTIPLY_ON") >= 0) { m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); dirty = true; }
        if (Array.IndexOf(m.shaderKeywords, "_ALPHABLEND_ON") < 0) { m.EnableKeyword("_ALPHABLEND_ON"); dirty = true; }
        if (Array.IndexOf(m.shaderKeywords, "_EMISSION") < 0) { m.EnableKeyword("_EMISSION"); dirty = true; }
        if (dirty) { EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); }
        return m;
    }

    /// <summary>走查修复 3：只重修头灯光斑材质（末班头灯 + 03:15 光环共用），不动其它。</summary>
    public static string FixHeadlightGlow()
    {
        var m = HeadlightGlowMaterial();
        return "MC_HeadlightGlow: kw=" + string.Join("|", m.shaderKeywords) + " mode=" + m.GetFloat("_Mode")
            + " queue=" + m.renderQueue + " emission=" + m.GetColor("_EmissionColor").ToString("F2");
    }

    /// <summary>给拾取物一个「世界尺寸 0.4m」的盒碰撞：素材 FBX 导入后靠缩放补偿尺寸，碰撞体尺寸必须除以缩放。</summary>
    private static void FitBoxCollider(GameObject go, float worldSize)
    {
        foreach (var c in go.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(c);
        float s = Mathf.Max(0.0001f, go.transform.lossyScale.x);
        Vector3 center = Vector3.zero;
        Bounds b = default; bool first = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        if (!first) center = go.transform.InverseTransformPoint(b.center);
        var bc = go.AddComponent<BoxCollider>();
        bc.size = Vector3.one * (worldSize / s);
        bc.center = center;
    }

    private static void StripColliders(GameObject go)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    }

    private static GameObject Slab(string name, Transform parent, Vector3 worldCenter, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = worldCenter;
        go.transform.localScale = size;
        go.isStatic = true;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>钟头离地高度：97.75 − 94.03。模型原点在钟面中心，吊杆翻下来落地成柱（见 PlaceClock）。</summary>
    private const float ClockHeadHeight = 3.72f;

    /// <summary>
    /// 落地站钟。groundPos = 钟柱落点（x/z 摆位，y 应为 FloorY；提案 §4 的站钟坐标一律按地面落点写），钟头抬到 FloorY + ClockHeadHeight = 97.75
    /// ——与 2026-12-19 立柱式改法（头 97.75、柱落地）完全等价，只是把坐标口径统一成地面落点。yaw 0 = 钟盘朝北（门区）。
    /// </summary>
    private static MetroStationClock PlaceClock(string name, Transform parent, Vector3 groundPos, float yaw)
    {
        Vector3 pos = new Vector3(groundPos.x, FloorY + ClockHeadHeight, groundPos.z);
        var inst = InstantiateModel("metro_station_clock.glb", parent, pos, Quaternion.Euler(0f, yaw, 0f));
        if (inst == null) { Debug.LogWarning("station clock model missing"); return null; }
        inst.name = name;
        StripColliders(inst);
        // 2026-12-19 总监：模型自带 3m 吊杆是按「挂顶」设计的，可这站隧道净高 17m，钟悬在 3.7m 半空什么都没挂着。
        // 和「对面的灯」改立柱式是同一个理由——把吊杆绕 X 翻 180° 朝下，再按 (97.75−94.03)/3.25 拉长 1.15 倍落地成柱，
        // 柱身 0.14m，不挡安全岛主道；补一根细碰撞体。
        // （FindNodes 按 "_名字_" 匹配、要求后面还有一段；这个节点以 MC_SteelMid 结尾，按后缀找）
        foreach (var rod in inst.GetComponentsInChildren<Transform>(true))
        {
            if (rod == inst.transform || !rod.name.EndsWith("MC_SteelMid", StringComparison.Ordinal)) continue;
            rod.localRotation = Quaternion.Euler(180f, 0f, 0f);
            rod.localScale = new Vector3(1f, 1.15f, 1f);
        }
        AddBox("MC_钟柱碰撞", inst.transform, new Vector3(pos.x, (pos.y + FloorY) * 0.5f, pos.z), new Vector3(0.14f, pos.y - FloorY, 0.14f), Quaternion.identity);
        // 指针网格的顶点本来就在「指针钟面中心」的局部坐标里：各归到一个摆在钟面中心的空节点下，脚本只转节点
        // （模型是预镜像导出的： authored 原点 = Unity 局部坐标，钟面中心 x -0.17、z 0.05）
        Transform Hand(string node)
        {
            var h = new GameObject(node).transform;
            h.SetParent(inst.transform, false);
            h.localPosition = new Vector3(-0.17f, 0f, 0.05f);
            foreach (var t in FindNodes(inst, node))
            {
                t.SetParent(h, false);
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
            }
            return h;
        }
        var hour = Hand("HourHand");
        var minute = Hand("MinuteHand");
        // 编辑器里也摆出「死停在 03:12」的样子（运行时由脚本接管：OnEnable 先拨回这个时刻）
        hour.localRotation = Quaternion.Euler(0f, 0f, -96f);
        minute.localRotation = Quaternion.Euler(0f, 0f, -72f);
        var c = EnsureComp<MetroStationClock>(inst);
        SetPrivate(c, "hourHand", hour);
        SetPrivate(c, "minuteHand", minute);
        EditorUtility.SetDirty(c);
        return c;
    }

    /// <summary>
    /// 轨排带电指示灯合并网格。顶点按世界坐标取点、再转到挂点 transform 的本地坐标——
    /// 2026-12-20 走查第 4 条：以前直接写世界高度 94.415，而挂点父链已经把 Metro 整体抬高 +93.9，灯落到了 y≈188。
    /// </summary>
    private static Mesh BuildRailIndicatorMesh(UnityEngine.Transform localSpace)
    {
        const string path = "Assets/Art/Props/MetroCustom/metro_rail_live_indicators.asset";
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        float y = FloorY + 0.385f;
        Vector3 L(float wx, float wy, float wz)
        {
            var w = new Vector3(wx, wy, wz);
            return localSpace != null ? localSpace.InverseTransformPoint(w) : w;
        }
        foreach (float x in new[] { -44.35f, -40.75f, -54.35f, -50.75f })
        {
            for (float z = 30f; z <= 190f; z += 8f)
            {
                int b = verts.Count;
                verts.Add(L(x - 0.12f, y, z - 0.45f));
                verts.Add(L(x + 0.12f, y, z - 0.45f));
                verts.Add(L(x + 0.12f, y, z + 0.45f));
                verts.Add(L(x - 0.12f, y, z + 0.45f));
                for (int k = 0; k < 4; k++) { norms.Add(Vector3.up); uvs.Add(Vector2.zero); }
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
            }
        }
        var mesh = new Mesh { name = "metro_rail_live_indicators" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    /// <summary>走查修复 4：只重烘轨排带电指示灯这一份网格（不重跑整个阶段 9），并重新挂回场景里的对象。</summary>
    public static string RebakeRailIndicators()
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var indicator = root.Find("复明显形/轨排带电指示");
        if (indicator == null) return "复明显形/轨排带电指示 NOT FOUND";
        var mf = indicator.GetComponent<MeshFilter>();
        if (mf == null) mf = indicator.gameObject.AddComponent<MeshFilter>();
        if (mf.sharedMesh && AssetDatabase.GetAssetPath(mf.sharedMesh) == "Assets/Art/Props/MetroHardware/RailLive.asset")
            return "已使用表站分段轨灯。要更新网格请运行 MetroPlatformHardware.Apply()。";
        mf.sharedMesh = BuildRailIndicatorMesh(indicator);   // 旧资产被删重建，必须重新挂回
        EditorUtility.SetDirty(mf);
        AssetDatabase.SaveAssets();
        var c = indicator.TransformPoint(mf.sharedMesh.bounds.center);
        return "rail indicators rebaked: " + mf.sharedMesh.vertexCount + " verts, world center " + c.ToString("F2") + "（应为 y≈94.4）";
    }

    private static void MakeScrap(GameObject go, string disp, int pts)
    {
        var sp = EnsureComp<ScrapPickup>(go);
        var so = new SerializedObject(sp);
        so.FindProperty("scrapName").stringValue = disp;
        so.FindProperty("pointValue").intValue = pts;
        so.FindProperty("iconName").stringValue = "scrap";
        so.ApplyModifiedPropertiesWithoutUndo();
        SetText(EnsureComp<InteractionLabel>(go), "text", "拾取 " + disp);
    }

    private static GameObject MakeArchive(string name, Transform parent, string entryId, string model, Vector3 pos, float size, float yaw)
    {
        var go = InstantiateModel(model, name, pos, size, yaw);
        if (go == null) { Debug.LogWarning("archive model missing: " + model); return null; }
        go.transform.SetParent(parent, true);
        FitBoxCollider(go, 0.4f);
        var ap = EnsureComp<ArchivePickup>(go);
        var so = new SerializedObject(ap);
        so.FindProperty("entryId").stringValue = entryId;
        so.FindProperty("interactionRange").floatValue = 2.0f;
        so.ApplyModifiedPropertiesWithoutUndo();
        SetText(EnsureComp<InteractionLabel>(go), "text", "阅读前人残档");
        return go;
    }

    /// <summary>阶段 9 验收（编辑模式，只读）。</summary>
    public static string Verify9()
    {
        var sb = new StringBuilder();
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        UnityEngine.Physics.SyncTransforms();
        var hz = root.GetComponentInChildren<MetroTrackHazard>(true);
        sb.Append("hazard=" + (hz != null) + " tracks=" + (hz != null ? hz.tracks.Length : 0) + " pads=" + (hz != null ? hz.pads.Length : 0)
            + " ghost=" + (hz != null && new SerializedObject(hz).FindProperty("ghost").objectReferenceValue != null)
            + " zap=" + (hz != null && new SerializedObject(hz).FindProperty("zapClip").objectReferenceValue != null) + " | ");
        var clocks = root.GetComponentsInChildren<MetroStationClock>(true);
        sb.Append("clocks=" + clocks.Length);
        foreach (var c in clocks)
        {
            var so = new SerializedObject(c);
            sb.Append(" [" + c.name + " hour=" + (so.FindProperty("hourHand").objectReferenceValue != null)
                + " minute=" + (so.FindProperty("minuteHand").objectReferenceValue != null) + " hands=" + c.GetComponentsInChildren<Renderer>(true).Length + "]");
        }
        sb.Append(" | ");
        var la = root.GetComponentInChildren<MetroLastArrival>(true);
        if (la != null)
        {
            var so = new SerializedObject(la);
            sb.Append("arrival refs: rush=" + (so.FindProperty("rush").objectReferenceValue != null) + " hazard=" + (so.FindProperty("hazard").objectReferenceValue != null)
                + " clocks=" + so.FindProperty("clocks").arraySize + " wind=" + (so.FindProperty("windSource").objectReferenceValue != null)
                + " whistle=" + (so.FindProperty("whistleClip").objectReferenceValue != null) + " chime=" + (so.FindProperty("chimeClip").objectReferenceValue != null) + " | ");
        }
        else sb.Append("arrival MISSING | ");
        var st = root.GetComponentInChildren<MetroShadowStalker>(true);
        if (st != null)
        {
            var so = new SerializedObject(st);
            var ba = so.FindProperty("blockingAnchors");
            int alive = 0;
            for (int i = 0; i < ba.arraySize; i++) if (ba.GetArrayElementAtIndex(i).objectReferenceValue != null) alive++;
            sb.Append("stalker blockAnchors=" + alive + " | ");
        }
        var rv = root.GetComponentInChildren<MetroPoweredReveal>(true);
        if (rv != null)
        {
            var so = new SerializedObject(rv);
            var ta = so.FindProperty("targets");
            int active = 0, total = 0;
            for (int i = 0; i < ta.arraySize; i++) { var o = ta.GetArrayElementAtIndex(i).objectReferenceValue as GameObject; if (o == null) continue; total++; if (o.activeSelf) active++; }
            sb.Append("reveal targets=" + total + " activeNow=" + active + " | ");
        }
        foreach (var n in new[] { "过轨板", "高压警示牌", "黄线与地胶", "站钟", "复明显形" })
        {
            var t = root.Find(n);
            int rends = t != null ? t.GetComponentsInChildren<Renderer>(true).Length : -1;
            long tris = 0;
            if (t != null) foreach (var r in t.GetComponentsInChildren<MeshFilter>(true)) if (r.sharedMesh != null && r.gameObject.activeInHierarchy) tris += r.sharedMesh.triangles.Length / 3;
            sb.Append(n + "=" + rends + "(" + tris + "tris) ");
        }
        var mask = root.Find("废料") != null ? root.Find("废料").Find("废料_防毒面具_隧道B") : null;
        sb.Append("| mask@L2=" + (mask != null ? mask.position.ToString("F1") : "missing"));
        UnityEngine.RaycastHit gh;
        sb.Append(" floorBelowMask=" + (mask != null && Physics.Raycast(mask.position + Vector3.up * 0.5f, Vector3.down, out gh, 2f) ? gh.point.y.ToString("F2") : "?"));
        var chalk = root.GetComponentInChildren<ChalkTrail>(true);
        sb.Append(" | chalkX=" + (chalk != null ? chalk.transform.position.x.ToString("F1") : "?"));
        sb.Append(" | ArchiveLog total=" + ArchiveLog.TotalCount);
        return sb.ToString();
    }

    /// <summary>PT_Hazards（Play 模式）：黄线规则 / 复电轨排 / 末班进站触发 / 复明显形 / 暗影掠袭与堵路，同步驱动。</summary>
    public static string PT_Hazards()
    {
        var sb = new StringBuilder();
        GamePause.Set(false);
        Application.runInBackground = true;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var bs = BatterySystem.Instance;
        var hz = UnityEngine.Object.FindObjectsOfType<MetroTrackHazard>(true).FirstOrDefault();
        var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        if (hz == null || bs == null || mb == null || PlayerRef.Root == null) return "hazard/blackout/battery/player missing";
        bs.SetAmbientDrain(0f);
        bs.SetFlashlightDrain(0f);
        typeof(BatterySystem).GetProperty("Battery").SetValue(bs, 100f, null);
        typeof(MetroBlackout).GetProperty("PlayerInZone").SetValue(mb, true, null);
        var upd = typeof(MetroTrackHazard).GetMethod("Update", bf);
        var fPush = typeof(MetroTrackHazard).GetField("pushing", bf);
        var fCool = typeof(MetroTrackHazard).GetField("cooldown", bf);
        var fTaught = typeof(MetroTrackHazard).GetField("<TaughtArrival>k__BackingField", bf);
        Action step = () => { fPush.SetValue(hz, false); fCool.SetValue(hz, 0f); upd.Invoke(hz, null); };
        Action<float, float> tele = (x, z) => PlayerRef.Teleport(new Vector3(x, 94.2f, z), Quaternion.identity);
        Func<float, string> bat = delta => { float now = bs.Battery; return (now - delta).ToString("F0") + "->" + now.ToString("F0"); };

        float b0 = bs.Battery;
        hz.DebugSetLive(false); hz.DebugSetArrivalPeak(false); hz.SetSurging(false);
        tele(-42.5f, 100f); step();
        sb.AppendLine("1 pre-restore on track: " + bat(b0) + " ev=" + hz.LastEvent + " (expect no change)");

        hz.DebugSetArrivalPeak(true);
        fTaught.SetValue(hz, false);
        float b1 = bs.Battery; step(); step();
        sb.AppendLine("2 first peak (teach): " + bat(b1) + " ev=" + hz.LastEvent + " taught=" + hz.TaughtArrival + " (expect no drain, ev=teach)");
        hz.DebugSetArrivalPeak(false); hz.DebugSetArrivalPeak(true);
        float b2 = bs.Battery; step();
        sb.AppendLine("3 second peak on track: " + bat(b2) + " ev=" + hz.LastEvent + " (expect -25, ev=arrival)");
        tele(-47.5f, 100f); float b3 = bs.Battery; step();
        sb.AppendLine("4 peak on island: " + bat(b3) + " ev=" + hz.LastEvent + " (expect no change)");
        hz.DebugSetArrivalPeak(false);

        hz.DebugSetLive(true);
        tele(-42.5f, 100f); float b4 = bs.Battery; step();
        sb.AppendLine("5 live rail on track: " + bat(b4) + " ev=" + hz.LastEvent + " (expect -8, ev=rail)");
        fPush.SetValue(hz, false); upd.Invoke(hz, null);
        sb.AppendLine("5b immediate re-check under cooldown: " + bat(b4 - 8f) + " (expect no further drain)");
        tele(-44.35f, 169.6f); float b5 = bs.Battery; step();
        sb.AppendLine("6 on crossing plate N: " + bat(b5) + " ev=" + hz.LastEvent + " (expect no change)");
        tele(-44.4f, 31.5f); float b6 = bs.Battery; step();
        sb.AppendLine("7 on platform east-edge pad: " + bat(b6) + " (expect no change)");
        // 2026-12-19 新增三块宽板（站厅 / 西走道南北）：复电后站上去都不该扣
        tele(-42.55f, HallBridgeZ); float b6b = bs.Battery; step();
        sb.AppendLine("7b on hall plate: " + bat(b6b) + " ev=" + hz.LastEvent + " (expect no change)");
        tele(-52.55f, SouthBridgeZ); float b6c = bs.Battery; step();
        sb.AppendLine("7c on west-south plate: " + bat(b6c) + " ev=" + hz.LastEvent + " (expect no change)");
        tele(-52.55f, 160f); float b6d = bs.Battery; step();
        sb.AppendLine("7d on west-north plate: " + bat(b6d) + " ev=" + hz.LastEvent + " (expect no change)");
        tele(-52.0f, 100f); float b6e = bs.Battery; step();
        sb.AppendLine("7e live rail B off-plate: " + bat(b6e) + " ev=" + hz.LastEvent + " (expect -8, ev=rail)");

        hz.SetSurging(true);
        typeof(BatterySystem).GetProperty("Battery").SetValue(bs, 100f, null);
        // At the peak every insulated surface must still prevent both drain and knockback.
        foreach (var pad in hz.pads)
        {
            float beforePad = bs.Battery;
            int hits = hz.Hits;
            tele((pad.xMin + pad.xMax) * .5f, (pad.zMin + pad.zMax) * .5f);
            step();
            bool ok = hz.Hits == hits && bs.Battery == beforePad && !hz.IsPushing;
            sb.AppendLine((ok ? "PASS " : "FAIL ") + "surge protected " + pad.name + " " + bat(beforePad));
        }
        tele(-42.5f, 100f);
        float bare = bs.Battery;
        step();
        sb.AppendLine((Mathf.Approximately(bare - bs.Battery, 12f) && hz.LastEvent == "surge" ? "PASS " : "FAIL ")
            + "surge exposed " + bat(bare));
        hz.SetSurging(false);
        tele(-47.5f, 100f);   // 回到安全岛等待演出。

        var rv = UnityEngine.Object.FindObjectOfType<MetroPoweredReveal>(true);
        bool before = rv != null && rv.Revealed;
        if (!MetroBlackout.PowerRestored) mb.RestoreAll();
        sb.AppendLine("9 reveal: before=" + before + " after=" + (rv != null && rv.Revealed) + " restored=" + MetroBlackout.PowerRestored + " live=" + hz.IsLive + " ArchiveLog=" + ArchiveLog.TotalCount);

        var la = UnityEngine.Object.FindObjectOfType<MetroLastArrival>(true);
        if (la != null)
        {
            la.TriggerNow();
            sb.AppendLine("10 arrival: fired=" + la.Fired + " running=" + la.Running + " surging=" + hz.IsSurging
                + " clocks=" + string.Join(",", UnityEngine.Object.FindObjectsOfType<MetroStationClock>(true).Select(c => c.Ticking + "@" + c.Hours.ToString("F2")).ToArray()) + " (expect fired/running/surging true, ticking 3.20)");
        }
        else sb.AppendLine("10 arrival MISSING");

        var st = UnityEngine.Object.FindObjectOfType<MetroShadowStalker>(true);
        if (st != null)
        {
            PlayerGear.AcquireFlashlight();
            PlayerGear.AddHeld(PlayerGear.ItemKeyFlashlight);
            // Direct Metro Play has no light component until the held gear is mounted.
            GearComponents.Sync();
            PlayerGear.SetFlashlight(true);
            typeof(BatterySystem).GetProperty("Battery").SetValue(bs, 100f, null);
            float b8 = bs.Battery;
            typeof(MetroShadowStalker).GetMethod("TriggerAmbush", bf).Invoke(st, null);
            var fl = PlayerRef.Root.GetComponentInChildren<Flashlight>(true);
            sb.AppendLine("11 stalker ambush: " + bat(b8) + " (expect -20) flashlightOn=" + PlayerGear.FlashlightOn + " componentEnabled=" + (fl != null && fl.enabled)
                + " outUntil=" + (st.FlashlightOutUntil > Time.time) + " (expect false/false/true)");
            typeof(MetroShadowStalker).GetField("manifest", bf).SetValue(st, true);
            typeof(MetroShadowStalker).GetField("blockUntil", bf).SetValue(st, Time.time + 25f);
            sb.AppendLine("12 stalker blocking flag=" + st.IsBlocking + " (expect true)");
            typeof(MetroShadowStalker).GetField("manifest", bf).SetValue(st, false);
            typeof(MetroShadowStalker).GetField("blockUntil", bf).SetValue(st, 0f);
        }
        sb.AppendLine("hits=" + hz.Hits + " errors: see console");
        return sb.ToString();
    }

    /// <summary>PT_HazardsLate（Play 模式，PT_Hazards 之后至少 22 秒再调）：确认末班进站演出自己收尾。</summary>
    public static string PT_HazardsLate()
    {
        var la = UnityEngine.Object.FindObjectOfType<MetroLastArrival>(true);
        var hz = UnityEngine.Object.FindObjectsOfType<MetroTrackHazard>(true).FirstOrDefault();
        if (la == null || hz == null) return "arrival/hazard missing";
        var st = UnityEngine.Object.FindObjectOfType<MetroShadowStalker>(true);
        var fl = PlayerRef.Root != null ? PlayerRef.Root.GetComponentInChildren<Flashlight>(true) : null;
        return "fired=" + la.Fired + " running=" + la.Running + " surging=" + hz.IsSurging
            + " clocks=" + string.Join(",", UnityEngine.Object.FindObjectsOfType<MetroStationClock>(true).Select(c => c.Ticking + "@" + c.Hours.ToString("F2")).ToArray())
            + " headlightLeft=" + UnityEngine.Object.FindObjectsOfType<Light>(true).Count(l => l.name == "末班头灯")
            + " flashlightComponent=" + (fl != null && fl.enabled) + " stalkerOut=" + (st != null && st.FlashlightOutUntil <= Time.time)
            + " (expect running=false surging=false clocks false@3.25 headlightLeft=0 flashlightComponent=true)";
    }
}
