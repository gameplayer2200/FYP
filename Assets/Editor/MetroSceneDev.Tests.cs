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
