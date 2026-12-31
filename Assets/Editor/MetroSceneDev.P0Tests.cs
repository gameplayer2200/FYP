using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Metro 异世界开发工具（分部 P0）：Metro 增补提案（2026-12-22）P0 波的 Play 测试。
/// PT_ClockRail —— P0-2 钟走轨活（03:15 报时并入轨排规则）+ 补电限 &lt;50% + 铜铃按进站重置。
/// 全部同步驱动（反射调 MetroTrackHazard.Update / MetroClockAnomaly.TickActiveEcho），一次调用跑完、不依赖帧间隔；照 PT_Hazards 的写法。
/// </summary>
public static partial class MetroSceneDev
{
    /// <summary>
    /// PT_ClockRail（Play 模式）：
    ///   1. TriggerNow() 开启钟走轨活峰值 → 峰值内踩站厅轨排：首次只掀不罚（LastEvent=chimeTeach、电量不变、掀退协程启动、报时不中断、教学独立记账）；
    ///   2. 同一峰值内站安全岛：无事；
    ///   3. 已教过后、下一轮峰值再踩：掀退 + 失步惩罚（电量 −runPenaltyDrain、PenaltiesTriggered+1、报时中止、峰值关闭）；
    ///   4. 电量 80% 静默平息：不补电（铜铃照常凝结）；5. 电量 40%：补电 +calmRechargeBonus；
    ///   6. OnVisitBegin：spawnsThisVisit 复位为 0。
    /// ⚠️ 站厅轨排脚点用 (−42.5, 128)：任务书写的 (−42.5, 132) 落在过轨板_站厅（x −45~−40.1, z 128.6~132.6）上——峰值内过轨板是安全的
    ///    （M1 §9 N1 解法 ②「踩上过轨板」），踩它不该被掀；第 0 步把这个前置也断言出来。
    /// 末班进站触发后，本次进站不再报时。测试应在新一局、末班进站与冲刺触发前运行。
    /// </summary>
    public static string PT_ClockRail()
    {
        var sb = new StringBuilder();
        if (!Application.isPlaying) return "PT_ClockRail 需要在 Play 模式下调用（驱动运行时脚本）";
        GamePause.Set(false);
        Application.runInBackground = true;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var bs = BatterySystem.Instance;
        var hz = UnityEngine.Object.FindObjectsOfType<MetroTrackHazard>(true).FirstOrDefault();
        var ca = UnityEngine.Object.FindObjectOfType<MetroClockAnomaly>(true);
        var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        if (bs == null || hz == null || ca == null || mb == null || PlayerRef.Root == null)
            return "battery/hazard/clockAnomaly/blackout/player missing";
        if (hz.tracks == null || hz.pads == null) return "MetroTrackHazard 区域数据为空（先在编辑模式跑 Stage9_Run）";

        int pass = 0, fail = 0;
        Action<bool, string> check = (ok, what) => { if (ok) { pass++; sb.AppendLine("  ✓ " + what); } else { fail++; sb.AppendLine("  ✗ " + what); } };

        bs.SetAmbientDrain(0f);
        bs.SetFlashlightDrain(0f);
        typeof(MetroBlackout).GetProperty("PlayerInZone").SetValue(mb, true, null);
        hz.DebugSetLive(false); hz.DebugSetArrivalPeak(false); hz.SetSurging(false);

        // —— 轨道规则侧（照 PT_Hazards：清 pushing / cooldown 后同步驱动一次 Update）——
        var upd = typeof(MetroTrackHazard).GetMethod("Update", bf);
        var fPush = typeof(MetroTrackHazard).GetField("pushing", bf);
        var fCool = typeof(MetroTrackHazard).GetField("cooldown", bf);
        var fChimeTaught = typeof(MetroTrackHazard).GetField("chimeTaught", bf);
        var fTaught = typeof(MetroTrackHazard).GetField("<TaughtArrival>k__BackingField", bf);
        Action step = () => { fPush.SetValue(hz, false); fCool.SetValue(hz, 0f); upd.Invoke(hz, null); };
        Action<float, float> tele = (x, z) => PlayerRef.Teleport(new Vector3(x, 94.2f, z), Quaternion.identity);
        Action<float> setBat = v => typeof(BatterySystem).GetProperty("Battery").SetValue(bs, v, null);
        Func<string> bat = () => bs.Battery.ToString("F1");

        // —— 报时侧（照 PT_NewMechanics：反射驱动 TickActiveEcho / EndEcho）——
        var mEnd = typeof(MetroClockAnomaly).GetMethod("EndEcho", bf);
        Action endEcho = () => mEnd.Invoke(ca, new object[] { false, false, true });
        var fCalm = typeof(MetroClockAnomaly).GetField("calmTimer", bf);
        var fGrace = typeof(MetroClockAnomaly).GetField("judgeGraceUntil", bf);
        var fLastPos = typeof(MetroClockAnomaly).GetField("lastPlayerPos", bf);
        var mTick = typeof(MetroClockAnomaly).GetMethod("TickActiveEcho", bf);
        float calmNeed = (float)typeof(MetroClockAnomaly).GetField("calmRequiredSeconds", bf).GetValue(ca);
        float runDrain = (float)typeof(MetroClockAnomaly).GetField("runPenaltyDrain", bf).GetValue(ca);
        float bonus = (float)typeof(MetroClockAnomaly).GetField("calmRechargeBonus", bf).GetValue(ca);
        float below = (float)typeof(MetroClockAnomaly).GetField("rechargeBelowPercent", bf).GetValue(ca);
        Action resolve = () =>
        {
            fGrace.SetValue(ca, Time.time - 1f);
            fCalm.SetValue(ca, calmNeed + 0.1f);   // 静默进度直接给满
            fLastPos.SetValue(ca, PlayerRef.Root.position);
            mTick.Invoke(ca, null);
        };

        Vector3 hallTrack = new Vector3(-42.5f, 94.03f, 128f);   // 轨排 A 站厅段（z 126~142），过轨板_站厅（z 128.6~132.6）之外
        Vector3 hallPlate = new Vector3(-42.5f, 94.03f, 132f);   // 过轨板_站厅上（任务书原坐标）
        Vector3 island = new Vector3(-47.5f, 94.03f, 132f);      // 安全岛
        check(hz.OnTrack(hallTrack) && hz.InChimeDanger(hallTrack), "0 前置：(−42.5, 128) 是站厅轨排且无过轨板覆盖（InChimeDanger=True）");
        check(hz.OnPad(hallPlate) && !hz.InChimeDanger(hallPlate), "0 前置：(−42.5, 132) 在过轨板_站厅上——峰值内安全（InChimeDanger=False），踩轨用例因此改用 (−42.5, 128)");
        check(!hz.InChimeDanger(island), "0 前置：(−47.5, 132) 安全岛不在判定内");

        // 运行中可能恰好遇到自然报时。先退出该轮，再从静默状态验证新峰值。
        // 不修改末班进站和冲刺的互斥标记，仍要求真实的 TriggerNow 成功。
        if (ca.IsActive)
        {
            sb.AppendLine("  前置：已存在报时，结束该轮后开始测试");
            endEcho();
        }

        // 1) 首次：只掀不罚
        setBat(100f);
        fChimeTaught.SetValue(hz, false);
        fTaught.SetValue(hz, false);
        tele(island.x, island.z);
        bool started = ca.TriggerNow();
        check(started && ca.IsActive && hz.IsChimePeak, "1 TriggerNow → 钟走轨活峰值开启（started=" + started + " active=" + ca.IsActive + " IsChimePeak=" + hz.IsChimePeak + "）");
        bool duplicate = ca.TriggerNow();
        check(!duplicate && ca.IsActive && hz.IsChimePeak,
            "1b 同一峰值内重复触发应被拒绝并保持活跃（重复触发=" + duplicate + "，峰值=" + hz.IsChimePeak + "）");
        tele(hallTrack.x, hallTrack.z);
        int pen0 = ca.PenaltiesTriggered;
        step();
        bool pushing1 = (bool)fPush.GetValue(hz);
        check(hz.LastEvent == "chimeTeach" && pushing1 && Mathf.Approximately(bs.Battery, 100f) && ca.IsActive && ca.PenaltiesTriggered == pen0,
            "2 峰值内首次踩站厅轨排：掀退 ev=" + hz.LastEvent + " pushing=" + pushing1 + " 电量=" + bat() + "（expect chimeTeach / true / 100 不扣电）报时仍在=" + ca.IsActive);
        check(hz.ChimeTaught && !hz.TaughtArrival, "3 教学独立记账：ChimeTaught=" + hz.ChimeTaught + " TaughtArrival=" + hz.TaughtArrival + "（expect true / false——不吃掉幽灵进站的教学）");

        // 2) 同一峰值内站安全岛：无事
        tele(island.x, island.z);
        string ev1 = hz.LastEvent;
        step();
        check(hz.LastEvent == ev1 && !(bool)fPush.GetValue(hz) && Mathf.Approximately(bs.Battery, 100f) && ca.IsActive && hz.IsChimePeak,
            "4 同一峰值内站安全岛 (−47.5, 132)：无事 ev=" + hz.LastEvent + " 电量=" + bat() + " 峰值仍开=" + hz.IsChimePeak);

        // 2b) 被轨排掀退的位移不算「奔跑」：宽限期已过 + 滑窗测到 ≈4 m/s（照 PT_NewMechanics 3a 的造法），但 pushing=True → 不罚、报时继续
        {
            var fWinT = typeof(MetroClockAnomaly).GetField("speedWindowTime", bf);
            var fWinD = typeof(MetroClockAnomaly).GetField("speedWindowDist", bf);
            fGrace.SetValue(ca, Time.time - 1f);
            fWinT.SetValue(ca, 0.24f);
            fWinD.SetValue(ca, 0.99f);
            fLastPos.SetValue(ca, PlayerRef.Root.position - new Vector3(0f, 0f, 0.09f));
            fPush.SetValue(hz, true);   // 模拟掀退进行中（PushRoutine 的 0.3 s 分帧推移段）
            int penB = ca.PenaltiesTriggered;
            mTick.Invoke(ca, null);
            fPush.SetValue(hz, false);
            check(ca.IsActive && ca.PenaltiesTriggered == penB && Mathf.Approximately(bs.Battery, 100f),
                "2b 被轨排掀退的位移不算奔跑：宽限期后 ≈4 m/s 但 pushing=True → 不罚（active=" + ca.IsActive + " 电量=" + bat() + "）");
        }

        // 3) 已教过：下一轮峰值再踩 → 失步惩罚
        endEcho();
        check(!ca.IsActive && !hz.IsChimePeak, "5 报时结束 → 峰值同步关闭（active=" + ca.IsActive + " IsChimePeak=" + hz.IsChimePeak + "）");
        tele(island.x, island.z);
        setBat(100f);
        bool again = ca.TriggerNow();
        check(again && hz.IsChimePeak, "6 第二次报时开启峰值（started=" + again + "）");
        tele(hallTrack.x, hallTrack.z);
        int pen1 = ca.PenaltiesTriggered, hits1 = hz.Hits;
        step();
        bool pushing7 = (bool)fPush.GetValue(hz);
        check(hz.LastEvent == "chime" && pushing7 && hz.Hits == hits1 + 1 && ca.PenaltiesTriggered == pen1 + 1
              && bs.Battery <= 100f - runDrain + 0.01f && !ca.IsActive && !hz.IsChimePeak,
            "7 已教过后峰值内踩站厅轨排：掀退 + 失步惩罚 ev=" + hz.LastEvent + " pushing=" + pushing7 + " 电量 100→" + bat() + "（expect −" + runDrain.ToString("F0") + "）报时中止=" + !ca.IsActive + " 峰值关闭=" + !hz.IsChimePeak);

        // 固定 0.25 秒的测速窗口，避免刚解除暂停时的零帧长跳过测速。
        // 两段位移始终在同一块绝缘板内，单独检查报时失步，排除轨道电击。
        {
            var tickEcho = typeof(MetroClockAnomaly).GetMethod("TickEchoStep", bf);
            Vector3 p = new Vector3(hallPlate.x - .75f, 94.51f, hallPlate.z);
            PlayerRef.Teleport(p, Quaternion.identity);
            setBat(40f);
            int pen = ca.PenaltiesTriggered, hits = hz.Hits;
            bool began = ca.TriggerNow();
            fGrace.SetValue(ca, Time.time - 1f);
            void MoveOnPlate(float speed)
            {
                p.x += speed * .25f;
                PlayerRef.Teleport(p, Quaternion.identity);
                step();
                tickEcho.Invoke(ca, new object[] { .25f });
            }
            MoveOnPlate(3f);
            check(began && hz.OnPad(p) && hz.Hits == hits && ca.IsActive &&
                  ca.PenaltiesTriggered == pen && Mathf.Approximately(bs.Battery, 40f),
                "7b 站厅板上正常步行 3 m/s，报时继续，电量 40→" + bat() + "，无电击");
            setBat(100f);
            MoveOnPlate(4f);
            check(hz.OnPad(p) && hz.Hits == hits && !ca.IsActive &&
                  ca.PenaltiesTriggered == pen + 1 && Mathf.Approximately(bs.Battery, 100f - runDrain),
                "7c 站厅板上奔跑 4 m/s，仅触发报时失步，电量 100→" + bat() + "，无电击");
        }

        // 4) 电量 ≥ rechargeBelowPercent：静默平息不补电（铜铃照常凝结）
        tele(island.x, island.z);
        setBat(80f);
        int res0 = ca.ResolvedCount;
        bool r4 = ca.TriggerNow();
        resolve();
        check(r4 && !ca.IsActive && ca.ResolvedCount == res0 + 1 && !ca.LastResolveRecharged && Mathf.Approximately(bs.Battery, 80f) && !hz.IsChimePeak,
            "8 电量 80% 静默平息：不补电 recharged=" + ca.LastResolveRecharged + " 电量=" + bat() + "（expect 80；阈值 " + below.ToString("F0") + "%）");

        // 5) 电量 < rechargeBelowPercent：补电 +calmRechargeBonus
        setBat(40f);
        int res1 = ca.ResolvedCount;
        bool r5 = ca.TriggerNow();
        resolve();
        check(r5 && !ca.IsActive && ca.ResolvedCount == res1 + 1 && ca.LastResolveRecharged && Mathf.Approximately(bs.Battery, 40f + bonus),
            "9 电量 40% 静默平息：补电 40→" + bat() + "（expect " + (40f + bonus).ToString("F0") + "）");

        // 6) OnVisitBegin：铜铃次数按进站重置（静态事件只能在 MetroBlackout 内部 Invoke，这里取它的委托字段）
        int spawns = ca.SpawnsThisVisit;
        var fVisit = typeof(MetroBlackout).GetField("OnVisitBegin", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        var onVisit = fVisit != null ? fVisit.GetValue(null) as Action : null;
        if (onVisit == null) check(false, "10 MetroBlackout.OnVisitBegin 不存在或无订阅者（t3 的重访重武装未集成？）");
        else
        {
            onVisit.Invoke();
            check(spawns >= 1 && ca.SpawnsThisVisit == 0, "10 OnVisitBegin → spawnsThisVisit " + spawns + "→" + ca.SpawnsThisVisit + "（expect ≥1→0）");
        }

        tele(island.x, island.z);
        setBat(100f);
        sb.Insert(0, "PT_ClockRail: " + pass + " passed, " + fail + " failed\n");
        return sb.ToString();
    }
}
