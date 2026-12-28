using UnityEngine;

/// <summary>
/// 瘦长鬼影（PrisonSlender）的「黑雾」外观：没有任何模型，整团是运行时用粒子系统
/// 程序生成的黑色烟雾——一个细高的人形雾柱（核心）+ 外围更淡更散的游丝。
///
/// <para><b>为什么不用模型</b>：Slender 的核心是「你看着它，它就不动」，它需要的是
/// 一个在黑暗里也能辨认的高瘦剪影，而不是可读的五官和衣服。黑色烟雾刚好：
/// 在亮处是一团吞光的黑影，在暗处只剩轮廓边缘的微光。</para>
///
/// <para><b>零外部资源</b>：贴图（柔边 + fbm 噪声的烟团）在 Awake 里临时生成，
/// 材质用 Resources 里的 <c>FYP/VFX/PrisonSlenderFog</c> 无光照叠加着色器。
/// 不依赖任何图片 / 预制体 / 模型文件，不会因为换机器丢引用。</para>
///
/// <para><b>和 PrisonSlender 的配合</b>：SetShown 负责出场/退场（会立刻补发一层粒子，
/// 不会「淡入半天才出现」）；SetFrozen 在玩家注视时把粒子系统 Pause 住，
/// 让雾也定格——「它不动」的规则连雾一起算。</para>
/// </summary>
[DisallowMultipleComponent]
public class PrisonSlenderFog : MonoBehaviour
{
    [Header("雾团尺寸（米）")]
    [SerializeField] private float height = 2.9f;
    [SerializeField] private float width = 1.05f;
    [SerializeField] private float depth = 0.5f;

    [Header("雾气")]
    [Tooltip("0 = 很淡，1 = 浓黑")]
    [Range(0f, 1f)]
    [SerializeField] private float density = 0.82f;

    [Tooltip("雾的颜色，默认近乎纯黑")]
    [SerializeField] private Color fogColor = new Color(0.012f, 0.012f, 0.018f, 1f);

    private const int TextureSize = 64;

    private ParticleSystem core;
    private ParticleSystem wisps;
    private ParticleSystemRenderer coreRenderer;
    private ParticleSystemRenderer wispsRenderer;
    private Material runtimeMaterial;
    private Texture2D puffTexture;
    private bool built;
    private bool shown;
    private bool frozen;
    private bool dispersing;
    private float disperseLeft;
    private float disperseTotal = 1f;

    /// <summary>雾团当前是否显示。</summary>
    public bool IsShown { get { return shown; } }

    /// <summary>雾团当前是否被「注视」定格。</summary>
    public bool IsFrozen { get { return frozen; } }

    private void Awake()
    {
        Build();
        SetShown(false);
    }

    private void Update()
    {
        if (!dispersing) return;

        disperseLeft -= Time.deltaTime;
        float k = Mathf.Clamp01(disperseLeft / Mathf.Max(0.01f, disperseTotal));
        if (runtimeMaterial != null)
            runtimeMaterial.SetColor("_Color", new Color(1f, 1f, 1f, k));

        if (disperseLeft <= 0f)
        {
            dispersing = false;
            SetShown(false);
        }
    }

    /// <summary>
    /// 「被瞪散」：停止发射新粒子，剩余的雾在 duration 秒内淡掉（同时粒子寿命也会自然耗尽）。
    /// 期间 PrisonSlender 自己处理状态；结束后雾会自动隐藏。
    /// </summary>
    public void BeginDisperse(float duration)
    {
        if (!built || !shown) return;

        SetFrozen(false);
        dispersing = true;
        disperseTotal = Mathf.Max(0.05f, duration);
        disperseLeft = disperseTotal;

        if (core != null) core.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (wisps != null) wisps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    /// <summary>显形 / 隐藏。每次显形补发一层粒子，保证一出现就是完整的雾团。</summary>
    public void SetShown(bool on)
    {
        Build();
        shown = on;
        frozen = false;
        dispersing = false;

        if (runtimeMaterial != null)
            runtimeMaterial.SetColor("_Color", Color.white);

        if (coreRenderer != null) coreRenderer.enabled = on;
        if (wispsRenderer != null) wispsRenderer.enabled = on;

        if (core == null || wisps == null) return;

        if (!on)
        {
            core.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            wisps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return;
        }

        core.Play(true);
        wisps.Play(true);
        core.Emit(36);
        wisps.Emit(10);
    }

    /// <summary>玩家是否正盯着它：盯着时雾也定格，松眼后继续飘。</summary>
    public void SetFrozen(bool value)
    {
        if (!built || !shown || frozen == value) return;

        frozen = value;
        if (frozen)
        {
            core.Pause(true);
            wisps.Pause(true);
        }
        else
        {
            core.Play(true);
            wisps.Play(true);
        }
    }

    /// <summary>瞬移落点后补一小口雾（让新位置立刻「浓」起来）。</summary>
    public void Puff()
    {
        if (!built || !shown) return;
        core.Emit(14);
        wisps.Emit(4);
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
        if (puffTexture != null) Destroy(puffTexture);
    }

    // ------------------------------------------------------------------
    // 运行时构建
    // ------------------------------------------------------------------

    private void Build()
    {
        if (built) return;
        built = true;

        puffTexture = BuildPuffTexture(TextureSize);

        Shader shader = Resources.Load<Shader>("VFX/PrisonSlenderFog");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        runtimeMaterial = new Material(shader);
        runtimeMaterial.name = "PrisonSlenderFog (Runtime)";
        runtimeMaterial.mainTexture = puffTexture;
        runtimeMaterial.hideFlags = HideFlags.HideAndDontSave;

        float coreAlpha = Mathf.Clamp01(0.55f + 0.4f * density);
        float wispAlpha = Mathf.Clamp01(0.18f + 0.25f * density);

        // 核心：细高的人形雾柱，从左到右大约 1 个头宽，2.9 米高
        core = CreateFogSystem(
            "FogCore",
            minSize: 0.62f, maxSize: 1.30f,
            minLifetime: 2.4f, maxLifetime: 3.9f,
            rate: 22f, alphaMin: coreAlpha * 0.7f, alphaMax: coreAlpha,
            noiseStrength: 0.22f, noiseFrequency: 0.35f, driftSpeed: 0.16f,
            boxSize: new Vector3(width, height, depth),
            boxCenter: new Vector3(0f, height * 0.5f, 0f),
            sortingFudge: 0f);

        // 游丝：更大更淡的外围烟，把轮廓边缘打散
        wisps = CreateFogSystem(
            "FogWisps",
            minSize: 1.3f, maxSize: 2.5f,
            minLifetime: 3.2f, maxLifetime: 5.4f,
            rate: 7f, alphaMin: wispAlpha * 0.6f, alphaMax: wispAlpha,
            noiseStrength: 0.40f, noiseFrequency: 0.22f, driftSpeed: 0.24f,
            boxSize: new Vector3(width * 1.1f, height * 0.92f, depth * 1.3f),
            boxCenter: new Vector3(0f, height * 0.5f, 0f),
            sortingFudge: 1f);

        coreRenderer = core.GetComponent<ParticleSystemRenderer>();
        wispsRenderer = wisps.GetComponent<ParticleSystemRenderer>();
    }

    private ParticleSystem CreateFogSystem(
        string childName,
        float minSize, float maxSize,
        float minLifetime, float maxLifetime,
        float rate, float alphaMin, float alphaMax,
        float noiseStrength, float noiseFrequency, float driftSpeed,
        Vector3 boxSize, Vector3 boxCenter, float sortingFudge)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.prewarm = false;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLifetime, maxLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, driftSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(fogColor.r, fogColor.g, fogColor.b, alphaMin),
            new Color(fogColor.r, fogColor.g, fogColor.b, alphaMax));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 140;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = rate;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;
        shape.position = boxCenter;
        shape.rotation = Vector3.zero;
        shape.randomDirectionAmount = 0.45f;

        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = noiseStrength > 0f;
        noise.strength = noiseStrength;
        noise.frequency = noiseFrequency;
        noise.scrollSpeed = 0.1f;
        noise.octaveCount = 2;
        noise.quality = ParticleSystemNoiseQuality.Medium;
        noise.damping = true;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.separateAxes = false;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.25f, 1f),
            new Keyframe(0.7f, 1.05f),
            new Keyframe(1f, 0.45f)));

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.22f),
                new GradientAlphaKey(0.9f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = ps.rotationOverLifetime;
        rotationOverLifetime.enabled = true;
        rotationOverLifetime.separateAxes = false;
        rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.alignment = ParticleSystemRenderSpace.View;
        psr.sharedMaterial = runtimeMaterial;
        psr.sortingFudge = sortingFudge;
        psr.maxParticleSize = 1f;
        psr.minParticleSize = 0f;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        psr.receiveShadows = false;

        return ps;
    }

    /// <summary>生成一张柔边 + 分形噪声的烟团 alpha 贴图（白色 RGB，仅 alpha 有形状）。</summary>
    private static Texture2D BuildPuffTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        tex.name = "PrisonSlenderFogPuff";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float fx = (x + 0.5f) / size * 2f - 1f;
                float fy = (y + 0.5f) / size * 2f - 1f;
                float radius = Mathf.Sqrt(fx * fx + fy * fy);
                float falloff = Mathf.Clamp01(1f - radius);
                falloff = falloff * falloff * (3f - 2f * falloff);

                float n = Mathf.PerlinNoise(x * 0.085f + 11.3f, y * 0.085f + 4.7f) * 0.55f
                        + Mathf.PerlinNoise(x * 0.18f + 3.1f, y * 0.18f + 9.2f) * 0.30f
                        + Mathf.PerlinNoise(x * 0.36f + 7.7f, y * 0.36f + 1.9f) * 0.15f;

                float a = Mathf.Clamp01(falloff * (0.35f + 0.95f * n));
                a = a * a;

                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }
}
