using UnityEngine;

/// <summary>
/// 机器人视窗层：把整块 HUD 收进"机体视觉系统"的框里。
///
/// 画什么：
///   · 视窗轨道（上下边轨 + 等分刻度）与四角光学角标 —— 让画面看起来是"从镜头里看出去"的；
///   · 遥测只留两行：方位与速度（右下角右对齐）。坐标、视场、系统标识、张力/锚定仪表都撤掉了，
///     那些读数在别的 HUD（订单板 / 播报）里已经有对应信息，重复只会糊屏；
///   · 开机自检三行打字机文字（每次 Play 一次，3 秒后淡出）。
///
/// 层级：负的执行序（比所有 HUD 先画），电量块、准心、提示条、交互目标框都压在框线之上，
/// 不会被视窗压住。暂停 / 回收商店 / 装载页接管界面时整体收起。
/// </summary>
[DefaultExecutionOrder(-100)]
public class RobotVisor : MonoBehaviour
{
    private static RobotVisor instance;

    private float spawnedAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        if (instance != null) return;
        var go = new GameObject("Robot Visor");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<RobotVisor>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    private void Awake()
    {
        spawnedAt = Time.unscaledTime;
    }

    private void OnGUI()
    {
        if (!PlayerRef.IsReady) return;
        if (GamePause.Paused || UiCursorGate.Active || PlayerInputGate.Locked) return;

        float w = Screen.width;
        float h = Screen.height;
        float inset = CrtTheme.Px(14f);
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));

        DrawRails(w, h, inset, t);
        DrawOptics(w, h, inset, t);
        DrawTelemetry(w, h, inset);
        DrawBoot();
    }

    // ── 视窗导轨：上下两条机加工导轨（两端端板 + 螺栓）+ 等分刻度 + 来回走的扫描游标 ──
    private static void DrawRails(float w, float h, float inset, float t)
    {
        var rail = new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.26f);
        var steel = new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.85f);
        float railT = t * 2f;

        CrtTheme.Fill(new Rect(inset, inset, w - inset * 2f, railT), rail);
        CrtTheme.Fill(new Rect(inset, h - inset - railT, w - inset * 2f, railT), rail);

        // 端板 + 螺栓：导轨不是一根线，是装在机体上的零件
        float capW = CrtTheme.Px(20f), capH = CrtTheme.Px(9f);
        float bolt = Mathf.Max(3f, CrtTheme.Px(5f));
        EndCap(inset, inset - (capH - railT) * 0.5f, capW, capH, bolt, steel);
        EndCap(w - inset - capW, inset - (capH - railT) * 0.5f, capW, capH, bolt, steel);
        EndCap(inset, h - inset - railT - (capH - railT) * 0.5f, capW, capH, bolt, steel);
        EndCap(w - inset - capW, h - inset - railT - (capH - railT) * 0.5f, capW, capH, bolt, steel);

        float tick = CrtTheme.Px(7f);
        for (int i = 1; i < 18; i++)
        {
            if (i == 9) continue;
            float x = Mathf.Round(inset + (w - inset * 2f) * i / 18f);
            bool major = i % 3 == 0;
            float len = major ? tick : tick * 0.55f;
            CrtTheme.Fill(new Rect(x, inset + railT, t, len), rail);
            CrtTheme.Fill(new Rect(x, h - inset - railT - len, t, len), rail);
        }

        // 扫描游标：两枚指示灯沿导轨缓慢对走（镜头在巡检）
        float span = w - inset * 2f - capW * 2f;
        float p = Mathf.Repeat(Time.unscaledTime * 0.055f, 1f);
        float p2 = Mathf.Repeat(p + 0.5f, 1f);
        float lampW = CrtTheme.Px(16f);
        UiFx.Lamp(new Rect(inset + capW + span * p, inset - CrtTheme.Px(1f), lampW, railT + CrtTheme.Px(2f)), CrtTheme.Done, 0.9f);
        UiFx.Lamp(new Rect(inset + capW + span * p2, h - inset - railT - CrtTheme.Px(1f), lampW, railT + CrtTheme.Px(2f)), CrtTheme.Done, 0.9f);

        // 左右关节臂：中段一小截竖臂 + 上下螺栓，只交代"镜筒边界"，不封边
        float mid = h * 0.5f;
        for (int i = -1; i <= 1; i++)
        {
            float y = Mathf.Round(mid + i * CrtTheme.Px(34f));
            CrtTheme.Fill(new Rect(inset, y, CrtTheme.Px(9f), t), rail);
            CrtTheme.Fill(new Rect(w - inset - CrtTheme.Px(9f), y, CrtTheme.Px(9f), t), rail);
        }
        float armH = CrtTheme.Px(72f), armW = CrtTheme.Px(4f);
        CrtTheme.Fill(new Rect(inset, mid - armH * 0.5f, armW, armH), rail);
        CrtTheme.Fill(new Rect(w - inset - armW, mid - armH * 0.5f, armW, armH), rail);
        CrtChassis.Bolt(inset - CrtTheme.Px(1f), mid - armH * 0.5f - bolt * 0.5f, bolt, steel);
        CrtChassis.Bolt(inset - CrtTheme.Px(1f), mid + armH * 0.5f - bolt * 0.5f, bolt, steel);
        CrtChassis.Bolt(w - inset - bolt + CrtTheme.Px(1f), mid - armH * 0.5f - bolt * 0.5f, bolt, steel);
        CrtChassis.Bolt(w - inset - bolt + CrtTheme.Px(1f), mid + armH * 0.5f - bolt * 0.5f, bolt, steel);
    }

    private static void EndCap(float x, float y, float w, float h, float bolt, Color c)
    {
        CrtTheme.Fill(new Rect(x, y, w, h), new Color(c.r, c.g, c.b, 0.30f));
        CrtTheme.Fill(new Rect(x, y, w, Mathf.Max(1f, Mathf.Round(CrtTheme.Scale))), new Color(1f, 1f, 1f, 0.10f));
        CrtChassis.Bolt(x + (w - bolt) * 0.5f, y + (h - bolt) * 0.5f, bolt, c);
    }

    // ── 四角光学角标：加粗的 L 形支架 + 角上一枚螺栓 ──
    private static void DrawOptics(float w, float h, float inset, float t)
    {
        float arm = CrtTheme.Px(28f);
        float th = t * 2f;
        var c = new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.62f);
        Corner(inset, inset, 1f, 1f, arm, th, c);
        Corner(w - inset, inset, -1f, 1f, arm, th, c);
        Corner(inset, h - inset, 1f, -1f, arm, th, c);
        Corner(w - inset, h - inset, -1f, -1f, arm, th, c);
    }

    private static void Corner(float x, float y, float dx, float dy, float arm, float t, Color c)
    {
        CrtTheme.Fill(new Rect(dx > 0f ? x : x - arm, dy > 0f ? y : y - t, arm, t), c);
        CrtTheme.Fill(new Rect(dx > 0f ? x : x - t, dy > 0f ? y : y - arm, t, arm), c);
    }

    // ── 遥测：只留两行（方位 / 速度），右下角右对齐 ──
    // 版面约束：左上归电量块，右上归订单板 / 值班播报 / 异常物计数；坐标、视场、
    // 系统标识、张力与锚定仪表都撤掉了——重复读数只会糊屏。
    private static void DrawTelemetry(float w, float h, float inset)
    {
        float pad = CrtTheme.Px(12f);
        var dimR = CrtTheme.Style(10, CrtTheme.InkDim, false, false, TextAnchor.MiddleRight);
        float colW = CrtTheme.Px(300f);
        float rx = w - inset - pad - colW;

        int yaw = 0;
        if (PlayerRef.Root != null) yaw = Mathf.RoundToInt(Mathf.Repeat(PlayerRef.Root.eulerAngles.y, 360f));
        float speed = 0f;
        if (PlayerRef.Controller != null)
        {
            Vector3 v = PlayerRef.Controller.velocity;
            speed = new Vector2(v.x, v.z).magnitude;
        }

        float rowH = CrtTheme.Px(18f);
        float bottom = h - inset - CrtTheme.Px(8f) - rowH;

        GUI.Label(new Rect(rx, bottom, colW, rowH),
            "速度 " + speed.ToString("F1") + " m/s", dimR);
        GUI.Label(new Rect(rx, bottom - rowH, colW, rowH),
            "方位 " + yaw.ToString("000") + "°", dimR);

        // 左下：机体钢印（这台机器自己的编号）——与右下遥测对称，把画面收成"一台设备"
        GUI.Label(new Rect(inset + pad, bottom, CrtTheme.Px(260f), rowH),
            "UNIT FYP-07 // 机体", CrtTheme.DataStyle(9, CrtTheme.InkFaint, TextAnchor.MiddleLeft));
    }

    // ── 开机自检：每次 Play 一次，3 秒后淡出 ──
    private void DrawBoot()
    {
        float age = Time.unscaledTime - spawnedAt;
        if (age > 3.2f) return;

        float fade = Mathf.Clamp01((3.2f - age) / 0.7f);
        var c = new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, fade);
        float x = CrtTheme.Px(40f);
        float y = Screen.height * 0.30f;
        string[] lines = { "> 视觉子系统 上线", "> 眼机标定 完成", "> 姿态解算 就绪" };

        for (int i = 0; i < lines.Length; i++)
        {
            string shown = CrtTheme.Reveal(lines[i], age - i * 0.45f, 34f);
            if (string.IsNullOrEmpty(shown)) continue;
            GUI.Label(new Rect(x, y + i * CrtTheme.Px(20f), CrtTheme.Px(360f), CrtTheme.Px(18f)),
                shown, CrtTheme.Style(11, c, false, false, TextAnchor.MiddleLeft));
        }
    }
}