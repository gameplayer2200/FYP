using UnityEngine;

/// <summary>
/// 主菜单：挂在 MainMenu 场景的一个空物体上（场景里只有它和一台相机）。
/// 新游戏 / 继续（读档）/ 设置 / 退出游戏。进实验室的流程全部交给 <see cref="GameFlow"/>。
///
/// 只在主菜单场景里存在——不是常驻件：进游戏之后它随场景一起卸掉。
/// Build Settings 里它排第 0 项，打包出来的程序从这里启动；编辑器里从任意场景 Play 不受影响
/// （那等于从那个场景直接开局，见 GameFlow 对自动存档的限定）。
/// </summary>
[DefaultExecutionOrder(31900)]
public class MainMenu : MonoBehaviour
{
    private enum Page { Root, Settings }
    private enum Confirm { None, NewGame }

    private Page page;
    private Confirm confirm;

    private void Awake()
    {
        // 从暂停菜单回来时指针是暂停菜单放出来的；从编辑器直接 Play 本场景时也统一成自由指针
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        // Esc 只在同一层内退回：设置页 / 新游戏确认 → 根页。根页上 Esc 不做事（避免误退游戏）
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (confirm != Confirm.None) confirm = Confirm.None;
            else if (page == Page.Settings) page = Page.Root;
        }
    }

    private void OnGUI()
    {
        // 标题三行从上往下排：中文标题 → 英文副标题 → 一句话简介。各行贴着上一行的底边放，不靠目测偏移
        float tw = CrtTheme.Px(640f);
        var title = new Rect(Mathf.Round((Screen.width - tw) * 0.5f), CrtTheme.Px(56f), tw, CrtTheme.Px(66f));
        GUI.Label(title, "门后领域", CrtTheme.Style(46, CrtTheme.Ink, false, false, TextAnchor.MiddleCenter));
        float subY = title.yMax;
        GUI.Label(new Rect(title.x, subY, tw, CrtTheme.Px(30f)), "T H E   B E Y O N D",
            CrtTheme.Style(28, CrtTheme.InkDim, false, true, TextAnchor.MiddleCenter));
        GUI.Label(new Rect(title.x, subY + CrtTheme.Px(36f), tw, CrtTheme.Px(20f)),
            "推开一扇门，进入不讲逻辑的层域；在归途的门锁死之前，带着异常物回到实验室。",
            CrtTheme.Style(13, CrtTheme.InkFaint, false, false, TextAnchor.MiddleCenter));

        // 菜单面板压在标题下方；窗口矮的时候面板往上收，别把底部按钮顶出屏幕
        float W = CrtTheme.Px(360f), H = CrtTheme.Px(250f);
        float panelY = Mathf.Min(Screen.height * 0.5f, subY + CrtTheme.Px(62f) + CrtTheme.Px(6f));
        panelY = Mathf.Clamp(panelY, CrtTheme.Px(8f), Mathf.Max(CrtTheme.Px(8f), Screen.height - H - CrtTheme.Px(8f)));
        var panel = new Rect(Mathf.Round((Screen.width - W) * 0.5f), Mathf.Round(panelY), W, H);

        if (page == Page.Settings)
        {
            MenuUi.Dim(0.55f);   // 设置面板盖在标题上：先把标题压暗，别让大字从半透明底里透出来
            panel = MenuUi.Centered(480f, 336f);
            CrtTheme.Panel(panel, "FYP // 设置");
            if (MenuUi.SettingsPage(panel)) page = Page.Root;
            return;
        }

        CrtTheme.Panel(panel, confirm == Confirm.NewGame ? "FYP // 确认" : "FYP // 终端");

        float x = panel.x + CrtTheme.Px(20f);
        float w = panel.width - CrtTheme.Px(40f);
        float y = panel.y + CrtTheme.Px(34f);
        float step = CrtTheme.Px(MenuUi.RowH + MenuUi.RowGap);

        if (confirm == Confirm.NewGame)
        {
            GUI.Label(new Rect(x, y + CrtTheme.Px(4f), w, CrtTheme.Px(76f)),
                "新游戏会从实验室重新开始，并清回开局的装备与点数。现有存档（" + SaveSystem.SavedAtText
                + "）会被下一次保存覆盖。", CrtTheme.Style(13, CrtTheme.Ink, true));
            y += CrtTheme.Px(92f);
            float bw = (w - CrtTheme.Px(8f)) * 0.5f;
            if (MenuUi.Button(new Rect(x, y, bw, CrtTheme.Px(MenuUi.RowH)), "确定")) { confirm = Confirm.None; GameFlow.StartNewGame(); }
            if (MenuUi.Button(new Rect(x + bw + CrtTheme.Px(8f), y, bw, CrtTheme.Px(MenuUi.RowH)), "取消")) confirm = Confirm.None;
            return;
        }

        if (GameFlow.Switching)
        {
            GUI.Label(new Rect(x, y + CrtTheme.Px(8f), w, CrtTheme.Px(20f)),
                "正在进入实验室" + (CrtTheme.Blink() ? "▌" : " "), CrtTheme.Style(14, CrtTheme.Ink, false));
            return;
        }

        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "继续", SaveSystem.HasSave,
            SaveSystem.HasSave ? "存档 " + SaveSystem.SavedAtText : "暂无存档"))
        {
            GameFlow.LoadSavedGame();
            return;
        }
        y += step;
        // 有存档先确认（下一次保存会覆盖它）；没有存档直接开局
        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "新游戏"))
        {
            if (SaveSystem.HasSave) confirm = Confirm.NewGame;
            else GameFlow.StartNewGame();
        }
        y += step;
        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "设置")) page = Page.Settings;
        y += step;
        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "退出游戏"))
        {
#if UNITY_EDITOR
            GameFlow.SetStatus("编辑器里请直接停止 Play");
#else
            Application.Quit();
#endif
        }

        string status = GameFlow.Status;
        if (!string.IsNullOrEmpty(status))
            GUI.Label(new Rect(x, panel.yMax - CrtTheme.Px(26f), w, CrtTheme.Px(18f)), "> " + status, CrtTheme.Style(12, CrtTheme.Warn, false));
    }
}
