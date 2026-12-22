using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 3/3）：镜像探针、灯光质心收尾与 Play 模式自动化验收驱动。
/// </summary>
public static partial class MetroSceneDev
{
    /// <summary>镜像探针：从地铁侧离屏渲染门洞（取景屏含红/蓝标记），返回两色像素的平均 x（0~1，&lt;0.5=左）。</summary>
    public static string MirrorProbe()
    {
        int w = 960, h = 540;
        var go = new GameObject("MirrorProbeCam");
        var cam = go.AddComponent<Camera>();
        var door = FindMetroDoor();
        Vector3 doorPos = door != null ? door.transform.position : new Vector3(-46.24f, 94.03f, 133.87f);
        go.transform.position = doorPos + new Vector3(2.2f, 1.55f, 3.8f);
        go.transform.LookAt(doorPos + new Vector3(0f, 1.5f, 0f));
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 250f;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        Object.DestroyImmediate(go);

        var px = tex.GetPixels();
        double redSum = 0; int redN = 0; double blueSum = 0; int blueN = 0; int bright = 0;
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i];
            if (c.r + c.g + c.b > 0.25f) bright++;
            if (c.r > 0.55f && c.g < 0.3f && c.b < 0.3f) { redSum += i % w; redN++; }
            else if (c.b > 0.55f && c.r < 0.3f && c.g < 0.45f) { blueSum += i % w; blueN++; }
        }
        string dir = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "PortalDumps");
        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "mirror_probe.png"), ImageConversion.EncodeToPNG(tex));
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        return "bright=" + (bright * 100 / px.Length) + "%"
            + " red: n=" + redN + " x=" + (redN > 0 ? (redSum / redN / w).ToString("F2") : "none")
            + " blue: n=" + blueN + " x=" + (blueN > 0 ? (blueSum / blueN / w).ToString("F2") : "none");
    }

    private static Transform PlayerRoot()
    {
        return PlayerRef.Root;
    }

    public static string PT_Setup()
    {
        Application.runInBackground = true;
        foreach (var mb in Object.FindObjectsOfType<MetroBlackout>(true)) mb.enabled = false;
        var bs = Object.FindObjectsOfType<BatterySystem>(true);
        if (bs.Length > 0)
        {
            bs[0].SetAmbientDrain(0f);
            typeof(BatterySystem).GetProperty("Battery").SetValue(bs[0], 100f, null);
        }
        return "setup ok (runInBackground=true, blackout paused, battery=100)";
    }

    public static string PT_FastBlackout()
    {
        var root = PlayerRoot();
        if (root != null) PlayerRef.Teleport(new Vector3(-41f, 94.2f, 150f), Quaternion.identity);
        foreach (var mb in Object.FindObjectsOfType<MetroBlackout>(true))
        {
            var so = new SerializedObject(mb);
            so.FindProperty("segmentInterval").floatValue = 2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            mb.enabled = true;
        }
        return "fast blackout on (2s/组)";
    }

    public static string PT_Status()
    {
        var sb = new StringBuilder();
        var root = PlayerRoot();
        sb.AppendLine("player=" + (root != null ? root.position.ToString("F1") : "null"));
        var bs = Object.FindObjectsOfType<BatterySystem>(true);
        if (bs.Length > 0) sb.AppendLine("battery=" + bs[0].Battery.ToString("F1") + " dead=" + bs[0].IsDead);
        foreach (var mb in Object.FindObjectsOfType<MetroBlackout>(true))
            sb.AppendLine("blackout enabled=" + mb.enabled + " inZone=" + mb.PlayerInZone + " killed=" + mb.KilledGroups + " restored=" + mb.IsRestored);
        sb.AppendLine("extraction armed=" + ExtractionClock.Armed + " rem=" + ExtractionClock.Remaining.ToString("F1"));
        foreach (var lg in Object.FindObjectsOfType<LightGroup>(true))
            sb.AppendLine("  " + lg.name + " on=" + lg.IsOn);
        return sb.ToString();
    }

    /// <summary>PT5：完整解谜（合副闸 → 拿表 → 先测死线验证电弧惩罚 → 再测带电线合闸复明）。</summary>
    public static string PT_SolvePuzzle()
    {
        var sb = new StringBuilder();
        PlayerGear.AcquireMultimeter();
        PlayerGear.AddHeld(PlayerGear.ItemKeyMultimeter);

        var sub = Object.FindObjectOfType<MetroSubBreaker>(true);
        if (sub != null)
        {
            sub.CloseBreaker();
            sb.AppendLine("subBreaker closed=" + sub.IsClosed);
        }

        var cabinet = Object.FindObjectOfType<PowerCabinet>(true);
        if (cabinet == null) return "cabinet NOT FOUND";
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int liveIdx = (int)typeof(PowerCabinet).GetField("liveIndex", bf).GetValue(cabinet);
        var wireArr = (PowerWire[])typeof(PowerCabinet).GetField("wires", bf).GetValue(cabinet);
        var breaker = Object.FindObjectOfType<BreakerSwitch>(true);
        var root = PlayerRoot();

        // 先故意测死线并合闸，验证电弧扣电惩罚
        int deadIdx = (liveIdx + 1) % wireArr.Length;
        float batBefore = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : -1f;
        wireArr[deadIdx].TestAndSelect();
        if (breaker != null) breaker.Interact(root != null ? root.gameObject : null);
        float batAfterWrong = BatterySystem.Instance != null ? BatterySystem.Instance.Battery : -1f;
        sb.AppendLine("wrongWire test: battery " + batBefore.ToString("F1") + " -> " + batAfterWrong.ToString("F1") + " restored=" + MetroBlackout.PowerRestored);

        // 再测带电线并合闸
        wireArr[liveIdx].TestAndSelect();
        if (breaker != null) breaker.Interact(root != null ? root.gameObject : null);
        sb.AppendLine("liveWire close -> restored=" + MetroBlackout.PowerRestored);

        var carDoor = Object.FindObjectOfType<PowerLockedDoor>(true);
        sb.AppendLine("carriageDoor opened=" + (carDoor != null && !carDoor.enabled));
        var req = Object.FindObjectOfType<RequiresPower>(true);
        var lbl = req != null ? req.GetComponent<InteractionLabel>() : null;
        sb.AppendLine("charger powered=" + (req != null && !req.enabled) + " label=" + (lbl != null ? lbl.Text : "null"));
        return sb.ToString();
    }

    /// <summary>PT_VerifyUpgrade：一次性验证阶段 7 全部核心机制（Play 模式调用）。</summary>
    public static string PT_VerifyUpgrade()
    {
        var sb = new StringBuilder();
        var mb = Object.FindObjectOfType<MetroBlackout>(true);
        var ctrl = mb != null ? mb.LightController : null;
        var ext = Object.FindObjectOfType<ExtractionTimer>(true);
        var knock = Object.FindObjectOfType<MetroKnockAnomaly>(true);
        var rush = Object.FindObjectOfType<MetroLastTrainRush>(true);
        var stalker = Object.FindObjectOfType<MetroShadowStalker>(true);

        // 1. 验证 ExtractionTimer 自动绑定门并武装
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var doorObj = ext != null ? typeof(ExtractionTimer).GetField("exitDoor", bf).GetValue(ext) : null;
        sb.AppendLine("1. ExtractionTimer exitDoor=" + (doorObj != null ? ((AnywhereDoor)doorObj).name : "NULL")
            + " armed=" + ExtractionClock.Armed + " rem=" + ExtractionClock.Remaining.ToString("F1"));

        // 2. 验证 MetroLightController 仲裁不串灯（先设第0组逻辑灭，再叠异常亮覆写，清覆写后必须回落灭）
        if (ctrl != null && ctrl.GroupCount > 0)
        {
            ctrl.SetBaseState(0, false, false);
            ctrl.SetOverride(ext, MetroLightController.PriorityAnomaly, 0, true);
            bool duringOv = ctrl.GetGroup(0).IsOn;
            ctrl.ClearOverrides(ext);
            bool afterClear = ctrl.GetGroup(0).IsOn;
            ctrl.SetBaseState(0, true, false);
            sb.AppendLine("2. LightArbiter: duringOverride=" + duringOv + " afterClear(expect False)=" + afterClear);
        }

        // 3. 验证废料与残档数量
        sb.AppendLine("3. Scraps=" + Object.FindObjectsOfType<ScrapPickup>(true).Length
            + " Archives=" + Object.FindObjectsOfType<ArchivePickup>(true).Length);

        // 4. 验证副闸 + 误接扣电 + 复明级联
        sb.AppendLine("4. Puzzle: " + PT_SolvePuzzle().Replace("\n", " | "));

        // 5. 验证末班撤离冲刺压缩撤离窗口
        if (rush != null)
        {
            if (!ExtractionClock.Armed) ExtractionClock.Arm(600f);
            float before = ExtractionClock.Remaining;
            rush.TriggerNow();
            sb.AppendLine("5. LastTrainRush: window " + before.ToString("F0") + "s -> " + ExtractionClock.Remaining.ToString("F0") + "s rushing=" + rush.IsRushing);
        }

        // 6. 验证敲击异常与暗影存在就绪
        sb.AppendLine("6. KnockReady=" + (knock != null) + " StalkerReady=" + (stalker != null));
        return sb.ToString();
    }

    public static string PT_Pos()
    {
        var root = PlayerRoot();
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var rf = typeof(PortalWindow).GetField("ready", bf);
        var b = FindMetroDoor();
        return "player=" + (root != null ? root.position.ToString("F2") : "null")
            + " metroDoor=" + (b != null ? b.name : "NULL")
            + " metroReady=" + (b != null && (bool)rf.GetValue(b.GetComponentInChildren<PortalWindow>(true)));
    }

    // ================= P0-0 / P0-4：末班冲刺链（2026-12-22） =================
    // MetroBlackout.OnVisitBegin（PlayerInZone 上升沿，t3 在 MetroBlackout 提供）。静态事件只能在 MetroBlackout
    // 内部 Invoke，所以这里走真实上升沿：瞬移玩家出 / 进站 + 反射驱动一次 MetroBlackout.Update（直接改
    // PlayerInZone 是假值、不发事件）；真实上升沿没发出来时退回取委托字段直调，并在输出里注明（via）。
    // 全部同步驱动、无跨调用状态（段别由现场状态推出），照 PT_Hazards 的写法。

    /// <summary>Metro 安全岛脚点（黄线内、不踩轨排：末班进站期间轨排是加倍档，踩上去会被掀退扣电）。</summary>
    private static Vector3 RushIslandPoint() { return new Vector3(-47.5f, 94.2f, 100f); }

    /// <summary>反射驱动一次私有 Update，不依赖帧序（照 PT_Hazards 同步驱动）。</summary>
    private static void RushDrive(Component c)
    {
        if (c == null) return;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var m = c.GetType().GetMethod("Update", bf);
        if (m != null) m.Invoke(c, null);
    }

    /// <summary>读私有序列化 float（照 PT_FastBlackout 的 SerializedObject 写法，Play 下可用）。</summary>
    private static float RushFloat(Component c, string field)
    {
        var p = new SerializedObject(c).FindProperty(field);
        return p != null ? p.floatValue : float.NaN;
    }

    /// <summary>
    /// 把玩家挪出 / 挪进 Metro 世界范围，并同步驱动一次 MetroBlackout.Update：PlayerInZone 与 OnVisitBegin
    /// 上升沿都走真实代码路径。挪出点取世界上方（盒外：y 140 &gt; 132.9）；整段同步执行、中间不过物理帧，落点无需讲究。
    /// 返回驱动后的 PlayerInZone。
    /// </summary>
    private static bool RushSetZone(MetroBlackout mb, bool inside)
    {
        if (mb == null || PlayerRef.Root == null) return false;
        PlayerRef.Teleport(inside ? RushIslandPoint() : new Vector3(-34f, 140f, 125f), Quaternion.identity);
        RushDrive(mb);
        return mb.PlayerInZone;
    }

    /// <summary>
    /// 走一次 OnVisitBegin：先试真实上升沿（出站 → 进站，探针计数）；没发出来再退回直调委托字段。
    /// 返回触发次数；via = "edge"（真实上升沿）/ "delegate"（退回直调）/ "none"（事件不存在）。
    /// </summary>
    private static int RushFireVisitBegin(MetroBlackout mb, out string via)
    {
        int fired = 0;
        System.Action probe = () => fired++;
        MetroBlackout.OnVisitBegin += probe;
        try
        {
            if (mb != null) { RushSetZone(mb, false); RushSetZone(mb, true); }
        }
        finally { MetroBlackout.OnVisitBegin -= probe; }
        if (fired > 0) { via = "edge"; return fired; }

        var f = typeof(MetroBlackout).GetField("OnVisitBegin",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        var onVisit = f != null ? f.GetValue(null) as System.Action : null;
        if (onVisit == null) { via = "none"; return 0; }
        onVisit.Invoke();
        via = "delegate";
        return 1;
    }

    /// <summary>清理用：停掉进行中的末班进站演出（切 enabled 走 OnDisable：停协程 + Cleanup + Running=false），走针中或已停在 03:15 的站钟拨回死停时刻。</summary>
    private static string RushStopArrival(MetroLastArrival la)
    {
        string s = "";
        if (la != null && la.Running)
        {
            bool wasEnabled = la.enabled;
            la.enabled = false;
            if (wasEnabled) la.enabled = true;
            s += "arrival stopped(running=" + la.Running + ") ";
        }
        foreach (var c in Object.FindObjectsOfType<MetroStationClock>(true))
        {
            if (c == null) continue;
            bool ticking = c.Ticking;
            float finalHours = RushFloat(c, "finalHours");
            if (ticking || (!float.IsNaN(finalHours) && Mathf.Approximately(c.Hours, finalHours)))
            {
                c.StopHands();
                s += "clock " + c.name + (ticking ? " stopped" : " reset") + " ";
            }
        }
        return s;
    }

    /// <summary>清理用：把测试拾走的车厢异常物放回原位——从物品栏随身列表摘掉（不走丢出物理）、原地 SetActive(true)，与拾取前一致。</summary>
    private static string RushRestoreSpecimen(GameObject specimen)
    {
        if (specimen == null) return "specimen null ";
        string s = "";
        var inv = Inventory.Instance;
        if (inv != null)
        {
            var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var t = typeof(Inventory);
            var fPending = t.GetField("pending", bf);
            var fSources = t.GetField("pendingSources", bf);
            var pending = fPending != null ? fPending.GetValue(inv) as System.Collections.IList : null;
            var sources = fSources != null ? fSources.GetValue(inv) as System.Collections.IList : null;
            int i = sources != null ? sources.IndexOf(specimen) : -1;
            if (i >= 0)
            {
                sources.RemoveAt(i);
                if (pending != null && i < pending.Count) pending.RemoveAt(i);
            }
            var count = t.GetProperty("SpecimenCount");
            if (count != null) count.SetValue(inv, pending != null ? pending.Count : 0, null);
            var notify = t.GetMethod("NotifySpecimen", bf);
            if (notify != null) notify.Invoke(inv, null);
            s += "inventory pending=" + (pending != null ? pending.Count : -1) + " ";
        }
        specimen.SetActive(true);
        return s + "specimen activeSelf=" + specimen.activeSelf + " ";
    }

    /// <summary>清理用：撤离窗口复位（玩家在站内时 ExtractionTimer 下一帧按 windowSeconds 重新武装）；测试期间若归零锁了归途门，走私有 Unlock 解开。</summary>
    private static string RushRestoreWindow()
    {
        var ext = Object.FindObjectOfType<ExtractionTimer>(true);
        if (ext != null)
        {
            var unlock = typeof(ExtractionTimer).GetMethod("Unlock",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (unlock != null) unlock.Invoke(ext, null);
        }
        string before = ExtractionClock.Armed + "@" + ExtractionClock.Remaining.ToString("F0");
        ExtractionClock.Reset();
        return "window " + before + " -> reset ";
    }

    /// <summary>
    /// PT_RushChain（Play 模式，两段式，不用 TriggerNow 直驱）：走真实拾取路径验证 P0-0 断链修复 + P0-4 拾物宽限。
    /// 第一段（冲刺未触发且车厢异常物在原位时调用）：车厢 SpecimenPickup.Interact() 真实拾取（与按 E 同一条路径，
    ///   对象只是 SetActive(false)）→ 反射驱动 rush.Update → 断言冲刺已触发、窗口 ≤150；再把窗口压到 ≤ triggerAtRemaining(75)，
    ///   驱动 arrival.Update → 断言末班进站仍未开始（拾物后 &lt;8 s）；断言完把窗口放回 150（免得第二段迟迟不来时窗口归零锁门 / 触发门阈回拉）。
    ///   玩家留在安全岛等。
    /// 第二段（第一段之后 ≥8 秒游戏时间 Time.time 再调；暂停期间 Time.time 不走）：断言末班进站已开始且
    ///   StartedAt − TriggeredAt ≥ 宽限（未自行开始则把窗口压回 ≤75 后驱动 arrival.Update，输出注明是真实 Update 还是驱动拉起）；
    ///   然后清理：停演出 / 站钟回位 / 异常物放回 / 窗口复位 / 真实 OnVisitBegin 复位两枚标记。
    /// 无跨调用状态：段别由现场状态推出（未触发 + 异常物在原位 = 第一段；已触发 = 第二段）。
    /// </summary>
    public static string PT_RushChain()
    {
        var sb = new StringBuilder();
        if (!Application.isPlaying) return "PT_RushChain: 请先进入 Play 模式";
        GamePause.Set(false);
        Application.runInBackground = true;
        var rushArr = Object.FindObjectsOfType<MetroLastTrainRush>(true);
        var laArr = Object.FindObjectsOfType<MetroLastArrival>(true);
        var mb = Object.FindObjectOfType<MetroBlackout>(true);
        if (rushArr.Length == 0 || laArr.Length == 0) return "PT_RushChain: MetroLastTrainRush / MetroLastArrival MISSING";
        if (mb == null || PlayerRef.Root == null) return "PT_RushChain: blackout / player missing";
        var r = rushArr[0];
        var la = laArr[0];
        int pass = 0, fail = 0;
        System.Action<bool, string> check = (ok, what) =>
        {
            if (ok) { pass++; sb.AppendLine("  ✓ " + what); } else { fail++; sb.AppendLine("  ✗ " + what + "  <<FAIL"); }
        };
        GameObject specimen = new SerializedObject(r).FindProperty("carriageSpecimen").objectReferenceValue as GameObject;
        bool inPlace = specimen != null && specimen.activeSelf;

        if (!r.Triggered && inPlace)
        {
            // ---- 第一段：真实拾取 → 冲刺触发 → 宽限内不开始 ----
            Vector3 pos0 = PlayerRef.Root.position;
            sb.AppendLine("phase 1: 玩家原位 " + pos0.ToString("F1") + " inZone=" + mb.PlayerInZone
                + " restored=" + mb.IsRestored + " armed=" + ExtractionClock.Armed + " rem=" + ExtractionClock.Remaining.ToString("F0")
                + " arrival.enabled=" + la.enabled + " rush.enabled=" + r.enabled);
            if (!mb.IsRestored) mb.RestoreAll();
            if (!ExtractionClock.Armed) ExtractionClock.Arm(600f);
            // 前置清场：上次测试若留着演出 / 标记，先走一次真实 OnVisitBegin 复位（异常物在原位 → 拾取触发重新武装）
            string preVia;
            RushStopArrival(la);
            int preFired = RushFireVisitBegin(mb, out preVia);
            if (!mb.PlayerInZone) return "PT_RushChain: 进站失败（驱动 blackout.Update 后 PlayerInZone=false）\n" + sb;
            float before = ExtractionClock.Remaining;
            var pickup = specimen.GetComponent<SpecimenPickup>();
            check(pickup != null && preFired == 1 && !r.Triggered && !la.Fired, "0 车厢异常物 " + specimen.name + " 挂 SpecimenPickup=" + (pickup != null) + " activeSelf=" + specimen.activeSelf
                + "；前置清场 OnVisitBegin " + preFired + " 次（" + preVia + "）→ rush.Triggered=" + r.Triggered + " arrival.Fired=" + la.Fired + "（expect True/True/1 次/False/False）");
            if (pickup == null) return "PT_RushChain: 车厢异常物没挂 SpecimenPickup\n" + sb;
            if (Inventory.Instance == null) return "PT_RushChain: Inventory.Instance 为空（玩家 / 物品栏未就绪）\n" + sb;

            // 真实拾取：与按 E 同一条路径（SpecimenPickup.Interact → AddSpecimen → SetActive(false)，不销毁）
            pickup.Interact(PlayerRef.Root.gameObject);
            bool picked = specimen != null && !specimen.activeSelf;
            check(picked, "1 SpecimenPickup.Interact 真实拾取：specimen!=null=" + (specimen != null) + " activeSelf=" + specimen.activeSelf + "（expect True/False：隐藏≠null，正是 P0-0 根因）");
            if (!picked)
                return "PT_RushChain: 拾取未生效——HandsFull=" + CarryLoad.HandsFull + " slotsUsed=" + Inventory.Instance.SlotsUsed + "/" + Inventory.Instance.SlotCapacity
                    + " 同名已在盒=" + Inventory.Instance.HasSpecimenNamed(new SerializedObject(pickup).FindProperty("specimenName").stringValue) + "\n" + sb;

            // 与真实游玩同一条判定：驱动 rush.Update（不用 TriggerNow）
            RushDrive(r);
            check(r.Triggered && r.IsRushing, "2 rush.Update 经 activeSelf 判定触发：triggered=" + r.Triggered + " isRushing=" + r.IsRushing + "（expect True/True）");
            check(ExtractionClock.Remaining <= 150.01f && ExtractionClock.Remaining <= before + 0.01f, "3 撤离窗口 " + before.ToString("F0") + " → " + ExtractionClock.Remaining.ToString("F0") + "（expect ≤150 且只缩不延）");

            // P0-4：拾物时窗口已 ≤ triggerAtRemaining 也不许下一帧就开始
            float grace = la.RushGraceSeconds;
            float trigAt = RushFloat(la, "triggerAtRemaining");
            check(grace >= 8f, "4 拾物宽限 rushGraceSeconds=" + grace + "（expect ≥8）");
            if (ExtractionClock.Remaining > trigAt - 5f) ExtractionClock.Tick(ExtractionClock.Remaining - (trigAt - 5f));
            float since = Time.time - r.TriggeredAt;
            RushDrive(la);
            check(!la.Fired && !la.Running, "5 窗口压到 " + ExtractionClock.Remaining.ToString("F0") + " ≤ triggerAtRemaining " + trigAt + " 后驱动 arrival.Update：fired=" + la.Fired + " running=" + la.Running + " 距触发 " + since.ToString("F2") + "s（expect 未开始）");
            ExtractionClock.Reset();
            ExtractionClock.Arm(150f);   // 断言完把窗口放回 150：第二段再来压回 ≤75（见函数注释）
            sb.Insert(0, "PT_RushChain phase 1: " + pass + " passed, " + fail + " failed\n");
            sb.AppendLine("=> 第一段完成：玩家留在安全岛 " + RushIslandPoint().ToString("F1") + "（原位 " + pos0.ToString("F1") + "），窗口放回 150；≥" + grace + " s 游戏时间后再调 PT_RushChain() 进第二段（GamePause.Paused 期间 Time.time 不走）");
            return sb.ToString();
        }

        // ---- 第二段：宽限已过 → 末班进站开始 → 清理 ----
        if (!r.Triggered)
            return "PT_RushChain: 冲刺未触发且车厢异常物不在原位（" + (specimen == null ? "carriageSpecimen 未接线" : "activeSelf=false，已被拾走")
                + "）——上次测试没清理或真实游玩已拾走；先调 PT_RushReset() 清理或重开 Play\n" + sb;
        Vector3 pos = PlayerRef.Root.position; Quaternion rot = PlayerRef.Root.rotation;
        float grace2 = la.RushGraceSeconds;
        float since2 = Time.time - r.TriggeredAt;
        sb.AppendLine("phase 2: 距触发 " + since2.ToString("F2") + "s 宽限 " + grace2 + "s paused=" + GamePause.Paused + " time=" + Time.time.ToString("F1")
            + " fired=" + la.Fired + " running=" + la.Running + " inZone=" + mb.PlayerInZone + " armed=" + ExtractionClock.Armed + " rem=" + ExtractionClock.Remaining.ToString("F0"));
        if (since2 < grace2)
        {
            if (!la.Fired) RushDrive(la);   // 仍在宽限内：再驱动一次也不该开始
            check(!la.Fired && !la.Running, "6a 宽限内（" + since2.ToString("F2") + "s < " + grace2 + "s）复检：arrival.Update 后 fired=" + la.Fired + "（expect False）");
            sb.Insert(0, "PT_RushChain phase 2（宽限内复检）: " + pass + " passed, " + fail + " failed\n");
            sb.AppendLine("=> 未到 " + grace2 + " s，不清理；再等 " + (grace2 - since2).ToString("F1") + " s 游戏时间后重调 PT_RushChain()（若 paused=True：编辑器失焦自动暂停会冻结 Time.time，先 GamePause.Set(false) 并让 Game 视图保持运行）");
            return sb.ToString();
        }
        bool byRealUpdate = la.Fired;
        if (!la.Fired)
        {
            if (!mb.IsRestored) mb.RestoreAll();
            if (!r.IsRushing) RushSetZone(mb, true);   // 等待期间玩家可能被挪出站：IsRushing 掉了会挡住 arrival.Update
            float trigAt = RushFloat(la, "triggerAtRemaining");
            if (!ExtractionClock.Armed) ExtractionClock.Arm(trigAt - 5f);
            else if (ExtractionClock.Remaining > trigAt) ExtractionClock.Tick(ExtractionClock.Remaining - (trigAt - 5f));
            RushDrive(la);
        }
        check(la.Fired, "6 宽限后末班进站已开始：fired=" + la.Fired + " running=" + la.Running + " 由" + (byRealUpdate ? "真实 Update 自行拉起" : "驱动 arrival.Update 拉起（窗口压到 " + ExtractionClock.Remaining.ToString("F0") + "）") + "（expect fired=True）");
        float gap = la.StartedAt - r.TriggeredAt;
        check(gap >= grace2 - 0.001f, "7 开始时刻距冲刺触发 " + gap.ToString("F2") + "s（expect ≥" + grace2 + "：P0-4 宽限）");

        // 清理：停演出 → 异常物放回 → 窗口复位 → 真实 OnVisitBegin 复位两枚标记 → 玩家回位
        string cleanup = "";
        cleanup += RushStopArrival(la);
        cleanup += RushRestoreSpecimen(specimen);
        cleanup += RushRestoreWindow();
        string via;
        int fired = RushFireVisitBegin(mb, out via);
        check(fired == 1 && !r.Triggered && !r.IsRushing && !la.Fired && !la.Running, "8 清理·OnVisitBegin（" + via + "）" + fired + " 次 → rush.Triggered=" + r.Triggered + " isRushing=" + r.IsRushing + " arrival.Fired=" + la.Fired + " running=" + la.Running + "（expect 1 次 / False×4）");
        PlayerRef.Teleport(pos, rot);
        RushDrive(mb);
        sb.Insert(0, "PT_RushChain phase 2: " + pass + " passed, " + fail + " failed\n清理：" + cleanup + "\n");
        sb.AppendLine("=> 玩家回 " + pos.ToString("F1") + " inZone=" + mb.PlayerInZone + "；张力 / 提示 / 震动是一次性演出副作用不回滚（TensionMeter=" + TensionMeter.Value.ToString("F2") + "）");
        return sb.ToString();
    }

    /// <summary>
    /// PT_RushReset（Play 模式）：验证 MetroBlackout.OnVisitBegin 复位末班冲刺链的「每次进站一次」标记。
    /// 置位用直驱（rush.TriggerNow / arrival.TriggerNow——本测试只验复位，真实拾取路径见 PT_RushChain）；
    /// 上升沿走真实路径（探针计数，没发出来退回直调委托字段并注明）。
    /// 断言：复位后 triggered / Fired 回 false、TriggeredAt 回负无穷、IsRushing 不粘真、
    /// 异常物已被带走的重访再驱动 rush.Update / arrival.Update 也不会重新拉起。
    /// </summary>
    public static string PT_RushReset()
    {
        var sb = new StringBuilder();
        if (!Application.isPlaying) return "PT_RushReset: 请先进入 Play 模式";
        GamePause.Set(false);
        Application.runInBackground = true;
        var rushArr = Object.FindObjectsOfType<MetroLastTrainRush>(true);
        var laArr = Object.FindObjectsOfType<MetroLastArrival>(true);
        var mb = Object.FindObjectOfType<MetroBlackout>(true);
        if (rushArr.Length == 0 || laArr.Length == 0) return "PT_RushReset: MetroLastTrainRush / MetroLastArrival MISSING";
        if (mb == null || PlayerRef.Root == null) return "PT_RushReset: blackout / player missing";
        var r = rushArr[0];
        var la = laArr[0];
        int pass = 0, fail = 0;
        System.Action<bool, string> check = (ok, what) =>
        {
            if (ok) { pass++; sb.AppendLine("  ✓ " + what); } else { fail++; sb.AppendLine("  ✗ " + what + "  <<FAIL"); }
        };
        Vector3 pos0 = PlayerRef.Root.position; Quaternion rot0 = PlayerRef.Root.rotation;
        bool inZone0 = mb.PlayerInZone;
        GameObject specimen = new SerializedObject(r).FindProperty("carriageSpecimen").objectReferenceValue as GameObject;
        bool specActive = specimen != null && specimen.activeSelf;
        string cleanup = "";
        try
        {
            if (!mb.IsRestored) mb.RestoreAll();
            if (!RushSetZone(mb, true)) return "PT_RushReset: 进站失败（驱动 blackout.Update 后 PlayerInZone=false）\n" + sb;
            ExtractionClock.Reset();
            ExtractionClock.Arm(600f);   // 窗口放回 600（> triggerAtRemaining）：第 6 条驱动 arrival.Update 时只剩「进站复位」这一个变量
            check(r.enabled && la.enabled, "0 组件 enabled：rush=" + r.enabled + " arrival=" + la.enabled + "（订阅在 OnEnable：被禁用的组件收不到 OnVisitBegin）");

            // 1 置位（直驱）：两枚「每次进站一次」标记置真，再把演出停掉（Running=false；演出进行中的进站按设计算本次已发生）
            r.TriggerNow();
            la.TriggerNow();
            bool flagsSet = r.Triggered && la.Fired && la.Running && !float.IsNegativeInfinity(r.TriggeredAt);
            RushStopArrival(la);
            check(flagsSet && !la.Running, "1 置位：rush.TriggerNow + arrival.TriggerNow → triggered=" + r.Triggered + " fired=" + la.Fired
                + " startedAt−触发=" + (la.StartedAt - r.TriggeredAt).ToString("F2") + "s；停演出后 running=" + la.Running + "（expect True/True/False）");

            // 2 模拟「上次进站已拾走」：异常物不在原位（拾取物只是 SetActive(false)）
            if (specimen != null && specActive) specimen.SetActive(false);
            check(specimen == null || !specimen.activeSelf, "2 异常物不在原位 activeSelf=" + (specimen != null ? specimen.activeSelf.ToString() : "null") + "（模拟已拾走）");

            // 3 真实上升沿
            string via;
            int fired = RushFireVisitBegin(mb, out via);
            check(fired == 1, "3 OnVisitBegin 触发 " + fired + " 次（" + via + "：edge=真实上升沿）（expect 1）");
            check(!r.Triggered && float.IsNegativeInfinity(r.TriggeredAt) && !r.IsRushing, "4 复位 rush：triggered=" + r.Triggered + " isRushing=" + r.IsRushing + " TriggeredAt=" + r.TriggeredAt + "（expect False/False/负无穷）");
            check(!la.Fired && !la.Running, "5 复位 arrival：fired=" + la.Fired + " running=" + la.Running + "（expect False/False）");

            // 4 不粘真：复明 + 在站 + 异常物不在原位 → 驱动 rush.Update 不得再次触发；arrival 也不会被拉起
            RushDrive(r);
            RushDrive(la);
            check(!r.Triggered && !r.IsRushing && !la.Fired && !la.Running, "6 异常物已被带走的重访：驱动 rush.Update / arrival.Update 后 triggered=" + r.Triggered + " isRushing=" + r.IsRushing + " fired=" + la.Fired + "（expect 全 False：IsRushing 不粘真）");

            // 清理
            if (specimen != null && specActive) specimen.SetActive(true);
            cleanup += RushRestoreWindow();
            PlayerRef.Teleport(pos0, rot0);
            RushDrive(mb);
            check(mb.PlayerInZone == inZone0, "7 清理·玩家回原位 " + pos0.ToString("F1") + " inZone=" + mb.PlayerInZone + "（expect " + inZone0 + "）");
        }
        catch (System.Exception e)
        {
            PlayerRef.Teleport(pos0, rot0);
            return "PT_RushReset: exception " + e.GetType().Name + ": " + e.Message + "\n" + sb;
        }
        sb.Insert(0, "PT_RushReset: " + pass + " passed, " + fail + " failed\n清理：" + cleanup + "\n");
        return sb.ToString();
    }

    /// <summary>场景收尾：灯组 GO 摆到灯泡质心（供黑暗区段判定用）+ 配电箱重链渐熄中枢。</summary>
    public static string Finalize2()
    {
        var sb = new StringBuilder();
        var lightsField = typeof(LightGroup).GetField("lights",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        foreach (var lg in Object.FindObjectsOfType<LightGroup>(true))
        {
            var lights = (Light[])lightsField.GetValue(lg);
            if (lights == null || lights.Length == 0) continue;
            Vector3 c = Vector3.zero; int n = 0;
            foreach (var l in lights) { if (l == null) continue; c += l.transform.position; n++; }
            if (n > 0)
            {
                c /= n;
                lg.transform.position = c;
                sb.AppendLine(lg.name + " -> " + c.ToString("F1"));
            }
        }
        var cab = Object.FindObjectsOfType<PowerCabinet>(true);
        var mb = Object.FindObjectsOfType<MetroBlackout>(true);
        if (cab.Length > 0 && mb.Length > 0)
        {
            SetPrivate(cab[0], "blackout", mb[0]);
            sb.AppendLine("cabinet->blackout relinked");
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return sb.ToString();
    }
}
