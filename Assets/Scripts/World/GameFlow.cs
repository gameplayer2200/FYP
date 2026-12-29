using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏流程（World，运行时常驻）：主菜单 ⇄ 实验室之间的整场景切换，以及"回到实验室自动存档"。
///
/// 【为什么切换要分两步】
/// 世界装卸器随时可能有邻居世界在途（预载到一半、停在 0.9 等激活）。直接整场景替换会被它们卡住，
/// 所以先让装卸器把在途的排空（<see cref="WorldStreamer.DrainForSceneSwitch"/>），再替换场景；替换完成后清账并复位。
///
/// 【读档 / 新游戏】
/// 两者都先整场景重装实验室（玩家与 HUD 都住在起始世界，异世界随之全部卸掉），区别在装载完成后：
/// 新游戏清回开局；读档还原存档后，由本类的落位器按快照把玩家送回保存时所在的世界与落点
/// （<see cref="SaveSystem.TakePlacement"/> + <see cref="WorldStreamer.BeginRestore"/>），
/// 世界内部状态仍按新的一局重置（见 <see cref="SaveSystem"/>）。
///
/// 【自动存档】回到实验室、退出游戏、离开前各存一次；游玩期间每 30 秒也存一次（实时落盘当前世界与位置）。
/// 只在本局的起始世界确实是实验室时才自动存——从异世界直接 Play 做测试时起始世界是那个异世界，
/// 那种会话不该动正式存档。
/// </summary>
[DefaultExecutionOrder(32990)]
public class GameFlow : MonoBehaviour
{
    public const string MenuSceneName = "MainMenu";
    public const string HomeSceneName = "SpecimenLab";

    /// <summary>排空等待的上限。超时就直接替换场景——宁可冒一次险，也不能把玩家永远留在"切换中"。</summary>
    private const float SwitchTimeoutSeconds = 6f;

    /// <summary>游玩期间实时自动存档的间隔（秒）。</summary>
    private const float AutoSaveInterval = 30f;

    /// <summary>读档落位等待目标世界就绪的上限（秒）；超时退回实验室出生点。</summary>
    private const float RestoreTimeoutSeconds = 20f;

    /// <summary>从主菜单进入时等预载好的实验室激活的上限（秒）。</summary>
    private const float MenuEntryTimeoutSeconds = 15f;

    /// <summary>主菜单开机遮蔽：至少让预载尽量走完再揭示菜单；异常时兜底超时，不能永远黑屏。</summary>
    private const float MenuBootTimeoutSeconds = 30f;

    /// <summary>主菜单开机遮蔽完成后，从全黑平滑亮到主菜单的时长（秒）。</summary>
    private const float MenuBootRevealSeconds = 0.8f;

    /// <summary>从主菜单直进已预激活世界时，纯黑幕渐亮到游戏画面的时长（秒）。
    /// 与原 StartupDeployment 的 RevealSeconds 一致：进游戏不再有加载动画，但保留"黑屏慢慢变正常"。</summary>
    private const float GameEntryRevealSeconds = 2.2f;

    private enum AfterLoad { None, ApplySave, NewGame, RestartAtLab }

    private static GameFlow instance;

    private string targetScene;          // 排空后要切到的场景；空 = 没有切换在排队
    private float switchRequestedAt;
    private bool menuEntry;              // 从主菜单以预载方式进入实验室（不整场景替换）
    private float menuEntryAt;
    private bool menuBootActive;         // 主菜单启动遮蔽中：四世界预载藏在开机动画后
    private float menuBootAt;
    private bool menuBootDone;           // 当前这次主菜单会话已揭幕（不重复播开机）
    private bool menuWorldsActivating;   // 开机遮蔽第二阶段：四世界已预载到 0.9，正在遮蔽下激活
    private bool menuWorldsPrimed;       // 四世界都已在开机遮蔽下激活完成：点开始直接进游戏、无加载动画
    private bool playerParkedForMenu;    // 玩家节点在揭示主菜单前被暂存停用，进入游戏时恢复
    private bool skipNextDeployment;     // 本轮从主菜单进入已预激活，不再启动 StartupDeployment
    private readonly HashSet<string> menuBootTargets = new HashSet<string>();
    private Camera parkedMenuCamera;      // 主菜单揭示时暂存的主菜单相机（遮掉背后的已激活世界）
    private CameraClearFlags parkedCamFlags;
    private int parkedCamMask;
    private Color parkedCamBg;
    private GameObject parkedInventoryCanvas;  // 主菜单揭示时暂存停用的实验室 UGUI Canvas
    private AfterLoad afterLoad;         // 新场景装载完成后要做的事（由 sceneLoaded 消费）
    private static SaveSystem.Snapshot placement;  // 读档快照，等目标世界就绪后落位
    private float restoreRequestedAt;
    private float lastAutoSaveAt;
    private bool autoSaveTimerValid;
    private float noAutoSaveUntil;       // 刚读档时别把实验室出生点反写回存档
    private bool wasInHome;
    private string status;
    private float statusUntil = -1f;

    /// <summary>读档落位尚未完成（开局部署应等落位结束再亮画面）。</summary>
    public static bool RestorePending { get { return placement != null; } }

    /// <summary>此刻是否在主菜单场景。</summary>
    public static bool InMenu
    {
        get { var s = SceneManager.GetActiveScene(); return s.IsValid() && s.name == MenuSceneName; }
    }

    /// <summary>是否有整场景切换在排队 / 排空。</summary>
    public static bool Switching { get { return instance != null && !string.IsNullOrEmpty(instance.targetScene); } }

    /// <summary>主菜单是否正在开机遮蔽动画里预载世界；为 true 时 MainMenu 不绘制、不响应。</summary>
    public static bool MenuBooting { get { return instance != null && instance.menuBootActive; } }

    /// <summary>正在切去的场景名；没有切换为空。</summary>
    public static string SwitchTarget { get { return Switching ? instance.targetScene : null; } }

    /// <summary>一行结果文字（"已保存"之类），给菜单显示；过期返回空串。</summary>
    public static string Status
    {
        get
        {
            if (instance == null || string.IsNullOrEmpty(instance.status)) return string.Empty;
            return Time.unscaledTime < instance.statusUntil ? instance.status : string.Empty;
        }
    }

    public static void SetStatus(string text, float seconds = 3f)
    {
        if (instance == null) return;
        instance.status = text;
        instance.statusUntil = Time.unscaledTime + seconds;
    }

    /// <summary>新游戏：绑到这个档位、清回开局并回到实验室。该档位原有存档由调用方先确认——下次保存就会覆盖它。</summary>
    public static void StartNewGame(int slot)
    {
        SaveSystem.Bind(slot);
        if (InMenu) BeginFromMenu(AfterLoad.NewGame);
        else Queue(HomeSceneName, AfterLoad.NewGame);
    }

    /// <summary>读档：绑到指定档位、读入后还原存档并落位到保存时的世界与位置。</summary>
    public static bool LoadSavedGame(int slot)
    {
        if (!SaveSystem.Read(slot))
        {
            SetStatus("NO SAVE IN SLOT " + slot);
            return false;
        }
        SaveSystem.Bind(slot);
        if (InMenu) BeginFromMenu(AfterLoad.ApplySave);
        else Queue(HomeSceneName, AfterLoad.ApplySave);
        return true;
    }

    /// <summary>重读本局当前绑定的档位（暂停菜单的「读取存档」）。</summary>
    public static bool LoadSavedGame()
    {
        if (!SaveSystem.IsBound) return false;
        return LoadSavedGame(SaveSystem.Slot);
    }

    /// <summary>
    /// 手动存一次。没绑定档位（编辑器直接 Play 的调试会话）时落到档位 1 并从此绑定它——
    /// 手动保存是玩家的明确动作，不该因为"这一局没有档位"而什么都不做。
    /// </summary>
    public static bool SaveNow()
    {
        if (!SaveSystem.IsBound) SaveSystem.Bind(1);
        return SaveSystem.Write();
    }

    /// <summary>返回主菜单。离开前自动存一次档（在主菜单里调用则无事发生）。</summary>
    public static void GoToMenu()
    {
        if (InMenu) return;
        if (CanAutoSave) SaveSystem.Write();
        Queue(MenuSceneName, AfterLoad.None);
    }

    /// <summary>本局的起始世界是实验室——只有这种会话才会动正式存档。</summary>
    private static bool CanAutoSave
    {
        get { return !InMenu && WorldPresence.Home == HomeSceneName; }
    }

    private static void Queue(string scene, AfterLoad after)
    {
        if (instance == null || Switching) return;
        AbortRestore();
        instance.targetScene = scene;
        instance.afterLoad = after;
        instance.switchRequestedAt = Time.unscaledTime;
        WorldStreamer.BeginSceneSwitch();
    }

    /// <summary>
    /// 从主菜单进入实验室：不走整场景替换，而是放行主菜单期间已后台预载好的实验室场景
    /// （见 WorldStreamer.TickMenuPreload），随后把它设为活动场景并异步卸下主菜单。
    /// 这样装卸器账上停驻的 Factory / Metro / Flooded_Grounds 原样保留，开局部署只需付激活成本。
    /// 立即启动开局部署黑幕：实验室激活那一下的卡顿与旧场景卸载都被盖住。
    /// </summary>
    private static void BeginFromMenu(AfterLoad after)
    {
        if (instance == null || Switching || instance.menuEntry) return;
        AbortRestore();
        instance.menuEntry = true;
        instance.afterLoad = after;
        instance.menuEntryAt = Time.unscaledTime;
        // 开机遮蔽期间四世界已全部激活：直接进游戏，不再播第二段开局加载动画。
        if (instance.menuWorldsPrimed) instance.skipNextDeployment = true;
        else StartupDeployment.Run();
    }

    private static void AbortRestore()
    {
        placement = null;
        WorldStreamer.EndRestore();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        if (instance != null) return;
        var go = new GameObject("GameFlow");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameFlow>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        placement = null;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        CollapsePenalty.OnCollapseRestart += HandleCollapseRestart;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        CollapsePenalty.OnCollapseRestart -= HandleCollapseRestart;
    }

    /// <summary>
    /// 瘫倒兜底：正常从实验室出发时 BatterySystem 会经 restartAnchor 直接送回实验室门口；
    /// 如果从世界场景直接 Play（身上没有实验室锚点、实验室也没装载），就整场景切回实验室重启。
    /// 水淹区保留自己的本地重生点。
    /// </summary>
    private void HandleCollapseRestart(bool returnedHome, Vector3 dropPoint)
    {
        if (returnedHome || InMenu || Switching) return;
        var active = SceneManager.GetActiveScene();
        if (!active.IsValid() || active.name == HomeSceneName) return;
        if (active.name == "Flooded_Grounds") return;
        Queue(HomeSceneName, AfterLoad.RestartAtLab);
    }

    private void Update()
    {
        // 玩家引用在场景切换后会换人：每帧对一次视野（有差才真的写相机）
        GameSettings.ApplyFov();

        TickPlacementRestore();

        if (menuEntry)
        {
            TickMenuEntry();
            return;
        }

        if (InMenu && string.IsNullOrEmpty(targetScene))
        {
            if (!menuBootDone)
            {
                // 世界预载很重（主线程反序列化尖峰 0.4~1.9s/世界），绝不放在可交互主菜单里：
                // 先盖开机遮蔽动画，在遮蔽下预载完四世界，再揭示并重播主菜单入场。
                if (!menuBootActive) BeginMenuBoot();
                TickMenuBoot();
                return;
            }
        }

        if (!string.IsNullOrEmpty(targetScene))
        {
            bool drained = WorldStreamer.DrainForSceneSwitch();
            if (!drained && Time.unscaledTime - switchRequestedAt <= SwitchTimeoutSeconds) return;

            if (!drained)
            {
                Debug.LogWarning("[GameFlow] 世界装卸排空超时（" + SwitchTimeoutSeconds + "s），强制切换到 " + targetScene);
                WorldStreamer.ForceReleaseParkedOps();
            }
            string next = targetScene;
            targetScene = null;
            // afterLoad 留给 OnSceneLoaded 消费。整场景替换会卸掉除常驻对象之外的一切，异世界随之清空。
            SceneManager.LoadScene(next, LoadSceneMode.Single);
            return;
        }

        // 游玩期间实时自动存档（当前世界与落点），并累计游玩时长
        TickAutoSave();

        // 回到实验室自动存档（上升沿：从"不在实验室"变成"在实验室"）
        bool inHome = CanAutoSave && WorldPresence.InHome && !RestorePending
                      && Time.unscaledTime >= noAutoSaveUntil;
        if (inHome && !wasInHome) SaveSystem.Write();
        wasInHome = inHome;
    }

    /// <summary>
    /// 主菜单开机遮蔽开始：全屏黑幕 + 光学环扫描动画（复用 ThresholdLoadScreen 的部署模式），
    /// 进程内不再绘制 MainMenu，也不接输入。
    /// </summary>
    private void BeginMenuBoot()
    {
        menuBootActive = true;
        menuBootAt = Time.unscaledTime;
        menuWorldsActivating = false;
        menuWorldsPrimed = false;
        menuBootTargets.Clear();
        ThresholdLoadScreen.ShowDeployment();
        ThresholdLoadScreen.SetDeploymentProgress(0f);
    }

    /// <summary>
    /// 开机遮蔽下逐帧推进：先四世界预载到 0.9（进度 0~0.72），再在遮蔽下把它们逐个激活（0.72~1）。
    /// 全部就绪后暂存玩家节点并冻结世界，只揭示主菜单。这样点击开始时无需任何加载画面。
    /// </summary>
    private void TickMenuBoot()
    {
        bool timedOut = Time.unscaledTime - menuBootAt > MenuBootTimeoutSeconds;

        if (!menuWorldsActivating)
        {
            WorldStreamer.TickMenuPreload();
            float loadProgress = WorldStreamer.MenuPreloadProgress;
            ThresholdLoadScreen.SetDeploymentProgress(loadProgress * 0.72f);
            if (!WorldStreamer.MenuPreloadComplete && !timedOut) return;

            if (WorldStreamer.MenuPreloadComplete)
            {
                menuWorldsActivating = true;
                menuBootTargets.Clear();
            }
            else
            {
                Debug.LogWarning("[GameFlow] 主菜单开机预载超时（" + MenuBootTimeoutSeconds + "s，进度 "
                                 + (loadProgress * 100f).ToString("F0") + "%），先揭示主菜单。");
                FinishMenuBoot(loadProgress, false);
                return;
            }
        }

        // ── 遮蔽下激活阶段 ──
        if (!WorldStreamer.IsWorldReady(HomeSceneName))
            WorldStreamer.TryActivateMenuHome(HomeSceneName);
        if (!PlayerRef.IsReady)
        {
            ThresholdLoadScreen.SetDeploymentProgress(0.72f);
            if (timedOut)
            {
                Debug.LogWarning("[GameFlow] 主菜单开机激活超时（实验室未激活），先揭示主菜单。");
                FinishMenuBoot(0.72f, false);
            }
            return;
        }

        // 先 Tick 一帧：实验室激活后的首次 Tick 会登记起始世界并把链式世界写进 ResidentWorlds。
        WorldStreamer.Tick();
        menuBootTargets.Clear();
        menuBootTargets.Add(HomeSceneName);
        foreach (string w in WorldStreamer.PreloadWindow) menuBootTargets.Add(w);
        foreach (string w in WorldStreamer.ResidentWorlds) menuBootTargets.Add(w);
        if (!string.IsNullOrEmpty(WorldStreamer.RestoreWorld)) menuBootTargets.Add(WorldStreamer.RestoreWorld);

        int total = 0, ready = 0;
        foreach (string w in menuBootTargets)
        {
            total++;
            if (WorldStreamer.IsWorldReady(w)) { ready++; continue; }
            WorldStreamer.RequestActivation(w);
        }
        WorldStreamer.Tick();   // 原 PortalWindow.Update 也会 Tick；这里显式推进一帧，加速遮蔽下激活
        ready = 0;
        foreach (string w in menuBootTargets) if (WorldStreamer.IsWorldReady(w)) ready++;
        float activateFrac = total > 0 ? (float)ready / total : 1f;
        float progress = 0.72f + 0.28f * activateFrac;
        ThresholdLoadScreen.SetDeploymentProgress(progress * 0.99f);
        if (ready >= total)
        {
            PrimeWorldsForMenu();
            FinishMenuBoot(1f, true);
            return;
        }
        if (timedOut)
        {
            Debug.LogWarning("[GameFlow] 主菜单开机激活超时（" + ready + "/" + total + " 就绪），先揭示主菜单。");
            FinishMenuBoot(progress, false);
        }
    }

    /// <summary>四世界已在遮蔽下激活完成：把玩家节点暂存停用、冻结世界，避免 HUD/相机/输入干扰主菜单。</summary>
    private void PrimeWorldsForMenu()
    {
        menuWorldsPrimed = true;
        var root = PlayerRef.Root;
        if (root != null && root.gameObject.activeSelf)
        {
            root.gameObject.SetActive(false);
            playerParkedForMenu = true;
        }
        // 已激活的实验室/异世界对象会被主菜单相机看见（相机渲染所有已加载场景），
        // 而主菜单 IMGUI 底衬不是全不透明。暂存主相机为纯黑、不渲染任何层；进游戏时恢复。
        // ⚠️ 主菜单相机叫 "Main Camera" 但 tag 是 Untagged，Camera.main 会返回 null；按所属场景找。
        Camera menuCam = null;
        var allCams = Resources.FindObjectsOfTypeAll<Camera>();
        for (int i = 0; i < allCams.Length; i++)
        {
            var c = allCams[i];
            if (c != null && c.enabled && c.gameObject.activeInHierarchy
                && c.gameObject.scene.name == MenuSceneName) { menuCam = c; break; }
        }
        if (menuCam != null && parkedMenuCamera == null)
        {
            parkedMenuCamera = menuCam;
            parkedCamFlags = menuCam.clearFlags;
            parkedCamMask = menuCam.cullingMask;
            parkedCamBg = menuCam.backgroundColor;
            menuCam.clearFlags = CameraClearFlags.SolidColor;
            menuCam.backgroundColor = Color.black;
            menuCam.cullingMask = 0;
        }
        // 实验室的 UGUI 物品栏（ScreenSpaceOverlay）不受暂停/玩家停用影响，单独暂存隐藏。
        if (parkedInventoryCanvas == null)
        {
            var canvases = Resources.FindObjectsOfTypeAll<Canvas>();
            for (int i = 0; i < canvases.Length; i++)
            {
                var c = canvases[i];
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                if (c.rootCanvas != c || c.gameObject.scene.name != HomeSceneName) continue;
                parkedInventoryCanvas = c.gameObject;
                parkedInventoryCanvas.SetActive(false);
                break;
            }
        }
        GamePause.Set(true);              // RobotVisor / Crosshair 等 pause 感知层收起，世界时间冻结
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>进入游戏前恢复 PrimeWorldsForMenu 暂存隐藏的主菜单相机设置与实验室 Canvas。</summary>
    private void RestoreMenuParkedVisuals()
    {
        if (parkedMenuCamera != null)
        {
            parkedMenuCamera.clearFlags = parkedCamFlags;
            parkedMenuCamera.backgroundColor = parkedCamBg;
            parkedMenuCamera.cullingMask = parkedCamMask;
            parkedMenuCamera = null;
        }
        if (parkedInventoryCanvas != null)
        {
            parkedInventoryCanvas.SetActive(true);
            parkedInventoryCanvas = null;
        }
    }

    private void FinishMenuBoot(float progress, bool allWorldsReady)
    {
        ThresholdLoadScreen.SetDeploymentProgress(1f);
        ThresholdLoadScreen.Reveal(MenuBootRevealSeconds);
        menuBootActive = false;
        menuBootDone = true;
        var menu = FindObjectOfType<MainMenu>();
        if (menu != null) menu.ReplayIntro();
        Debug.Log("[GameFlow] 主菜单开机遮蔽完成：进度 " + (progress * 100f).ToString("F0")
                  + "%，四世界已激活=" + allWorldsReady + "，用时 "
                  + (Time.unscaledTime - menuBootAt).ToString("F1") + "s");
    }

    /// <summary>
    /// 从主菜单进入实验室的逐帧推进：等预载好的实验室被放行并激活 → 设为活动场景、异步卸下主菜单 →
    /// 只做会话状态复位与 afterLoad 收尾。这里**不调 WorldStreamer.ResetSession**：
    /// 装卸器账上停驻的 Factory / Metro / Flooded_Grounds 要原样留给 TickInner 继续预热 / 激活。
    /// </summary>
    private void TickMenuEntry()
    {
        if (!WorldStreamer.IsWorldReady(HomeSceneName))
        {
            WorldStreamer.TickMenuPreload(true);            // 只轮询进度，不发起新装载
            WorldStreamer.TryActivateMenuHome(HomeSceneName);
            if (Time.unscaledTime - menuEntryAt > MenuEntryTimeoutSeconds)
            {
                Debug.LogError("[GameFlow] 从主菜单进入实验室超时（实验室未能在 " + MenuEntryTimeoutSeconds
                               + "s 内激活），放弃本次进入。");
                menuEntry = false;
                afterLoad = AfterLoad.None;
                var waiting = FindObjectOfType<StartupDeployment>();
                if (waiting != null) Destroy(waiting.gameObject);
                ThresholdLoadScreen.Hide();
                PlayerInputGate.Set(false);
            }
            return;
        }
        if (!PlayerRef.IsReady) return;

        Scene homeScene = SceneManager.GetSceneByName(HomeSceneName);
        if (!homeScene.IsValid() || !homeScene.isLoaded) return;

        Scene menuScene = SceneManager.GetSceneByName(MenuSceneName);
        if (SceneManager.GetActiveScene().name == MenuSceneName) SceneManager.SetActiveScene(homeScene);
        // Unity 的异步场景操作排队：只要还有停在 0.9 的预载 op（此刻 Flooded_Grounds 可能还没轮到激活），
        // UnloadSceneAsync 就会挂起。所以先把主菜单根物体（含其相机）停用，画面与 OnGUI 立刻消失；
        // 卸载 op 留在队列里，等开机部署把最后一个世界激活完就自然完成（随后 MainMenu 被卸净）。
        if (menuScene.IsValid() && menuScene.isLoaded)
        {
            var roots = menuScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                if (roots[i] != null) roots[i].SetActive(false);
            SceneManager.UnloadSceneAsync(menuScene);
        }

        menuEntry = false;
        EnterHomeSession();
    }

    /// <summary>
    /// 实验室已成为活动场景后的公共收尾：复位会话状态，按 afterLoad 还原存档 / 清回开局，然后启动开局部署。
    /// 调用方负责场景层面的准备（Single 装载后由 OnSceneLoaded；主菜单预载路径由 TickMenuEntry）。
    /// 不碰 WorldStreamer 的预载账目。
    /// </summary>
    private void EnterHomeSession()
    {
        if (playerParkedForMenu)
        {
            playerParkedForMenu = false;
            var parked = PlayerRef.Root;
            if (parked != null && !parked.gameObject.activeSelf) parked.gameObject.SetActive(true);
        }
        RestoreMenuParkedVisuals();
        GamePause.Set(false);
        WorldLightIsolation.ResetSession();   // 新场景的灯要重新收敛，否则实验室灯照进工厂夜层
        ResetSessionStatics();

        if (afterLoad == AfterLoad.ApplySave)
        {
            SaveSystem.Apply();
            GearComponents.Sync();     // 读档只还原持有状态，道具组件要在这里补挂
            placement = SaveSystem.TakePlacement();
            noAutoSaveUntil = Time.unscaledTime + 2f;
            autoSaveTimerValid = false;
            // 实验室也要恢复落点，避免回到出生点后又被回家自动存档覆盖。
            // 旧档缺少世界名时按实验室处理。没有位置的快照保留默认出生点。
            if (placement != null && placement.hasPosition)
            {
                if (string.IsNullOrEmpty(placement.world)) placement.world = HomeSceneName;
                restoreRequestedAt = Time.unscaledTime;
                WorldStreamer.BeginRestore(placement.world);
                Debug.Log("[GameFlow] 读档落位等待世界：" + placement.world + " @ ("
                          + placement.x.ToString("F1") + ", " + placement.y.ToString("F1")
                          + ", " + placement.z.ToString("F1") + ")");
            }
            else
            {
                placement = null;
                WorldStreamer.EndRestore();
            }
            SetStatus("已读取存档 " + SaveSystem.Slot + " · " + SaveSystem.SavedAtText(SaveSystem.Slot), 4f);
        }
        else if (afterLoad == AfterLoad.NewGame)
        {
            SaveSystem.ResetAll();
            GearComponents.Sync();
            SetStatus("新的一局", 3f);
        }
        else if (afterLoad == AfterLoad.RestartAtLab)
        {
            GearComponents.Sync();
            SetStatus("在实验室重新启动", 3f);
        }
        afterLoad = AfterLoad.None;
        if (skipNextDeployment)
        {
            skipNextDeployment = false;
            menuWorldsPrimed = false;
            Debug.Log("[GameFlow] 从主菜单直接进入已预激活的世界（无加载动画）");
            // 只补回黑幕渐亮（ThresholdLoadScreen 的 Reveal 分支只画纯黑 alpha 渐退，不画光学环/进度条）。
            ThresholdLoadScreen.Reveal(GameEntryRevealSeconds);
        }
        else
        {
            StartupDeployment.Run();   // 旧路径 / 超时兜底：主菜单预载路径中已在点击时启动，这里重复调用会直接返回
        }
        wasInHome = false;
    }

    /// <summary>
    /// 读档落位：实验室整场景装载完毕、存档还原后，把玩家送回快照记录的世界与位置。
    /// 目标世界由装卸器按需激活；开局部署的黑幕会一直盖着直到落位完成（见 StartupDeployment）。
    /// </summary>
    private void TickPlacementRestore()
    {
        var snap = placement;
        if (snap == null || !PlayerRef.IsReady) return;

        string world = snap.world;
        if (WorldStreamer.RestoreBlocked)
        {
            Debug.LogWarning("[GameFlow] 读档目标世界不可用：" + world + "，退回实验室出生点");
            FailRestore();
            return;
        }
        if (!WorldStreamer.IsWorldReady(world))
        {
            WorldStreamer.RequestActivation(world);
            if (Time.unscaledTime - restoreRequestedAt > RestoreTimeoutSeconds)
            {
                Debug.LogWarning("[GameFlow] 读档目标世界就绪超时：" + world + "，退回实验室出生点");
                FailRestore();
            }
            return;
        }

        Vector3 pos = new Vector3(snap.x, snap.y, snap.z);
        Quaternion rot = Quaternion.Euler(0f, snap.yaw, 0f);
        PlayerRef.Teleport(pos, rot);
        var pm = PlayerRef.Root.GetComponent<PlayerMovement>();
        if (pm != null) pm.SetLook(snap.yaw, snap.pitch);

        WorldStreamer.NotifyCrossed(world);         // 世界快照 / HUD / 音频随人切过去
        WorldStreamer.ResetAllCrossBaselines();     // 别让落位被门误判成"刚跨过门"
        WorldStreamer.EndRestore();
        placement = null;
        autoSaveTimerValid = false;
        Debug.Log("[GameFlow] 读档落位完成：" + world + " @ " + pos.ToString("F1")
                  + " yaw=" + snap.yaw.ToString("F1") + " pitch=" + snap.pitch.ToString("F1"));
    }

    private void FailRestore()
    {
        AbortRestore();
        noAutoSaveUntil = Time.unscaledTime + 2f;   // 别把退回实验室的出生点反写回存档
        autoSaveTimerValid = false;
    }

    private void TickAutoSave()
    {
        bool playable = CanAutoSave && SaveSystem.IsBound && !GamePause.Paused && !Switching
                        && !RestorePending && !PlayerInputGate.Locked && PlayerRef.IsReady
                        && Time.unscaledTime >= noAutoSaveUntil;
        if (!playable)
        {
            autoSaveTimerValid = false;
            return;
        }
        SaveSystem.PlayedSeconds += Time.unscaledDeltaTime;
        if (!autoSaveTimerValid)
        {
            autoSaveTimerValid = true;
            lastAutoSaveAt = Time.unscaledTime;
            return;
        }
        if (Time.unscaledTime - lastAutoSaveAt >= AutoSaveInterval)
        {
            SaveSystem.Write();
            lastAutoSaveAt = Time.unscaledTime;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;      // 逐世界装卸走 Additive，不归这里管

        GamePause.Set(false);
        WorldStreamer.ResetSession();         // 整场景替换才清装卸账目；主菜单预载进入不走这里
        if (scene.name == HomeSceneName)
        {
            EnterHomeSession();
            return;
        }

        WorldLightIsolation.ResetSession();
        ResetSessionStatics();
        afterLoad = AfterLoad.None;
        // 主菜单里没有玩家。把世界快照拨回"在实验室"，张力导演这类常驻系统才会安静下来。
        WorldPresence.SetCurrent(WorldPresence.Home);
        wasInHome = false;
        menuBootActive = false;
        menuBootDone = false;      // 每次从游戏回到主菜单都重新走"开机遮蔽下预载"
        menuWorldsActivating = false;
        menuWorldsPrimed = false;
        playerParkedForMenu = false;
        skipNextDeployment = false;
    }

    /// <summary>整局重来时清掉不随场景销毁的进度状态（异世界的状态不存档，见 SaveSystem）。</summary>
    private static void ResetSessionStatics()
    {
        placement = null;
        FloodedLoopState.ResetAll();     // 水淹区闭环：进门锁死 → 保险箱 → 钥匙，整局重来
        ExtractionClock.Reset();         // 撤离窗口：回实验室即复位
        TensionMeter.Reset();
        GlitchState.Clear();             // 用 Clear 不用 Reset：Reset 会把订阅方一并清掉
        EmfStorm.Set(false);
    }

    private void OnApplicationQuit()
    {
        if (Switching || !CanAutoSave) return;
        SaveSystem.Write();
    }
}
