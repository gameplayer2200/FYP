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

    // ── 视窗轨道：上下边轨 + 等分刻度（中段留空，不把画面切成两半）──
    private static void DrawRails(float w, float h, float inset, float t)
    {
        var rail = new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.20f);
        CrtTheme.Fill(new Rect(inset, inset, w - inset * 2f, t), rail);
        CrtTheme.Fill(new Rect(inset, h - inset - t, w - inset * 2f, t), rail);

        float tick = CrtTheme.Px(7f);
        for (int i = 1; i < 18; i++)
        {
            if (i == 9) continue;
            float x = Mathf.Round(inset + (w - inset * 2f) * i / 18f);
            bool major = i % 3 == 0;
            float len = major ? tick : tick * 0.55f;
            CrtTheme.Fill(new Rect(x, inset, t, len), rail);
            CrtTheme.Fill(new Rect(x, h - inset - len, t, len), rail);
        }

        // 左右侧轨中段短刻度：只交代"镜筒边界"，不封边
        float mid = h * 0.5f;
        for (int i = -1; i <= 1; i++)
        {
            float y = Mathf.Round(mid + i * CrtTheme.Px(34f));
            CrtTheme.Fill(new Rect(inset, y, CrtTheme.Px(9f), t), rail);
            CrtTheme.Fill(new Rect(w - inset - CrtTheme.Px(9f), y, CrtTheme.Px(9f), t), rail);
        }
    }

    // ── 四角光学角标 ──
    private static void DrawOptics(float w, float h, float inset, float t)
    {
        float arm = CrtTheme.Px(26f);
        var c = new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.50f);
        Corner(inset, inset, 1f, 1f, arm, t, c);
        Corner(w - inset, inset, -1f, 1f, arm, t, c);
        Corner(inset, h - inset, 1f, -1f, arm, t, c);
        Corner(w - inset, h - inset, -1f, -1f, arm, t, c);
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