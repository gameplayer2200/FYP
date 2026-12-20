using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏流程（World，运行时常驻）：主菜单 ⇄ 实验室之间的整场景切换，以及"回到实验室自动存档"。
///
/// 【为什么切换要分两步】
/// 世界装卸器随时可能有邻居世界在途（预载到一半、停在 0.9 等激活）。直接整场景替换会被它们卡住，
/// 所以先让装卸器把在途的排空（<see cref="WorldStreamer.DrainForSceneSwitch"/>），再替换场景；替换完成后清账并复位。
///
/// 【读档 / 新游戏为什么都是"回到实验室"】
/// 见 <see cref="SaveSystem"/>：存档只存已落袋的进度，异世界状态一概不存。所以两种操作都是把实验室整场景
/// 重新装载一遍（异世界随之全部卸掉），区别只在装载完成后"还原存档"还是"清回开局"。
///
/// 【自动存档】回到实验室的那一刻存一次、退出游戏时存一次。只在本局的起始世界确实是实验室时才自动存——
/// 从异世界直接 Play 做测试时起始世界是那个异世界，那种会话不该动正式存档。
/// </summary>
[DefaultExecutionOrder(32990)]
public class GameFlow : MonoBehaviour
{
    public const string MenuSceneName = "MainMenu";
    public const string HomeSceneName = "SpecimenLab";

    /// <summary>排空等待的上限。超时就直接替换场景——宁可冒一次险，也不能把玩家永远留在"切换中"。</summary>
    private const float SwitchTimeoutSeconds = 6f;

    private enum AfterLoad { None, ApplySave, NewGame, RestartAtLab }

    private static GameFlow instance;

    private string targetScene;          // 排空后要切到的场景；空 = 没有切换在排队
    private float switchRequestedAt;
    private AfterLoad afterLoad;         // 新场景装载完成后要做的事（由 sceneLoaded 消费）
    private bool wasInHome;
    private string status;
    private float statusUntil = -1f;

    /// <summary>此刻是否在主菜单场景。</summary>
    public static bool InMenu
    {
        get { var s = SceneManager.GetActiveScene(); return s.IsValid() && s.name == MenuSceneName; }
    }

    /// <summary>是否有整场景切换在排队 / 排空。</summary>
    public static bool Switching { get { return instance != null && !string.IsNullOrEmpty(instance.targetScene); } }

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
        Queue(HomeSceneName, AfterLoad.NewGame);
    }

    /// <summary>读档：绑到指定档位、读入并回到实验室还原。该档位没有存档时给一句提示并返回 false。</summary>
    public static bool LoadSavedGame(int slot)
    {
        if (!SaveSystem.Read(slot))
        {
            SetStatus("档位 " + slot + " 没有可读取的存档");
            return false;
        }
        SaveSystem.Bind(slot);
        Queue(HomeSceneName, AfterLoad.ApplySave);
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
        instance.targetScene = scene;
        instance.afterLoad = after;
        instance.switchRequestedAt = Time.unscaledTime;
        WorldStreamer.BeginSceneSwitch();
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

        // 回到实验室自动存档（上升沿：从"不在实验室"变成"在实验室"）
        bool inHome = CanAutoSave && WorldPresence.InHome;
        if (inHome && !wasInHome) SaveSystem.Write();
        wasInHome = inHome;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;      // 逐世界装卸走 Additive，不归这里管

        GamePause.Set(false);
        WorldStreamer.ResetSession();
        ResetSessionStatics();

        if (scene.name == HomeSceneName)
        {
            if (afterLoad == AfterLoad.ApplySave)
            {
                SaveSystem.Apply();
                GearComponents.Sync();     // 读档只还原持有状态，道具组件要在这里补挂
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
            StartupDeployment.Run();       // 从主菜单进来没有"进 Play"那一步，开局部署由这里补上
        }
        else
        {
            afterLoad = AfterLoad.None;
            // 主菜单里没有玩家。把世界快照拨回"在实验室"，张力导演这类常驻系统才会安静下来。
            WorldPresence.SetCurrent(WorldPresence.Home);
        }
        wasInHome = false;
    }

    /// <summary>整局重来时清掉不随场景销毁的进度状态（异世界的状态不存档，见 SaveSystem）。</summary>
    private static void ResetSessionStatics()
    {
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
