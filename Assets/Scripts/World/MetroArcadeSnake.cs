using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Metro 上层大厅的「LINE SNAKE」街机（World）：一台还亮着的老游戏机，按 E 就能站在柜子前玩贪吃蛇。
///
/// 规则（见 production/levels/metro/tech-report-snake-arcade.md，总监 2026-12-17 拍板“按报告推荐做”）：
///   · 复电之后才能玩（停电时屏保不动，提示“没电”）；
///   · E 开玩、再按 E 退出；WASD / 方向键转向；游玩期间用 <see cref="PlayerInputGate"/> 冻住移动（鼠标仍可转头）；
///   · 22×12 的格子，撞墙或撞自己结束；每个食物 10 分，速度随分数加快；
///   · **80 分换一枚「游戏代币」**（废料，带回实验室入账），**每次进站只能兑一次**；分数超过「夜班」留下的
///     120 分时屏幕抽一下——“记录已更新”。
///
/// 画面：48×32 的像素画布写进一张 <see cref="Texture2D"/>，用 MaterialPropertyBlock 同时喂给屏幕的
/// _MainTex 与 _EmissionMap（Point 采样）。屏保和游戏画面都走这一条路——这台机器的屏幕走“材质 → 导入 PNG”
/// 渲染时屏保会左右镜像（原因未查清），所以运行时不碰材质里那张图。
/// 本脚本不引用 Content：奖励靠预制体引用吐一件 ScrapPickup，遵守 ADR-0004 的单向依赖。
/// </summary>
[DisallowMultipleComponent]
public class MetroArcadeSnake : MonoBehaviour, IInteractable
{
    private enum State { Idle, Countdown, Playing, Result }

    [Header("引用")]
    [SerializeField] private Renderer screenRenderer;
    [Tooltip("吐币口：代币从这里弹出来")]
    [SerializeField] private Transform coinTray;
    [Tooltip("游戏代币预制件（ScrapPickup）")]
    [SerializeField] private GameObject rewardPrefab;
    [SerializeField] private AudioSource sfx;
    [SerializeField] private InteractionLabel label;
    [Tooltip("屏幕待机材质（含静态屏保图）。运行时显式赋回一次：场景里存的引用若不是这份资产，待机画面会左右镜像")]
    [SerializeField] private Material idleMaterial;

    [Header("规则")]
    [SerializeField] private int gridW = 22;
    [SerializeField] private int gridH = 12;
    [SerializeField] private float startSpeed = 5f;
    [SerializeField] private float maxSpeed = 10f;
    [SerializeField] private int foodPerSpeedUp = 4;
    [SerializeField] private int scorePerFood = 10;
    [Tooltip("多少分换一枚代币")]
    [SerializeField] private int rewardScore = 80;
    [Tooltip("「夜班」留下的最高分")]
    [SerializeField] private int hiScore = 120;
    [SerializeField] private bool requirePower = true;
    [Tooltip("退出键（开玩后交互中枢被闸门锁住，这一键由本脚本自己读）")]
    [SerializeField] private KeyCode exitKey = KeyCode.E;
    [SerializeField] private KeyCode keyUp = KeyCode.W;
    [SerializeField] private KeyCode keyDown = KeyCode.S;
    [SerializeField] private KeyCode keyLeft = KeyCode.A;
    [SerializeField] private KeyCode keyRight = KeyCode.D;
    [SerializeField] private float resultHoldSeconds = 6f;

    [Header("文案")]
    [SerializeField] private string idleLabel = "按 E 玩《轨道贪吃蛇》（80 分换一枚代币）";
    [SerializeField] private string idleLabelRewarded = "按 E 玩《轨道贪吃蛇》（本次代币已兑完）";
    [SerializeField] private string idleLabelNoPower = "游戏机没电——车站复电后才能玩";
    [SerializeField] private string playingLabel = "WASD / 方向键转向 · 按 E 离开游戏机";
    [SerializeField] private string tokenHint = "机器吐出了一枚游戏代币——带回收容台兑换点数";
    [SerializeField] private string recordHint = "机器记下了你的成绩。";

    // —— 运行时状态 ——
    private State state = State.Idle;
    private Texture2D canvas;
    private MaterialPropertyBlock block;
    private readonly Color32[] px = new Color32[48 * 32];
    private readonly List<Vector2Int> snake = new List<Vector2Int>(64);
    private Vector2Int dir, lastQueued;                       // lastQueued = 转向队列里最后一次（或当前方向），用来判 180° 回头
    private readonly Queue<Vector2Int> turns = new Queue<Vector2Int>(2);   // 转向队列：最多排两格，一个节拍吃一格
    private int ignoreExitFrames;                             // 开玩后的头两帧不读退出键——同一个 E 不能既开又关
    private float interactBlockUntil = -1f;                   // 退出后 0.25s 内不理会 Interact——防止同一个 E 把局重开
    private const float LeaveDistance = 3.5f;                 // 人离屏超过这个距离（瘫倒 / 被传走）就自动退出
    private Vector2Int food;
    private int score, eaten;
    private float tickTimer, tickInterval;
    private float stateTimer;
    private bool rewardedThisVisit, newRecord, rewardedThisGame, glitching;
    private float glitchUntil;
    private bool lockedByMe;
    private GameObject lastReward;

    public float InteractionRange { get { return 2.2f; } }
    public Transform GetInteractionPoint() { return screenRenderer != null ? screenRenderer.transform : transform; }

    /// <summary>本局是否已经吐过代币（进站一次；世界重载自然复位）。</summary>
    public bool RewardedThisVisit { get { return rewardedThisVisit; } }
    public bool IsPlaying { get { return state == State.Countdown || state == State.Playing || state == State.Result; } }
    public string StateName { get { return state.ToString(); } }
    public int Score { get { return score; } }

    private static readonly Dictionary<char, string> Font35 = BuildFont35();

    private static Dictionary<char, string> BuildFont35()
    {
        var d = new Dictionary<char, string>();
        string table =
            "A=111101111101101|B=110101110101110|C=111100100100111|D=110101101101110|E=111100110100111|F=111100110100100|" +
            "G=111100101101111|H=101101111101101|I=111010010010111|J=001001001101111|K=101101110101101|L=100100100100111|" +
            "M=101111111101101|N=101111111101101|O=111101101101111|P=111101111100100|Q=111101101111001|R=111101110101101|" +
            "S=111100111001111|T=111010010010010|U=101101101101111|V=101101101101010|W=101101111111101|X=101101010101101|" +
            "Y=101101010010010|Z=111001010100111|0=111101101101111|1=010110010010111|2=111001111100111|3=111001111001111|" +
            "4=101101111001001|5=111100111001111|6=111100111101111|7=111001001010010|8=111101111101111|9=111101111001111|" +
            "-=000000111000000|.=000000000000010|:=000010000010000|!=010010010000010|/=100100010001001|>=100010001010100";
        foreach (var entry in table.Split('|'))
        {
            int eq = entry.IndexOf('=');
            if (eq == 1) d[entry[0]] = entry.Substring(2);
        }
        return d;
    }

    // ------------------------------------------------------------------ 生命周期

    private void Awake()
    {
        if (label == null) label = GetComponent<InteractionLabel>();
        rewardedThisVisit = false;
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
        RefreshLabel();
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        MetroBlackout.OnPowerRestored -= HandlePowerRestored;
        ReleaseLock();
        RestoreScreen();
    }

    private void HandlePowerRestored() { RefreshLabel(); }

    private void RefreshLabel()
    {
        if (label == null) return;
        if (IsPlaying) label.Text = playingLabel;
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
        StartGame();
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (state == State.Idle) return;

        // 人被瘫倒 / 被传走：离屏太远就自动退出并解锁，别让锁跟着人走到别处
        if (PlayerRef.Root != null && screenRenderer != null
            && Vector3.Distance(PlayerRef.Root.position, screenRenderer.bounds.center) > LeaveDistance)
        {
            ExitToIdle();
            return;
        }

        if (ignoreExitFrames > 0) ignoreExitFrames--;
        else if (Input.GetKeyDown(exitKey)) { ExitToIdle(); return; }

        // 转向：WASD + 方向键，每个节拍只吃一次，禁止 180° 回头
        Vector2Int? want = null;
        if (Input.GetKeyDown(keyUp) || Input.GetKeyDown(KeyCode.UpArrow)) want = Vector2Int.up;
        else if (Input.GetKeyDown(keyDown) || Input.GetKeyDown(KeyCode.DownArrow)) want = Vector2Int.down;
        else if (Input.GetKeyDown(keyLeft) || Input.GetKeyDown(KeyCode.LeftArrow)) want = Vector2Int.left;
        else if (Input.GetKeyDown(keyRight) || Input.GetKeyDown(KeyCode.RightArrow)) want = Vector2Int.right;
        if (want.HasValue) QueueTurn(want.Value);

        stateTimer += Time.deltaTime;
        if (state == State.Countdown)
        {
            DrawCountdown();
            if (stateTimer >= 3f) { state = State.Playing; stateTimer = 0f; tickTimer = 0f; RefreshLabel(); }
            return;
        }
        if (state == State.Playing)
        {
            tickTimer += Time.deltaTime;
            while (tickTimer >= tickInterval && state == State.Playing)
            {
                tickTimer -= tickInterval;
                Tick();
            }
            if (glitching && Time.time >= glitchUntil) { glitching = false; DrawPlay(); }
            else if (state == State.Playing && (Time.frameCount % 12) == 0) DrawPlay();   // 食物闪烁
            return;
        }
        if (state == State.Result)
        {
            if (glitching && Time.time >= glitchUntil) { glitching = false; DrawResult(); }
            if (stateTimer >= resultHoldSeconds) ExitToIdle();
        }
    }

    private void StartGame()
    {
        EnsureCanvas();
        snake.Clear();
        int cx = gridW / 4, cy = gridH / 2;
        for (int i = 0; i < 3; i++) snake.Add(new Vector2Int(cx - i, cy));   // 头在前，朝右
        dir = Vector2Int.right; lastQueued = dir; turns.Clear();
        score = 0; eaten = 0; newRecord = false; rewardedThisGame = false;
        tickInterval = 1f / startSpeed; tickTimer = 0f; stateTimer = 0f;
        ignoreExitFrames = 2;
        PlaceFood();
        ApplyCanvas(emission: 1.2f);
        Lock();
        state = State.Countdown;
        RefreshLabel();
        PlayTone(660f, 0.09f, 0.5f);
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
        if (PlayerInputGate.Locked) return;      // 别人锁的（开局部署）不是我们的，不动
        PlayerInputGate.Set(true);
        lockedByMe = true;
    }

    private void ReleaseLock()
    {
        if (!lockedByMe) return;
        PlayerInputGate.Set(false);
        lockedByMe = false;
    }

    private void QueueTurn(Vector2Int d)
    {
        if (state != State.Playing && state != State.Countdown) return;
        if (turns.Count >= 2) return;                        // 队列满了：再快的手也只排两格
        Vector2Int from = turns.Count > 0 ? lastQueued : dir;
        if (d + from == Vector2Int.zero) return;            // 相对“上一次排的方向”回头，不算
        if (d == from) return;
        turns.Enqueue(d);
        lastQueued = d;
    }

    // ------------------------------------------------------------------ 游戏逻辑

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
        // 撞墙 / 撞自己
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
        DrawPlay();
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

    /// <summary>从币口弹出一枚代币：0.35 秒内沿柜子正面方向滑 0.25m、落 0.2m，停在地上等玩家按 E 拾取。</summary>
    private void DispenseToken()
    {
        if (rewardPrefab == null) return;
        Vector3 fwd = coinTray != null ? coinTray.forward : transform.forward;      // 币口的朝向 = 柜子正面
        Vector3 at = coinTray != null ? coinTray.position : transform.position + fwd * 0.45f + Vector3.up * 0.3f;
        // 落点：柜子前 0.3m 的地面上。先向下探一次地板，别让代币停在半空（币半径 4.5cm，立着放）
        Vector3 landing = at + fwd * 0.3f;
        RaycastHit hit;
        float floorY = Physics.Raycast(landing + Vector3.up * 0.6f, Vector3.down, out hit, 3f, ~0, QueryTriggerInteraction.Ignore)
            && hit.point.y < at.y - 0.05f ? hit.point.y : at.y - 0.3f;
        landing.y = floorY + 0.05f;
        lastReward = Instantiate(rewardPrefab, at, Quaternion.FromToRotation(Vector3.up, fwd));   // 代币面朝玩家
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

    // ------------------------------------------------------------------ 画面

    private static readonly Color32 Bg = new Color32(3, 8, 10, 255);
    private static readonly Color32 Teal = new Color32(57, 242, 200, 255);
    private static readonly Color32 TealDim = new Color32(20, 96, 80, 255);
    private static readonly Color32 Amber = new Color32(255, 179, 71, 255);
    private static readonly Color32 White = new Color32(239, 255, 250, 255);

    private void EnsureCanvas()
    {
        if (block == null) block = new MaterialPropertyBlock();
        if (canvas != null) return;
        canvas = new Texture2D(48, 32, TextureFormat.RGBA32, false) { name = "arcade_snake_canvas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        if (block == null) block = new MaterialPropertyBlock();
    }

    private void ApplyCanvas(float emission)
    {
        canvas.SetPixels32(px);
        canvas.Apply(false, false);
        if (screenRenderer == null) return;
        if (block == null) block = new MaterialPropertyBlock();
        block.SetTexture("_MainTex", canvas);
        block.SetTexture("_EmissionMap", canvas);
        // 不要在这里写 _MainTex_ST / _EmissionMap_ST：材质里的 (1,1,0,0) 就是对的（实测写任何 ST 都会镜像或整屏空掉）
        block.SetColor("_Color", Color.white);
        block.SetColor("_EmissionColor", Color.white * emission);
        screenRenderer.SetPropertyBlock(block);
    }

    /// <summary>待机画面 = 屏保。和游戏画面走**同一条路**（像素画布 → PropertyBlock）：
    /// 这台机器的屏幕走材质渲染那张静态 PNG 时会左右镜像（原因没查清：同一网格、同一 ST，
    /// 运行时画布正向、导入的 PNG 镜像），所以运行时干脆不碰 PNG，屏保也由画布画。</summary>
    private void ShowIdle()
    {
        if (screenRenderer == null) return;
        EnsureCanvas();
        DrawAttract();
    }

    /// <summary>待机屏保：标题、最高分、一条蛇和一个食物、「PRESS E」。</summary>
    private void DrawAttract()
    {
        Clear();
        for (int x = 0; x < 48; x++) { Set(x, 0, TealDim); Set(x, 31, TealDim); }
        for (int y = 0; y < 32; y++) { Set(0, y, TealDim); Set(47, y, TealDim); }
        Text(px, "LINE SNAKE", 5, 26, Teal);
        Text(px, "HI " + hiScore.ToString("0000"), 11, 20, Amber);
        for (int i = 0; i < 6; i++) px[13 * 48 + 14 + i * 2] = i == 5 ? White : Teal;
        px[14 * 48 + 25] = Teal; px[12 * 48 + 25] = Teal;
        px[16 * 48 + 36] = Amber; px[16 * 48 + 37] = Amber; px[17 * 48 + 36] = Amber; px[17 * 48 + 37] = Amber;
        Text(px, "PRESS E", 11, 4, Teal);
        Scanlines(0, 31);
        ApplyCanvas(1.1f);
    }

    /// <summary>退出后把屏幕还给静态屏保。</summary>
    private void RestoreScreen()
    {
        ShowIdle();
    }

    private void Clear()
    {
        for (int i = 0; i < px.Length; i++) px[i] = Bg;
    }

    private void Set(int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= 48 || y >= 32) return;
        px[y * 48 + x] = c;
    }

    /// <summary>画一行 3×5 点阵字（scale = 一个点阵像素占几个画布像素）；返回宽度。</summary>
    private static int Text(Color32[] buf, string text, int x0, int y0, Color32 col, int scale = 1)
    {
        int x = x0;
        foreach (char ch in text.ToUpperInvariant())
        {
            string g;
            if (!Font35.TryGetValue(ch, out g)) { x += 4 * scale; continue; }
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 3; c++)
                {
                    if (g[r * 3 + c] != '1') continue;
                    for (int sy = 0; sy < scale; sy++)
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int xx = x + c * scale + sx, yy = y0 + (4 - r) * scale + sy;
                            if (xx >= 0 && xx < 48 && yy >= 0 && yy < 32) buf[yy * 48 + xx] = col;
                        }
                }
            x += 4 * scale;
        }
        return x - scale;
    }

    private static int TextWidth(string text, int scale = 1) { return text.Length * 4 * scale - scale; }

    /// <summary>隔行扫描线：奇数行压暗，做出老显像管的味道。</summary>
    private void Scanlines(int fromY, int toY)
    {
        for (int y = fromY; y <= toY; y++)
        {
            if (y % 2 == 0) continue;
            for (int x = 0; x < 48; x++)
            {
                var c = px[y * 48 + x];
                px[y * 48 + x] = new Color32((byte)(c.r * 0.6f), (byte)(c.g * 0.6f), (byte)(c.b * 0.6f), 255);
            }
        }
    }

    // 场地区域：像素 (2,2) 起，22×12 格，每格 2px → 44×24，外框 1px
    private const int Fx = 2, Fy = 2, Cell = 2;

    private void DrawFieldFrame()
    {
        for (int x = Fx - 1; x <= Fx + gridW * Cell; x++) { Set(x, Fy - 1, TealDim); Set(x, Fy + gridH * Cell, TealDim); }
        for (int y = Fy - 1; y <= Fy + gridH * Cell; y++) { Set(Fx - 1, y, TealDim); Set(Fx + gridW * Cell, y, TealDim); }
    }

    private void CellFill(Vector2Int cell, Color32 c)
    {
        int x0 = Fx + cell.x * Cell, y0 = Fy + cell.y * Cell;
        for (int dy = 0; dy < Cell; dy++) for (int dx = 0; dx < Cell; dx++) Set(x0 + dx, y0 + dy, c);
    }

    private void DrawHeader()
    {
        Text(px, score.ToString("0000"), 1, 27, White);
        string hi = "HI " + Mathf.Max(hiScore, score).ToString("0000");
        Text(px, hi, 48 - TextWidth(hi) - 1, 27, score > hiScore ? Amber : Teal);
    }

    private void DrawPlay()
    {
        Clear();
        DrawFieldFrame();
        DrawHeader();
        for (int i = snake.Count - 1; i >= 0; i--)
        {
            var c = i == 0 ? White : (i >= snake.Count - 2 ? TealDim : Teal);
            CellFill(snake[i], c);
        }
        bool blink = (Time.frameCount % 12) < 7;
        CellFill(food, blink ? Amber : new Color32(140, 95, 40, 255));
        Scanlines(0, 31);
        ApplyCanvas(1.2f);
    }

    private void DrawCountdown()
    {
        Clear();
        DrawFieldFrame();
        DrawHeader();
        string title = "LINE SNAKE";
        Text(px, title, (48 - TextWidth(title)) / 2, 20, Teal);                      // 第 20~24 行
        int n = 3 - Mathf.Min(2, Mathf.FloorToInt(stateTimer));
        string digit = n.ToString();
        Text(px, digit, (48 - TextWidth(digit, 3)) / 2, 3, Amber, 3);               // 3 倍大字占第 3~17 行，和标题不叠
        Scanlines(0, 31);
        ApplyCanvas(1.2f);
    }

    private void DrawResult()
    {
        if (glitching)
        {
            // 屏幕抽一下：满屏噪点，几帧后恢复
            var rng = new System.Random(Time.frameCount);
            for (int i = 0; i < px.Length; i++) { byte v = (byte)(rng.Next(0, 2) == 0 ? 0 : 200); px[i] = new Color32((byte)(v / 3), v, (byte)(v * 0.8f), 255); }
            ApplyCanvas(1.2f);
            return;
        }
        Clear();
        DrawHeader();
        string over = newRecord ? "NEW RECORD" : "GAME OVER";
        Text(px, over, (48 - TextWidth(over)) / 2, 20, newRecord ? Amber : White);
        string sc = "SCORE " + score.ToString("0000");
        Text(px, sc, (48 - TextWidth(sc)) / 2, 13, Teal);
        string info = rewardedThisGame ? "TOKEN OUT" : (score >= rewardScore ? "NO TOKEN LEFT" : "NEED " + rewardScore + " FOR TOKEN");
        Text(px, info, (48 - TextWidth(info)) / 2, 7, rewardedThisGame ? Amber : TealDim);
        string hint = "PRESS E";
        Text(px, hint, (48 - TextWidth(hint)) / 2, 1, TealDim);
        Scanlines(0, 31);
        ApplyCanvas(1.2f);
    }

    // ------------------------------------------------------------------ 声音（程序合成，零素材）

    private void PlayTone(float freq, float seconds, float volume)
    {
        if (sfx == null) return;
        int sr = AudioSettings.outputSampleRate;
        int n = Mathf.Max(1, (int)(sr * seconds));
        var clip = AudioClip.Create("arcade_tone_" + freq.ToString("F0"), n, 1, sr, false);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((seconds - t) / (seconds * 0.6f));
            float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t)) * 0.6f + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.2f;
            data[i] = square * env * volume * 0.35f;
        }
        clip.SetData(data, 0);
        sfx.PlayOneShot(clip, 1f);
        Destroy(clip, seconds + 0.5f);   // 播完就销毁，不留 AudioClip
    }

    // ------------------------------------------------------------------ 测试钩子（PT_Snake 用；正常游玩不调用）

    public void DebugSkipCountdown() { state = State.Playing; stateTimer = 0f; tickTimer = 0f; RefreshLabel(); }
    public void DebugTurn(int dx, int dy) { QueueTurn(new Vector2Int(dx, dy)); }
    public void DebugTick() { if (state == State.Playing) Tick(); }
    public void DebugPlaceFood(int x, int y) { food = new Vector2Int(x, y); }
    public void DebugSetScore(int s) { score = s; }
    public void DebugSetSnake(int x, int y, int len, int dx, int dy)
    {
        snake.Clear();
        for (int i = 0; i < len; i++) snake.Add(new Vector2Int(x - dx * i, y - dy * i));
        dir = new Vector2Int(dx, dy); lastQueued = dir; turns.Clear();
    }
    public string DebugState()
    {
        return "state=" + state + " score=" + score + " len=" + snake.Count + " dir=" + dir + " head=" + (snake.Count > 0 ? snake[0].ToString() : "-")
            + " food=" + food + " rewarded=" + rewardedThisVisit + " locked=" + PlayerInputGate.Locked + " lockedByMe=" + lockedByMe
            + " label=" + (label != null ? label.Text : "?");
    }
    public GameObject LastReward { get { return lastReward; } }
}
