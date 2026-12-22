using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Metro「信号频闪与轨排接地继电柱」（World，IInteractable）：
/// 沿安全岛布置（中段与北段各一座），耗 8 电触发的双阶段战术机关，让玩家主动用电量换取路线与反制空间：
///   · 复明前（停电期）→「信号强闪驱影」：8 秒冷青高频爆闪，瞬间逼退 22m 内的轨道暗影（手电没电/被吹灭时的救命解法）；
///   · 复明后（轨排带电期）→「轨排临时接地」：向 <see cref="MetroTrackHazard"/> 注册 15 秒 / 48m 临时接地短路区，
///     期间无需绕过轨板即可直接横穿附近轨排（末班进站期间仍无效），代价为电量 -8、短路巨响、灯组短暂骤暗与 40 秒冷却。
/// </summary>
public class MetroSignalRelay : MonoBehaviour, IInteractable
{
    [Header("引用")]
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private MetroTrackHazard trackHazard;
    [SerializeField] private MetroShadowStalker stalker;
    [SerializeField] private Renderer beaconRenderer;
    [SerializeField] private Renderer ledRenderer;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip triggerClip;
    [SerializeField] private AudioClip groundZapClip;
    [SerializeField] private InteractionLabel label;

    [Header("战术参数")]
    [SerializeField] private float interactionRange = 2.4f;
    [SerializeField] private float batteryCost = 8f;
    [SerializeField] private float minBatteryRequired = 15f;
    [SerializeField] private float cooldownSeconds = 40f;
    [SerializeField] private float strobeSeconds = 8f;
    [SerializeField] private float strobeRadius = 22f;
    [SerializeField] private float groundSeconds = 15f;
    [SerializeField] private float groundRadius = 48f;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock block;
    private Light strobeLight;
    private float cooldownUntil = -1f;
    private float activeUntil = -1f;
    private bool groundMode;
    private int activationCount;
    private bool archiveMarked;   // 首次激活（任一模式）即把 metro_b8《信号继电柱操作手册》标为已读——b8 无拾取物，拍柱即读；实例布尔防重复

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return beaconRenderer != null ? beaconRenderer.transform : transform; }

    public bool IsActive { get { return Time.time < activeUntil; } }
    public bool IsOnCooldown { get { return !IsActive && Time.time < cooldownUntil; } }
    public float CooldownRemaining { get { return Mathf.Max(0f, cooldownUntil - Time.time); } }
    public bool LastActivatedGroundMode { get { return groundMode; } }
    public int ActivationCount { get { return activationCount; } }

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        if (label == null) label = GetComponent<InteractionLabel>();
        if (blackout == null) blackout = FindObjectOfType<MetroBlackout>();
        if (trackHazard == null) trackHazard = FindObjectOfType<MetroTrackHazard>();
        if (stalker == null) stalker = FindObjectOfType<MetroShadowStalker>();
        RefreshLabel();
    }

    private void OnEnable()
    {
        InteractionRegistry.Register(this);
        MetroBlackout.OnPowerRestored += RefreshLabel;
        RefreshLabel();
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        MetroBlackout.OnPowerRestored -= RefreshLabel;
        StopAllCoroutines();
        SetStrobeLight(false);
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
        activeUntil = -1f;
    }

    public void Interact(GameObject player)
    {
        if (IsActive) return;
        if (IsOnCooldown)
        {
            HintToast.Show("信号继电柱电容回充中（剩余 " + Mathf.CeilToInt(CooldownRemaining) + " 秒）", 2.2f);
            return;
        }

        var bat = BatterySystem.Instance;
        if (bat != null && !bat.IsDead && bat.Battery < minBatteryRequired)
        {
            HintToast.Show("电量不足（需 ≥" + Mathf.RoundToInt(minBatteryRequired) + "% 才能安全拉闸）", 2.4f);
            return;
        }

        if (bat != null && batteryCost > 0f) bat.Drain(batteryCost);
        Activate();
    }

    /// <summary>触发继电柱（玩家按 E 或测试脚本调用）。</summary>
    public void Activate()
    {
        activationCount++;
        if (!archiveMarked)
        {
            archiveMarked = true;
            ArchiveLog.MarkRead("metro_b8");
        }
        groundMode = MetroBlackout.PowerRestored;
        activeUntil = Time.time + (groundMode ? groundSeconds : strobeSeconds);
        cooldownUntil = activeUntil + cooldownSeconds;

        NoiseBus.Emit(transform.position, groundMode ? 0.95f : 0.7f);
        if (sfxSource != null)
        {
            var clip = groundMode && groundZapClip != null ? groundZapClip : triggerClip;
            if (clip != null) sfxSource.PlayOneShot(clip, 0.9f);
        }

        StartCoroutine(FlickerRoutine());

        if (groundMode)
        {
            if (trackHazard != null) trackHazard.RegisterGroundZone(transform.position, groundRadius, groundSeconds);
            CameraShake.Impulse(0.055f, 0.35f, 18f);
            TensionMeter.Add(0.06f);
            HintToast.Show("轨排馈线已临时接地——" + Mathf.RoundToInt(groundSeconds) + " 秒内可直接横穿附近轨道！（电量 -"
                + Mathf.RoundToInt(batteryCost) + "）", 3.8f);
        }
        else
        {
            bool hitShadow = stalker != null && stalker.RepelByRelay(transform.position, strobeRadius);
            MetroHiddenAnomaly.BroadcastRelayPulse(transform.position, strobeRadius);
            CameraShake.Impulse(0.04f, 0.25f, 16f);
            TensionMeter.Add(0.04f);
            HintToast.Show(hitShadow
                ? "信号强闪命中！黑暗里的轮廓被逼退了（电量 -" + Mathf.RoundToInt(batteryCost) + "）"
                : "信号强闪启动——周围 " + Mathf.RoundToInt(strobeRadius) + " 米强光压制 " + Mathf.RoundToInt(strobeSeconds) + " 秒（电量 -" + Mathf.RoundToInt(batteryCost) + "）",
                3.5f);
        }

        RefreshLabel();
    }

    private void Update()
    {
        if (GamePause.Paused) return;

        bool nowActive = IsActive;
        bool wasOnCooldown = cooldownUntil > 0f && Time.time < cooldownUntil;

        if (nowActive)
        {
            EnsureStrobeLight();
            // 频闪节奏：复明前高频冷青爆闪；复明后接地稳态蓝白脉冲
            float pulse = groundMode
                ? 0.55f + 0.45f * Mathf.Sin(Time.time * 8f)
                : (Mathf.Sin(Time.time * 24f) > 0f ? 1f : 0.15f);
            if (strobeLight != null)
            {
                strobeLight.enabled = pulse > 0.25f;
                strobeLight.intensity = groundMode ? 4.2f * pulse : 7.5f * pulse;
            }
            ApplyBeacon(groundMode
                ? Color.Lerp(new Color(0.2f, 0.8f, 1.1f), new Color(0.5f, 1.4f, 1.6f), pulse)
                : Color.Lerp(new Color(0.15f, 0.9f, 0.8f) * 0.3f, new Color(0.75f, 2.2f, 2.0f), pulse));
        }
        else
        {
            SetStrobeLight(false);
            if (activeUntil > 0f && Time.time >= activeUntil)
            {
                activeUntil = -1f;
                RefreshLabel();
            }
            float idlePulse = 0.35f + 0.25f * Mathf.Sin(Time.time * 2.2f);
            if (Time.time < cooldownUntil)
                ApplyBeacon(new Color(0.55f, 0.32f, 0.08f) * (0.4f + 0.3f * Mathf.Sin(Time.time * 5f)));
            else
                ApplyBeacon(new Color(0.12f, 0.68f, 0.56f) * idlePulse);
        }

        if (wasOnCooldown && Time.time >= cooldownUntil)
        {
            cooldownUntil = -1f;
            RefreshLabel();
        }
    }

    private void RefreshLabel()
    {
        if (label == null) return;
        if (IsActive)
            label.Text = groundMode ? "信号继电柱（轨排临时接地中）" : "信号继电柱（频闪驱影运行中）";
        else if (IsOnCooldown)
            label.Text = "信号继电柱（冷却中 " + Mathf.CeilToInt(CooldownRemaining) + "s）";
        else
            label.Text = MetroBlackout.PowerRestored
                ? "启动轨排临时接地（耗 8 电 · 15 秒安全跨轨）"
                : "启动信号强闪（耗 8 电 · 逼退 22m 内暗影）";
    }

    private IEnumerator FlickerRoutine()
    {
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl == null) yield break;
        int idx = ctrl.FindNearestGroupIndex(transform.position);
        for (int i = 0; i < 4; i++)
        {
            if (idx >= 0) ctrl.SetOverride(this, MetroLightController.PriorityAnomaly, idx, (i % 2) == 1);
            yield return new WaitForSeconds(0.11f);
        }
        if (idx >= 0) ctrl.SetOverride(this, MetroLightController.PriorityAnomaly, idx, true);
        yield return new WaitForSeconds(1.6f);
        ctrl.ClearOverrides(this);
    }

    private void EnsureStrobeLight()
    {
        if (strobeLight == null)
        {
            var go = new GameObject("继电频闪灯");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.26f, 0f);
            strobeLight = go.AddComponent<Light>();
            strobeLight.type = LightType.Point;
            strobeLight.shadows = LightShadows.None;
            strobeLight.renderMode = LightRenderMode.ForcePixel;
            strobeLight.cullingMask = CopyWorldMask();
        }
        // 每次按当前模式同步颜色与射程（复明前强闪=冷青 26m，复明后接地=冷蓝 22m）
        strobeLight.range = groundMode ? 22f : 26f;
        strobeLight.color = groundMode ? new Color(0.45f, 0.85f, 1f) : new Color(0.55f, 1f, 0.92f);
    }

    private void SetStrobeLight(bool on)
    {
        if (strobeLight != null && strobeLight.enabled != on) strobeLight.enabled = on;
    }

    private void ApplyBeacon(Color emissive)
    {
        if (block == null) block = new MaterialPropertyBlock();
        if (beaconRenderer != null)
        {
            beaconRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColor, emissive);
            beaconRenderer.SetPropertyBlock(block);
        }
        if (ledRenderer != null)
        {
            ledRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColor, emissive);
            ledRenderer.SetPropertyBlock(block);
        }
    }

    private LayerMask CopyWorldMask()
    {
        if (blackout != null)
        {
            foreach (var l in blackout.GetComponentsInChildren<Light>(true))
                if (l.enabled && l.cullingMask != 0) return l.cullingMask;
        }
        return ~0;
    }
}
