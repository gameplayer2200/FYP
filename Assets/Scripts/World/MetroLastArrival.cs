using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Metro「末班进站」名场面（World，冲刺段，无车体）：这站的传说是“末班车永远不来”——
/// 玩家在站内恢复供电并停留 arrivalDelaySeconds 秒后，所有进站的征兆到齐：站钟走动、
/// 北口亮起一团冷白头灯沿轨排 A 扫过来、风压渐强、鬼鸣、轨排跳火花——然后灯灭、声停，
/// 播报一句「列车已进站」。站台上什么都没有。恐怖感来自缺席，所以本组件**不创建任何列车模型**：
/// 头灯 = 一盏 SpotLight + 一张始终面朝相机的柔边光斑（让玩家看得见“一团光”在逼近）。
/// 演出期间把 <see cref="MetroTrackHazard"/> 切到加倍档（轨排 -40、过轨板失效）。
/// 层域不限时：触发不再依赖撤离窗口（无倒计时），也不以冲刷（rush）为前提。
/// 「每次进站一次」（2026-12-22 重访重武装）：进站时 MetroBlackout.OnVisitBegin 复位 Fired；
/// 拾物触发冲刺后至少隔 rushGraceSeconds 才允许开始（P0-4 拾物宽限）。
/// </summary>
public class MetroLastArrival : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private MetroLastTrainRush rush;
    [SerializeField] private MetroTrackHazard hazard;
    [SerializeField] private MetroStationClock[] clocks;

    [Header("声音")]
    [Tooltip("风压（3D，摆在北口）")]
    [SerializeField] private AudioSource windSource;
    [Tooltip("鬼鸣 / 火花 / 站钟（3D，跟着头灯走）")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip whistleClip;
    [SerializeField] private AudioClip chimeClip;
    [SerializeField] private AudioClip sparkClip;
    [SerializeField] private float windPeakVolume = 0.9f;

    [Header("时机（秒）")]
    [Tooltip("站内恢复供电并停留多少秒后开始（层域不限时，不再依赖撤离窗口）")]
    [SerializeField] private float arrivalDelaySeconds = 60f;
    [Tooltip("拾物触发冲刺后至少隔多少秒才允许开始（P0-4 拾物宽限：让玩家来得及走下失效的过轨板）")]
    [SerializeField] private float rushGraceSeconds = 8f;
    [Tooltip("播报到头灯亮起的间隔")]
    [SerializeField] private float headlightDelay = 3f;
    [Tooltip("头灯从北口扫到站厅南侧的时间")]
    [SerializeField] private float sweepSeconds = 12f;
    [Tooltip("头灯在站厅里熄灭用的时间")]
    [SerializeField] private float fadeSeconds = 3f;
    [Tooltip("从开始到站钟敲响的时间（站钟在这之前走到 03:15）")]
    [SerializeField] private float chimeAt = 20f;

    [Header("头灯")]
    [SerializeField] private Vector3 lightStart = new Vector3(-42.55f, 95.7f, 195f);
    [SerializeField] private Vector3 lightEnd = new Vector3(-42.55f, 95.7f, 118f);
    [SerializeField] private float lightIntensity = 7f;
    [SerializeField] private float lightRange = 45f;
    [SerializeField] private float lightAngle = 36f;
    [SerializeField] private Color lightColor = new Color(0.81f, 0.91f, 1f);
    [Tooltip("头灯的光斑材质（柔边自发光）")]
    [SerializeField] private Material glowMaterial;
    [SerializeField] private float glowSize = 1.8f;

    /// <summary>本次进站是否已经发生过（进站时复位；演出进行中发生的进站算作本次已发生）。</summary>
    public bool Fired { get; private set; }
    /// <summary>演出是否进行中。</summary>
    public bool Running { get; private set; }
    /// <summary>演出开始的时刻（Time.time，测试用）。</summary>
    public float StartedAt { get; private set; }
    internal float DueIn => isActiveAndEnabled && ExtractionClock.Armed
        ? ExtractionClock.Remaining - triggerAtRemaining : float.PositiveInfinity;
    private float announcedAt = float.NegativeInfinity;
    /// <summary>拾物宽限秒数（P0-4，测试读它）。</summary>
    public float RushGraceSeconds { get { return rushGraceSeconds; } }
    /// <summary>站内复明后的触发延时秒数（测试读它）。</summary>
    public float ArrivalDelaySeconds { get { return arrivalDelaySeconds; } }

    private Light headlight;
    private GameObject glow;
    private MaterialPropertyBlock glowBlock;
    private Coroutine routine;
    private float restoredAt = float.NegativeInfinity;

    private void OnEnable()
    {
        MetroBlackout.OnVisitBegin += HandleVisitBegin;
    }

    private void OnDisable()
    {
        MetroBlackout.OnVisitBegin -= HandleVisitBegin;
        StopArrival();
    }

    internal void StopArrival()
    {
        if (Running)
        {
            if (sfxSource != null) sfxSource.Stop();
            if (clocks != null) foreach (var c in clocks) if (c) c.StopHands();
        }
        if (routine != null) StopCoroutine(routine);
        routine = null;
        Cleanup();
        Running = false;   // 演出已被停掉，就不再「进行中」（否则要等看门狗 chimeAt+6 才清）
    }

    /// <summary>重访重武装：每次进站一次。演出还在进行中的「进站」算作本次已发生，不复位。</summary>
    private void HandleVisitBegin()
    {
        announcedAt = float.NegativeInfinity;
        if (!Running) Fired = false;
        restoredAt = float.NegativeInfinity;
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (blackout == null || !blackout.PlayerInZone)
        {
            if (Running) StopArrival();
            return;
        }
        // 看门狗：演出无论如何都该在 chimeAt 之后几秒内收尾（瘫倒 / 离站都不该把「进行中」留成脏状态）
        if (Running && Time.time - StartedAt > chimeAt + 6f)
            StopArrival();
        if (Fired || Running) return;
<<<<<<< HEAD
        // 末班进站「每次进站一次」：站内恢复供电并停留 arrivalDelaySeconds 后开始，
        // 不以 rush 为前提——首次进站没拾车厢异常物也会来车；重访时 Fired 已随 OnVisitBegin 复位。
        // 层域不限时，不再读撤离窗口 / 倒计时。
        if (blackout == null || !blackout.IsRestored || !blackout.PlayerInZone)
        {
            restoredAt = float.NegativeInfinity;
            return;
        }
        if (restoredAt < 0f) restoredAt = Time.time;
        if (Time.time - restoredAt < arrivalDelaySeconds) return;
||||||| 20b8b2b
        // Q1=A（2026-12-22 总监拍板，XF-revisit §5 B / P1-5）：末班进站「撤离窗口剩 triggerAtRemaining，每次进站一次」，
        // 不以 rush 为前提——首次进站没拾车厢异常物也会在剩 75 s 来车；重访时 Fired 已随 OnVisitBegin 复位。
        if (!ExtractionClock.Armed || ExtractionClock.Remaining > triggerAtRemaining) return;
=======
        // Q1=A（2026-12-22 总监拍板，XF-revisit §5 B / P1-5）：末班进站「撤离窗口剩 triggerAtRemaining，每次进站一次」，
        // 不以 rush 为前提——首次进站没拾车厢异常物也会在剩 75 s 来车；重访时 Fired 已随 OnVisitBegin 复位。
        if (float.IsNegativeInfinity(announcedAt) && DueIn <= 6f && ExtractionClock.Remaining > 0f)
        {
            announcedAt = Time.time;
            HintToast.Show("末班车即将通过。退回黄线内，过轨板也会带电！", 5f);
        }
        if (DueIn > 0f || ExtractionClock.Remaining <= 0f) return;
        // 从里站回来时可能已经错过正常预告，至少留出三秒离开轨排。
        if ((rush == null || !rush.IsRushing) && Time.time - announcedAt < 3f) return;
>>>>>>> 9fbff6343d06c87ec32ae43c3fe5b3be47eb4d9c
        // P0-4 拾物宽限：冲刺刚触发时玩家多半正站在车厢前的过轨板上，而演出会把 MetroTrackHazard 切到加倍档——
        // 拾物那一下就被掀回失效的过轨板再吃 -40 是非设计尖刺。到点也要等满宽限。
        // 未触发过冲刺（TriggeredAt = 负无穷）或未接线 rush 时 Time.time − TriggeredAt 为正无穷，天然放行，不会卡在宽限上。
        if (rush != null && Time.time - rush.TriggeredAt < rushGraceSeconds) return;
        TriggerNow();
    }

    /// <summary>立刻开始末班进站演出（测试驱动用，不受拾物宽限约束；每次进站只生效一次）。</summary>
    public void TriggerNow()
    {
        if (Fired) return;
        MetroPacing.BeginEvacuation();
        Fired = true;
        Running = true;
        StartedAt = Time.time;
        routine = StartCoroutine(ArrivalRoutine());
    }

    private IEnumerator ArrivalRoutine()
    {
        float t = 0f;
        if (hazard != null) hazard.SetSurging(true);
        if (clocks != null) foreach (var c in clocks) if (c != null) c.BeginCountdown(chimeAt);
        HintToast.Show("值班播报：末班车……即将进站。", 4f);

        while (t < headlightDelay) { yield return null; t += Time.deltaTime; }

        headlight = CreateHeadlight();
        if (windSource != null) { windSource.volume = 0f; windSource.Play(); }
        if (sfxSource != null) { sfxSource.transform.position = lightStart; if (whistleClip != null) sfxSource.PlayOneShot(whistleClip, 0.9f); }

        // 亮起（1.2 秒）
        float e = 0f;
        while (e < 1.2f)
        {
            e += Time.deltaTime; t += Time.deltaTime;
            if (headlight != null) headlight.intensity = Mathf.Lerp(0f, lightIntensity, e / 1.2f);
            FaceGlow();
            if (windSource != null) windSource.volume = Mathf.Lerp(0f, windPeakVolume, Mathf.Clamp01(e / (sweepSeconds * 0.7f)));
            yield return null;
        }

        // 沿轨排 A 从北口扫向站厅
        e = 0f;
        while (e < sweepSeconds)
        {
            e += Time.deltaTime; t += Time.deltaTime;
            float k = e / sweepSeconds;
            if (headlight != null) headlight.transform.position = Vector3.Lerp(lightStart, lightEnd, k);
            if (sfxSource != null && headlight != null) sfxSource.transform.position = headlight.transform.position;
            FaceGlow();
            if (windSource != null) windSource.volume = Mathf.Lerp(0f, windPeakVolume, Mathf.Clamp01(e / (sweepSeconds * 0.7f)));
            CameraShake.Impulse(0.012f * k, 0.3f, 16f);
            yield return null;
        }

        // 掠过站厅：轨排跳火花、灯组抽搐
        var ctrl = blackout != null ? blackout.LightController : null;
        if (sfxSource != null && sparkClip != null) sfxSource.PlayOneShot(sparkClip, 0.8f);
        e = 0f;
        while (e < 2.4f)
        {
            e += 0.09f; t += 0.09f;
            if (ctrl != null) ctrl.SetAllOverride(this, MetroLightController.PriorityHighScare, Random.value > 0.35f);
            FaceGlow();
            yield return new WaitForSeconds(0.09f);
        }
        if (ctrl != null) ctrl.ClearOverrides(this);

        // 头灯熄灭、风压骤停、死寂
        e = 0f;
        while (e < fadeSeconds && headlight != null)
        {
            e += Time.deltaTime; t += Time.deltaTime;
            headlight.intensity = Mathf.Lerp(lightIntensity, 0f, e / fadeSeconds);
            FaceGlow();
            yield return null;
        }
        Cleanup();
        if (hazard != null) hazard.SetSurging(false);

        // 死寂到站钟敲响
        while (t < chimeAt) { yield return null; t += Time.deltaTime; }
        if (sfxSource != null)
        {
            sfxSource.transform.position = lightEnd;
            if (chimeClip != null) sfxSource.PlayOneShot(chimeClip, 0.8f);
        }
        HintToast.Show("值班播报：列车已进站。", 4f);
        Running = false;
        routine = null;
    }

    /// <summary>光斑始终面朝相机（Quad 的可见面朝本地 -Z，所以让 +Z 背对相机），亮度跟着灯走。</summary>
    private void FaceGlow()
    {
        if (glow == null) return;
        if (headlight != null && headlight.intensity <= 0.05f) { glow.SetActive(false); return; }
        glow.SetActive(true);
        var cam = Camera.main;
        Vector3 eye = cam != null ? cam.transform.position : transform.position + Vector3.back * 10f;
        Vector3 toEye = glow.transform.position - eye;
        toEye.y = 0f;
        if (toEye.sqrMagnitude > 0.01f) glow.transform.rotation = Quaternion.LookRotation(toEye.normalized);
        var r = glow.GetComponent<Renderer>();
        if (r != null && headlight != null)
        {
            if (glowBlock == null) glowBlock = new MaterialPropertyBlock();
            float k = headlight.intensity / Mathf.Max(0.01f, lightIntensity);
            glowBlock.SetColor("_EmissionColor", lightColor * 3f * k);
            r.SetPropertyBlock(glowBlock);
        }
    }

    private Light CreateHeadlight()
    {
        var go = new GameObject("末班头灯");
        go.transform.SetParent(transform, false);
        go.transform.position = lightStart;
        // 朝南（-Z）略向下照：像一束从远处铺过来的车头灯，但灯里什么都没有
        go.transform.rotation = Quaternion.LookRotation((lightEnd - lightStart).normalized + Vector3.down * 0.05f);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.range = lightRange;
        l.spotAngle = lightAngle;
        l.intensity = 0f;
        l.color = lightColor;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.ForcePixel;
        // 世界光影隔离只处理装载时存在的灯：运行时新建的灯要自己抄一盏本世界灯的遮罩
        l.cullingMask = CopyWorldMask();
        if (glowMaterial != null)
        {
            glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "末班头灯光斑";
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = Vector3.zero;
            glow.transform.localScale = Vector3.one * glowSize;
            var r = glow.GetComponent<Renderer>();
            r.sharedMaterial = glowMaterial;
            // 走查 2026-12-20 第 3 条：这份 Standard 材质在编辑器里一存盘就会被剥掉 _EMISSION（光斑成黑方块），
            // 运行时在这里兜底开一次——光环（MetroClockAnomaly）那边同样处理
            glowMaterial.EnableKeyword("_EMISSION");
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            glow.SetActive(false);
        }
        return l;
    }

    private LayerMask CopyWorldMask()
    {
        foreach (var l in blackout != null ? blackout.GetComponentsInChildren<Light>(true) : new Light[0])
            if (l.enabled && l.cullingMask != 0) return l.cullingMask;
        return ~0;
    }

    private void Cleanup()
    {
        if (windSource != null) windSource.Stop();
        if (headlight != null) { Destroy(headlight.gameObject); headlight = null; }
        glow = null;
        if (hazard != null) hazard.SetSurging(false);
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
    }
}
