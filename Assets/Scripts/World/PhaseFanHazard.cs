using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 相位风机危险区：白班设备完好、走廊可过；夜班炸机，去水淹区的传送门前铺开一片火海，
/// 持续扣电。
///
/// 这是「Effect and Cause」式的互补障碍：夜班火海够深够烫，硬闯会被烧光电量（满电也过不去）；
/// 白班同一条路是完好的——切到白班走过火场，再在门前切回夜班，是唯一过得去的办法。
/// 火海南缘与门之间留出空隙，所以换回来时不会被包在火里。
///
/// 火焰贴图来自 Kenney Particle Pack（CC0，随包保留 License.txt）：
/// Assets/Resources/Sourced/VFX/Kenney_ParticlePack/（Resources.Load 依赖这些路径，勿改名）。
/// 火舌剪影包里没有，运行时程序化生成；两张软粒子贴图是兜底（贴图缺失时不让粒子变成硬方块）。
///
/// 为什么判定用位置盒而不是 Trigger：玩家是 CharacterController，没有 Rigidbody，
/// 触发事件在密集几何里不稳；直接用坐标盒判定更可靠。
///
/// 为什么燃烧区在夜层而不是本物体下面：工厂昼夜是同一场景里上下叠放的两层
/// （白班层 8、夜班层 9，地板差约 100 米，见 FactoryTimeSwap）。本物体属于白班层，
/// 夜班玩家站在另一层——把粒子挂在这里，夜里根本看不见，判定盒也套不到人。
/// 所以运行时在夜层同一 XZ 落一把火，判定也按夜层地面来算。
/// </summary>
public class PhaseFanHazard : MonoBehaviour
{
    private const string VoPackRoot = "Sourced/VFX/Kenney_ParticlePack/";

    [Header("视觉（风机件）：白班转、夜班停转（炸机）")]
    [SerializeField] private GameObject[] fans;

    [Header("火焰 + 黑烟（留空 = 运行时程序化生成）")]
    [SerializeField] private GameObject fireSmoke;

    [Header("燃烧区")]
    [Tooltip("火海中心：相对本物体的本地偏移（只用 XZ 定位；Y 由夜层地面重算）。火海铺在传送门之前，南缘与门留出空隙")]
    [SerializeField] private Vector3 burnZoneLocal = new Vector3(-1f, 0f, -4.7f);

    [Tooltip("危险区半尺寸（本地坐标，相对火海中心）")]
    [SerializeField] private Vector3 halfExtents = new Vector3(6.5f, 3f, 5.5f);

    [Header("燃烧扣电")]
    [Tooltip("火海每秒扣电。按最大速度 4 m/s 穿过 11 米火场约 2.75 秒 ≈ 110 电——满电也过不去，只能换班绕")]
    [SerializeField] private float drainPerSecond = 40f;
    [SerializeField] private float hintCooldown = 7f;

    [Header("夜层落位")]
    [Tooltip("两层地板的高差（米）：夜层地板 = 白班地板 + 这个值。射线探不到地板时才用")]
    [SerializeField] private float nightFloorOffset = 100f;

    private int nightLayer = -1;
    private float nextHint;
    private Vector3 burnCenter;   // 夜层燃烧区的世界基准（地面）
    private Light glowA, glowB;
    private ParticleSystem[] burnSystems;
    private readonly List<Material> ownedMats = new List<Material>();
    private Texture2D softTex;    // 兜底贴图（贴图缺失时用）
    private Texture2D flameTex;   // 程序化火舌剪影
    private bool runtimeFx;

    // ── 火势（2026-12-16 灭火器）：1 = 满火，0 = 被浇灭；换班昼→夜复位 ──
    private float fireLevel = 1f;
    private bool wasNight;
    private float[] baseRates;

    /// <summary>火势（1 = 满火；0 = 已浇灭）。</summary>
    public float FireLevel { get { return fireLevel; } }

    private bool NightActive
    {
        get { return FactoryShift.Current == FactoryShift.Phase.Night; }
    }

    /// <summary>
    /// 查询某世界坐标当前是否处在燃烧区内；返回 0 = 不在/未起火，否则返回当前火势（0~1）。
    /// 供敌人（发条更夫）受火海伤害用；盒子边界与玩家扣电判定一致。
    /// </summary>
    public float BurnStrengthAt(Vector3 worldPos)
    {
        if (!NightActive || fireLevel <= 0f) return 0f;
        Vector3 delta = worldPos - burnCenter;
        if (Mathf.Abs(Vector3.Dot(delta, transform.right)) > halfExtents.x) return 0f;
        if (Mathf.Abs(Vector3.Dot(delta, transform.forward)) > halfExtents.z) return 0f;
        if (delta.y < -0.6f || delta.y > halfExtents.y) return 0f;
        return fireLevel;
    }

    private void OnEnable() { FireBus.OnSpray += HandleSpray; }
    private void OnDisable() { FireBus.OnSpray -= HandleSpray; }

    private bool HandleSpray(Vector3 from, Vector3 dir, float range, float coneDot, float amountPerSecond, float dt)
    {
        return SprayExtinguish(from, dir, range, coneDot, amountPerSecond, dt);
    }

    private void Awake()
    {
        ResolveBurnSpot();
        EnsureBurnFx();
    }

    private void Update()
    {
        bool night = NightActive;

        // 换班到夜班 → 火海复燃（灭火器浇灭后换班会复燃，2026-12-16 用户定）。
        if (night && !wasNight) ResetFire();
        wasNight = night;

        // 风机：白班转（激活）、夜班停转（炸毁）。
        for (int i = 0; i < fans.Length; i++)
            if (fans[i] != null && fans[i].activeSelf == night)
                fans[i].SetActive(!night);

        // 火焰 + 黑烟：夜班且火还没被浇灭（fireLevel > 0）才开。
        bool burning = night && fireLevel > 0f;
        if (fireSmoke != null && fireSmoke.activeSelf != burning)
        {
            fireSmoke.SetActive(burning);
            if (burning) PlayBurnFx();
        }

        if (!burning) return;

        // 火光晃动：让夜里的火场活起来（只是表现，不影响扣电）；随火势一起减弱。
        if (glowA != null) glowA.intensity = (2.4f + Mathf.PerlinNoise(Time.time * 4f, 0.37f) * 1.6f) * fireLevel;
        if (glowB != null) glowB.intensity = (2.2f + Mathf.PerlinNoise(Time.time * 5.1f, 7.7f) * 1.8f) * fireLevel;

        var player = PlayerRef.Root;
        if (player == null) return;

        Vector3 delta = player.position - burnCenter;
        if (Mathf.Abs(Vector3.Dot(delta, transform.right)) > halfExtents.x) return;
        if (Mathf.Abs(Vector3.Dot(delta, transform.forward)) > halfExtents.z) return;
        if (delta.y < -0.2f || delta.y > halfExtents.y) return;

        var battery = BatterySystem.Instance;
        if (battery != null && !battery.IsDead)
            battery.Drain(drainPerSecond * fireLevel * Time.deltaTime);

        if (Time.time >= nextHint)
        {
            nextHint = Time.time + hintCooldown;
            HintToast.Show("火势过大，无法通过。", 4f);
        }
    }

    // ── 灭火器喷雾（2026-12-16）────────────────────────────────────

    /// <summary>
    /// 玩家朝 dir 喷出喷雾时调用（Inventory.Spray 每帧喂进来）。
    /// 命中判定 = 眼睛到「盒形燃烧区里离得最近的一点」的距离 ≤ 射程，且方向在喷雾锥内
    /// （人站在火里时距离为 0，直接算命中）。命中就按 amountPerSecond 压火势。
    /// </summary>
    public bool SprayExtinguish(Vector3 from, Vector3 dir, float range, float coneDot, float amountPerSecond, float dt)
    {
        if (!NightActive || fireLevel <= 0f) return false;

        Vector3 closest = ClosestBurnPoint(from);
        Vector3 to = closest - from;
        float dist = to.magnitude;
        if (dist > range) return false;
        if (dist > 0.05f && Vector3.Dot(to / dist, dir) < coneDot) return false;

        fireLevel = Mathf.Max(0f, fireLevel - amountPerSecond * dt);
        ApplyFireVisual();
        if (fireLevel <= 0f)
            HintToast.Show("火势已减弱。", 3.5f);
        return true;
    }

    /// <summary>盒形燃烧区里离 p 最近的点（轴取本物体的 right / up / forward）。</summary>
    private Vector3 ClosestBurnPoint(Vector3 p)
    {
        Vector3 d = p - burnCenter;
        float x = Mathf.Clamp(Vector3.Dot(d, transform.right), -halfExtents.x, halfExtents.x);
        float y = Mathf.Clamp(d.y, 0f, halfExtents.y);
        float z = Mathf.Clamp(Vector3.Dot(d, transform.forward), -halfExtents.z, halfExtents.z);
        return burnCenter + transform.right * x + Vector3.up * y + transform.forward * z;
    }

    /// <summary>换班到夜班：火势拉回满火（浇灭后换班复燃）。</summary>
    private void ResetFire()
    {
        fireLevel = 1f;
        ApplyFireVisual();
    }

    /// <summary>粒子发射率按火势缩放（0 = 灭）。</summary>
    private void ApplyFireVisual()
    {
        if (burnSystems == null || burnSystems.Length == 0) return;
        if (baseRates == null || baseRates.Length != burnSystems.Length) CaptureBurnRates();
        float f = Mathf.Clamp01(fireLevel);
        for (int i = 0; i < burnSystems.Length; i++)
        {
            if (burnSystems[i] == null) continue;
            var em = burnSystems[i].emission;
            em.rateOverTime = baseRates[i] * f;
        }
    }

    private void CaptureBurnRates()
    {
        if (burnSystems == null || burnSystems.Length == 0) return;
        baseRates = new float[burnSystems.Length];
        for (int i = 0; i < burnSystems.Length; i++)
            baseRates[i] = burnSystems[i] != null ? burnSystems[i].emission.rateOverTime.constant : 0f;
    }

    // ── 夜层落点 ──

    /// <summary>
    /// 事故点在世界坐标里的基准：XZ 取本物体的本地偏移（两层几何在世界 XZ 重合），
    /// Y 取夜层在该 XZ 的地面；射线探不到时按两层地板高差平移。
    /// </summary>
    private void ResolveBurnSpot()
    {
        burnCenter = transform.TransformPoint(burnZoneLocal);

        nightLayer = LayerMask.NameToLayer("World_FactoryNight");
        if (nightLayer < 0) nightLayer = 9;   // TagManager 索引 9 = World_FactoryNight

        Transform nightRoot = FindNightRoot();
        if (nightRoot == null)
        {
            Debug.LogWarning("[PhaseFanHazard] 找不到夜层根节点 Night——燃烧区留在白班层，夜里看不见。", this);
            return;
        }

        Vector3 probeOrigin = new Vector3(burnCenter.x, nightRoot.position.y + 6f, burnCenter.z);
        float floorY = ProbeNightFloor(probeOrigin);
        if (floorY < float.MaxValue)
        {
            // 取最低命中面：先扫到的是顶棚/横梁，地板在下面。
            burnCenter.y = floorY + 0.02f;
        }
        else
        {
            // 没探到地板：按两层地板高差平移（实测地板差 100 米，层根差 102.5，不能拿层根算）。
            burnCenter.y = transform.position.y + nightFloorOffset;
            Debug.LogWarning("[PhaseFanHazard] 夜层该 XZ 没探到地板，按高差落位 y=" + burnCenter.y, this);
        }

        Debug.Log("[PhaseFanHazard] 燃烧区落在夜层 " + burnCenter.ToString("F2") + "（layer " + nightLayer + "）", this);
    }

    /// <summary>
    /// 在燃烧区范围内打一片向下的射线，取最低的命中面当地板。
    /// 为什么不止一个点：地板常是一块大网格或某个房间的地板件，正好压不住中心点时能靠邻点兜住。
    /// </summary>
    private float ProbeNightFloor(Vector3 origin)
    {
        float ax = Mathf.Max(1f, halfExtents.x * 0.6f);
        float az = Mathf.Max(1f, halfExtents.z * 0.6f);
        float[] dx = { 0f, ax, -ax, 0f, 0f, ax, -ax, ax, -ax };
        float[] dz = { 0f, 0f, 0f, az, -az, az, az, -az, -az };

        int mask = 1 << nightLayer;
        var hits = new RaycastHit[16];
        float floorY = float.MaxValue;

        for (int s = 0; s < dx.Length; s++)
        {
            Vector3 from = new Vector3(origin.x + dx[s], origin.y, origin.z + dz[s]);
            int n = Physics.RaycastNonAlloc(from, Vector3.down, hits, 16f, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (hits[i].point.y < floorY) floorY = hits[i].point.y;
        }

        return floorY;
    }

    private Transform FindNightRoot()
    {
        var scene = gameObject.scene;
        if (!scene.IsValid()) return null;
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Night") return root.transform;
        return null;
    }

    // ── 火焰 + 余烬 + 黑烟 ──

    private void EnsureBurnFx()
    {
        if (fireSmoke != null)
        {
            burnSystems = fireSmoke.GetComponentsInChildren<ParticleSystem>(true);
            CaptureBurnRates();
            return;
        }
        runtimeFx = true;

        Texture2D fireATex = LoadTex(VoPackRoot + "fire_01");
        Texture2D fireBTex = LoadTex(VoPackRoot + "fire_02");
        Texture2D smokeTex = LoadTex(VoPackRoot + "smoke_02");
        flameTex = MakeFlameTexture(96);

        Material fireMat = ParticleMaterial(true, fireATex, "BurnFire (runtime)");
        Material coreMat = ParticleMaterial(true, fireBTex, "BurnFireCore (runtime)");
        Material flameMat = ParticleMaterial(true, flameTex, "BurnFlame (runtime)");
        Material smokeMat = ParticleMaterial(false, smokeTex, "BurnSmoke (runtime)");

        Transform nightRoot = FindNightRoot();
        Transform parent = nightRoot != null ? nightRoot : transform;

        var root = new GameObject("FanHazard_Burning");
        root.transform.SetParent(parent, false);
        root.transform.position = burnCenter;
        root.transform.rotation = transform.rotation;

        BuildFireBody(root.transform, fireMat);
        BuildFlameTongues(root.transform, flameMat);
        BuildEmbers(root.transform, coreMat);
        BuildSmoke(root.transform, smokeMat);
        BuildLights(root.transform);

        // 分层要等子物体建完再刷：粒子渲染器不在夜层，夜班的相机就剔掉了。
        if (nightRoot != null && nightLayer >= 0) SetLayerRecursively(root, nightLayer);

        burnSystems = root.GetComponentsInChildren<ParticleSystem>(true);
        CaptureBurnRates();

        root.SetActive(false);   // 白班不显示；夜班由 Update 打开
        fireSmoke = root;
    }

    private void PlayBurnFx()
    {
        if (burnSystems == null) return;
        for (int i = 0; i < burnSystems.Length; i++)
            if (burnSystems[i] != null) burnSystems[i].Play();
    }

    /// <summary>火焰主体：Kenney 的云朵状火团，叠出整片火场的厚度。</summary>
    private void BuildFireBody(Transform parent, Material mat)
    {
        var ps = NewSystem("FireBody", parent);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = -0.12f;
        main.maxParticles = 1000;

        var em = ps.emission;
        em.rateOverTime = 200f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = new Vector3(0f, 0.35f, 0f);
        shape.scale = new Vector3(halfExtents.x * 1.8f, 0.4f, halfExtents.z * 1.6f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(FireGradient());

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.7f), new Keyframe(0.35f, 1.1f), new Keyframe(1f, 0.85f)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
        noise.frequency = 0.4f;
        noise.scrollSpeed = 0.45f;
        noise.damping = true;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.material = mat;
        r.sortingFudge = 45f;
        r.maxParticleSize = 14f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    /// <summary>火舌：程序化剪影，竖直朝上窜，给火场"舔舐"的轮廓。</summary>
    private void BuildFlameTongues(Transform parent, Material mat)
    {
        var ps = NewSystem("FlameTongues", parent);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        main.gravityModifier = -0.15f;
        main.maxParticles = 320;

        var em = ps.emission;
        em.rateOverTime = 70f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = new Vector3(0f, 0.15f, 0f);
        shape.scale = new Vector3(halfExtents.x * 1.6f, 0.2f, halfExtents.z * 1.4f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(TongueGradient());

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.8f), new Keyframe(0.3f, 1.15f), new Keyframe(1f, 0.9f)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        noise.frequency = 0.6f;
        noise.damping = true;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.material = mat;
        r.sortingFudge = 50f;
        r.maxParticleSize = 16f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    /// <summary>余烬：小、快、抛物线，给火场"炸过"的运动感。</summary>
    private void BuildEmbers(Transform parent, Material mat)
    {
        var ps = NewSystem("Embers", parent);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = 0.12f;           // 先甩上去再落
        main.maxParticles = 300;

        var em = ps.emission;
        em.rateOverTime = 60f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = new Vector3(0f, 0.5f, 0f);
        shape.scale = new Vector3(halfExtents.x * 1.6f, 0.4f, halfExtents.z * 1.4f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(EmberGradient());

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 1.2f;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.material = mat;
        r.sortingFudge = 75f;
        r.maxParticleSize = 1f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    /// <summary>黑烟：Kenney 的柔和烟团，慢速上升、越飘越大。</summary>
    private void BuildSmoke(Transform parent, Material mat)
    {
        var ps = NewSystem("Smoke", parent);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = -0.04f;
        main.maxParticles = 360;

        var em = ps.emission;
        em.rateOverTime = 34f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = new Vector3(0f, 1.6f, 0f);
        shape.scale = new Vector3(halfExtents.x * 1.5f, 0.5f, halfExtents.z * 1.4f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(SmokeGradient());

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.8f), new Keyframe(1f, 3.2f)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        noise.frequency = 0.22f;
        noise.scrollSpeed = 0.18f;
        noise.damping = true;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.material = mat;
        r.sortingFudge = 15f;
        r.maxParticleSize = 24f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private void BuildLights(Transform parent)
    {
        glowA = NewGlow("Glow_A", parent, new Vector3(-halfExtents.x * 0.55f, 1.6f, 0f));
        glowB = NewGlow("Glow_B", parent, new Vector3(halfExtents.x * 0.55f, 1.6f, 0f));
    }

    private Light NewGlow(string name, Transform parent, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.5f, 0.18f);
        l.intensity = 2.4f;
        l.range = 14f;
        l.shadows = LightShadows.None;
        // 与 WorldLightIsolation 同一语义：世界灯只照本世界图层。
        l.cullingMask = nightLayer >= 0 ? 1 << nightLayer : ~0;
        return l;
    }

    private ParticleSystem NewSystem(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    // ── 颜色 ──

    private static Gradient FireGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.97f, 0.72f), 0f),
                new GradientColorKey(new Color(1f, 0.55f, 0.12f), 0.4f),
                new GradientColorKey(new Color(0.35f, 0.07f, 0.02f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.95f, 0.12f),
                new GradientAlphaKey(0.85f, 0.55f),
                new GradientAlphaKey(0f, 1f),
            });
        return g;
    }

    private static Gradient TongueGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 1f, 0.85f), 0f),
                new GradientColorKey(new Color(1f, 0.7f, 0.2f), 0.35f),
                new GradientColorKey(new Color(1f, 0.3f, 0.05f), 0.75f),
                new GradientColorKey(new Color(0.3f, 0.05f, 0.01f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.15f),
                new GradientAlphaKey(0.9f, 0.6f),
                new GradientAlphaKey(0f, 1f),
            });
        return g;
    }

    private static Gradient EmberGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.85f, 0.45f), 0f),
                new GradientColorKey(new Color(1f, 0.4f, 0.08f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.9f, 0.4f),
                new GradientAlphaKey(0f, 1f),
            });
        return g;
    }

    private static Gradient SmokeGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.14f, 0.13f, 0.12f), 0f),
                new GradientColorKey(new Color(0.07f, 0.07f, 0.07f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.55f, 0.2f),
                new GradientAlphaKey(0.3f, 0.7f),
                new GradientAlphaKey(0f, 1f),
            });
        return g;
    }

    // ── 贴图 ──

    /// <summary>
    /// Kenney 贴图走 Resources；缺了就退回程序化软贴图，不让粒子变回硬方块。
    /// </summary>
    private Texture2D LoadTex(string path)
    {
        var tex = Resources.Load<Texture2D>(path);
        if (tex != null) return tex;

        if (softTex == null) softTex = MakeParticleTexture(96, 1.6f, 0f, 0);
        return softTex;
    }

    /// <summary>
    /// 程序化粒子贴图：中心亮、边缘软，烟再叠一层噪声做出絮状轮廓。
    /// 只在 Kenney 贴图缺失时当兜底用。
    /// </summary>
    private static Texture2D MakeParticleTexture(int size, float falloff, float noise, int seed)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color32[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), falloff);
                if (noise > 0f)
                {
                    float n = Mathf.PerlinNoise((x + seed) * 0.09f, (y + seed) * 0.09f);
                    a *= Mathf.Clamp01((1f - noise) + noise * n * 2f);
                }
                byte v = (byte)(Mathf.Clamp01(a) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, v);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = "BurnSoft (runtime)";
        return tex;
    }

    /// <summary>
    /// 火舌剪影：下宽上尖，边缘用噪声推成锯齿。Kenney 包里没有火焰剪影，这张是自绘的。
    /// </summary>
    private static Texture2D MakeFlameTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            float t = y / (float)(size - 1);              // 0 = 底
            float halfW = 0.42f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(0.15f + 0.85f * t) * Mathf.PI), 0.8f) * (1f - 0.8f * t);
            halfW = Mathf.Max(halfW, 0.02f);

            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs(x - half) / half;
                float n = Mathf.PerlinNoise(x * 0.06f + 11f, y * 0.05f);
                float wobble = 1f + (n - 0.5f) * 0.6f;
                float a = Mathf.Clamp01(1f - u / (halfW * wobble));
                a = Mathf.Pow(a, 1.3f);
                a *= Mathf.Clamp01(1f - Mathf.Pow(t, 3f));   // 顶部自然收尖
                byte v = (byte)(Mathf.Clamp01(a) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, v);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = "BurnFlame (runtime)";
        return tex;
    }

    /// <summary>
    /// 粒子材质：优先内置粒子着色器；都找不到时退回 Sprites/Default，至少能看见颜色。
    /// </summary>
    private Material ParticleMaterial(bool additive, Texture2D tex, string name)
    {
        string[] names = additive
            ? new[] { "Legacy Shaders/Particles/Additive", "Particles/Standard Unlit", "Sprites/Default" }
            : new[] { "Legacy Shaders/Particles/Alpha Blended", "Particles/Standard Unlit", "Sprites/Default" };

        for (int i = 0; i < names.Length; i++)
        {
            Shader shader = Shader.Find(names[i]);
            if (shader == null) continue;

            var m = new Material(shader);
            m.name = name;
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex != null ? tex : Texture2D.whiteTexture);
            ownedMats.Add(m);
            return m;
        }
        return null;
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    private void OnDestroy()
    {
        // 只销毁自己造的东西：Kenney 贴图是 Resources 资产，不能动。
        if (!runtimeFx) return;
        for (int i = 0; i < ownedMats.Count; i++)
            if (ownedMats[i] != null) Destroy(ownedMats[i]);
        ownedMats.Clear();
        if (softTex != null) Destroy(softTex);
        if (flameTex != null) Destroy(flameTex);
    }
}
