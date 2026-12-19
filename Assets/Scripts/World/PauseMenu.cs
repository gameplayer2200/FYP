using UnityEngine;

/// <summary>
/// 暂停菜单（World，运行时常驻、自动生成，无需场景摆放）：Esc 开关。
/// 继续 / 保存进度 / 读取存档 / 设置 / 返回主菜单。
///
/// 【Esc 在编辑器里读不到】指针锁着的时候按 Esc，编辑器是自己拦截的：它解锁指针（甚至让 Game 视图失焦），
/// 这个键不一定送到脚本。所以除了 Esc 键，还盯住两件事——指针锁被拿走、窗口失去焦点，任一发生都当作暂停请求。
/// 打包后的程序里 Esc 正常进脚本；失焦自动暂停在两边都成立（切走再切回来，不会站在原地挨打）。
///
/// 【Esc 归谁】工程里已有三处响应 Esc：回收商店（关面板）、残档阅读窗（关窗）、换班继电器（取消转阀）。
/// 它们开着的时候 Esc 是它们的，指针和焦点也不归我管。规矩是"上一帧有别的模态开着，这一帧的 Esc 就不归我"——
/// 关掉商店的那一下 Esc 不会顺手把暂停菜单也弹出来。
///
/// 【暂停做什么】冻结交给 GamePause（时间归零 + 静音 + 各输入点早退）。这里只管菜单本身和鼠标：
/// 打开时放出指针，关闭时锁回去。锁回去不看"打开前锁没锁"——这个工程里指针只有锁定一种游玩状态，
/// 以前"Esc 放开鼠标、点左键重新锁定"那条路现在归暂停菜单（失焦切回来仍然点一下就继续）。
///
/// 【整场景切换期间】选了"读取存档 / 返回主菜单"之后菜单不收，改显示一行进度，等 GameFlow 把场景换完。
/// 到站后 GameFlow 直接解除暂停，本组件发现"暂停没了"就把菜单收起（不动鼠标——新场景自己管）。
///
/// 画在 CrtOverlay（32000）之前：扫描线要盖在菜单上，菜单才像是贴在显像管里。
/// </summary>
[DefaultExecutionOrder(31900)]
public class PauseMenu : MonoBehaviour
{
    private static PauseMenu instance;

    private enum Page { Root, Settings }
    private enum Confirm { None, Load, ReturnMenu }

    /// <summary>恢复游戏后这么久之内不受理暂停请求：指针锁和焦点要过一两帧才落定，不能把"还没锁上"当成"又被拿走"。</summary>
    private const float ResumeSettleSeconds = 0.6f;

    /// <summary>弹出菜单后这么久之内不受理 Esc：编辑器可能先解锁指针、隔一帧才把那个 Esc 送进来，不能把同一下按键当成"继续"。</summary>
    private const float OpenSettleSeconds = 0.3f;

    private bool open;
    private Page page;
    private Confirm confirm;
    private bool modalLastFrame;

    /// <summary>当前面板（根页 / 设置 / 确认）的键与换页时刻：换页时重播开机动效。</summary>
    private string viewKey = "";
    private float viewAt;

    private bool wasCursorLocked;
    private bool focusLost;
    private float settleUntil = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        if (instance != null) return;
        var go = new GameObject("PauseMenu");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PauseMenu>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    /// <summary>窗口失去焦点（编辑器里按 Esc、切窗口、Alt+Tab 都会走到这里）。记一笔，由 Update 决定要不要暂停。</summary>
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) focusLost = true;
    }

    private void Update()
    {
        // 整场景切换到站：GameFlow 解除了暂停，菜单跟着收起（鼠标交给新场景）
        if (open && !GamePause.Paused)
        {
            open = false;
            page = Page.Root;
            confirm = Confirm.None;
        }

        // 别的模态：回收商店 / 换班转阀 / 开局部署与残档阅读窗（后两者都走 PlayerInputGate）
        bool foreignModal = UiCursorGate.Active || UiCursorGate.ScrollCaptured || PlayerInputGate.Locked;
        bool esc = Input.GetKeyDown(KeyCode.Escape);
        bool settled = Time.unscaledTime >= settleUntil;
        // 主菜单里没有可暂停的东西；整场景切换排队期间也不响应（菜单正显示进度）
        bool canPause = !GameFlow.InMenu && !GameFlow.Switching && !foreignModal && !modalLastFrame;
        bool playing = PlayerRef.IsReady;

        if (open)
        {
            if (esc && settled) Back();
        }
        else if (canPause)
        {
            bool lockLost = settled && playing && wasCursorLocked && Cursor.lockState != CursorLockMode.Locked;
            if ((esc && settled) || lockLost || (focusLost && playing && settled)) Open();
        }

        wasCursorLocked = Cursor.lockState == CursorLockMode.Locked;
        modalLastFrame = foreignModal;
        focusLost = false;   // 用过就清；别的模态开着、或正在切换时失焦，不算到暂停头上
    }

    private void Open()
    {
        open = true;
        page = Page.Root;
        confirm = Confirm.None;
        viewKey = "";          // 每次打开都重播面板开机
        GamePause.Set(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        settleUntil = Time.unscaledTime + OpenSettleSeconds;
    }

    private void Close()
    {
        if (!open) return;
        open = false;
        page = Page.Root;
        confirm = Confirm.None;
        GamePause.Set(false);
        LockCursor();
        settleUntil = Time.unscaledTime + ResumeSettleSeconds;
    }

    private static void LockCursor()
    {
        if (!PlayerRef.IsReady) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>Esc / 取消：确认框 → 根页 → 设置页 → 根页 → 继续游戏。</summary>
    private void Back()
    {
        if (confirm != Confirm.None) confirm = Confirm.None;
        else if (page == Page.Settings) page = Page.Root;
        else Close();
    }

    private void OnGUI()
    {
        if (!open) return;

        // 换页（根页 / 设置 / 确认）时重播面板开机：压暗渐入 + 扫描线 + 按钮错峰滑入
        string key = page + "/" + confirm;
        if (key != viewKey)
        {
            viewKey = key;
            viewAt = Time.unscaledTime;
        }
        float raw = Mathf.Clamp01((Time.unscaledTime - viewAt) / 0.42f);
        float k = UiMotion.EaseOutCubic(raw);

        MenuUi.Dim(0.72f * k);

        if (page == Page.Settings)
        {
            var panel = MenuUi.Centered(470f, 404f);
            CrtTheme.LightPanel(panel, "设置");
            if (MenuUi.SettingsPage(panel)) page = Page.Root;
            Boot(panel, raw);
            return;
        }

        var box = MenuUi.Centered(430f, 434f);
        float x = box.x + CrtTheme.Px(22f);
        float w = box.width - CrtTheme.Px(44f);
        float y = box.y + CrtTheme.Px(48f);
        float step = CrtTheme.Px(MenuUi.RowH + MenuUi.RowGap);
        var ev = Event.current;

        if (GameFlow.Switching)
        {
            CrtTheme.LightPanel(box, "暂停");
            string where = GameFlow.SwitchTarget == GameFlow.MenuSceneName ? "主菜单" : "实验室";
            GUI.Label(new Rect(x, y + CrtTheme.Px(8f), w, CrtTheme.Px(20f)),
                "正在返回" + where + (CrtTheme.Blink() ? " _" : ""),
                CrtTheme.Style(11, CrtTheme.Done, false, false, TextAnchor.MiddleCenter));
            Boot(box, raw);
            return;
        }

        if (confirm != Confirm.None)
        {
            CrtTheme.LightPanel(box, "确认");
            bool toLoad = confirm == Confirm.Load;
            GUI.Label(new Rect(x, y + CrtTheme.Px(2f), w, CrtTheme.Px(92f)),
                toLoad
                    ? "读取档位 " + SaveSystem.Slot + " 会把你送回实验室，进度停在最后一次保存。\n"
                      + "随身带着但尚未收容的东西不会保留。"
                    : "返回主菜单将结束本局。\n"
                      + "离开前会自动保存（只含已收容的进度）。",
                CrtTheme.Style(12, CrtTheme.Ink, true, false, TextAnchor.UpperCenter));
            y += CrtTheme.Px(104f);
            float bw = (w - CrtTheme.Px(14f)) * 0.5f;
            string subMain = toLoad ? "档位 " + SaveSystem.Slot : "存档后离开";
            float pairW = Mathf.Max(MenuUi.FitWidth(toLoad ? "读取" : "返回主菜单", subMain, CrtTheme.Px(MenuUi.RowH), bw),
                MenuUi.FitWidth("取消", "留在层域", CrtTheme.Px(MenuUi.RowH), bw));
            if (MenuUi.Button(new Rect(x, y, bw, CrtTheme.Px(MenuUi.RowH)),
                    toLoad ? "读取" : "返回主菜单", subMain, true, pairW, k))
            {
                if (toLoad) GameFlow.LoadSavedGame();
                else GameFlow.GoToMenu();
                confirm = Confirm.None;
            }
            if (MenuUi.Button(new Rect(x + bw + CrtTheme.Px(14f), y, bw, CrtTheme.Px(MenuUi.RowH)),
                    "取消", "留在层域", true, pairW, k))
                confirm = Confirm.None;
            Boot(box, raw);
            return;
        }

        CrtTheme.LightPanel(box, "暂停");

        // 五行按钮合成一组：先算本组最宽行，再统一宽度——否则长短不一，看着像排歪了
        string subResume = "回到层域";
        string subSave = "写入档位 " + SaveSystem.Slot;
        string subLoad = SaveSystem.IsBound ? "上次保存 " + SaveSystem.SavedAtText(SaveSystem.Slot) : "尚未绑定档位";
        string subSettings = "声音 · 画面 · 操控";
        string subMenu = "结束本局";
        float groupW = Mathf.Max(
            Mathf.Max(MenuUi.FitWidth("继续", subResume, CrtTheme.Px(MenuUi.RowH), w),
                      MenuUi.FitWidth("保存进度", subSave, CrtTheme.Px(MenuUi.RowH), w)),
            Mathf.Max(MenuUi.FitWidth("读取存档", subLoad, CrtTheme.Px(MenuUi.RowH), w),
                      Mathf.Max(MenuUi.FitWidth("设置", subSettings, CrtTheme.Px(MenuUi.RowH), w),
                                MenuUi.FitWidth("返回主菜单", subMenu, CrtTheme.Px(MenuUi.RowH), w))));

        float since = Time.unscaledTime - viewAt;
        int row = 0;
        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "继续", subResume, true, groupW,
                UiMotion.Stagger(since, row++))) { Close(); return; }
        y += step;
        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "保存进度", subSave, true, groupW,
                UiMotion.Stagger(since, row++)))
            GameFlow.SetStatus(GameFlow.SaveNow()
                ? "已保存到档位 " + SaveSystem.Slot + " · " + SaveSystem.SavedAtText(SaveSystem.Slot)
                : "保存失败（详见控制台）");
        y += step;
        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "读取存档",
            subLoad, SaveSystem.IsBound, groupW, UiMotion.Stagger(since, row++))) confirm = Confirm.Load;
        y += step;
        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "设置", subSettings, true, groupW,
                UiMotion.Stagger(since, row++))) page = Page.Settings;
        y += step;
        if (MenuUi.Button(new Rect(x, y, w, CrtTheme.Px(MenuUi.RowH)), "返回主菜单", subMenu, true, groupW,
                UiMotion.Stagger(since, row++))) confirm = Confirm.ReturnMenu;

        // 底部状态行：刚做的操作的结果，或存档时间
        string status = GameFlow.Status;
        string line = !string.IsNullOrEmpty(status)
            ? "> " + status
            : (SaveSystem.IsBound && SaveSystem.GetSummary(SaveSystem.Slot).exists
                ? "档位 " + SaveSystem.Slot + " · 上次保存 " + SaveSystem.SavedAtText(SaveSystem.Slot) + " · ESC 返回游戏"
                : "尚未保存 · ESC 返回游戏");
        GUI.Label(new Rect(x, box.yMax - CrtTheme.Px(32f), w, CrtTheme.Px(18f)), line,
            CrtTheme.Style(10, CrtTheme.InkDim, false, false, TextAnchor.MiddleCenter));

        Boot(box, raw);

        // 吃掉落在面板外的左键：暂停时鼠标归菜单，这一下不能漏给游戏（否则恢复后会被当成"点左键重锁"）
        if (ev.type == EventType.MouseDown && ev.button == 0 && !box.Contains(ev.mousePosition)) ev.Use();
    }

    /// <summary>面板开机：内容淡入 + 扫描线与扫光各走一遍（播完零开销）。</summary>
    private static void Boot(Rect panel, float raw)
    {
        UiFx.Veil(panel, UiMotion.EaseOutCubic(raw));
        UiFx.PanelBoot(panel, raw);
    }
}
