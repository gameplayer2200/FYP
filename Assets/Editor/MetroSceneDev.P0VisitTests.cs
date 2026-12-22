using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Metro 异世界开发工具（分部 4/4）：P0 波 Play 模式验收——P1-5 重访重武装（PT_VisitReset）与 P0-1 门阈回拉（PT_ThresholdPullback）。
/// 用法：Play 下经 execute_code 调 `return MetroSceneDev.PT_VisitReset();` / `return MetroSceneDev.PT_ThresholdPullback();`。
/// PT_ThresholdPullback 是两段式：第一次调用 = 前置检查 + 走 ExtractionClock.OnLocked 真实路径触发，返回 phase=triggered；
/// ≥ 9 s（scaled time）后再调一次 = 断言（提示 / 信标变色与还原 / 8 s 后进瘫倒管线 / 电量归零），返回 phase=verify。
/// 期间靠 EditorApplication.update 轮询记录 HintToast 与信标颜色，所以晚一点再调也不会漏证据。
/// </summary>
public static partial class MetroSceneDev
{
    private const BindingFlags P0PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
    private const BindingFlags P0PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

    /// <summary>安全岛上、站厅层、MetroBlackout 判定盒内（与 PT_FastBlackout 同一落点，y 含 +93.9 抬高；离归途门 16 m，不进门洞触发带）。</summary>
    private static readonly Vector3 P0MetroStand = new Vector3(-41f, 94.2f, 150f);

    private static object P0Read(object owner, string field)
    {
        if (owner == null) return null;
        var f = owner.GetType().GetField(field, P0PrivateInstance);
        return f != null ? f.GetValue(owner) : null;
    }

    private static bool P0Write(object owner, string field, object value)
    {
        if (owner == null) return false;
        var f = owner.GetType().GetField(field, P0PrivateInstance);
        if (f == null) return false;
        f.SetValue(owner, value);
        return true;
    }

    private static object P0ReadStatic(Type type, string field)
    {
        var f = type.GetField(field, P0PrivateStatic);
        return f != null ? f.GetValue(null) : null;
    }

    /// <summary>HintToast 当前文案（静态 message，过期后仍保留到被覆盖——只做证据读数，不改它）。</summary>
    private static string P0ToastText()
    {
        return P0ReadStatic(typeof(HintToast), "message") as string;
    }

    /// <summary>某实例是否已订阅某静态事件（按委托 Target 比对）。</summary>
    private static bool P0IsSubscribed(Type ownerType, string eventName, object subscriber)
    {
        var d = P0ReadStatic(ownerType, eventName) as Delegate;
        if (d == null || subscriber == null) return false;
        foreach (var inv in d.GetInvocationList())
            if (inv.Target == subscriber) return true;
        return false;
    }

    private static string P0Bool(bool ok)
    {
        return ok ? "✓" : "✗";
    }

    // ------------------------------------------------------------------ P1-5 重访重武装

    /// <summary>
    /// A. 事件复位：把街机「本次代币已兑」与暗影「堵路提示已弹」置真 → 手动 Invoke MetroBlackout.OnVisitBegin → 两者必须复位，
    ///    且事件确有这两家订阅（否则「复位」只是 Awake 的初值）。
    /// B. 真实上升沿：制造「停电中重进站」（已熄 2 组、timer 只差 5 s 到点、人从站外进来），反射驱动 MetroBlackout.Update 一帧
    ///    → timer 必须夹到 segmentInterval − 10，HintToast 弹一句提示。测完把 killedCount / timer / 环境耗电 / 玩家位置全部还原。
    /// </summary>
    public static string PT_VisitReset()
    {
        if (!Application.isPlaying) return "FAIL: PT_VisitReset 需要 Play 模式（订阅发生在 OnEnable，编辑态不跑）";
        var sb = new StringBuilder();
        bool pass = true;

        // ---------- A. 事件复位 ----------
        var arcade = UnityEngine.Object.FindObjectOfType<MetroArcadeSnake>(true);
        var stalker = UnityEngine.Object.FindObjectOfType<MetroShadowStalker>(true);
        if (arcade == null) return "FAIL: 场景里没有 MetroArcadeSnake";
        if (stalker == null) return "FAIL: 场景里没有 MetroShadowStalker";

        var onVisit = P0ReadStatic(typeof(MetroBlackout), "OnVisitBegin") as Action;
        bool subArcade = P0IsSubscribed(typeof(MetroBlackout), "OnVisitBegin", arcade);
        bool subStalker = P0IsSubscribed(typeof(MetroBlackout), "OnVisitBegin", stalker);

        bool setRewarded = P0Write(arcade, "rewardedThisVisit", true);
        bool setBlock = P0Write(stalker, "blockHintShown", true);
        sb.AppendLine("A.pre : rewardedThisVisit=" + arcade.RewardedThisVisit + " blockHintShown=" + P0Read(stalker, "blockHintShown")
            + " (arcade.active=" + arcade.isActiveAndEnabled + " stalker.active=" + stalker.isActiveAndEnabled + ")");

        if (onVisit == null)
            return "FAIL: MetroBlackout.OnVisitBegin 没有任何订阅者——街机 / 暗影的 OnEnable 订阅没成立\n" + sb;
        onVisit.Invoke();

        bool rewardedAfter = arcade.RewardedThisVisit;
        bool blockAfter = (bool)P0Read(stalker, "blockHintShown");
        var label = P0Read(arcade, "label") as InteractionLabel;
        sb.AppendLine("A.post: rewardedThisVisit=" + rewardedAfter + " blockHintShown=" + blockAfter
            + " label=" + (label != null ? label.Text : "null"));
        sb.AppendLine("A.sub : arcade=" + P0Bool(subArcade) + " stalker=" + P0Bool(subStalker)
            + " total=" + onVisit.GetInvocationList().Length);
        pass &= setRewarded && setBlock && subArcade && subStalker && !rewardedAfter && !blockAfter;

        // ---------- B. 真实上升沿：停电中重进站的 timer 夹值 + 提示 ----------
        var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        var root = PlayerRef.Root;
        if (mb == null) sb.AppendLine("B.skip: 场景里没有 MetroBlackout");
        else if (root == null) sb.AppendLine("B.skip: 没有 PlayerRef.Root");
        else
        {
            var update = typeof(MetroBlackout).GetMethod("Update", P0PrivateInstance);
            int savedKilled = mb.KilledGroups;
            float savedTimer = (float)P0Read(mb, "timer");
            bool savedInZone = mb.PlayerInZone;
            Vector3 savedPos = root.position;
            Quaternion savedRot = root.rotation;
            float interval = (float)P0Read(mb, "segmentInterval");
            float grace = (float)P0Read(mb, "revisitGraceSeconds");
            string hintTemplate = P0Read(mb, "revisitBlackoutHint") as string;
            float cap = Mathf.Max(0f, interval - grace);
            var bs = BatterySystem.Instance;
            object savedDrain = bs != null ? P0Read(bs, "ambientDrain") : null;

            // 制造「停电中重进站」：已熄 2 组、timer 只差 5 s 就到点、人从站外进来
            P0Write(mb, "killedCount", 2);
            P0Write(mb, "timer", interval - 5f);
            P0Write(mb, "playerInZone", false);
            PlayerRef.Teleport(P0MetroStand, savedRot);
            float timerBefore = (float)P0Read(mb, "timer");
            update.Invoke(mb, null);   // 这一帧 = PlayerInZone false→true 上升沿 → HandleVisitBegin
            float timerAfter = (float)P0Read(mb, "timer");
            bool inZoneAfter = mb.PlayerInZone;
            string toast = P0ToastText();
            string expectedHint = string.IsNullOrEmpty(hintTemplate) ? null : string.Format(hintTemplate, Mathf.RoundToInt(grace));

            // 还原（别把测试用的「已熄 2 组」和环境耗电留给后续验收）
            P0Write(mb, "killedCount", savedKilled);
            P0Write(mb, "timer", savedTimer);
            P0Write(mb, "playerInZone", savedInZone);
            if (bs != null && savedDrain != null) P0Write(bs, "ambientDrain", savedDrain);
            PlayerRef.Teleport(savedPos, savedRot);

            bool clampOk = inZoneAfter && timerBefore > cap && timerAfter >= cap - 0.001f && timerAfter <= cap + 0.25f;
            bool hintOk = !string.IsNullOrEmpty(expectedHint) && toast == expectedHint;
            sb.AppendLine("B.rise: inZone false→" + inZoneAfter + " timer " + timerBefore.ToString("F1") + " → " + timerAfter.ToString("F1")
                + " (cap=" + cap.ToString("F1") + " +dt) " + P0Bool(clampOk));
            sb.AppendLine("B.hint: toast=" + (toast ?? "null") + " " + P0Bool(hintOk));
            sb.AppendLine("B.restore: killed=" + savedKilled + " timer=" + savedTimer.ToString("F1") + " player→" + savedPos.ToString("F1"));
            pass &= clampOk && hintOk;
        }

        return (pass ? "PASS" : "FAIL") + ": PT_VisitReset\n" + sb;
    }

    // ------------------------------------------------------------------ P0-1 门阈回拉（两段式）

    private static bool p0PullbackActive;
    private static float p0PullbackStart = -1f;
    private static MetroThresholdPullback p0Pullback;
    private static bool p0RuntimeMounted;
    private static Color p0WarmColor;
    private static float p0WarmIntensity;
    private static bool p0HadBeacon;
    private static float p0BatteryBefore;
    private static bool p0ToastSeen;
    private static bool p0ColorShiftSeen;
    private static bool p0Fired, p0Collapse, p0Running;
    private static float p0BatteryAfter = -1f, p0HintAt = -1f;
    private static string p0LastHint;
    private static EditorApplication.CallbackFunction p0Poller;

    /// <summary>每编辑器帧抄一份回拉状态：Metro 直开的会话瘫倒后会整场景切回实验室、把本组件连同 Metro 一起卸掉，证据得先留下。</summary>
    private static void P0PollPullback()
    {
        if (!p0PullbackActive || p0Pullback == null)
        {
            if (p0Poller != null) { EditorApplication.update -= p0Poller; p0Poller = null; }
            return;
        }
        var p = p0Pullback;
        p0Fired = p.Fired;
        p0Collapse = p.CollapseTriggered;
        p0Running = p.IsRunning;
        p0BatteryAfter = p.BatteryAfterDrain;
        p0HintAt = p.HintShownAt;
        p0LastHint = p.LastHint;
        if (!p0ToastSeen && P0ToastText() == p.HintText) p0ToastSeen = true;
        var l = p.Beacon;
        if (!p0ColorShiftSeen && l != null && ColorDistance(l.color, p0WarmColor) > 0.05f) p0ColorShiftSeen = true;
        if (p0Fired && !p0Running)
        {
            EditorApplication.update -= p0Poller;
            p0Poller = null;
        }
    }

    private static float ColorDistance(Color a, Color b)
    {
        return Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b));
    }

    /// <summary>
    /// P0-1 门阈回拉验收（两段式）。第一次调用：
    ///   ① 前置：Play 模式、玩家在 Metro（不在就瞬移到安全岛并 NotifyCrossed("Metro")，与穿门尾段同一写法）、GamePause.Paused==false、
    ///      组件存在（场景没挂就在 MetroBlackout 物体上运行时补一个，输出里标 runtime-mounted）、电量 &gt; 0 且未瘫倒；
    ///   ② 触发：ExtractionClock.Reset → Arm(0.5) → Tick(1)，即归零 → OnLocked 的真实路径（ExtractionTimer 锁门 + 本脚本回拉）；
    ///   ③ 立刻断言 IsRunning、订阅成立、守卫 PlayerInMetro、记录信标暖橙快照。
    /// 第二次调用（≥ duration + 0.5 s 后）：断言 Fired / CollapseTriggered / BatteryAfterDrain==0 / HintToast 出现过 / 信标中途偏锈红并已还原。
    /// </summary>
    public static string PT_ThresholdPullback()
    {
        if (!Application.isPlaying) return "FAIL: PT_ThresholdPullback 需要 Play 模式";
        Application.runInBackground = true;
        var sb = new StringBuilder();

        // —— 第二段：断言（组件可能已随瘫倒的整场景切换被卸掉：p0PullbackActive 仍为真，用轮询抄本断言）——
        if (p0PullbackActive)
        {
            float elapsed = Time.time - p0PullbackStart;
            float need = (p0Pullback != null ? p0Pullback.DurationSeconds : 8f) + 0.5f;
            if (elapsed < need)
                return "pending: PT_ThresholdPullback 已触发 " + elapsed.ToString("F1") + " s / 需 " + need.ToString("F1")
                    + " s（scaled；paused=" + GamePause.Paused + " running=" + p0Running + "）——稍后再调一次";
            return P0VerifyPullback(sb, elapsed);
        }
        p0PullbackActive = false;
        if (p0Poller != null) { EditorApplication.update -= p0Poller; p0Poller = null; }

        // —— 第一段：前置 + 触发 ——
        bool pass = true;
        var root = PlayerRef.Root;
        if (root == null) return "FAIL: 没有 PlayerRef.Root（玩家未就绪）";
        if (GamePause.Paused) return "FAIL: GamePause.Paused==true（编辑器失焦自动暂停？）——恢复后重试；回拉走 scaled time，暂停会一直冻结";

        // 玩家在 Metro：不在就瞬移到安全岛 + NotifyCrossed（穿门尾段同款）
        string worldBefore = WorldPresence.Current;
        bool moved = WorldPresence.Current != "Metro";
        if (moved)
        {
            PlayerRef.Teleport(P0MetroStand, root.rotation);
            WorldStreamer.NotifyCrossed("Metro");
            // 让渐熄中枢在同一调用里看到人进站（真实游玩里是下一帧的 Update）：PlayerInZone 门槛与上升沿都走真实代码
            var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
            var mbUpdate = mb != null ? typeof(MetroBlackout).GetMethod("Update", P0PrivateInstance) : null;
            if (mbUpdate != null) mbUpdate.Invoke(mb, null);
        }
        sb.AppendLine("pre: world " + (worldBefore ?? "null") + " → " + WorldPresence.Current + (moved ? " (teleport+NotifyCrossed)" : " (已在站)"));

        // 组件：场景没挂就在渐熄中枢上运行时补一个（挂载由集成任务落场景，这里只保证脚本能验）
        var pullback = UnityEngine.Object.FindObjectOfType<MetroThresholdPullback>(true);
        p0RuntimeMounted = false;
        if (pullback == null)
        {
            var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
            if (mb == null) return "FAIL: 场景里没有 MetroBlackout，也没有 MetroThresholdPullback";
            pullback = mb.gameObject.AddComponent<MetroThresholdPullback>();
            p0RuntimeMounted = true;
        }
        if (!pullback.isActiveAndEnabled) return "FAIL: MetroThresholdPullback 存在但未启用（未订阅 OnLocked）";
        bool subLocked = P0IsSubscribed(typeof(ExtractionClock), "OnLocked", pullback);
        sb.AppendLine("pre: pullback=" + pullback.gameObject.name + (p0RuntimeMounted ? " (runtime-mounted)" : "")
            + " subscribed(OnLocked)=" + P0Bool(subLocked) + " playerInMetro=" + pullback.PlayerInMetro
            + " beacon=" + (pullback.Beacon != null ? pullback.Beacon.name : "null"));

        var bs = BatterySystem.Instance;
        if (bs == null) return "FAIL: 没有 BatterySystem.Instance";
        p0BatteryBefore = bs.Battery;
        sb.AppendLine("pre: battery=" + p0BatteryBefore.ToString("F1") + " dead=" + bs.IsDead + " armed=" + ExtractionClock.Armed + " rem=" + ExtractionClock.Remaining.ToString("F1"));
        if (bs.IsDead || p0BatteryBefore <= 0f) return "FAIL: 电量为 0 或已瘫倒，回拉无电可扣——先充电再测\n" + sb;

        var beacon = pullback.Beacon;
        p0HadBeacon = beacon != null;
        pass &= subLocked && pullback.PlayerInMetro && p0HadBeacon;

        // 真实路径：撤离窗口归零 → OnLocked
        ExtractionClock.Reset();
        ExtractionClock.Arm(0.5f);
        ExtractionClock.Tick(1f);

        bool running = pullback.IsRunning;
        p0Pullback = pullback;
        p0PullbackStart = pullback.StartedAt;
        p0WarmColor = pullback.WarmColor;
        p0WarmIntensity = pullback.WarmIntensity;
        p0ToastSeen = false;
        p0ColorShiftSeen = false;
        p0Fired = pullback.Fired;
        p0Collapse = pullback.CollapseTriggered;
        p0Running = running;
        p0BatteryAfter = pullback.BatteryAfterDrain;
        p0HintAt = pullback.HintShownAt;
        p0LastHint = null;
        sb.AppendLine("fire: OnLocked → running=" + running + " startedAt=" + p0PullbackStart.ToString("F2")
            + " warm=" + p0WarmColor.ToString("F2") + " I=" + p0WarmIntensity.ToString("F2")
            + " toast(t+0)=" + (P0ToastText() ?? "null") + " armed=" + ExtractionClock.Armed + " rem=" + ExtractionClock.Remaining.ToString("F1"));
        pass &= running;

        if (running)
        {
            p0PullbackActive = true;
            if (p0Poller == null)
            {
                p0Poller = P0PollPullback;
                EditorApplication.update += p0Poller;
            }
        }
        sb.AppendLine((running ? "next" : "stop") + ": " + (running ? "≥ " + (pullback.DurationSeconds + 0.5f).ToString("F1") + " s 后再调 PT_ThresholdPullback() 取断言" : "回拉没起：查订阅 / 守卫 / 组件启用"));
        return (pass ? "phase=triggered" : "FAIL") + ": PT_ThresholdPullback\n" + sb;
    }

    private static string P0VerifyPullback(StringBuilder sb, float elapsed)
    {
        bool pass = true;
        var bs = BatterySystem.Instance;
        var p = p0Pullback;
        bool alive = p != null;

        // 回拉自身的记录（轮询抄本优先——组件可能已随整场景切换被卸掉）
        bool fired = p0Fired, collapse = p0Collapse, running = p0Running;
        float batteryAfter = p0BatteryAfter, hintAt = p0HintAt;
        if (alive)
        {
            fired = p.Fired; collapse = p.CollapseTriggered; running = p.IsRunning;
            batteryAfter = p.BatteryAfterDrain; hintAt = p.HintShownAt;
        }

        sb.AppendLine("elapsed=" + elapsed.ToString("F1") + " s (need≥" + (p != null ? p.DurationSeconds + 0.5f : 8.5f).ToString("F1") + ") component=" + (alive ? "alive" : "unloaded(整场景切回实验室)"));
        sb.AppendLine("1. fired(Drain 已调)=" + fired + " " + P0Bool(fired));
        sb.AppendLine("2. collapse(IsDead@Drain)=" + collapse + " " + P0Bool(collapse) + "  batteryAfterDrain=" + batteryAfter.ToString("F2") + " " + P0Bool(batteryAfter <= 0.001f));
        sb.AppendLine("3. hint: seen=" + p0ToastSeen + " shownAt=" + hintAt.ToString("F2") + " text=" + (p0LastHint ?? "null") + " " + P0Bool(p0ToastSeen && hintAt > 0f));
        sb.AppendLine("4. beacon: colorShiftSeen=" + p0ColorShiftSeen + " " + P0Bool(p0ColorShiftSeen || !p0HadBeacon));
        pass &= fired && collapse && batteryAfter <= 0.001f && p0ToastSeen && hintAt > 0f && (p0ColorShiftSeen || !p0HadBeacon);

        if (alive)
        {
            sb.AppendLine("5. running=" + running + " " + P0Bool(!running));
            pass &= !running;
            var l = p.Beacon;
            if (l != null && p0HadBeacon)
            {
                float dc = ColorDistance(l.color, p0WarmColor);
                float di = Mathf.Abs(l.intensity - p0WarmIntensity);
                sb.AppendLine("6. beacon restored: dColor=" + dc.ToString("F3") + " dIntensity=" + di.ToString("F3") + " " + P0Bool(dc < 0.01f && di < 0.01f));
                pass &= dc < 0.01f && di < 0.01f;
            }
            else sb.AppendLine("6. beacon restored: skip (beacon 不在了)");
        }
        else sb.AppendLine("5/6. skip (组件已随 Metro 卸载：瘫倒整场景切回实验室，信标随场景重建)");

        // 现场电量：8 s 刚过应仍在瘫倒（IsDead、电量 0）；晚于 restartDelay(3 s)+起身 则已回实验室重启（电量 30）
        if (bs != null)
        {
            bool stillDown = bs.IsDead && bs.Battery <= 0f;
            bool restarted = !bs.IsDead && bs.Battery > 0f;
            sb.AppendLine("7. live: battery=" + bs.Battery.ToString("F1") + " dead=" + bs.IsDead + " recovering=" + bs.IsRecovering
                + " world=" + (WorldPresence.Current ?? "null") + " → " + (stillDown ? "瘫倒中" : restarted ? "已重启" : "??"));
            pass &= stillDown || restarted;
        }

        // 清场
        p0PullbackActive = false;
        if (p0Poller != null) { EditorApplication.update -= p0Poller; p0Poller = null; }
        p0Pullback = null;
        return (pass ? "PASS" : "FAIL") + ": PT_ThresholdPullback (phase=verify)\n" + sb;
    }
}
