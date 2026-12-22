using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 6）：阶段 10 —— 归途门西侧安全岛上的「LINE SNAKE」街机。
/// 2026-12-19 总监：原先摆在上层大厅 L1 东墙前 (0.55, 100.80, 196)，但那位置被原生 Tunnel_Nexus 墙件封死、
/// 而且 L1 整层从 L2 走不下去——玩家看不见也走不到。改到门边，出门转头即见。
/// 本次只建柜子、贴屏幕静态画面、摆进场景、加碰撞；**不含游戏逻辑**（设计见 tech-report-snake-arcade.md）。
/// 幂等，可反复重跑。
/// </summary>
public static partial class MetroSceneDev
{
    // ================= 阶段 10：街机（只建柜子） =================

    /// <summary>3×5 点阵字体（每个字形 5 行、每行 3 位）。够画「LINE SNAKE」「PRESS E」「HI 0120」这类屏幕字。</summary>
    private static readonly Dictionary<char, string> PixelFont35 = BuildPixelFont35();

    private static Dictionary<char, string> BuildPixelFont35()
    {
        var d = new Dictionary<char, string>();
        string table =
            "A=111101111101101|B=110101110101110|C=111100100100111|D=110101101101110|E=111100110100111|F=111100110100100|" +
            "G=111100101101111|H=101101111101101|I=111010010010111|J=001001001101111|K=101101110101101|L=100100100100111|" +
            "M=101111111101101|N=101111111101101|O=111101101101111|P=111101111100100|Q=111101101111001|R=111101110101101|" +
            "S=111100111001111|T=111010010010010|U=101101101101111|V=101101101101010|W=101101111111101|X=101101010101101|" +
            "Y=101101010010010|Z=111001010100111|0=111101101101111|1=010110010010111|2=111001111100111|3=111001111001111|" +
            "4=101101111001001|5=111100111001111|6=111100111101111|7=111001001010010|8=111101111101111|9=111101111001111|" +
            "-=000000111000000|.=000000000000010|:=000010000010000|=000010111010000|/=100100010001001|!=010010010000010";
        foreach (var entry in table.Split('|'))
        {
            int eq = entry.IndexOf('=');
            if (eq == 1) d[entry[0]] = entry.Substring(2);
        }
        return d;
    }

    private static Color32 Px(string hex, float k = 1f)
    {
        Color c; ColorUtility.TryParseHtmlString("#" + hex, out c);
        return new Color32((byte)(c.r * 255f * k), (byte)(c.g * 255f * k), (byte)(c.b * 255f * k), 255);
    }

    /// <summary>在像素画布上写一行 3×5 点阵字（scale = 一个点阵像素占几个画布像素）。返回写入的宽度。</summary>
    private static int DrawText(Color32[] px, int w, int h, string text, int x0, int y0, Color32 col, int scale = 1)
    {
        int x = x0;
        foreach (char ch in text.ToUpperInvariant())
        {
            string g;
            if (!PixelFont35.TryGetValue(ch, out g)) { x += 4 * scale; continue; }
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 3; c++)
                {
                    if (g[r * 3 + c] != '1') continue;
                    for (int sy = 0; sy < scale; sy++)
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int xx = x + c * scale + sx, yy = y0 + (4 - r) * scale + sy;
                            if (xx >= 0 && xx < w && yy >= 0 && yy < h) px[yy * w + xx] = col;
                        }
                }
            x += 4 * scale;
        }
        return x - scale;
    }

    private static void Fill(Color32[] px, Color32 c) { for (int i = 0; i < px.Length; i++) px[i] = c; }

    /// <summary>把像素画布存成 PNG 资产并按“像素风”导入（Point 采样、Clamp、不生成 mipmap）。</summary>
    private static Texture2D SavePixelTexture(string path, Color32[] px, int w, int h)
    {
        System.IO.File.WriteAllBytes(path, ImageConversion.EncodeArrayToPNG(px, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, (uint)w, (uint)h));
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.filterMode = FilterMode.Point;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>屏幕静态画面（48×32）：待机屏保——标题、最高分、一条蛇和一个食物、「PRESS E」、隔行扫描线。</summary>
    private static Texture2D ArcadeAttractTexture()
    {
        const int w = 48, h = 32;
        var px = new Color32[w * h];
        var bg = Px("03080A"); var teal = Px("39F2C8"); var amber = Px("FFB347"); var dim = Px("39F2C8", 0.35f);
        Fill(px, bg);
        for (int x = 0; x < w; x++) { px[(h - 1) * w + x] = dim; px[0 * w + x] = dim; }
        for (int y = 0; y < h; y++) { px[y * w + 0] = dim; px[y * w + w - 1] = dim; }
        DrawText(px, w, h, "LINE SNAKE", 5, 26, teal);
        DrawText(px, w, h, "HI 0120", 11, 20, amber);
        // 一条蛇：从左往右，蛇头在右
        for (int i = 0; i < 6; i++) px[13 * w + 14 + i * 2] = i == 5 ? Px("CFFFEF") : teal;
        px[14 * w + 25] = teal; px[12 * w + 25] = teal;                        // 蛇头的“眼睛”上下各一点
        px[16 * w + 36] = amber; px[16 * w + 37] = amber; px[17 * w + 36] = amber; px[17 * w + 37] = amber;   // 食物
        DrawText(px, w, h, "PRESS E", 11, 4, teal);
        // 隔行扫描线：奇数行压暗，做出老显像管的味道
        for (int y = 1; y < h; y += 2)
            for (int x = 0; x < w; x++) { var c = px[y * w + x]; px[y * w + x] = new Color32((byte)(c.r * 0.55f), (byte)(c.g * 0.55f), (byte)(c.b * 0.55f), 255); }
        return SavePixelTexture("Assets/Art/Props/MetroCustom/metro_arcade_attract.png", px, w, h);
    }

    /// <summary>灯箱标题图（128×34）：琥珀色大字「METRO-OS」+ 青色底线（机台内置贪吃蛇与推箱子双终端游戏）。</summary>
    private static Texture2D ArcadeMarqueeTexture()
    {
        const int w = 128, h = 34;
        var px = new Color32[w * h];
        var bg = Px("0B0E12"); var amber = Px("FFB347"); var teal = Px("39F2C8");
        Fill(px, bg);
        DrawText(px, w, h, "METRO-OS", 17, 10, amber, 3);
        for (int x = 6; x < w - 6; x++) px[6 * w + x] = teal;
        for (int x = 6; x < w - 6; x++) px[31 * w + x] = teal;
        return SavePixelTexture("Assets/Art/Props/MetroCustom/metro_arcade_marquee.png", px, w, h);
    }

    /// <summary>把生成的像素图接到材质的固有色 + 自发光上（不再用图集瓦片）。
    /// ST 固定 (1,1,0,0)：实测屏幕这一格从正面看，材质与运行时画布用默认 ST 都能正向读字；
    /// 试图用负的 u 缩放“翻回来”反而会镜像或整屏空掉，别再改。</summary>
    private static void ApplyPixelTexture(Material mat, Texture2D tex, float emission)
    {
        mat.SetTexture("_MainTex", tex);
        mat.SetTextureScale("_MainTex", Vector2.one);
        mat.SetTextureOffset("_MainTex", Vector2.zero);
        mat.SetColor("_Color", Color.white);
        mat.EnableKeyword("_EMISSION");
        mat.SetTexture("_EmissionMap", tex);
        mat.SetTextureScale("_EmissionMap", Vector2.one);
        mat.SetTextureOffset("_EmissionMap", Vector2.zero);
        mat.SetColor("_EmissionColor", Color.white * emission);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mat);
    }

    /// <summary>阶段 10 搭建（幂等）：同步材质 → 生成屏幕 / 灯箱图 → 摆柜子 → 加碰撞 → 存场景。</summary>
    public static string Stage10_Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Metro") return "请在 Metro 场景里运行（当前：" + scene.name + "）";
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        sb.AppendLine(Stage8_Materials());

        var screenMat = McMaterial("MC_ArcadeScreen");
        var marqueeMat = McMaterial("MC_ArcadeMarquee");
        if (screenMat == null || marqueeMat == null) return "街机材质缺失（MC_ArcadeScreen / MC_ArcadeMarquee），先确认 metro_materials.json 里有它们";
        ApplyPixelTexture(screenMat, ArcadeAttractTexture(), 1.1f);
        ApplyPixelTexture(marqueeMat, ArcadeMarqueeTexture(), 0.9f);
        AssetDatabase.SaveAssets();

        var old = root.Find("街机");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        // 归途门 (−46.24, 94.03, 133.87) 西侧 3.3m、与出生点齐平：安全岛西缘黄线 (x −50.15) 内 20cm，屏幕朝东对着安全岛。
        // 复电前按 E 得「游戏机没电」——出门第一分钟就埋下「回头再来」的钩子。
        var pos = new Vector3(-49.45f, 94.03f, 139.5f);
        var rot = Quaternion.Euler(0f, 90f, 0f);
        var host = Child(root, "街机");
        var inst = InstantiateModel("metro_arcade_cabinet.glb", host, pos, rot);
        if (inst == null) return sb + "ERROR: metro_arcade_cabinet.glb missing";
        inst.name = "MC_街机模型";
        StripColliders(inst);
        AddBox("MC_街机碰撞", inst.transform, pos + rot * new Vector3(0f, 0.88f, 0.07f), new Vector3(0.70f, 1.76f, 0.94f), rot);
        var screen = FindRendererBySuffix(inst, "MC_ArcadeScreen");
        var marquee = FindRendererBySuffix(inst, "MC_ArcadeMarquee");
        sb.AppendLine("arcade placed @ " + pos.ToString("F2") + " yaw 90 | renderers=" + inst.GetComponentsInChildren<Renderer>(true).Length
            + " | screen=" + (screen != null) + " marquee=" + (marquee != null));
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        sb.AppendLine(SaveAll());
        return sb.ToString();
    }

    /// <summary>阶段 10 验收（只读）。</summary>
    public static string Verify10()
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var t = root.Find("街机");
        if (t == null) return "街机 MISSING";
        var rs = t.GetComponentsInChildren<Renderer>(true);
        long tris = 0;
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
        var col = t.GetComponentInChildren<Collider>(true);
        var sm = McMaterial("MC_ArcadeScreen"); var mm = McMaterial("MC_ArcadeMarquee");
        return "街机 pos=" + t.position.ToString("F2") + " renderers=" + rs.Length + " tris=" + tris
            + " collider=" + (col != null ? col.bounds.min.ToString("F1") + ".." + col.bounds.max.ToString("F1") : "NONE")
            + " | screen tex=" + (sm != null && sm.GetTexture("_EmissionMap") != null ? sm.GetTexture("_EmissionMap").name : "none")
            + " marquee tex=" + (mm != null && mm.GetTexture("_EmissionMap") != null ? mm.GetTexture("_EmissionMap").name : "none")
            + " | gltf mats left=" + rs.Count(r => r.sharedMaterial != null && r.sharedMaterial.name != null && !r.sharedMaterial.name.StartsWith("MC_"));
    }
}
