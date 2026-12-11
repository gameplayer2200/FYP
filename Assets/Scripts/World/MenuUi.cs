using UnityEngine;

/// <summary>
/// 菜单小件（暂停菜单与主菜单共用）：终端风格的按钮 / 滑条 / 开关，以及"设置"页本身。
/// 全部走 IMGUI + CrtTheme，与 HUD、回收商店是同一套画法；菜单组件挂在一个空物体上就能画，
/// 不需要在场景里摆 Canvas。
///
/// 鼠标交互沿用回收商店的做法（见 SalvageShop.OnGUI）：整行可点、按下即算点击（ev.Use），
/// 不等抬起——FPS 里的菜单是"点一下就走"的东西，按住没有意义。
/// 滑条是唯一要按住拖的件：用 GUIUtility.hotControl 记住"正被拖着的是我"，拖出轨道也继续跟手。
/// </summary>
public static class MenuUi
{
    /// <summary>按钮行高（720p 基准，随屏幕等比放大）。</summary>
    public const float RowH = 34f;
    public const float RowGap = 8f;

    /// <summary>按屏幕居中的矩形（尺寸按 720p 基准给）。</summary>
    public static Rect Centered(float w, float h)
    {
        float W = CrtTheme.Px(w), H = CrtTheme.Px(h);
        return new Rect(Mathf.Round((Screen.width - W) * 0.5f), Mathf.Round((Screen.height - H) * 0.5f), W, H);
    }

    /// <summary>整屏压暗。菜单盖在游戏画面上时先把画面压下去一档，文字才读得清。</summary>
    public static void Dim(float alpha = 0.62f)
    {
        CrtTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, alpha));
    }

    /// <summary>
    /// 一行按钮。返回 true = 这一帧被左键点中。enabled = false 时画成暗字、不响应点击。
    /// right = 右侧的小字注脚（存档时间之类），不传不画。
    /// </summary>
    public static bool Button(Rect r, string label, bool enabled = true, string right = null)
    {
        var ev = Event.current;
        bool hover = enabled && r.Contains(ev.mousePosition);

        // 悬停：淡底 + 左侧竖条。前缀固定占两格（"> " / 空格），悬停切换时文字不跳动
        if (hover)
        {
            CrtTheme.Fill(r, new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.12f));
            CrtTheme.Fill(new Rect(r.x, r.y, CrtTheme.Px(2f), r.height), CrtTheme.Ink);
        }

        Color c = enabled ? (hover ? Color.white : CrtTheme.Ink) : CrtTheme.InkFaint;
        GUI.Label(r, (hover ? "> " : "  ") + label, CrtTheme.Style(14, c, false, false, TextAnchor.MiddleLeft));

        if (right != null)
        {
            float rw = CrtTheme.Px(170f);
            GUI.Label(new Rect(r.xMax - CrtTheme.Px(12f) - rw, r.y, rw, r.height), right,
                CrtTheme.Style(12, enabled ? CrtTheme.InkDim : CrtTheme.InkFaint, false, false, TextAnchor.MiddleRight));
        }

        if (hover && ev.type == EventType.MouseDown && ev.button == 0)
        {
            ev.Use();
            return true;
        }
        return false;
    }

    /// <summary>开关行。返回这一帧之后的新状态。</summary>
    public static bool Toggle(Rect r, string label, bool value)
    {
        return Button(r, label, true, value ? "[ 开 ]" : "[ 关 ]") ? !value : value;
    }

    /// <summary>
    /// 分格滑条：一格一步，step 是每步多少。返回这一帧之后的新值；没动就原样返回 value。
    /// 可点区 = 名称行 + 轨道；点哪儿跳哪儿，按住可以拖。
    /// </summary>
    public static float Slider(Rect r, string label, float value, float min, float max, float step, string valueText)
    {
        float lineH = CrtTheme.Px(18f);
        GUI.Label(new Rect(r.x, r.y, r.width * 0.7f, lineH), label, CrtTheme.Style(14, CrtTheme.Ink, false));
        GUI.Label(new Rect(r.x + r.width * 0.7f, r.y, r.width * 0.3f, lineH), valueText,
            CrtTheme.Style(14, CrtTheme.Done, false, false, TextAnchor.MiddleRight));

        var track = new Rect(r.x, r.y + lineH + CrtTheme.Px(6f), r.width, CrtTheme.Px(12f));
        int steps = Mathf.Max(1, Mathf.RoundToInt((max - min) / step));
        int cells = steps + 1;
        float gap = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        float cw = (track.width - gap * (cells - 1)) / cells;
        int on = Mathf.Clamp(Mathf.RoundToInt((value - min) / step), 0, steps);
        for (int i = 0; i < cells; i++)
        {
            var cell = new Rect(track.x + i * (cw + gap), track.y, cw, track.height);
            CrtTheme.Fill(cell, new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, i < on ? 0.75f : 0.14f));
        }
        // 手柄：当前格亮白（最小值那一格也亮，否则"拉到头"看起来像空的）
        CrtTheme.Fill(new Rect(track.x + on * (cw + gap), track.y, cw, track.height), Color.white);

        var ev = Event.current;
        var hit = new Rect(r.x, r.y, r.width, track.yMax - r.y);
        int id = GUIUtility.GetControlID(label.GetHashCode(), FocusType.Passive, hit);
        bool mine = GUIUtility.hotControl == id;
        if (hit.Contains(ev.mousePosition))
        {
            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                GUIUtility.hotControl = id;
                mine = true;
            }
            if (mine && (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag))
            {
                float t = Mathf.Clamp01((ev.mousePosition.x - track.x) / track.width);
                value = min + Mathf.Round(t * steps) * step;
                ev.Use();
            }
        }
        if (mine && ev.type == EventType.MouseUp)
        {
            GUIUtility.hotControl = 0;
            ev.Use();
        }
        return Mathf.Clamp(value, min, max);
    }

    /// <summary>
    /// 设置页（暂停菜单与主菜单共用同一份）。返回 true = 玩家点了"返回"。
    /// 每改一项立刻生效并落盘——没有"确定"这一步，也不会因为忘了保存而丢设置。
    /// </summary>
    public static bool SettingsPage(Rect panel)
    {
        float x = panel.x + CrtTheme.Px(22f);
        float w = panel.width - CrtTheme.Px(44f);
        float y = panel.y + CrtTheme.Px(38f);
        float row = CrtTheme.Px(50f);

        float v = Slider(new Rect(x, y, w, row), "鼠标灵敏度", GameSettings.Sensitivity,
            GameSettings.SensitivityMin, GameSettings.SensitivityMax, 0.1f, "×" + GameSettings.Sensitivity.ToString("F2"));
        if (!Mathf.Approximately(v, GameSettings.Sensitivity)) { GameSettings.Sensitivity = v; ApplyAndSave(); }
        y += row;

        v = Slider(new Rect(x, y, w, row), "主音量", GameSettings.Volume, 0f, 1f, 0.05f,
            Mathf.RoundToInt(GameSettings.Volume * 100f) + "%");
        if (!Mathf.Approximately(v, GameSettings.Volume)) { GameSettings.Volume = v; ApplyAndSave(); }
        y += row;

        // 没调过视野时滑条停在玩家相机此刻的值上（主菜单里没有玩家，报的是预制件原值 60）
        v = Slider(new Rect(x, y, w, row), "视野", GameSettings.EffectiveFov, GameSettings.FovMin, GameSettings.FovMax, 5f,
            Mathf.RoundToInt(GameSettings.EffectiveFov) + "°");
        if (!Mathf.Approximately(v, GameSettings.EffectiveFov)) { GameSettings.Fov = v; ApplyAndSave(); }
        y += row + CrtTheme.Px(4f);

        bool fs = Toggle(new Rect(x, y, w, CrtTheme.Px(30f)), "全屏", GameSettings.Fullscreen == 1);
        if (fs != (GameSettings.Fullscreen == 1)) { GameSettings.Fullscreen = fs ? 1 : 0; ApplyAndSave(); }

        float bw = (w - CrtTheme.Px(8f)) * 0.5f;
        float by = panel.yMax - CrtTheme.Px(52f);
        float bh = CrtTheme.Px(RowH);
        if (Button(new Rect(x, by, bw, bh), "恢复默认"))
        {
            GameSettings.Sensitivity = 1f;
            GameSettings.Volume = 1f;
            GameSettings.Fov = 0f;
            GameSettings.Fullscreen = -1;
            ApplyAndSave();
        }
        return Button(new Rect(x + bw + CrtTheme.Px(8f), by, bw, bh), "返回");
    }

    private static void ApplyAndSave()
    {
        GameSettings.Apply();
        GameSettings.Save();
    }
}
