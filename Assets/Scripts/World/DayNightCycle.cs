using UnityEngine;

/// <summary>
/// 局部昼夜循环（World）：给「有明显光照、但没有双层世界」的层域用（水淹区）。
///
/// 与工厂昼夜的区别：工厂是同一场景里 Day/Night 两层上下错开 + 相机遮罩，换的是"世界"；
/// 这里换不了世界，只能在**同一片空间**里调光——环境光强度、雾色/雾距、平行光强弱。
/// 所以它只做"调光暗"，不搬人、不换层。
///
/// 计时是**各世界独立**的：本组件只在玩家身处本世界（WorldPresence.Current == 本世界名）时走钟，
/// 离开即暂停；进入本世界从白天重新开始，与工厂的 FactoryShift 互不影响。
/// </summary>
[DisallowMultipleComponent]
public class DayNightCycle : MonoBehaviour
{
    public enum Phase { Day, Night }

    [Header("计时（各世界独立：玩家在本世界才走）")]
    [Tooltip("每个相位持续秒数")]
    [SerializeField] private float phaseSeconds = 120f;
    [SerializeField] private bool startAtDay = true;
    [Tooltip("本组件所属世界名（留空 = 当前场景名）。与 WorldPresence.Current 比对")]
    [SerializeField] private string worldName = "";

    [Header("白天")]
    [SerializeField] private float dayAmbientIntensity = 0.60f;
    [SerializeField] private float daySunIntensity = 1.00f;
    [SerializeField] private Color dayFogColor = new Color(0.62f, 0.66f, 0.62f);
    [SerializeField] private float dayFogDensity = 0.003f;

    [Header("夜晚")]
    [SerializeField] private float nightAmbientIntensity = 0.18f;
    [SerializeField] private float nightSunIntensity = 0.12f;
    [SerializeField] private Color nightFogColor = new Color(0.05f, 0.08f, 0.11f);
    [SerializeField] private float nightFogDensity = 0.02f;
    [SerializeField] private Color nightSunColor = new Color(0.42f, 0.55f, 0.75f);

    public Phase Current { get; private set; }

    /// <summary>相位切换时触发（本世界内的光照已经套用完毕）。</summary>
    public event System.Action<Phase> OnFlipped;

    private Light sun;
    private Color daySunColor = Color.white;
    private bool capturedSunColor;
    private float timeLeft;
    private bool ready;

    private string WorldName { get { return string.IsNullOrEmpty(worldName) ? gameObject.scene.name : worldName; } }

    /// <summary>玩家是否身处本世界（未初始化世界时视为在本世界，方便单独 Play 本场景调试）。</summary>
    private bool PlayerHere
    {
        get
        {
            string c = WorldPresence.Current;
            return string.IsNullOrEmpty(c) || c == WorldName;
        }
    }

    private void Awake()
    {
        ResolveSun();
        if (sun != null) { daySunColor = sun.color; capturedSunColor = true; }
        Current = startAtDay ? Phase.Day : Phase.Night;
        timeLeft = Mathf.Max(1f, phaseSeconds);
        ready = true;
        if (PlayerHere) Apply(Current);
    }

    private void Update()
    {
        if (!ready || !PlayerHere) return;
        timeLeft -= Time.deltaTime;
        if (timeLeft > 0f) return;
        timeLeft = Mathf.Max(1f, phaseSeconds);
        Flip();
    }

    /// <summary>立刻翻转相位（测试/外部驱动用）。</summary>
    public void ForceFlip()
    {
        timeLeft = Mathf.Max(1f, phaseSeconds);
        Flip();
    }

    private void Flip()
    {
        Current = Current == Phase.Day ? Phase.Night : Phase.Day;
        Apply(Current);
        if (OnFlipped != null) OnFlipped(Current);
    }

    /// <summary>把光照一次性套成某一相位（公开供测试直接驱动）。</summary>
    public void Apply(Phase phase)
    {
        Current = phase;
        bool night = phase == Phase.Night;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = night ? nightFogColor : dayFogColor;
        RenderSettings.fogDensity = night ? nightFogDensity : dayFogDensity;
        // 只改强度，不改 ambientMode：水淹区用的是 Skybox 环境光，保留它、整体压暗即可。
        RenderSettings.ambientIntensity = night ? nightAmbientIntensity : dayAmbientIntensity;

        ResolveSun();
        if (sun != null)
        {
            if (capturedSunColor) sun.color = night ? nightSunColor : daySunColor;
            sun.intensity = night ? nightSunIntensity : daySunIntensity;
        }
    }

    private void ResolveSun()
    {
        if (sun != null) return;
        var scene = gameObject.scene;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if (l.type == LightType.Directional) { sun = l; return; }
            }
        }
    }
}
