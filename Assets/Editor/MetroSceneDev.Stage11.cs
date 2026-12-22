using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Metro 异世界开发工具（分部 7）：阶段 11 —— 给上层大厅的「LINE SNAKE」街机接上贪吃蛇
/// （MetroArcadeSnake）：屏幕渲染器、币口、代币预制件、音源、交互标签；验收与 Play 测试。幂等。
/// </summary>
public static partial class MetroSceneDev
{
    // ================= 阶段 11：街机贪吃蛇 =================

    private const string TokenPrefabPath = "Assets/Prefab/Metro/GameToken.prefab";

    /// <summary>「游戏代币」预制件：黄铜圆片 + 红心 + ScrapPickup（15 点，图标 scrap）。已存在就直接返回。</summary>
    private static GameObject EnsureGameTokenPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(TokenPrefabPath);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder("Assets/Prefab/Metro")) AssetDatabase.CreateFolder("Assets/Prefab", "Metro");

        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "游戏代币";
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.localScale = new Vector3(0.09f, 0.006f, 0.09f);          // 圆片：半径 4.5cm、厚 1.2cm
        var brass = McMaterial("MC_Brass");
        if (brass != null) go.GetComponent<Renderer>().sharedMaterial = brass;

        var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        core.name = "币心";
        UnityEngine.Object.DestroyImmediate(core.GetComponent<Collider>());
        core.transform.SetParent(go.transform, false);
        core.transform.localScale = new Vector3(0.4f, 1.4f, 0.4f);
        var knob = McMaterial("MC_Knob");
        if (knob != null) core.GetComponent<Renderer>().sharedMaterial = knob;

        var bc = go.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.1f, 1.2f, 1.1f);                              // 父级缩放 (0.09,0.006,0.09) 后 ≈ 直径 10cm、厚 7mm
        var sp = go.AddComponent<ScrapPickup>();
        var so = new SerializedObject(sp);
        so.FindProperty("scrapName").stringValue = "游戏代币";
        so.FindProperty("pointValue").intValue = 15;
        so.FindProperty("iconName").stringValue = "token";
        so.FindProperty("weight").floatValue = 1.0f;
        so.FindProperty("pickupHint").stringValue = "拾取「游戏代币」——带回收容台兑换点数";
        so.ApplyModifiedPropertiesWithoutUndo();
        SetText(go.AddComponent<InteractionLabel>(), "text", "拾取 游戏代币");

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, TokenPrefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    /// <summary>老版本的代币预制件碰撞体只有 9mm（size 没乘父级缩放）：每次搭建都按现在的尺寸写一遍。</summary>
    private static void FixTokenCollider(GameObject prefab)
    {
        var root = PrefabUtility.LoadPrefabContents(TokenPrefabPath);
        try
        {
            var bc = root.GetComponent<BoxCollider>();
            var want = new Vector3(1.1f, 1.2f, 1.1f);
            if (bc != null && bc.size != want) { bc.size = want; PrefabUtility.SaveAsPrefabAsset(root, TokenPrefabPath); }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>阶段 11 搭建（幂等）：给街机挂脚本并接线。</summary>
    public static string Stage11_Run()
    {
        var sb = new StringBuilder();
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "Metro") return "请在 Metro 场景里运行（当前：" + scene.name + "）";
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var host = root.Find("街机");
        if (host == null) return "街机不存在——先跑 Stage10_Run";
        var inst = host.Find("MC_街机模型");
        if (inst == null) return "MC_街机模型不存在——先跑 Stage10_Run";

        var snake = EnsureComp<MetroArcadeSnake>(host.gameObject);
        {   // 场景里存着旧文案时顺手更新（双游戏终端选单 + 推箱子）
            var soSnake = new SerializedObject(snake);
            soSnake.FindProperty("idleLabel").stringValue = "按 E 启动街机终端（贪吃蛇 / 推箱子 · 可兑游戏代币）";
            soSnake.FindProperty("idleLabelRewarded").stringValue = "按 E 启动街机终端（本次代币已兑完）";
            soSnake.FindProperty("playingLabel").stringValue = "WASD / 方向键转向 · R 重开 · 按 E 离开游戏机";
            soSnake.ApplyModifiedPropertiesWithoutUndo();
        }
        var screen = FindRendererBySuffix(inst.gameObject, "MC_ArcadeScreen");
        if (screen == null) return "街机屏幕节点（MC_ArcadeScreen）找不到";
        SetPrivate(snake, "screenRenderer", screen);
        var idleMat = McMaterial("MC_ArcadeScreen");
        if (idleMat != null)
        {
            screen.sharedMaterial = idleMat;                 // 场景里也存成这份资产
            SetPrivate(snake, "idleMaterial", idleMat);
        }

        // 币口：柜子局部 (0, 0.30, 0.46)，朝向 = 柜子正面
        var tray = host.Find("MC_币口");
        if (tray == null) { tray = new GameObject("MC_币口").transform; tray.SetParent(host, true); }
        tray.SetPositionAndRotation(inst.transform.TransformPoint(new Vector3(0f, 0.30f, 0.46f)), inst.transform.rotation);
        SetPrivate(snake, "coinTray", tray);

        var prefab = EnsureGameTokenPrefab();
        FixTokenCollider(prefab);
        SetPrivate(snake, "rewardPrefab", prefab);
        sb.AppendLine("token prefab: " + TokenPrefabPath + " icon scrap exists=" + System.IO.File.Exists("Assets/Resources/UI/Icons/scrap.png"));

        var src = EnsureComp<AudioSource>(host.gameObject);
        src.playOnAwake = false; src.spatialBlend = 1f; src.minDistance = 2f; src.maxDistance = 14f; src.volume = 0.9f;
        SetPrivate(snake, "sfx", src);

        var lbl = EnsureComp<InteractionLabel>(host.gameObject);
        SetText(lbl, "text", "按 E 启动街机终端（贪吃蛇 / 推箱子）");
        SetPrivate(snake, "label", lbl);

        EditorUtility.SetDirty(snake);
        EditorUtility.SetDirty(host.gameObject);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        sb.AppendLine(SaveAll());
        return sb.ToString();
    }

    /// <summary>阶段 11 验收（只读）。</summary>
    public static string Verify11()
    {
        var root = GameRoot();
        if (root == null) return "MetroGameplay NOT FOUND";
        var host = root.Find("街机");
        if (host == null) return "街机 MISSING";
        var s = host.GetComponent<MetroArcadeSnake>();
        if (s == null) return "MetroArcadeSnake MISSING（先跑 Stage11_Run）";
        var so = new SerializedObject(s);
        var screen = so.FindProperty("screenRenderer").objectReferenceValue as Renderer;
        var tray = so.FindProperty("coinTray").objectReferenceValue as Transform;
        var prefab = so.FindProperty("rewardPrefab").objectReferenceValue as GameObject;
        var lbl = host.GetComponent<InteractionLabel>();
        var scrap = prefab != null ? prefab.GetComponent<ScrapPickup>() : null;
        var sso = scrap != null ? new SerializedObject(scrap) : null;
        return "街机: screen=" + (screen != null ? screen.name : "NULL") + " tray=" + (tray != null ? tray.position.ToString("F2") + " fwd=" + tray.forward.ToString("F1") : "NULL")
            + " rewardPrefab=" + (prefab != null ? prefab.name + "(" + (sso != null ? sso.FindProperty("pointValue").intValue + "点/" + sso.FindProperty("iconName").stringValue : "?") + ")" : "NULL")
            + " label=" + (lbl != null ? lbl.Text : "NULL") + " sfx=" + (so.FindProperty("sfx").objectReferenceValue != null)
            + " state=" + s.StateName + " rewarded=" + s.RewardedThisVisit;
    }

    /// <summary>PT_Snake（Play 模式）：没电时按 E 不开 → 复电后开玩并冻结 → 转向 / 禁止回头 / 吃食物 → 达标撞墙吐币 → 退出解锁 → 二次游玩不再吐币。</summary>
    public static string PT_Snake()
    {
        var sb = new StringBuilder();
        GamePause.Set(false);
        Application.runInBackground = true;
        var s = UnityEngine.Object.FindObjectOfType<MetroArcadeSnake>(true);
        var player = PlayerRef.Root;
        if (s == null || player == null) return "arcade/player missing";
        var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true);
        UnityEngine.Physics.SyncTransforms();
        PlayerRef.Teleport(new Vector3(-48.6f, 94.03f, 139.5f), Quaternion.Euler(0f, -90f, 0f));   // 站在机器前（柜子在 −49.45 朝东），面朝屏幕
        typeof(MetroBlackout).GetProperty("PlayerInZone").SetValue(mb, true, null);
        int pass = 0, fail = 0;
        Action<bool, string> check = (ok, what) => { if (ok) { pass++; sb.AppendLine("  ✓ " + what); } else { fail++; sb.AppendLine("  ✗ " + what + "  << " + s.DebugState()); } };

        // 0) 没电时按 E：不进游戏，只提示
        if (!MetroBlackout.PowerRestored)
        {
            s.Interact(player.gameObject);
            check(s.StateName == "Idle" && !PlayerInputGate.Locked, "没电时按 E 不开玩（state=" + s.StateName + "）");
            mb.RestoreAll();
        }
        else sb.AppendLine("  (已复电，跳过没电分支)");

        // 1) 开玩：按 E 进入 METRO-OS 选单并冻结移动 → 选 1 进入贪吃蛇倒计时
        s.Interact(player.gameObject);
        check(s.StateName == "Menu" && PlayerInputGate.Locked, "按 E 进入 METRO-OS 选单 → " + s.StateName + "，移动被冻结");
        var ft = typeof(MetroArcadeSnake);
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        check((int)ft.GetField("ignoreExitFrames", flags).GetValue(s) == 2, "开玩帧起两帧不读退出键（同一个 E 不会既开又关）");
        typeof(MetroArcadeSnake).GetMethod("StartGame", flags).Invoke(s, null);
        check(s.StateName == "Countdown", "启动 LINE SNAKE → Countdown");
        s.DebugSkipCountdown();
        check(s.StateName == "Playing", "倒计时结束 → Playing");

        // 2) 吃食物：蛇 (4,6)×3 朝右，食物放在 (6,6)
        s.DebugSetSnake(4, 6, 3, 1, 0);
        s.DebugPlaceFood(6, 6);
        s.DebugTick(); s.DebugTick();
        check(s.Score == 10 && s.DebugState().Contains("len=4"), "吃到食物：score=" + s.Score);

        // 3) 禁止 180° 回头；正常转向生效
        s.DebugTurn(-1, 0);
        s.DebugTick();
        check(s.DebugState().Contains("dir=(1, 0)") && s.DebugState().Contains("head=(7, 6)"), "按回头键无效，蛇继续向右");
        s.DebugTurn(0, 1);
        s.DebugTick();
        check(s.DebugState().Contains("dir=(0, 1)") && s.DebugState().Contains("head=(7, 7)"), "按上键转向 → dir=(0,1)");

        // 4) 达标：把分数推到 70，再吃一个到 80
        s.DebugSetScore(70);
        s.DebugSetSnake(10, 6, 3, 1, 0);
        s.DebugPlaceFood(11, 6);
        s.DebugTick();
        check(s.Score == 80, "分数到 " + s.Score);

        // 5) 撞墙 → 结算 + 吐币（按场上代币数量算，先后顺序无关）
        int tokensBefore = UnityEngine.Object.FindObjectsOfType<ScrapPickup>(true).Count(x => x.name.StartsWith("游戏代币"));
        s.DebugSetSnake(21, 6, 3, 1, 0);            // gridW = 22 → 下一格出界
        s.DebugTick();
        check(s.StateName == "Result", "撞墙 → " + s.StateName);
        int tokensAfter = UnityEngine.Object.FindObjectsOfType<ScrapPickup>(true).Count(x => x.name.StartsWith("游戏代币"));
        check(tokensAfter == tokensBefore + 1 && s.LastReward != null && s.RewardedThisVisit, "吐出一枚游戏代币（场上 " + tokensBefore + " → " + tokensAfter + "）");
        var scrap = s.LastReward != null ? s.LastReward.GetComponent<ScrapPickup>() : null;
        check(scrap != null && s.LastReward.GetComponent<InteractionLabel>() != null, "代币可拾取：ScrapPickup + InteractionLabel");
        check(s.DebugState().Contains("R 重开"), "标签切到贪吃蛇操作提示");

        // 6) 退出 → 解锁、屏幕还原
        s.Interact(player.gameObject);
        check(s.StateName == "Idle" && !PlayerInputGate.Locked, "按 E 退出 → Idle，移动解锁");
        s.Interact(player.gameObject);                       // 同一瞬间的第二次 Interact 必须被挡住
        check(s.StateName == "Idle" && !PlayerInputGate.Locked, "退出后 0.25s 内再按 E 不会重开");
        var screen = new SerializedObject(s).FindProperty("screenRenderer").objectReferenceValue as Renderer;
        var blk = new MaterialPropertyBlock();
        if (screen != null) screen.GetPropertyBlock(blk);
        var idleTex = blk.GetTexture("_MainTex");
        check(idleTex != null && idleTex.name == "arcade_terminal_canvas", "屏幕还原为屏保（block 贴图=" + (idleTex != null ? idleTex.name : "null") + "）");
        check(s.DebugState().Contains("本次代币已兑完"), "标签变为「本次代币已兑完」");
        ft.GetField("interactBlockUntil", flags).SetValue(s, -1f);   // 测试是同步跑的，Time.time 不走：手动把 0.25s 守卫拨过去

        // 7) 二次游玩：同样达标，不再吐币
        s.Interact(player.gameObject);
        typeof(MetroArcadeSnake).GetMethod("StartGame", flags).Invoke(s, null);
        s.DebugSkipCountdown();
        s.DebugSetScore(80);
        s.DebugSetSnake(21, 6, 3, 1, 0);
        GameObject token = s.LastReward;
        s.DebugTick();
        check(s.StateName == "Result" && s.LastReward == token, "二次游玩同样达标，但不再吐新币（LastReward 未变=" + (s.LastReward == token) + "）");
        s.Interact(player.gameObject);
        ft.GetField("interactBlockUntil", flags).SetValue(s, -1f);

        // 8) 离屏自动退出：人被瘫倒 / 传走时不该带着锁
        s.Interact(player.gameObject);
        typeof(MetroArcadeSnake).GetMethod("StartGame", flags).Invoke(s, null);
        s.DebugSkipCountdown();
        check(s.StateName == "Playing" && PlayerInputGate.Locked, "第三次开玩 → Playing，移动冻结");
        var restorePos = player.position;
        PlayerRef.Teleport(restorePos + Vector3.right * 6f, player.rotation);
        typeof(MetroArcadeSnake).GetMethod("Update", flags).Invoke(s, null);
        check(s.StateName == "Idle" && !PlayerInputGate.Locked, "人离屏 6m → 自动退出并解锁");
        PlayerRef.Teleport(restorePos, player.rotation);

        sb.Insert(0, "PT_Snake: " + pass + " passed, " + fail + " failed\n");
        return sb.ToString();
    }

    /// <summary>吐币落点复查（Play 模式，吐币 0.5s 后调用）：代币要立在地上，不能悬空；碰撞体要是硬币大小。</summary>
    public static string PT_SnakeTokenRest()
    {
        var s = UnityEngine.Object.FindObjectOfType<MetroArcadeSnake>(true);
        var tok = s != null ? s.LastReward : null;
        if (tok == null) return "PT_SnakeTokenRest: 场上没有代币";
        var bc = tok.GetComponent<BoxCollider>();
        Vector3 size = bc != null ? Vector3.Scale(bc.size, tok.transform.lossyScale) : Vector3.zero;
        RaycastHit floor;
        // 从代币旁边 0.3m 往下探，避免射线打到代币自己的碰撞体
        Vector3 probe = tok.transform.position + new Vector3(0f, 0.5f, 0.3f);
        float floorY = Physics.Raycast(probe, Vector3.down, out floor, 3f, ~0, QueryTriggerInteraction.Ignore) ? floor.point.y : float.NaN;
        float hover = tok.transform.position.y - floorY;
        bool ok = hover > 0.03f && hover < 0.08f && size.x > 0.08f && size.z > 0.08f;
        return "PT_SnakeTokenRest: " + (ok ? "PASS" : "FAIL") + " hover=" + hover.ToString("F3") + "m (expect 0.05) collider=" + size.ToString("F3") + " pos=" + tok.transform.position.ToString("F2");
    }

    /// <summary>PT_Snake 屏幕截图三连：待机 / 游玩 / 结算。Play 模式调用。</summary>
    public static string PT_SnakeShots()
    {
        var sb = new StringBuilder();
        var s = UnityEngine.Object.FindObjectOfType<MetroArcadeSnake>(true);
        if (s == null) return "arcade missing";
        var so = new SerializedObject(s);
        var screen = so.FindProperty("screenRenderer").objectReferenceValue as Renderer;
        if (screen == null) return "screen missing";
        Vector3 c = screen.bounds.center;
        Vector3 fwd = screen.transform.forward; fwd.y = 0f; fwd = fwd.normalized;
        Vector3 eye = c + fwd * 0.62f + Vector3.up * 0.03f;
        sb.AppendLine(Screenshot(eye.x, eye.y, eye.z, c.x, c.y, c.z, "metro_v10_snake_idle.png", 960, 540, 42f, true));
        if (!MetroBlackout.PowerRestored) { var mb = UnityEngine.Object.FindObjectOfType<MetroBlackout>(true); mb.RestoreAll(); }
        s.Interact(null);
        s.DebugSkipCountdown();
        s.DebugSetSnake(4, 6, 5, 1, 0);
        s.DebugPlaceFood(9, 6);
        s.DebugSetScore(40);
        s.DebugTick();
        sb.AppendLine(Screenshot(eye.x, eye.y, eye.z, c.x, c.y, c.z, "metro_v10_snake_play.png", 960, 540, 42f, true));
        s.DebugSetScore(80);
        s.DebugSetSnake(21, 6, 3, 1, 0);
        s.DebugTick();
        // 结算开头有 0.3 秒噪点“抽一下”，截图要等它过去：直接把噪点关掉重画结算
        var ft = typeof(MetroArcadeSnake);
        ft.GetField("glitching", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(s, false);
        ft.GetMethod("DrawResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, null);
        sb.AppendLine(Screenshot(eye.x, eye.y, eye.z, c.x, c.y, c.z, "metro_v10_snake_result.png", 960, 540, 42f, true));
        // 顺手拍一张吐出来的代币
        if (s.LastReward != null)
        {
            Vector3 t = s.LastReward.transform.position;
            sb.AppendLine(Screenshot(t.x - 0.5f, t.y + 0.35f, t.z - 0.35f, t.x, t.y, t.z, "metro_v10_snake_token.png", 960, 540, 40f, true));
        }
        s.Interact(null);
        return sb.ToString();
    }
}
