using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// CUBE-03 的任务终端 HUD。版式与 Content/OrderBoard 一致：右上角装甲板、CrtTheme.Panel 标题栏、
/// 左对齐的 14/13/12/11 号文本行、> 下一步、底部 [E] 提示 + 闪烁光标、细分隔线与展开详情。
/// 二维展开图仅作为终端内的附件示意图，不再自创卡片式面板或全屏大标题。
/// </summary>
public partial class FreeTwistMazeController
{
    private struct HudRow
    {
        public string text;
        public GUIStyle style;
        public float height;
        public float gap;
    }

    private static void AddHudRow(List<HudRow> rows, string text, GUIStyle style, float width, float gap)
    {
        float h = style.CalcHeight(new GUIContent(text), width);
        if (h < CrtTheme.Px(16f)) h = CrtTheme.Px(16f);
        rows.Add(new HudRow { text = text, style = style, height = Mathf.Ceil(h), gap = CrtTheme.Px(gap) });
    }

    private static float HudRowsHeight(List<HudRow> rows)
    {
        float h = 0f;
        for (int i = 0; i < rows.Count; i++) h += rows[i].height + rows[i].gap;
        return h;
    }

    private static void DrawHudRows(List<HudRow> rows, float x, float width, ref float y)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            GUI.Label(new Rect(x, y, width, r.height), r.text, r.style);
            y += r.height + r.gap;
        }
    }

    private int SolvedFaceCount()
    {
        int n = 0;
        for (int f = 0; f < 6; f++)
        {
            var g = state.FaceGrid(f);
            bool same = true;
            for (int i = 1; i < 9; i++) if (g[i] != g[0]) { same = false; break; }
            if (same) n++;
        }
        return n;
    }

    private void OnGUI()
    {
        if (GamePause.Paused) return;
        if (palmPhaseActive) DrawPlayerTwoDimensionalHud(); // 玩家二维化独立状态条，与任务板是否开启无关
        // 项目规矩：右上任务终端是任务提示板道具的显示面；玩家没有用任务板（F 开机）时绝不显示。
        if (!PlayerGear.OrderTerminalOn) { netScale = 0f; return; }
        if (!levelComplete && !held && !collapsed) return;
        if (!levelComplete && PlayerInputGate.Locked && !held) return;
        if (collapsing && !levelComplete) return;

        // 以下尺寸/字体层级直接对齐 OrderBoard：W=440、padX=12、标题栏 30、页脚 24、底边距 8。
        float W = CrtTheme.Px(440f);
        float padX = CrtTheme.Px(12f);
        float w = W - padX * 2f;
        var rows = new List<HudRow>();
        var detailRows = new List<HudRow>();
        string footer;
        bool showFigure = false;
        float Rpx = CrtTheme.Px(78f);
        var titleStyle = CrtTheme.Style(14, CrtTheme.Ink, true, false, TextAnchor.UpperLeft, false, true);
        var metaStyle = CrtTheme.Style(12, CrtTheme.InkFaint, true);
        var dataStyle = CrtTheme.Style(12, CrtTheme.InkDim, true);
        var footStyle = CrtTheme.Style(11, CrtTheme.InkFaint, false);
        var detailStyle = CrtTheme.Style(11, CrtTheme.InkDim, true);

        if (levelComplete)
        {
            AddHudRow(rows, "> 核验完成 · CUBE-03 六面归一", CrtTheme.Style(14, CrtTheme.Done, true, false, TextAnchor.UpperLeft, false, true), w, 4f);
            AddHudRow(rows, "  核验结果 PASS · 异常状态 已解除", metaStyle, w, 3f);
            AddHudRow(rows, "  回收物 掌心魔方（6 cm）· 斜转核验项目关闭", dataStyle, w, 4f);
            AddHudRow(rows, "> 产物已随行，核验流程结束。", CrtTheme.Style(13, CrtTheme.Done, true), w, 4f);
            footer = "[归档] 掌心魔方已登记 · 流程结束";
            AddHudRow(detailRows, "  六面内墙、台面圆盘与立体魔方已完成校准并坍缩。", detailStyle, w, 3f);
            AddHudRow(detailRows, "  回收物：掌心魔方（6 cm）· 核验编号 CUBE-03 · 结果 PASS", detailStyle, w, 2f);
        }
        else if (collapsed)
        {
            AddHudRow(rows, "> 核验项目 CUBE-03 · 产物回收", titleStyle, w, 4f);
            AddHudRow(rows, "  状态 六面归一 · 巨魔方坍缩完成", metaStyle, w, 3f);
            AddHudRow(rows, "  产物 掌心魔方 · 约 6 cm", dataStyle, w, 4f);
            AddHudRow(rows, "> 下一步 对准台面按 E 拾起掌心魔方", CrtTheme.Style(13, CrtTheme.Done, true), w, 4f);
            footer = "[E] 拾起产物并完成核验归档";
            AddHudRow(detailRows, "  六面内墙、台面圆盘与立体魔方已停止同步。", detailStyle, w, 3f);
            AddHudRow(detailRows, "  回收掌心魔方后，斜转核验项目关闭。", detailStyle, w, 2f);
        }
        else
        {
            int faces = SolvedFaceCount();
            AddHudRow(rows, "> 核验项目 CUBE-03 · 六面归一", titleStyle, w, 4f);
            AddHudRow(rows, "  异常物 斜转核验魔方 · 交联环真实转层", metaStyle, w, 3f);
            AddHudRow(rows, "  目标 已齐 " + faces + " / 6 面 · 已校准 " + twistCount + " 次", dataStyle, w, 4f);
            AddHudRow(rows, faces >= 6 ? "> 下一步 核验通过，等待内腔坍缩" : "> 下一步 拖住任意色点：整环四组×三点同步转动，各组走自己的真实弧长",
                CrtTheme.Style(13, faces >= 6 ? CrtTheme.Done : CrtTheme.Warn, true), w, 4f);
            footer = "[鼠标左键] 沿环拖动色点转层 · [E] 退出盘面";
            AddHudRow(detailRows, "  按住色点沿经过它的圆环拖动，指针偏离会自动吸附到理想圆周。", detailStyle, w, 3f);
            AddHudRow(detailRows, "> 拖过半程松手：四组三点一起平滑到位并整组换位；未过半程则整环阻尼回退。", CrtTheme.Style(13, CrtTheme.Done, true), w, 4f);
            AddHudRow(detailRows, "  二维展开图 · 六簇九点各自同色即还原", CrtTheme.Style(11, CrtTheme.InkFaint, true), w, 2f);
            showFigure = true;
        }

        float headerH = CrtTheme.Px(30f);
        float footerH = CrtTheme.Px(24f);
        float detailHead = CrtTheme.Px(8f);
        float bottomPad = CrtTheme.Px(8f);
        float figureH = showFigure ? (Rpx + CrtTheme.Px(6f)) * 2f : 0f;
        float h = headerH + HudRowsHeight(rows) + footerH + detailHead + HudRowsHeight(detailRows) + figureH + bottomPad;

        // 排在现有任务板下方，绝不覆盖 OrderBoard；未开机时上方已提前 return。
        float boardBottom = CrtTheme.Px(26f);
        var boardType = System.Type.GetType("OrderBoard");
        var bottomProp = boardType != null ? boardType.GetProperty("PanelBottom", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static) : null;
        if (bottomProp != null && PlayerGear.OrderTerminalOn) boardBottom = (float)bottomProp.GetValue(null, null);
        float top = Mathf.Max(CrtTheme.Px(26f), boardBottom + CrtTheme.Px(8f));
        var panel = new Rect(Screen.width - W - CrtTheme.Px(22f), top, W, h);
        CrtTheme.Panel(panel, "任务终端 CUBE");
        float x = panel.x + padX;
        float y = panel.y + headerH;
        DrawHudRows(rows, x, w, ref y);

        GUI.Label(new Rect(x, y, w, CrtTheme.Px(16f)), footer, footStyle);
        CrtTheme.Cursor(panel.xMax - CrtTheme.Px(22f), y + CrtTheme.Px(2f), 7f, 12f, 0.75f, false);
        y += footerH;

        if (detailRows.Count > 0)
        {
            CrtTheme.Fill(new Rect(panel.x + CrtTheme.Px(6f), y, panel.width - CrtTheme.Px(12f),
                Mathf.Max(1f, Mathf.Round(CrtTheme.Scale))),
                new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.18f));
            y += detailHead;
            DrawHudRows(detailRows, x, w, ref y);
        }
        if (showFigure)
        {
            // 图直接画在终端板面上，无独立卡片/边框；只保留与任务板一致的留白节奏。
            DrawNet(panel.x + panel.width * 0.5f, y + Rpx + CrtTheme.Px(6f), Rpx);
        }
        else if (!collapsed && !levelComplete) { netScale = 0f; }
    }

    private static Texture2D dotTexture;
    private static Texture2D ringTexture;
    // 与 build_standard_cube.py 的 Blender XY（Y 向上）完全同向。
    // Texture2D 也是 Y 向上、GUI.DrawTexture 会正常翻到屏幕；之前误用了屏幕 Y 向下的镜像坐标，导致整组环上下颠倒。
    private static readonly Vector2[] RingCenters =
    {
        new Vector2(-0.2337f, -0.1349f), new Vector2(-0.0003f, 0.2707f), new Vector2(0.2348f, -0.1360f)
    };
    private static readonly float[] RingRadii = { 0.3809f, 0.4901f, 0.5993f };

    private static Texture2D GetDotTexture()
    {
        if (dotTexture != null) return dotTexture;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.hideFlags = HideFlags.HideAndDontSave;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((0.92f - d) / 0.10f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        dotTexture = tex;
        return tex;
    }

    private static Texture2D GetRingTexture()
    {
        if (ringTexture != null) return ringTexture;
        const int size = 512;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.hideFlags = HideFlags.HideAndDontSave;
        Color ink = new Color(0.70f, 0.76f, 0.80f, 0.82f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = ((x + 0.5f) / size * 2f - 1f) * 0.90f;
                float py = ((y + 0.5f) / size * 2f - 1f) * 0.90f;
                float nearest = 9f;
                for (int ci = 0; ci < RingCenters.Length; ci++)
                {
                    float dx = px - RingCenters[ci].x, dy = py - RingCenters[ci].y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    for (int ri = 0; ri < RingRadii.Length; ri++)
                    {
                        float edge = Mathf.Abs(d - RingRadii[ri]);
                        if (edge < nearest) nearest = edge;
                    }
                }
                float alpha = Mathf.Clamp01((0.0048f - nearest) / 0.0022f);
                tex.SetPixel(x, y, new Color(ink.r, ink.g, ink.b, ink.a * alpha));
            }
        tex.Apply();
        ringTexture = tex;
        return tex;
    }

    /// <summary>终端附件：严格按54个解析交点绘制；拖拽中源点沿理想圆投影，目标点吸附提示由自动选择完成。</summary>
    private void DrawNet(float cx, float cy, float Rpx)
    {
        netCenterScreen = new Vector2(cx, cy);
        netRpx = Rpx;
        netScale = Rpx / 0.90f;
        float dotPx = CrtTheme.Px(9f);
        float pad = CrtTheme.Px(3f);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(cx - Rpx - pad, cy - Rpx - pad, (Rpx + pad) * 2f, (Rpx + pad) * 2f), GetRingTexture(), ScaleMode.StretchToFill, true);
        var dot = GetDotTexture();
        // 拖动预览：目标位置由移动中的源色点覆盖，源位置显示将被换过来的目标色。
        for (int i = 0; i < 54; i++)
        {
            int color = VisibleNodeColor(i);
            if (color < 0) continue;
            Vector2 p = NodeScreen(i) * netScale;
            GUI.color = StickerColor(color);
            GUI.DrawTexture(new Rect(cx + p.x - dotPx / 2f, cy + p.y - dotPx / 2f, dotPx, dotPx), dot);
        }
        if (dragNode >= 0)
        {
            GUI.color = StickerColor(nodeColors[dragNode]);
            GUI.DrawTexture(new Rect(dragPosHudScreen.x - dotPx * 0.56f, dragPosHudScreen.y - dotPx * 0.56f, dotPx * 1.12f, dotPx * 1.12f), dot);
            GUI.color = new Color(1f, 1f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(dragPosHudScreen.x - CrtTheme.Px(2f), dragPosHudScreen.y - CrtTheme.Px(2f), CrtTheme.Px(4f), CrtTheme.Px(4f)), dot);
        }
        GUI.color = Color.white;
    }

    private static Color StickerColor(int c)
    {
        switch (c)
        {
            case 0: return new Color(0.93f, 0.93f, 0.90f);
            case 1: return new Color(0.98f, 0.76f, 0.06f);
            case 2: return new Color(0.82f, 0.08f, 0.07f);
            case 3: return new Color(0.96f, 0.36f, 0.04f);
            case 4: return new Color(0.05f, 0.62f, 0.22f);
            case 5: return new Color(0.05f, 0.28f, 0.78f);
            default: return Color.magenta;
        }
    }
}
