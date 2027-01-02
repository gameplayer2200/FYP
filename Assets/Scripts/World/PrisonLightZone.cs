using System.Collections;
using UnityEngine;

/// <summary>
/// 「灯区」：监狱里的一排灯 / 一层灯。被 <see cref="PrisonSlender"/> 盯上时**逐盏**熄灭
/// （而不是整片瞬黑），复明时瞬时点亮。
///
/// <para><b>为什么逐盏而不是整片黑</b>：整片瞬黑只能吓一次；逐盏熄灭玩家能看见"吞噬的进度条"，
/// 会自己算"还有几盏轮到我"，这才是持续的压力来源。</para>
///
/// <para><b>用法</b>：挂在一个空物体上（不需要灯是它的子物体），把 <see cref="lights"/> 按
/// 「离玩家最远 → 最近」的顺序拖进来即可。留空则自动收集子物体里的灯。</para>
/// </summary>
public class PrisonLightZone : MonoBehaviour
{
    [Tooltip("这一区的灯，按熄灭顺序排列（远 → 近）。留空则自动收集子物体")]
    [SerializeField] private Light[] lights;

    [Tooltip("灯管/霓虹等自发光 Renderer（可选），熄灭时一起压暗")]
    [SerializeField] private Renderer[] emissiveRenderers;

    [Header("熄灭节奏")]
    [Tooltip("每盏灯之间的间隔（秒）")]
    [SerializeField] private float perLightDelay = 0.35f;

    [Tooltip("每盏灯熄灭前的抽搐时长（秒）")]
    [SerializeField] private float flickerTime = 0.5f;

    [Range(0f, 1f)]
    [Tooltip("抽搐时的最低亮度比例")]
    [SerializeField] private float flickerMinRatio = 0.05f;

    [Header("复明")]
    [Tooltip("复明时是否也走闪烁（默认瞬时亮起，更像通电）")]
    [SerializeField] private bool restoreWithFlicker = false;
    [SerializeField] private float restoreFlickerTime = 0.6f;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private bool[] baseEnabled;
    private float[] baseIntensity;
    private Color[] baseEmission;
    private MaterialPropertyBlock block;
    private Coroutine routine;
    private bool ready;

    /// <summary>这一区是否已经黑了（熄灭过程中即视为已黑）。</summary>
    public bool IsDark { get; private set; }

    /// <summary>这一区里的灯数量。</summary>
    public int LightCount
    {
        get
        {
            CollectIfNeeded();
            return lights == null ? 0 : lights.Length;
        }
    }

    /// <summary>这一区里的灯（供 Boss 的近身变暗读取；不会改变灯区自己的开关状态）。</summary>
    public Light[] GetLights()
    {
        CollectIfNeeded();
        return lights;
    }

    private void Awake()
    {
        CollectIfNeeded();
    }

    private void CollectIfNeeded()
    {
        if (ready) return;

        if (lights == null || lights.Length == 0)
        {
            // 只在明确要用自动收集时才找子物体；否则空数组就是空区
            lights = GetComponentsInChildren<Light>(true);
        }

        int n = lights == null ? 0 : lights.Length;
        baseEnabled = new bool[n];
        baseIntensity = new float[n];
        for (int i = 0; i < n; i++)
        {
            Light l = lights[i];
            if (l == null) continue;
            baseEnabled[i] = l.enabled;
            baseIntensity[i] = l.intensity;
        }

        int m = emissiveRenderers == null ? 0 : emissiveRenderers.Length;
        baseEmission = new Color[m];
        if (m > 0)
        {
            block = new MaterialPropertyBlock();
            for (int i = 0; i < m; i++)
            {
                Renderer r = emissiveRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                baseEmission[i] = block.GetColor(EmissionColor);
            }
        }

        ready = true;
    }

    /// <summary>逐盏熄灭；<paramref name="onDone"/> 在最后一盏灭掉后回调。</summary>
    public void KillProgressive(System.Action onDone = null)
    {
        CollectIfNeeded();
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(KillRoutine(onDone));
    }

    /// <summary>瞬时全部复明（可带一次回闪）。</summary>
    public void Restore()
    {
        CollectIfNeeded();
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        IsDark = false;

        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null) continue;
            l.enabled = baseEnabled[i];
            l.intensity = baseIntensity[i];
        }
        ApplyEmission(1f);

        if (restoreWithFlicker) routine = StartCoroutine(RestoreFlickerRoutine());
    }

    private IEnumerator KillRoutine(System.Action onDone)
    {
        IsDark = true;

        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l == null) continue;
            yield return StartCoroutine(FlickerThenOff(l));
            if (perLightDelay > 0f) yield return new WaitForSeconds(perLightDelay);
        }

        // 自发光整体压暗（灯管余光）
        ApplyEmission(0.06f);

        routine = null;
        if (onDone != null) onDone();
    }

    private IEnumerator FlickerThenOff(Light l)
    {
        float baseI = l.intensity;
        float t = 0f;
        while (t < flickerTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, flickerTime));
            float target = Mathf.Lerp(baseI, baseI * flickerMinRatio, k);
            // 抽搐：随机掉到更暗，制造"接触不良"感
            float jitter = Random.value > 0.55f ? 1f : 0.3f;
            l.intensity = target * jitter;
            yield return null;
        }

        l.enabled = false;
        l.intensity = baseI;
    }

    private IEnumerator RestoreFlickerRoutine()
    {
        float t = 0f;
        while (t < restoreFlickerTime)
        {
            t += Time.deltaTime;
            bool on = Random.value > 0.4f;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                lights[i].enabled = on && baseEnabled[i];
            }
            yield return null;
        }

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            lights[i].enabled = baseEnabled[i];
            lights[i].intensity = baseIntensity[i];
        }
        routine = null;
    }

    private void ApplyEmission(float scale)
    {
        if (emissiveRenderers == null || emissiveRenderers.Length == 0) return;
        if (block == null) block = new MaterialPropertyBlock();

        for (int i = 0; i < emissiveRenderers.Length; i++)
        {
            Renderer r = emissiveRenderers[i];
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor(EmissionColor, baseEmission[i] * scale);
            r.SetPropertyBlock(block);
        }
    }
}
