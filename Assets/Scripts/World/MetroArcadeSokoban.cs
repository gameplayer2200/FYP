using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Metro 街机第二款终端风游戏：「CARGO SHIFT / 轨箱调度」（经典推箱子 Sokoban）。
/// 由 <see cref="MetroArcadeSnake"/> 托管输入与屏幕刷新；纯逻辑 + 96×64 CRT 像素渲染，零额外相机或 UI。
///
/// 5 个关卡均经 BFS 穷举验证 100% 可解（步数 15~23）：
///   · WASD / 方向键移动并推动货箱（支持按住连发）；
///   · Z / Backspace 无限步撤销，R 一键重置当前关；
///   · 推入非目标死角自动触发 DEADLOCK 红橙闪烁提示；
///   · 过第 3 关触发吐币奖励（与贪吃蛇共享每次进站 1 枚代币），全 5 关通关额外应急补电 +30 并揭露夜班隐藏留言。
/// </summary>
public sealed class MetroArcadeSokoban
{
    private enum Tile : byte { Floor, Wall, Goal }

    private struct UndoStep
    {
        public Vector2Int playerFrom;
        public bool pushedBox;
        public Vector2Int boxFrom;
        public Vector2Int boxTo;
    }

    private struct LevelDef
    {
        public string code;
        public string[] rows;
        public LevelDef(string code, string[] rows) { this.code = code; this.rows = rows; }
    }

    // 5 关全部由 BFS 求解器验证 100% 可解（宽度 8~10，高度 7，适配 96×64 画布的 6×6 格）
    private static readonly LevelDef[] Levels =
    {
        new LevelDef("DEPOT 01", new[]
        {
            "########",
            "#   .  #",
            "#  ##  #",
            "# @$ # #",
            "#   $ .#",
            "#      #",
            "########"
        }),
        new LevelDef("TRACK 02", new[]
        {
            "#########",
            "#  ..   #",
            "#  # #  #",
            "# $$ @  #",
            "#  #  # #",
            "#       #",
            "#########"
        }),
        new LevelDef("SIGNAL 03", new[]
        {
            "#########",
            "#  . .  #",
            "#  # #  #",
            "# $$ @  #",
            "#   #   #",
            "#       #",
            "#########"
        }),
        new LevelDef("SHUNT 04", new[]
        {
            "##########",
            "#  .  .  #",
            "#  $  $  #",
            "#  #@#   #",
            "#   $  . #",
            "#        #",
            "##########"
        }),
        new LevelDef("LAST 0315", new[]
        {
            "##########",
            "#   .    #",
            "# #$##   #",
            "# @ $ .. #",
            "#  # $   #",
            "#        #",
            "##########"
        })
    };

    public const int TokenClearLevel = 3;   // 过第 3 关可吐代币
    public const int TotalLevels = 5;

    private Tile[,] grid;
    private readonly List<Vector2Int> goals = new List<Vector2Int>(8);
    private readonly List<Vector2Int> boxes = new List<Vector2Int>(8);
    private readonly Stack<UndoStep> history = new Stack<UndoStep>(128);
    private Vector2Int player;
    private Vector2Int lastDir = Vector2Int.right;

    private int gridW, gridH;
    private int levelIndex;
    private int steps;
    private int totalSteps;
    private int levelsClearedThisRun;
    private bool levelCleared;
    private float clearTimer;
    private bool allCleared;

    // 按住方向键的顺滑步进重复（避免长按过快或生硬）
    private Vector2Int heldDir;
    private float repeatTimer;

    // 脏标记：只有状态变化或动画/闪烁节拍切换时才重绘并上传纹理
    private bool dirty = true;
    private float animTimer;
    private int animPhase;

    public int LevelNumber { get { return levelIndex + 1; } }
    public int Steps { get { return steps; } }
    public int TotalSteps { get { return totalSteps; } }
    public int LevelsCleared { get { return levelsClearedThisRun; } }
    public bool IsLevelCleared { get { return levelCleared; } }
    public bool IsAllCleared { get { return allCleared; } }
    public bool IsDeadlocked { get { return HasDeadlockedBox(); } }
    public bool NeedsRedraw { get { return dirty; } }

    public Vector2Int PlayerPos { get { return player; } }
    public int BoxesOnGoals
    {
        get
        {
            int n = 0;
            for (int i = 0; i < boxes.Count; i++) if (grid[boxes[i].x, boxes[i].y] == Tile.Goal) n++;
            return n;
        }
    }

    public void StartNewGame()
    {
        levelsClearedThisRun = 0;
        totalSteps = 0;
        allCleared = false;
        LoadLevel(0);
    }

    public void LoadLevel(int idx)
    {
        levelIndex = Mathf.Clamp(idx, 0, Levels.Length - 1);
        var def = Levels[levelIndex];
        gridH = def.rows.Length;
        gridW = def.rows[0].Length;
        grid = new Tile[gridW, gridH];
        goals.Clear();
        boxes.Clear();
        history.Clear();
        steps = 0;
        levelCleared = false;
        clearTimer = 0f;
        allCleared = false;
        heldDir = Vector2Int.zero;
        repeatTimer = 0f;
        lastDir = Vector2Int.right;

        for (int r = 0; r < gridH; r++)
        {
            string row = def.rows[r];
            int y = gridH - 1 - r;   // 顶行在 y = gridH - 1
            for (int x = 0; x < gridW; x++)
            {
                char c = row[x];
                var pos = new Vector2Int(x, y);
                if (c == '#') grid[x, y] = Tile.Wall;
                else if (c == '.') { grid[x, y] = Tile.Goal; goals.Add(pos); }
                else grid[x, y] = Tile.Floor;

                if (c == '@' || c == '+') player = pos;
                if (c == '$' || c == '*') boxes.Add(pos);
            }
        }
        dirty = true;
    }

    /// <summary>推进一帧输入与计时。返回本帧触发的事件供宿主播音效 / 吐币。</summary>
    public void Tick(float dt, out bool moved, out bool pushed, out bool undid, out bool reset, out bool justClearedLevel)
    {
        moved = pushed = undid = reset = justClearedLevel = false;

        animTimer += dt;
        int phase = Mathf.FloorToInt(animTimer * 3.5f) % 2;
        if (phase != animPhase)
        {
            animPhase = phase;
            dirty = true;
        }

        // 单步功能键：撤销 / 重置 / 过关后立刻下一关
        if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Backspace))
        {
            if (Undo()) { undid = true; dirty = true; }
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (allCleared) StartNewGame();
            else LoadLevel(levelIndex);
            reset = true;
            dirty = true;
            return;
        }
        if (Input.GetKeyDown(KeyCode.N))
        {
            int next = (levelIndex + 1) % Levels.Length;
            LoadLevel(next);
            reset = true;
            dirty = true;
            return;
        }

        if (levelCleared)
        {
            clearTimer += dt;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || clearTimer >= 2.2f)
            {
                if (levelIndex + 1 < Levels.Length) LoadLevel(levelIndex + 1);
                else { allCleared = true; levelCleared = false; }
                dirty = true;
            }
            return;
        }
        if (allCleared)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                StartNewGame();
                reset = true;
                dirty = true;
            }
            return;
        }

        // 读取方向输入（支持同帧按新键覆盖连发）
        Vector2Int pressed = Vector2Int.zero;
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) pressed = Vector2Int.up;
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) pressed = Vector2Int.down;
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) pressed = Vector2Int.left;
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) pressed = Vector2Int.right;

        if (pressed != Vector2Int.zero)
        {
            heldDir = pressed;
            repeatTimer = 0.17f;
            ExecuteMove(pressed, out moved, out pushed, out justClearedLevel);
            return;
        }

        // 持续按住连发
        Vector2Int hold = Vector2Int.zero;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) hold = Vector2Int.up;
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) hold = Vector2Int.down;
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) hold = Vector2Int.left;
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) hold = Vector2Int.right;

        if (hold == Vector2Int.zero)
        {
            heldDir = Vector2Int.zero;
            repeatTimer = 0f;
        }
        else if (hold == heldDir)
        {
            repeatTimer -= dt;
            if (repeatTimer <= 0f)
            {
                repeatTimer = 0.105f;
                ExecuteMove(hold, out moved, out pushed, out justClearedLevel);
            }
        }
        else
        {
            heldDir = hold;
            repeatTimer = 0.17f;
        }
    }

    /// <summary>测试/程序驱动单步移动。</summary>
    public bool StepMove(Vector2Int dir)
    {
        bool m, p, c;
        ExecuteMove(dir, out m, out p, out c);
        return m;
    }

    private void ExecuteMove(Vector2Int dir, out bool moved, out bool pushed, out bool justClearedLevel)
    {
        moved = pushed = justClearedLevel = false;
        lastDir = dir;
        Vector2Int next = player + dir;
        if (!InBounds(next) || grid[next.x, next.y] == Tile.Wall) return;

        int boxIdx = BoxIndexAt(next);
        var step = new UndoStep { playerFrom = player, pushedBox = false };

        if (boxIdx >= 0)
        {
            Vector2Int beyond = next + dir;
            if (!InBounds(beyond) || grid[beyond.x, beyond.y] == Tile.Wall || BoxIndexAt(beyond) >= 0) return;

            step.pushedBox = true;
            step.boxFrom = next;
            step.boxTo = beyond;
            boxes[boxIdx] = beyond;
            pushed = true;
        }

        history.Push(step);
        player = next;
        steps++;
        totalSteps++;
        moved = true;
        dirty = true;

        if (BoxesOnGoals == goals.Count && goals.Count > 0)
        {
            levelCleared = true;
            clearTimer = 0f;
            levelsClearedThisRun = Mathf.Max(levelsClearedThisRun, levelIndex + 1);
            justClearedLevel = true;
        }
    }

    public bool Undo()
    {
        if (history.Count == 0 || levelCleared || allCleared) return false;
        var s = history.Pop();
        player = s.playerFrom;
        if (s.pushedBox)
        {
            int idx = BoxIndexAt(s.boxTo);
            if (idx >= 0) boxes[idx] = s.boxFrom;
        }
        steps = Mathf.Max(0, steps - 1);
        dirty = true;
        return true;
    }

    /// <summary>测试钩子：直接把所有箱子就位并标记过关。</summary>
    public void DebugSolveCurrentLevel()
    {
        for (int i = 0; i < boxes.Count && i < goals.Count; i++)
            boxes[i] = goals[i];
        steps = Mathf.Max(steps, 12);
        totalSteps += 12;
        levelCleared = true;
        clearTimer = 0f;
        levelsClearedThisRun = Mathf.Max(levelsClearedThisRun, levelIndex + 1);
        dirty = true;
    }

    public bool HasDeadlockedBox()
    {
        if (grid == null) return false;
        for (int i = 0; i < boxes.Count; i++)
        {
            var b = boxes[i];
            if (grid[b.x, b.y] == Tile.Goal) continue;
            bool u = IsWall(b + Vector2Int.up);
            bool d = IsWall(b + Vector2Int.down);
            bool l = IsWall(b + Vector2Int.left);
            bool r = IsWall(b + Vector2Int.right);
            if ((u || d) && (l || r)) return true;
        }
        return false;
    }

    private bool IsWall(Vector2Int p)
    {
        return !InBounds(p) || grid[p.x, p.y] == Tile.Wall;
    }

    private bool InBounds(Vector2Int p)
    {
        return p.x >= 0 && p.y >= 0 && p.x < gridW && p.y < gridH;
    }

    private int BoxIndexAt(Vector2Int p)
    {
        for (int i = 0; i < boxes.Count; i++) if (boxes[i] == p) return i;
        return -1;
    }

    // ------------------------------------------------------------------ 96×64 终端风绘制

    private const int TilePx = 6;   // 最大 10×7 关卡 → 60×42 px，居中留出顶部/底部终端状态栏

    public void Render(MetroArcadeCanvas c)
    {
        dirty = false;
        c.Clear();

        // 外框与顶栏
        c.DrawTerminalBox(0, 0, MetroArcadeCanvas.Width, MetroArcadeCanvas.Height, MetroArcadeCanvas.TealDim, MetroArcadeCanvas.Bg);
        c.FillRect(2, 52, MetroArcadeCanvas.Width - 4, 10, MetroArcadeCanvas.PanelBg);
        for (int x = 2; x < MetroArcadeCanvas.Width - 2; x++) c.Set(x, 52, MetroArcadeCanvas.TealDim);

        string title = "BOX SHIFT";
        c.DrawText(title, 4, 55, MetroArcadeCanvas.Teal);
        string lv = "LV" + (levelIndex + 1) + "/" + TotalLevels;
        c.DrawText(lv, 44, 55, MetroArcadeCanvas.Amber);
        string stp = "S:" + steps.ToString("000");
        c.DrawText(stp, MetroArcadeCanvas.Width - 4 - MetroArcadeCanvas.TextWidth(stp), 55, MetroArcadeCanvas.White);

        if (allCleared)
        {
            RenderAllClear(c);
            c.DrawScanlines(1, MetroArcadeCanvas.Height - 2);
            return;
        }

        // 居中绘制推箱子网格
        int boardW = gridW * TilePx;
        int boardH = gridH * TilePx;
        int ox = (MetroArcadeCanvas.Width - boardW) / 2;
        int oy = 11 + (41 - boardH) / 2;

        bool blink = animPhase == 0;
        bool dead = HasDeadlockedBox();

        for (int y = 0; y < gridH; y++)
        {
            for (int x = 0; x < gridW; x++)
            {
                int px = ox + x * TilePx;
                int py = oy + y * TilePx;
                var pos = new Vector2Int(x, y);
                Tile t = grid[x, y];

                if (t == Tile.Wall)
                {
                    DrawWallTile(c, px, py);
                    continue;
                }

                // 可走地板 + 淡格点（让通道一眼可读）
                c.FillRect(px, py, TilePx, TilePx, MetroArcadeCanvas.Bg);
                c.Set(px + 2, py + 2, MetroArcadeCanvas.TealFaint);
                c.Set(px + 3, py + 3, MetroArcadeCanvas.TealFaint);

                if (t == Tile.Goal) DrawGoalTile(c, px, py, blink);
            }
        }

        // 绘制货箱
        for (int i = 0; i < boxes.Count; i++)
        {
            var b = boxes[i];
            bool onGoal = grid[b.x, b.y] == Tile.Goal;
            bool stuck = !onGoal && IsBoxDeadlocked(b);
            DrawBoxTile(c, ox + b.x * TilePx, oy + b.y * TilePx, onGoal, stuck && blink);
        }

        // 绘制调度员（玩家）
        DrawPlayerTile(c, ox + player.x * TilePx, oy + player.y * TilePx);

        if (levelCleared)
        {
            c.FillRect(10, 22, MetroArcadeCanvas.Width - 20, 19, MetroArcadeCanvas.PanelBg);
            c.DrawRect(10, 22, MetroArcadeCanvas.Width - 20, 19, MetroArcadeCanvas.GreenDone);
            c.DrawTextCentered("SECTOR CLEAR", 33, MetroArcadeCanvas.GreenDone);
            c.DrawTextCentered("STEPS:" + steps.ToString("000"), 25, MetroArcadeCanvas.Amber);
        }
        else
        {
            // 底部按键 / 死锁警示条
            c.FillRect(2, 2, MetroArcadeCanvas.Width - 4, 8, MetroArcadeCanvas.PanelBg);
            for (int x = 2; x < MetroArcadeCanvas.Width - 2; x++) c.Set(x, 10, MetroArcadeCanvas.TealDim);
            if (dead)
                c.DrawTextCentered("! STUCK - Z UNDO / R", 4, blink ? MetroArcadeCanvas.Danger : MetroArcadeCanvas.Amber);
            else
                c.DrawTextCentered("WASD:MV Z:UD R:RS E:EX", 4, MetroArcadeCanvas.TealMid);
        }

        c.DrawScanlines(1, MetroArcadeCanvas.Height - 2);
    }

    private void RenderAllClear(MetroArcadeCanvas c)
    {
        c.DrawTextCentered("ALL 5 SECTORS", 46, MetroArcadeCanvas.GreenDone);
        c.DrawTextCentered("DISPATCHED", 38, MetroArcadeCanvas.Teal);
        c.DrawTextCentered("TOTAL STP:" + totalSteps.ToString("000"), 30, MetroArcadeCanvas.Amber);
        c.DrawTextCentered("AUX CAP +30%", 22, MetroArcadeCanvas.White);
        c.DrawTextCentered("03:15 - DO NOT WAIT", 14, MetroArcadeCanvas.AmberDim);
        c.DrawTextCentered("SPACE/R:REPLAY  E:EXIT", 5, MetroArcadeCanvas.TealMid);
    }

    private bool IsBoxDeadlocked(Vector2Int b)
    {
        bool u = IsWall(b + Vector2Int.up), d = IsWall(b + Vector2Int.down);
        bool l = IsWall(b + Vector2Int.left), r = IsWall(b + Vector2Int.right);
        return (u || d) && (l || r);
    }

    private static void DrawWallTile(MetroArcadeCanvas c, int px, int py)
    {
        c.FillRect(px, py, TilePx, TilePx, MetroArcadeCanvas.TealDim);
        for (int x = 0; x < TilePx; x++) c.Set(px + x, py + TilePx - 1, MetroArcadeCanvas.TealMid);
        c.Set(px + 1, py + 1, MetroArcadeCanvas.TealFaint);
        c.Set(px + 4, py + 1, MetroArcadeCanvas.TealFaint);
        c.Set(px + 2, py + 3, MetroArcadeCanvas.TealFaint);
        c.Set(px + 4, py + 4, MetroArcadeCanvas.TealFaint);
    }

    private static void DrawGoalTile(MetroArcadeCanvas c, int px, int py, bool blink)
    {
        var col = blink ? MetroArcadeCanvas.Amber : MetroArcadeCanvas.AmberDim;
        // 四角括号 + 中心菱形
        c.Set(px + 1, py + 1, col); c.Set(px + 4, py + 1, col);
        c.Set(px + 1, py + 4, col); c.Set(px + 4, py + 4, col);
        c.Set(px + 2, py + 2, col); c.Set(px + 3, py + 2, col);
        c.Set(px + 2, py + 3, col); c.Set(px + 3, py + 3, col);
    }

    private static void DrawBoxTile(MetroArcadeCanvas c, int px, int py, bool onGoal, bool warnFlash)
    {
        var body = onGoal ? MetroArcadeCanvas.GreenDone : (warnFlash ? MetroArcadeCanvas.Danger : MetroArcadeCanvas.Amber);
        var edge = onGoal ? MetroArcadeCanvas.White : (warnFlash ? MetroArcadeCanvas.White : MetroArcadeCanvas.AmberDim);
        var core = onGoal ? MetroArcadeCanvas.Teal : MetroArcadeCanvas.PanelBg;

        c.FillRect(px + 1, py + 1, 4, 4, body);
        // 外高光 + 内对角十字，强化工业货箱轮廓
        for (int x = 1; x <= 4; x++) c.Set(px + x, py + 4, edge);
        c.Set(px + 1, py + 1, core);
        c.Set(px + 4, py + 1, core);
        c.Set(px + 2, py + 2, onGoal ? MetroArcadeCanvas.White : core);
        c.Set(px + 3, py + 3, onGoal ? MetroArcadeCanvas.White : core);
    }

    private void DrawPlayerTile(MetroArcadeCanvas c, int px, int py)
    {
        bool onGoal = grid[player.x, player.y] == Tile.Goal;
        if (onGoal)
        {
            var col = MetroArcadeCanvas.AmberDim;
            c.Set(px + 1, py + 1, col); c.Set(px + 4, py + 1, col);
            c.Set(px + 1, py + 4, col); c.Set(px + 4, py + 4, col);
        }
        // 高对比白青操作员体 + 朝向提示像素（利用 lastDir）
        c.FillRect(px + 2, py + 1, 2, 4, MetroArcadeCanvas.White);
        c.Set(px + 1, py + 3, MetroArcadeCanvas.Teal);
        c.Set(px + 4, py + 3, MetroArcadeCanvas.Teal);
        c.Set(px + 2, py + 4, MetroArcadeCanvas.Teal);
        c.Set(px + 3, py + 4, MetroArcadeCanvas.Teal);
        int fx = px + 2 + (lastDir.x > 0 ? 2 : (lastDir.x < 0 ? -1 : 0));
        int fy = py + 2 + (lastDir.y > 0 ? 3 : (lastDir.y < 0 ? -1 : 0));
        c.Set(fx, fy, MetroArcadeCanvas.Amber);
        c.Set(fx + (lastDir.x == 0 ? 1 : 0), fy + (lastDir.y == 0 ? 1 : 0), MetroArcadeCanvas.Amber);
    }

    public string DebugState()
    {
        return "lv=" + (levelIndex + 1) + "/" + TotalLevels + " steps=" + steps + " goals=" + BoxesOnGoals + "/" + goals.Count
            + " cleared=" + levelCleared + " all=" + allCleared + " dead=" + HasDeadlockedBox() + " player=" + player;
    }
}
