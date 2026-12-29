using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Metro 异世界开发工具（分部 4/4）：P0 波 Play 模式验收——P1-5 重访重武装（PT_VisitReset）。
/// 用法：Play 下经 execute_code 调 `return MetroSceneDev.PT_VisitReset();`。
/// （旧门阈回拉验收已随层域不限时口径整体移除。）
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
}
