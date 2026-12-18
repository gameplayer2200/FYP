using UnityEngine;

/// <summary>
/// 白班高温蒸汽喷口（工厂危险区）：只在白班喷发——定时循环（预警 → 喷发 → 安静）。
/// 站在喷口带里持续耗电并抖屏；夜班同位置是冷的（不喷），所以夜班路线不受影响。
///
/// 视觉用 Kenney Particle Pack 的 smoke_02（CC0，随包保留 License），
/// 运行时程序化建粒子 + 警示灯 + 嘶声；贴图缺失时退回默认粒子材质。
/// 判定用坐标盒（玩家是 CharacterController，没有 Rigidbody，触发事件不稳）。
/// </summary>
public class SteamHazard : MonoBehaviour
{
    private const string SmokeTexPath = "Sourced/VFX/Kenney_ParticlePack/smoke_02";

    [Header("危险区（本地坐标，中心在本物体）")]
    [SerializeField] private Vector3 zoneHalfExtents = new Vector3(6.0f, 2.5f, 1.2f);

    [Header("喷射循环")]
    [Tooltip("一个完整周期的秒数")]
    [SerializeField] private float cycleSeconds = 6.2f;
    [Tooltip("喷发前的预警秒数（只有嘶声与警示灯，不扣电）")]
    [SerializeField] private float warnSeconds = 0.9f;
    [Tooltip("喷发持续秒数")]
    [SerializeField] private float ventSeconds = 2.4f;
    [Tooltip("相位偏移：多个喷口错开节奏")]
    [SerializeField] private float phaseOffset = 0f;

    [Header("伤害")]
    [Tooltip("喷发时站在区内每秒扣电")]
    [SerializeField] private float drainPerSecond = 26f;
    [SerializeField] private float hintCooldown = 6f;

    private ParticleSystem steam;
    private Light warnLight;
    private AudioSource hiss;
    private Material ownedMat;
    private AudioClip hissClip;
    private bool warned;
    private float nextHint;

    private void Awake()
    {
        BuildVisuals();
    }

    private void BuildVisuals()
    {
        var root = new GameObject("SteamFx");
        root.layer = gameObject.layer;
        root.transform.SetParent(transform, false);

        steam = root.AddComponent<ParticleSystem>();
        steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = steam.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 4.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = new Color(0.86f, 0.9f, 0.93f, 0.55f);
        main.gravityModifier = -0.05f;
        main.maxParticles = 260;

        var em = steam.emission;
        em.enabled = true;
        em.rateOverTime = 0f;

        var shape = steam.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = new Vector3(0f, 0.1f, 0f);
        shape.scale = new Vector3(zoneHalfExtents.x * 1.55f, 0.1f, zoneHalfExtents.z * 0.5f);

        var col = steam.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f),
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.55f, 0.18f),
                new GradientAlphaKey(0f, 1f),
            });
        col.color = new ParticleSystem.MinMaxGradient(g);

        var size = steam.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.7f), new Keyframe(1f, 2.6f)));

        var noise = steam.noise;
        noise.enabled = true;
        noise.strength = 0.25f;
        noise.frequency = 0.5f;

        var r = steam.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        Texture2D tex = Resources.Load<Texture2D>(SmokeTexPath);
        Shader sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            ownedMat = new Material(sh);
            ownedMat.name = "SteamHiss (runtime)";
            if (ownedMat.HasProperty("_TintColor")) ownedMat.SetColor("_TintColor", Color.white);
            if (ownedMat.HasProperty("_Color")) ownedMat.SetColor("_Color", Color.white);
            if (tex != null && ownedMat.HasProperty("_MainTex")) ownedMat.SetTexture("_MainTex", tex);
            r.material = ownedMat;
        }
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.maxParticleSize = 6f;

        var lgo = new GameObject("SteamWarnLight");
        lgo.layer = gameObject.layer;
        lgo.transform.SetParent(transform, false);
        lgo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        warnLight = lgo.AddComponent<Light>();
        warnLight.type = LightType.Point;
        warnLight.color = new Color(1f, 0.55f, 0.22f);
        warnLight.range = 8f;
        warnLight.intensity = 0f;
        warnLight.shadows = LightShadows.None;
        warnLight.cullingMask = 1 << gameObject.layer;

        var ago = new GameObject("SteamHiss");
        ago.layer = gameObject.layer;
        ago.transform.SetParent(transform, false);
        hiss = ago.AddComponent<AudioSource>();
        hiss.spatialBlend = 1f;
        hiss.loop = true;
        hiss.playOnAwake = false;
        hiss.volume = 0f;
        hiss.minDistance = 2f;
        hiss.maxDistance = 18f;
        hiss.rolloffMode = AudioRolloffMode.Linear;
        hiss.clip = BuildHissClip();
        hiss.Play();
    }

    private static AudioClip BuildHissClip()
    {
        const int rate = 16000;
        const int len = rate; // 1 秒循环
        var data = new float[len];
        var rng = new System.Random(4731);
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, white, 0.55f);
            // 首尾淡入淡出，避免循环接缝爆音
            float edge = Mathf.Min(1f, Mathf.Min(i, len - 1 - i) / 220f);
            data[i] = lp * 0.55f * edge;
        }
        var clip = AudioClip.Create("SteamHiss (runtime)", len, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void Update()
    {
        if (GamePause.Paused) return;

        bool day = FactoryShift.Current == FactoryShift.Phase.Day;
        if (!day)
        {
            ApplyFx(false, false);
            warned = false;
            return;
        }

        float t = Mathf.Repeat(Time.time + phaseOffset, cycleSeconds);
        float ventStart = cycleSeconds - ventSeconds;
        float warnStart = ventStart - warnSeconds;
        bool venting = t >= ventStart;
        bool warning = !venting && t >= warnStart;

        ApplyFx(warning, venting);

        if (warning && !warned)
        {
            warned = true;
            var p = PlayerRef.Root;
            if (p != null && Vector3.Distance(p.position, transform.position) < 12f)
                HintToast.Show("蒸汽管在抖——要喷了", 2f);
        }
        if (!warning && !venting) warned = false;

        if (!venting) return;
        var player = PlayerRef.Root;
        if (player == null) return;

        Vector3 d = player.position - transform.position;
        if (Mathf.Abs(d.x) > zoneHalfExtents.x) return;
        if (Mathf.Abs(d.z) > zoneHalfExtents.z) return;
        if (d.y < -0.5f || d.y > zoneHalfExtents.y) return;

        var battery = BatterySystem.Instance;
        if (battery != null && !battery.IsDead)
            battery.Drain(drainPerSecond * Time.deltaTime);

        if (Time.time >= nextHint)
        {
            nextHint = Time.time + hintCooldown;
            HintToast.Show("高温蒸汽！站在喷口里会烫伤耗电——等白汽停了再过", 3.5f);
        }
    }

    private void ApplyFx(bool warning, bool venting)
    {
        if (steam != null)
        {
            var em = steam.emission;
            em.rateOverTime = venting ? 130f : 0f;
        }
        if (warnLight != null)
        {
            float target = venting ? 1.8f : warning ? 0.7f + 0.5f * Mathf.Sin(Time.time * 22f) : 0f;
            warnLight.intensity = Mathf.MoveTowards(warnLight.intensity, target, Time.deltaTime * 12f);
        }
        if (hiss != null)
        {
            float target = venting ? 0.7f : warning ? 0.28f : 0f;
            hiss.volume = Mathf.MoveTowards(hiss.volume, target, Time.deltaTime * 2.5f);
        }
    }

    private void OnDestroy()
    {
        if (ownedMat != null) Destroy(ownedMat);
        if (hissClip != null) Destroy(hissClip);
    }
}
