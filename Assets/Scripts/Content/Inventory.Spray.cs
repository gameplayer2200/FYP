using UnityEngine;

/// <summary>
/// <see cref="Inventory"/> 的灭火器喷雾那一半（2026-12-16）。
///
/// 灭火器是「废料」里唯一带功能的：选中那一格、按住 F 喷白色雾锥；
/// 喷雾命中 <see cref="PhaseFanHazard"/> 的夜班火海就把火势（fireLevel）往下压，
/// 压到 0 火就熄（换班昼→夜会复燃，见 PhaseFanHazard.Update）。
/// 喷雾有容量（extinguisherSpraySeconds，默认 5 秒）；喷完变成「空灭火器」，仍当废料卖。
///
/// 拆独立文件只为守住仓库规矩（pre-commit 拦 >20 KB 的 .cs）：partial 拆分，类型名/GUID 不变。
/// </summary>
public partial class Inventory
{
    private const string ExtinguisherIcon = "extinguisher";
    private const string SprayTexPath = "Sourced/VFX/Kenney_ParticlePack/smoke_02";

    [Header("灭火器喷雾（2026-12-16）")]
    [Tooltip("满瓶可喷几秒（用完变空罐）")]
    [SerializeField] private float extinguisherSpraySeconds = 5f;
    [Tooltip("每秒压掉多少火势（1 = 满火）。0.25 → 4 秒浇灭一片火海")]
    [SerializeField] private float extinguishPerSecond = 0.25f;
    [Tooltip("喷雾射程（米）")]
    [SerializeField] private float sprayRange = 5f;
    [Tooltip("喷雾锥：视线与火场方向夹角余弦下限（0.45 = 宽锥）")]
    [SerializeField] private float sprayConeDot = 0.45f;

    private ParticleSystem sprayFx;
    private AudioSource spraySfx;
    private AudioClip sprayClip;
    private Material sprayMat;
    private bool spraying;

    /// <summary>选中格是不是灭火器；是则给出它在 scrap 里的下标。</summary>
    private bool SelectedExtinguisher(out int local)
    {
        local = PlayerGear.SelectedIndex - PlayerGear.HeldGearCount;
        if (local < 0 || local >= scrap.Count) return false;
        return scrap[local].icon == ExtinguisherIcon;
    }

    private void UpdateSpray()
    {
        int local;
        if (!SelectedExtinguisher(out local))
        {
            StopSprayFx();
            return;
        }

        if (GamePause.Paused || UiCursorGate.Active || Cursor.lockState != CursorLockMode.Locked)
        {
            StopSprayFx();
            return;
        }

        if (scrap[local].charge <= 0f)
        {
            if (Input.GetKeyDown(KeyCode.F)) HintToast.Show("空罐一只 · 还能按废料称重");
            StopSprayFx();
            return;
        }

        if (!Input.GetKey(KeyCode.F))
        {
            StopSprayFx();
            return;
        }

        var cam = PlayerRef.Camera;
        if (cam == null) { StopSprayFx(); return; }

        float dt = Time.deltaTime;
        var e = scrap[local];
        e.charge = Mathf.Max(0f, e.charge - dt);

        StartSprayFx(cam);

        // 压火：经 Core 的 FireBus 广播（Content 看不到 World；PhaseFanHazard 那边订阅）
        FireBus.Spray(cam.transform.position, cam.transform.forward, sprayRange, sprayConeDot, extinguishPerSecond, dt);

        if (e.charge <= 0f)
        {
            e.name = "空灭火器";
                HintToast.Show("空罐一只 · 还能按废料称重", 2.5f);
            StopSprayFx();
        }
        scrap[local] = e;
    }

    // ── 喷雾视觉 + 嘶声（运行时生成，挂在相机的子物体上）────────────

    private void StartSprayFx(Camera cam)
    {
        if (!spraying)
        {
            EnsureSprayFx(cam);
            if (sprayFx != null) sprayFx.Play();
            if (spraySfx != null) spraySfx.Play();
            spraying = true;
        }
    }

    private void StopSprayFx()
    {
        if (!spraying) return;
        if (sprayFx != null) sprayFx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (spraySfx != null) spraySfx.Stop();
        spraying = false;
    }

    private void EnsureSprayFx(Camera cam)
    {
        if (sprayFx != null) return;

        var go = new GameObject("灭火器喷雾");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 0.35f);
        go.transform.localRotation = Quaternion.identity;

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startColor = new Color(0.9f, 0.95f, 1f, 0.5f);
        main.gravityModifier = 0.08f;
        main.maxParticles = 240;

        var em = ps.emission;
        em.rateOverTime = 140f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.03f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.6f), new Keyframe(1f, 3f)));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.9f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.maxParticleSize = 3f;
        Shader sh = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            sprayMat = new Material(sh);
            sprayMat.name = "ExtinguisherSpray (runtime)";
            if (sprayMat.HasProperty("_TintColor")) sprayMat.SetColor("_TintColor", Color.white);
            if (sprayMat.HasProperty("_Color")) sprayMat.SetColor("_Color", Color.white);
            Texture2D tex = Resources.Load<Texture2D>(SprayTexPath);
            if (tex != null && sprayMat.HasProperty("_MainTex")) sprayMat.SetTexture("_MainTex", tex);
            r.material = sprayMat;
        }
        sprayFx = ps;

        // 嘶声：运行时合成噪声，循环
        var sgo = new GameObject("喷雾声");
        sgo.transform.SetParent(go.transform, false);
        spraySfx = sgo.AddComponent<AudioSource>();
        spraySfx.spatialBlend = 0f;
        spraySfx.loop = true;
        spraySfx.playOnAwake = false;
        spraySfx.volume = 0.35f;
        sprayClip = BuildSprayClip();
        spraySfx.clip = sprayClip;
    }

    private static AudioClip BuildSprayClip()
    {
        const int rate = 16000;
        const int len = rate; // 1 秒循环
        var data = new float[len];
        var rng = new System.Random(9173);
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = Mathf.Lerp(lp, white, 0.75f);          // 近似高通：白噪声减掉一部分低频
            float hp = white - lp * 0.6f;
            float edge = Mathf.Min(1f, Mathf.Min(i, len - 1 - i) / 220f);   // 首尾淡入淡出，防循环接缝爆音
            data[i] = hp * 0.45f * edge;
        }
        var clip = AudioClip.Create("ExtinguisherSpray (runtime)", len, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
