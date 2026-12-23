using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Metro 站厅西侧安全岛上的双游戏终端街机（World）：
///   · 停电时提示“游戏机没电”，复电后按 E 进入「METRO-OS」终端选单；
///   · 内置两款 96×64 终端风 CRT 游戏：
///       1. 《轨道贪吃蛇 (LINE SNAKE)》：22×12 棋盘，WASD / 方向键转向，R 重开，80 分吐代币，120 分破「夜班」纪录抽屏；
///       2. 《轨箱调度 (BOX SHIFT)》：5 关经典推箱子，WASD 推箱、Z 撤销、R 重置、死角警示，过第 3 关吐代币，全 5 关通关额外应急补电 +30；
///   · 性能优化：按需脏标记重绘（倒计时仅变字时重绘、闪烁按固定 0.22s 节拍）+ 预缓存 8-bit 方波音效池（零 GC 抖动）；
///   · 游玩期间复用 <see cref="PlayerInputGate"/> 冻结移动，随时按 E 退出并解锁（离屏 3.5m / 组件下线自动解锁）。
///   · 游玩时视野经 <see cref="GameSettings.FovScale"/> 收窄到屏幕上（不挪相机），退出平滑还原到玩家设置的视野。
///   · 重访重武装（P1-5）：进站（<see cref="MetroBlackout.OnVisitBegin"/>）复位「本次代币已兑」，+30 补电仍按会话一次。
/// </summary>
[DisallowMultipleComponent]
public class MetroArcadeSnake : MonoBehaviour, IInteractable
{
    private enum State { Idle, Menu, Countdown, Playing, Result, Sokoban, SokobanComplete }

    [Header("引用")]
    [SerializeField] private Renderer screenRenderer;
    [Tooltip("吐币口：代币从这里弹出来")]
    [SerializeField] private Transform coinTray;
    [Tooltip("游戏代币预制件（ScrapPickup）")]
    [SerializeField] private GameObject rewardPrefab;
    [SerializeField] private AudioSource sfx;
    [SerializeField] private InteractionLabel label;
    [Tooltip("屏幕待机材质（含静态屏保图）。运行时显式赋回一次，防止镜像")]
    [SerializeField] private Material idleMaterial;

    [Header("贪吃蛇规则")]
    [SerializeField] private int gridW = 22;
    [SerializeField] private int gridH = 12;
    [SerializeField] private float startSpeed = 5f;
    [SerializeField] private float maxSpeed = 10f;
    [SerializeField] private int foodPerSpeedUp = 4;
    [SerializeField] private int scorePerFood = 10;
    [Tooltip("贪吃蛇多少分换一枚代币")]
    [SerializeField] private int rewardScore = 80;
    [Tooltip("「夜班」留下的最高分")]
    [SerializeField] private int hiScore = 120;
    [SerializeField] private bool requirePower = true;
    [SerializeField] private KeyCode exitKey = KeyCode.E;
    [SerializeField] private KeyCode keyUp = KeyCode.W;
    [SerializeField] private KeyCode keyDown = KeyCode.S;
    [SerializeField] private KeyCode keyLeft = KeyCode.A;
    [SerializeField] private KeyCode keyRight = KeyCode.D;
    [SerializeField] private float resultHoldSeconds = 6f;

    [Header("文案")]
    [SerializeField] private string idleLabel = "按 E 启动街机终端（贪吃蛇 / 推箱子 · 可兑游戏代币）";
    [SerializeField] private string idleLabelRewarded = "按 E 启动街机终端（本次代币已兑完）";
    [SerializeField] private string idleLabelNoPower = "游戏机没电——车站复电后才能玩";
    [SerializeField] private string menuLabel = "W/S 或 ↑/↓ 选游戏 · Space/Enter 开始 · 按 E 离开";
    [SerializeField] private string playingLabel = "WASD / 方向键转向 · R 重开 · 按 E 离开游戏机";
    [SerializeField] private string sokobanLabel = "WASD 推箱 · Z 撤销 · R 重置 · Tab 选单 · 按 E 离开";
    [SerializeField] private string tokenHint = "机器吐出了一枚游戏代币——带回收容台兑换点数";
    [SerializeField] private string recordHint = "机器记下了你的成绩。";
    [SerializeField] private string sokobanBonusHint = "轨箱调度全 5 关通过！备用电容应急补电 +30%。";

    [Header("镜头（走查 2026-12-20 第 13 条：屏幕太小、看不清）")]
    [Tooltip("游玩时视野收窄到玩家设置视野的这个倍率。不挪相机：挪相机会穿柜体、看见自己机体")]
    [SerializeField] private float focusFovScale = 0.45f;
    [Tooltip("收窄 / 还原的过渡秒数")]
    [SerializeField] private float focusFovSeconds = 0.35f;

    // —— 运行时状态 ——
    private State state = State.Idle;
    private MetroArcadeCanvas canvas;
    private MaterialPropertyBlock block;
    private readonly MetroArcadeSokoban sokoban = new MetroArcadeSokoban();
    private float focusBlend;      // 0 = 视野还原，1 = 完全收窄
    private bool focusApplied;     // FovScale 当前是否被本组件改写过（需要还原）

    private readonly List<Vector2Int> snake = new List<Vector2Int>(64);
    private Vector2Int dir, lastQueued;
    private readonly Queue<Vector2Int> turns = new Queue<Vector2Int>(2);
    private int ignoreExitFrames;
    private float interactBlockUntil = -1f;
    private const float LeaveDistance = 3.5f;

    private Vector2Int food;
    private int score, eaten;
    private float tickTimer, tickInterval;
    private float stateTimer;
    private int lastCountdownDigit = -1;
    private float blinkTimer;
    private bool blinkPhase;
    private bool snakeDirty = true;

    private int menuIndex; // 0 = LINE SNAKE, 1 = BOX SHIFT
    private bool menuDirty = true;

    private bool rewardedThisVisit, newRecord, rewardedThisGame, glitching;
    private float glitchUntil;
    private bool lockedByMe;
    private GameObject lastReward;
    private bool sokobanBatteryBonusGiven;

    public float InteractionRange { get { return 2.2f; } }
    public Transform GetInteractionPoint() { return screenRenderer != null ? screenRenderer.transform : transform; }

    public bool RewardedThisVisit { get { return rewardedThisVisit; } }
    public bool IsPlaying { get { return state != State.Idle; } }
    public string StateName
    {
        get
        {
            if (state == State.Sokoban && sokoban.IsAllCleared) return "SokobanComplete";
            return state.ToString();
        }
    }
    public int Score { get { return score; } }
    public MetroArcadeSokoban Sokoban { get { return sokoban; } }
    public string ActiveGameName { get { return state == State.Sokoban ? "BOX SHIFT" : (state == State.Menu ? "MENU" : "LINE SNAKE"); } }

    // ------------------------------------------------------------------ 生命周期

    private void Awake()
    {
        if (label == null) label = GetComponent<InteractionLabel>();
        rewardedThisVisit = false;
        sokobanBatteryBonusGiven = false;
        if (idleMaterial != null && screenRenderer != null) screenRenderer.sharedMaterial = idleMaterial;
        ShowIdle();
    }

    private void Start()
    {
        ShowIdle();
    }

    private void OnEnable()
    {
        InteractionRegistry.Register(this);
        MetroBlackout.OnPowerRestored += HandlePowerRestored;
        MetroBlackout.OnVisitBegin += HandleVisitBegin;
        RefreshLabel();
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        MetroBlackout.OnPowerRestored -= HandlePowerRestored;
        MetroBlackout.OnVisitBegin -= HandleVisitBegin;
        ReleaseLock();
        RestoreScreen();
        ResetFocusFov();
    }

    private void HandlePowerRestored() { RefreshLabel(); }

    /// <summary>
    /// 重访重武装（P1-5 口径 B）：每次进站代币重新可兑（「每次进站 1 枚」原本因常驻世界不重跑 Awake 而实为每会话 1 枚）。
    /// 推箱子 +30 应急补电仍按会话一次（sokobanBatteryBonusGiven 不复位——复明后可在充电桩退款，不做农场）。
    /// </summary>
    private void HandleVisitBegin()
    {
        rewardedThisVisit = false;
        if (state == State.Idle) ShowIdle();   // 待机屏保的 TOKEN DISPENSED → TOKEN REWARD READY
        RefreshLabel();
    }

    private void RefreshLabel()
    {
        if (label == null) return;
        if (state == State.Menu) label.Text = menuLabel;
        else if (state == State.Sokoban) label.Text = sokobanLabel;
        else if (state == State.Countdown || state == State.Playing || state == State.Result) label.Text = playingLabel;
        else if (requirePower && !MetroBlackout.PowerRestored) label.Text = idleLabelNoPower;
        else label.Text = rewardedThisVisit ? idleLabelRewarded : idleLabel;
    }

    // ------------------------------------------------------------------ 交互

    public void Interact(GameObject player)
    {
        if (IsPlaying) { ExitToIdle(); return; }
        if (Time.time < interactBlockUntil) return;
        if (requirePower && !MetroBlackout.PowerRestored)
        {
            HintToast.Show(idleLabelNoPower, 2.5f);
            return;
        }
        // 防止在开局部署等其他锁期间误进游戏导致解锁错乱
        if (PlayerInputGate.Locked) return;
        OpenMenu();
    }

    private void OpenMenu()
    {
        EnsureCanvas();
        state = State.Menu;
        stateTimer = 0f;
        ignoreExitFrames = 2;
        menuDirty = true;
        ApplyCanvas(emission: 1.25f);
        Lock();
        RefreshLabel();
        PlayTone(660f, 0.08f, 0.45f);
    }

    private void ExitToIdle()
    {
        state = State.Idle;
        glitching = false;
        turns.Clear();
        interactBlockUntil = Time.time + 0.25f;
        ReleaseLock();
        RestoreScreen();
        RefreshLabel();
    }

    private void Lock()
    {
        if (PlayerInputGate.Locked) return;
        PlayerInputGate.Set(true);
        lockedByMe = true;
    }

    private void ReleaseLock()
    {
        if (!lockedByMe) return;
        PlayerInputGate.Set(false);
        lockedByMe = false;
    }

    // ------------------------------------------------------------------ 镜头

    /// <summary>游玩时把视野平滑收窄到屏幕上；退出时平滑还原。只改 GameSettings.FovScale，不直接写相机。</summary>
    private void TickFocusFov(bool focus)
    {
        if (!focusApplied && !focus) return;
        float step = focusFovSeconds > 0f ? Time.unscaledDeltaTime / focusFovSeconds : 1f;
        focusBlend = Mathf.Clamp01(focusBlend + (focus ? step : -step));
        if (focusBlend <= 0f)
        {
            ResetFocusFov();
            return;
        }
        float k = focusBlend * focusBlend * (3f - 2f * focusBlend);   // smoothstep：起收都缓
        GameSettings.FovScale = Mathf.Lerp(1f, focusFovScale, k);
        focusApplied = true;
    }

    private void ResetFocusFov()
    {
        focusBlend = 0f;
        focusApplied = false;
        GameSettings.FovScale = 1f;
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        // Idle 态也要跑：退出后的视野还原没人推进就会一直窄着
        TickFocusFov(state != State.Idle);
        if (state == State.Idle) return;

        if (PlayerRef.Root != null && screenRenderer != null
            && Vector3.Distance(PlayerRef.Root.position, screenRenderer.bounds.center) > LeaveDistance)
        {
            ExitToIdle();
            return;
        }

        if (ignoreExitFrames > 0) ignoreExitFrames--;
        else if (Input.GetKeyDown(exitKey)) { ExitToIdle(); return; }

        stateTimer += Time.deltaTime;

        switch (state)
        {
            case State.Menu:
                UpdateMenu();
                break;
            case State.Countdown:
                UpdateSnakeCountdown();
                break;
            case State.Playing:
                UpdateSnakePlaying();
                break;
            case State.Result:
                UpdateSnakeResult();
                break;
            case State.Sokoban:
                UpdateSokoban();
                break;
        }
    }

    // ------------------------------------------------------------------ 终端选单（METRO-OS）

    private void UpdateMenu()
    {
        int prev = menuIndex;
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) menuIndex = (menuIndex + 1) % 2;
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) menuIndex = (menuIndex + 1) % 2;

        if (menuIndex != prev)
        {
            menuDirty = true;
            PlayTone(520f, 0.045f, 0.35f);
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) { menuIndex = 0; StartGame(); return; }
        if (Input.GetKeyDown(KeyCode.Alpha2)) { menuIndex = 1; StartSokoban(); return; }

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            if (menuIndex == 0) StartGame();
            else StartSokoban();
            return;
        }

        if (menuDirty)
        {
            DrawMenu();
            menuDirty = false;
        }
    }

    // ------------------------------------------------------------------ 游戏一：轨道贪吃蛇（LINE SNAKE）

    private void StartGame()
    {
        EnsureCanvas();
        snake.Clear();
        int cx = gridW / 4, cy = gridH / 2;
        for (int i = 0; i < 3; i++) snake.Add(new Vector2Int(cx - i, cy));
        dir = Vector2Int.right; lastQueued = dir; turns.Clear();
        score = 0; eaten = 0; newRecord = false; rewardedThisGame = false;
        tickInterval = 1f / startSpeed; tickTimer = 0f; stateTimer = 0f;
        lastCountdownDigit = -1;
        blinkTimer = 0f; blinkPhase = true; snakeDirty = true;
        ignoreExitFrames = 2;
        PlaceFood();
        Lock();
        state = State.Countdown;
        RefreshLabel();
        PlayTone(660f, 0.09f, 0.5f);
        DrawCountdown();
    }

    private void QueueTurn(Vector2Int d)
    {
        if (state != State.Playing && state != State.Countdown) return;
        if (turns.Count >= 2) return;
        Vector2Int from = turns.Count > 0 ? lastQueued : dir;
        if (d + from == Vector2Int.zero) return;
        if (d == from) return;
        turns.Enqueue(d);
        lastQueued = d;
    }

    private void UpdateSnakeCountdown()
    {
        // 允许倒计时里预输入方向
        ReadSnakeTurnInput();
        int n = 3 - Mathf.Min(2, Mathf.FloorToInt(stateTimer));
        if (n != lastCountdownDigit)
        {
            lastCountdownDigit = n;
            DrawCountdown();
        }
        if (stateTimer >= 3f)
        {
            state = State.Playing;
            stateTimer = 0f;
            tickTimer = 0f;
            snakeDirty = true;
            DrawPlay();
            RefreshLabel();
        }
    }

    private void ReadSnakeTurnInput()
    {
        // 四个方向独立检查，避免同帧连按两键（如急转弯 W+A）被 else if 吞掉
        if (Input.GetKeyDown(keyUp) || Input.GetKeyDown(KeyCode.UpArrow)) QueueTurn(Vector2Int.up);
        if (Input.GetKeyDown(keyDown) || Input.GetKeyDown(KeyCode.DownArrow)) QueueTurn(Vector2Int.down);
        if (Input.GetKeyDown(keyLeft) || Input.GetKeyDown(KeyCode.LeftArrow)) QueueTurn(Vector2Int.left);
        if (Input.GetKeyDown(keyRight) || Input.GetKeyDown(KeyCode.RightArrow)) QueueTurn(Vector2Int.right);
    }

    private void UpdateSnakePlaying()
    {
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.M)) { OpenMenu(); return; }
        if (Input.GetKeyDown(KeyCode.R)) { StartGame(); return; }

        ReadSnakeTurnInput();

        tickTimer += Time.deltaTime;
        while (tickTimer >= tickInterval && state == State.Playing)
        {
            tickTimer -= tickInterval;
            Tick();
        }

        if (state != State.Playing) return;

        blinkTimer += Time.deltaTime;
        if (blinkTimer >= 0.22f)
        {
            blinkTimer -= 0.22f;
            blinkPhase = !blinkPhase;
            snakeDirty = true;
        }

        if (glitching && Time.time >= glitchUntil) { glitching = false; snakeDirty = true; }
        if (snakeDirty) DrawPlay();
    }

    private void UpdateSnakeResult()
    {
        if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space)) { StartGame(); return; }
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.M)) { OpenMenu(); return; }

        if (glitching && Time.time >= glitchUntil) { glitching = false; DrawResult(); }
        if (stateTimer >= resultHoldSeconds) OpenMenu();
    }

    private void PlaceFood()
    {
        for (int tries = 0; tries < 200; tries++)
        {
            var f = new Vector2Int(UnityEngine.Random.Range(0, gridW), UnityEngine.Random.Range(0, gridH));
            if (!snake.Contains(f)) { food = f; return; }
        }
        food = new Vector2Int(0, 0);
    }

    private void Tick()
    {
        if (turns.Count > 0) dir = turns.Dequeue();
        var head = snake[0] + dir;
        if (head.x < 0 || head.y < 0 || head.x >= gridW || head.y >= gridH || snake.Contains(head))
        {
            Crash(head);
            return;
        }
        snake.Insert(0, head);
        if (head == food)
        {
            score += scorePerFood;
            eaten++;
            if (eaten % foodPerSpeedUp == 0) tickInterval = Mathf.Max(1f / maxSpeed, tickInterval - 0.05f);
            if (!newRecord && score > hiScore)
            {
                newRecord = true;
                glitching = true;
                glitchUntil = Time.time + 0.25f;
                HintToast.Show(recordHint, 2.5f);
                PlayTone(1320f, 0.12f, 0.6f);
            }
            else PlayTone(880f, 0.07f, 0.45f);
            PlaceFood();
        }
        else snake.RemoveAt(snake.Count - 1);
        snakeDirty = true;
    }

    private void Crash(Vector2Int head)
    {
        state = State.Result;
        stateTimer = 0f;
        glitching = true;
        glitchUntil = Time.time + 0.3f;
        PlayTone(110f, 0.4f, 0.7f);
        if (score >= rewardScore && !rewardedThisVisit)
        {
            rewardedThisVisit = true;
            rewardedThisGame = true;
            DispenseToken();
        }
        RefreshLabel();
        DrawResult();
    }

    // ------------------------------------------------------------------ 游戏二：轨箱调度（BOX SHIFT 推箱子）

    public void StartSokoban()
    {
        EnsureCanvas();
        ignoreExitFrames = 2;
        sokoban.StartNewGame();
        Lock();
        state = State.Sokoban;
        RefreshLabel();
        PlayTone(740f, 0.08f, 0.5f);
        DrawSokoban();
    }

    private void UpdateSokoban()
    {
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.M)) { OpenMenu(); return; }

        bool moved, pushed, undid, reset, justCleared;
        sokoban.Tick(Time.deltaTime, out moved, out pushed, out undid, out reset, out justCleared);

        if (reset) PlayTone(420f, 0.07f, 0.45f);
        else if (undid) PlayTone(360f, 0.045f, 0.35f);
        else if (justCleared)
        {
            HandleSokobanLevelClear();
        }
        else if (pushed) PlayTone(620f, 0.055f, 0.45f);
        else if (moved) PlayTone(460f, 0.03f, 0.25f);

        if (sokoban.NeedsRedraw) DrawSokoban();
    }

    private void HandleSokobanLevelClear()
    {
        bool isFinalBonus = sokoban.LevelNumber >= MetroArcadeSokoban.TotalLevels && !sokobanBatteryBonusGiven;
        PlayTone(988f, 0.12f, 0.55f);
        if (!isFinalBonus) StartCoroutine(ClearChimeRoutine());

        if (sokoban.LevelNumber >= MetroArcadeSokoban.TokenClearLevel && !rewardedThisVisit)
        {
            rewardedThisVisit = true;
            rewardedThisGame = true;
            DispenseToken();
        }
        if (isFinalBonus)
        {
            sokobanBatteryBonusGiven = true;
            if (BatterySystem.Instance != null) BatterySystem.Instance.Recharge(30f);
            HintToast.Show(sokobanBonusHint, 4.5f);
            StartCoroutine(ClearChimeRoutine());
        }
    }

    private IEnumerator ClearChimeRoutine()
    {
        yield return new WaitForSeconds(0.11f);
        PlayTone(1319f, 0.16f, 0.5f);
    }

    /// <summary>从币口弹出一枚代币：0.35 秒内沿柜子正面滑 0.25m、落 0.2m，停在地上等玩家按 E 拾取。</summary>
    private void DispenseToken()
    {
        if (rewardPrefab == null) return;
        Vector3 fwd = coinTray != null ? coinTray.forward : transform.forward;
        Vector3 at = coinTray != null ? coinTray.position : transform.position + fwd * 0.45f + Vector3.up * 0.3f;
        Vector3 landing = at + fwd * 0.3f;
        RaycastHit hit;
        float floorY = Physics.Raycast(landing + Vector3.up * 0.6f, Vector3.down, out hit, 3f, ~0, QueryTriggerInteraction.Ignore)
            && hit.point.y < at.y - 0.05f ? hit.point.y : at.y - 0.3f;
        landing.y = floorY + 0.05f;
        lastReward = Instantiate(rewardPrefab, at, Quaternion.FromToRotation(Vector3.up, fwd));
        lastReward.name = "游戏代币";
        StartCoroutine(TokenPopRoutine(lastReward.transform, landing));
        StartCoroutine(TokenChimeRoutine());
        HintToast.Show(tokenHint, 3.5f);
    }

    private IEnumerator TokenPopRoutine(Transform t, Vector3 to)
    {
        Vector3 from = t.position;
        float e = 0f;
        while (e < 0.35f && t != null)
        {
            e += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, e / 0.35f);
            t.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.08f;
            yield return null;
        }
    }

    private IEnumerator TokenChimeRoutine()
    {
        PlayTone(988f, 0.1f, 0.5f);
        yield return new WaitForSeconds(0.11f);
        PlayTone(1319f, 0.16f, 0.5f);
    }

    // ------------------------------------------------------------------ 96×64 终端风绘制

    private void EnsureCanvas()
    {
        if (block == null) block = new MaterialPropertyBlock();
        if (canvas == null) canvas = new MetroArcadeCanvas("arcade_terminal_canvas");
    }

    private void ApplyCanvas(float emission)
    {
        if (canvas == null || screenRenderer == null) return;
        canvas.ApplyTo(screenRenderer, block, emission);
    }

    private void ShowIdle()
    {
        if (screenRenderer == null) return;
        EnsureCanvas();
        DrawAttract();
    }

    private void RestoreScreen()
    {
        ShowIdle();
    }

    /// <summary>待机屏保（96×64 终端风）：METRO-OS 双游戏入口 + 最高分 + PRESS E。</summary>
    private void DrawAttract()
    {
        canvas.Clear();
        canvas.DrawTerminalBox(0, 0, MetroArcadeCanvas.Width, MetroArcadeCanvas.Height, MetroArcadeCanvas.TealDim, MetroArcadeCanvas.Bg);

        canvas.FillRect(2, 49, MetroArcadeCanvas.Width - 4, 13, MetroArcadeCanvas.PanelBg);
        canvas.DrawTextCentered("METRO-OS V1.4", 55, MetroArcadeCanvas.Teal);
        for (int x = 8; x < MetroArcadeCanvas.Width - 8; x++) canvas.Set(x, 49, MetroArcadeCanvas.TealDim);

        // 左侧：LINE SNAKE 迷你预览
        canvas.DrawText("1:LINE SNAKE", 10, 41, MetroArcadeCanvas.Amber);
        for (int i = 0; i < 6; i++) canvas.FillRect(12 + i * 4, 33, 3, 3, i == 5 ? MetroArcadeCanvas.White : MetroArcadeCanvas.Teal);
        canvas.FillRect(39, 33, 3, 3, MetroArcadeCanvas.Amber);
        canvas.DrawText("HI " + hiScore.ToString("0000"), 12, 26, MetroArcadeCanvas.TealMid);

        // 中线分隔
        for (int y = 24; y <= 46; y++) canvas.Set(48, y, MetroArcadeCanvas.TealFaint);

        // 右侧：BOX SHIFT 迷你预览
        canvas.DrawText("2:BOX SHIFT", 54, 41, MetroArcadeCanvas.GreenDone);
        DrawMiniBox(canvas, 56, 32, MetroArcadeCanvas.Amber);
        DrawMiniBox(canvas, 63, 32, MetroArcadeCanvas.GreenDone);
        DrawMiniBox(canvas, 70, 32, MetroArcadeCanvas.Amber);
        canvas.FillRect(77, 33, 3, 3, MetroArcadeCanvas.White);
        canvas.DrawText("5 LEVELS", 56, 26, MetroArcadeCanvas.TealMid);

        string sub = rewardedThisVisit ? "TOKEN DISPENSED" : "TOKEN REWARD READY";
        canvas.DrawTextCentered(sub, 15, rewardedThisVisit ? MetroArcadeCanvas.TealDim : MetroArcadeCanvas.Amber);
        canvas.DrawTextCentered("> PRESS E TO BOOT <", 6, MetroArcadeCanvas.White);

        canvas.DrawScanlines(1, MetroArcadeCanvas.Height - 2);
        ApplyCanvas(1.15f);
    }

    private static void DrawMiniBox(MetroArcadeCanvas c, int x, int y, Color32 col)
    {
        for (int dy = 0; dy < 5; dy++)
            for (int dx = 0; dx < 5; dx++)
                if (dx == 0 || dy == 0 || dx == 4 || dy == 4 || dx == 2 || dy == 2)
                    c.Set(x + dx, y + dy, col);
    }

    private void DrawMenu()
    {
        canvas.Clear();
        canvas.DrawTerminalBox(0, 0, MetroArcadeCanvas.Width, MetroArcadeCanvas.Height, MetroArcadeCanvas.Teal, MetroArcadeCanvas.Bg);

        canvas.FillRect(2, 51, MetroArcadeCanvas.Width - 4, 11, MetroArcadeCanvas.PanelBg);
        canvas.DrawTextCentered("METRO-OS // ROM MENU", 54, MetroArcadeCanvas.Teal);
        for (int x = 2; x < MetroArcadeCanvas.Width - 2; x++) canvas.Set(x, 51, MetroArcadeCanvas.TealDim);

        // 选项 1：LINE SNAKE
        int y1 = 37;
        if (menuIndex == 0) canvas.FillRect(6, y1 - 3, MetroArcadeCanvas.Width - 12, 12, MetroArcadeCanvas.PanelBg);
        canvas.DrawText(menuIndex == 0 ? "> 1. LINE SNAKE" : "  1. LINE SNAKE", 9, y1 + 2, menuIndex == 0 ? MetroArcadeCanvas.White : MetroArcadeCanvas.TealMid);
        canvas.DrawText("ARCADE  80PT=TOKEN", 13, y1 - 2, menuIndex == 0 ? MetroArcadeCanvas.Amber : MetroArcadeCanvas.TealDim);

        // 选项 2：BOX SHIFT（推箱子）
        int y2 = 21;
        if (menuIndex == 1) canvas.FillRect(6, y2 - 3, MetroArcadeCanvas.Width - 12, 12, MetroArcadeCanvas.PanelBg);
        canvas.DrawText(menuIndex == 1 ? "> 2. BOX SHIFT" : "  2. BOX SHIFT", 9, y2 + 2, menuIndex == 1 ? MetroArcadeCanvas.White : MetroArcadeCanvas.TealMid);
        canvas.DrawText("SOKOBAN 5 SECTORS", 13, y2 - 2, menuIndex == 1 ? MetroArcadeCanvas.GreenDone : MetroArcadeCanvas.TealDim);

        canvas.DrawTextCentered("W/S:SEL SPACE:GO E:EXIT", 5, MetroArcadeCanvas.TealMid);
        canvas.DrawScanlines(1, MetroArcadeCanvas.Height - 2);
        ApplyCanvas(1.25f);
    }

    // 贪吃蛇 22×12 棋盘映射到 96×64：每格 4×4 px → 88×48，区域 (4, 4) 起，顶栏 y=54..61
    private const int Fx = 4, Fy = 4, CellPx = 4;

    private void DrawSnakeFrame()
    {
        canvas.DrawRect(Fx - 1, Fy - 1, gridW * CellPx + 2, gridH * CellPx + 2, MetroArcadeCanvas.TealDim);
    }

    private void DrawSnakeHeader()
    {
        canvas.DrawText(score.ToString("0000"), 4, 56, MetroArcadeCanvas.White);
        canvas.DrawText("SNAKE", 38, 56, MetroArcadeCanvas.TealMid);
        string hi = "HI " + Mathf.Max(hiScore, score).ToString("0000");
        canvas.DrawText(hi, MetroArcadeCanvas.Width - 4 - MetroArcadeCanvas.TextWidth(hi), 56, score > hiScore ? MetroArcadeCanvas.Amber : MetroArcadeCanvas.Teal);
    }

    private void FillSnakeCell(Vector2Int cell, Color32 c, bool inset)
    {
        int x0 = Fx + cell.x * CellPx, y0 = Fy + cell.y * CellPx;
        if (inset)
        {
            canvas.FillRect(x0, y0, CellPx - 1, CellPx - 1, c);
            canvas.Set(x0 + 1, y0 + 1, MetroArcadeCanvas.Bg);
        }
        else
        {
            canvas.FillRect(x0, y0, CellPx - 1, CellPx - 1, c);
        }
    }

    private void DrawCountdown()
    {
        snakeDirty = false;
        canvas.Clear();
        DrawSnakeFrame();
        DrawSnakeHeader();
        canvas.DrawTextCentered("LINE SNAKE", 38, MetroArcadeCanvas.Teal);
        int n = 3 - Mathf.Min(2, Mathf.FloorToInt(stateTimer));
        canvas.DrawTextCentered(n.ToString(), 13, MetroArcadeCanvas.Amber, 3);
        canvas.DrawScanlines(1, MetroArcadeCanvas.Height - 2);
        ApplyCanvas(1.2f);
    }

    private void DrawPlay()
    {
        snakeDirty = false;
        canvas.Clear();
        DrawSnakeFrame();
        DrawSnakeHeader();
        for (int i = snake.Count - 1; i >= 0; i--)
        {
            var c = i == 0 ? MetroArcadeCanvas.White : (i >= snake.Count - 2 ? MetroArcadeCanvas.TealMid : MetroArcadeCanvas.Teal);
            FillSnakeCell(snake[i], c, false);
        }
        // 蛇头眼睛像素
        if (snake.Count > 0)
        {
            var h = snake[0];
            int hx = Fx + h.x * CellPx, hy = Fy + h.y * CellPx;
            canvas.Set(hx + 2, hy + 2, MetroArcadeCanvas.Bg);
        }
        // 食物按固定 0.22s 节拍闪烁
        var fc = blinkPhase ? MetroArcadeCanvas.Amber : MetroArcadeCanvas.AmberDim;
        int fx0 = Fx + food.x * CellPx, fy0 = Fy + food.y * CellPx;
        canvas.FillRect(fx0, fy0, 3, 3, fc);
        canvas.Set(fx0 + 1, fy0 + 1, MetroArcadeCanvas.White);
        canvas.DrawScanlines(1, MetroArcadeCanvas.Height - 2);
        ApplyCanvas(1.2f);
    }

    private void DrawResult()
    {
        if (glitching)
        {
            var rng = new System.Random(Time.frameCount);
            for (int i = 0; i < canvas.Pixels.Length; i++)
            {
                byte v = (byte)(rng.Next(0, 2) == 0 ? 0 : 200);
                canvas.Pixels[i] = new Color32((byte)(v / 3), v, (byte)(v * 0.8f), 255);
            }
            ApplyCanvas(1.2f);
            return;
        }
        canvas.Clear();
        canvas.DrawTerminalBox(0, 0, MetroArcadeCanvas.Width, MetroArcadeCanvas.Height, MetroArcadeCanvas.TealDim, MetroArcadeCanvas.Bg);
        DrawSnakeHeader();
        string over = newRecord ? "NEW RECORD!" : "GAME OVER";
        canvas.DrawTextCentered(over, 42, newRecord ? MetroArcadeCanvas.Amber : MetroArcadeCanvas.White, 2);
        canvas.DrawTextCentered("SCORE " + score.ToString("0000"), 29, MetroArcadeCanvas.Teal);
        string info = rewardedThisGame ? "TOKEN DISPENSED" : (score >= rewardScore ? "NO TOKEN LEFT" : "NEED " + rewardScore + " FOR TOKEN");
        canvas.DrawTextCentered(info, 19, rewardedThisGame ? MetroArcadeCanvas.Amber : MetroArcadeCanvas.TealMid);
        canvas.DrawTextCentered("SPACE/R:RETRY  TAB:MENU  E:EXIT", 6, MetroArcadeCanvas.TealDim);
        canvas.DrawScanlines(1, MetroArcadeCanvas.Height - 2);
        ApplyCanvas(1.2f);
    }

    private void DrawSokoban()
    {
        sokoban.Render(canvas);
        ApplyCanvas(1.25f);
    }

    // ------------------------------------------------------------------ 声音（走缓存池，零堆分配）

    private void PlayTone(float freq, float seconds, float volume)
    {
        MetroArcadeSfxCache.Play(sfx, freq, seconds, volume);
    }

    // ------------------------------------------------------------------ 测试钩子（PT_Snake / 验收脚本用）

    public void DebugOpenMenu() { OpenMenu(); }
    public void DebugSkipCountdown() { state = State.Playing; stateTimer = 0f; tickTimer = 0f; RefreshLabel(); DrawPlay(); }
    public void DebugTurn(int dx, int dy) { QueueTurn(new Vector2Int(dx, dy)); }
    public void DebugTick() { if (state == State.Playing) { Tick(); if (state == State.Playing) DrawPlay(); } }
    public void DebugPlaceFood(int x, int y) { food = new Vector2Int(x, y); snakeDirty = true; }
    public void DebugSetScore(int s) { score = s; }
    public void DebugSetSnake(int x, int y, int len, int dx, int dy)
    {
        snake.Clear();
        for (int i = 0; i < len; i++) snake.Add(new Vector2Int(x - dx * i, y - dy * i));
        dir = new Vector2Int(dx, dy); lastQueued = dir; turns.Clear();
        snakeDirty = true;
    }
    public void DebugForceRedraw()
    {
        if (state == State.Menu) DrawMenu();
        else if (state == State.Playing) DrawPlay();
        else if (state == State.Countdown) DrawCountdown();
        else if (state == State.Result) { glitching = false; DrawResult(); }
        else if (state == State.Sokoban) DrawSokoban();
        else DrawAttract();
    }
    public string DebugState()
    {
        return "state=" + StateName + " score=" + score + " len=" + snake.Count + " dir=" + dir
            + " head=" + (snake.Count > 0 ? snake[0].ToString() : "-")
            + " food=" + food + " rewarded=" + rewardedThisVisit
            + " locked=" + PlayerInputGate.Locked + " lockedByMe=" + lockedByMe
            + " sokoban=(" + sokoban.DebugState() + ")"
            + " label=" + (label != null ? label.Text : "?");
    }
    public GameObject LastReward { get { return lastReward; } }
}
