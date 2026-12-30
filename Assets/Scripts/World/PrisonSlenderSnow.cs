using UnityEngine;

/// <summary>
/// 瘦长鬼影「锁定玩家」时的雪花屏：CRT 电视失去信号的白噪声 + 横向撕裂条 + 一条缓慢下滚的亮带。
///
/// <para>出现时机：它已经**锁定玩家**（搜索阶段结束）、而玩家此刻**没看着它** → 雪花屏升起，
/// 强度由调用方按距离写入（离玩家越近越严重）；玩家把视线对准它 → 雪花屏退去。
/// 暂停菜单打开时完全不绘制（界面不受影响）；它被抓/消散/退场时立刻清空。</para>
///
/// <para>纯 OnGUI 绘制（与 <see cref="CrtOverlay"/> 同款、不需要 Canvas/材质/着色器），
/// 随机噪声贴图也是一次性生成的 128×128 灰度图，运行时零外部资源。</para>
/// </summary>
[DefaultExecutionOrder(32010)]
public class PrisonSlenderSnow : MonoBehaviour
{
    [Header("雪花屏")]
    [Tooltip("峰值不透明度")]
    [Range(0f, 1f)]
    [SerializeField] private float maxAlpha = 0.42f;

    [Tooltip("强度每秒变化量（1 = 1 秒从无到满）")]
    [SerializeField] private float blendSpeed = 1.6f;

    [Tooltip("雪花屏的色偏")]
    [SerializeField] private Color tint = new Color(0.86f, 0.90f, 0.95f, 1f);

    private const int NoiseSize = 128;

    private Texture2D noise;
    private float target;
    private float level;

    /// <summary>当前雪花强度 0~1。</summary>
    public float Level { get { return level; } }

    private void Awake()
    {
        BuildNoise();
    }

    private void OnDestroy()
    {
        if (noise != null) Destroy(noise);
    }

    /// <summary>雪花强度（0~1）：由 PrisonSlender 按锁定状态与距离写入。</summary>
    public void SetStrength(float strength)
    {
        target = Mathf.Clamp01(strength);
    }

    /// <summary>立刻清掉雪花（被抓 / 消散 / 退场）。</summary>
    public void Clear()
    {
        target = 0f;
        level = 0f;
    }

    private void Update()
    {
        if (level == target) return;
        level = Mathf.MoveTowards(level, target, blendSpeed * Time.unscaledDeltaTime);
    }

    private void OnGUI()
    {
        if (level <= 0.001f || noise == null) return;
        if (GamePause.Paused) return;   // 暂停菜单（Esc）不受花屏影响
        if (Event.current == null || Event.current.type != EventType.Repaint) return;

        float w = Screen.width;
        float h = Screen.height;
        float a = level;

        Color prev = GUI.color;

        // 1) 底噪：整屏雪花，逐帧随机偏移 UV（电视没有信号的沙沙感）
        float tilesX = Mathf.Max(1f, w / 320f);
        float tilesY = Mathf.Max(1f, h / 240f);
        float flicker = 0.82f + 0.18f * Random.value;
        GUI.color = new Color(tint.r, tint.g, tint.b, a * maxAlpha * flicker);
        GUI.DrawTextureWithTexCoords(
            new Rect(0f, 0f, w, h),
            noise,
            new Rect(Random.value, Random.value, tilesX, tilesY),
            true);

        // 2) 横向撕裂条：几道明暗相间的细条，逐帧随机出现
        int bars = Mathf.RoundToInt(Mathf.Lerp(0f, 5f, a));
        for (int i = 0; i < bars; i++)
        {
            float y = Random.value * h;
            float bh = Random.Range(1f, Mathf.Max(2f, h * 0.03f));
            if (Random.value < 0.65f)
                GUI.color = new Color(1f, 1f, 1f, Random.Range(0.05f, 0.18f) * a);
            else
                GUI.color = new Color(0f, 0f, 0f, Random.Range(0.15f, 0.35f) * a);
            GUI.DrawTexture(new Rect(0f, y, w, bh), Texture2D.whiteTexture);
        }

        // 3) 缓慢下滚的亮带（老电视的场同步条）
        float band = h * 0.06f;
        float bandY = Mathf.Repeat(Time.unscaledTime * h * 0.12f, h + band) - band;
        GUI.color = new Color(1f, 1f, 1f, 0.045f * a);
        GUI.DrawTexture(new Rect(0f, bandY, w, band), Texture2D.whiteTexture);

        GUI.color = prev;
    }

    private void BuildNoise()
    {
        if (noise != null) return;

        noise = new Texture2D(NoiseSize, NoiseSize, TextureFormat.RGBA32, false);
        noise.name = "PrisonSlenderSnowNoise";
        noise.wrapMode = TextureWrapMode.Repeat;
        noise.filterMode = FilterMode.Point;

        Color32[] px = new Color32[NoiseSize * NoiseSize];
        for (int i = 0; i < px.Length; i++)
        {
            byte v = (byte)Random.Range(0, 256);
            // 让一部分像素是纯暗/纯亮，雪花才有颗粒的对比度
            px[i] = new Color32(v, v, v, 255);
        }
        noise.SetPixels32(px);
        noise.Apply(false, true);
    }
}
