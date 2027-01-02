using UnityEngine;

/// <summary>
/// 瘦长鬼影（PrisonSlender）的人形 Boss 外观：Vampire Girl。
///
/// <para>挂在模型包装根节点（PrisonSlender.visualRoot）上，负责三件事：</para>
/// <list type="number">
/// <item>播放 Humanoid 动画（默认循环 Jog）。玩家盯着它时 animator.speed = 0，连动画也一起冻结，
///       保持「你看着它，它就不动」的核心规则。</item>
/// <item>水平朝向玩家。冻结（被看见）期间不再转身，避免「定住却还在原地转」的破绽；
///       刚瞬移出场时 PrisonSlender 会调 <see cref="FaceToward"/> 让它立刻面向玩家。</item>
/// <item>被瞪消散时把全身材质临时切到 Standard Fade 并逐帧降低 alpha，配合 PrisonSlender
///       的 dispelFadeTime 淡出；隐藏后还原材质，下次出场恢复正常。</item>
/// <item>奔跑时按 Jog 动画的落脚相位播放 3D 脚步声；被看见定格、消散或隐藏时立即停声，
///       保证「你看着它，它就不动」的规则连声音也一起成立。</item>
/// </list>
///
/// <para>不依赖黑雾 <see cref="PrisonSlenderFog"/>：场景里配了 visualRoot 就不会再生成黑雾。</para>
/// </summary>
[DisallowMultipleComponent]
public class PrisonSlenderVisual : MonoBehaviour
{
    [Header("引用")]
    [Tooltip("模型上的 Animator，留空则自动在子物体里找")]
    [SerializeField] private Animator animator;

    [Tooltip("追逐时循环播放的 Animator 状态名（默认 Jog）")]
    [SerializeField] private string chaseStateName = "Jog";

    [Tooltip("模型正面与 +Z 的偏航差。若背对玩家，填 180")]
    [SerializeField] private float yawOffset = 0f;

    [Header("脚步声")]
    [Tooltip("奔跑时随机播放的脚步片段（建议 4 个左右）")]
    [SerializeField] private AudioClip[] footstepClips;

    [Tooltip("脚步音源；留空时自动在模型根节点下创建一个 3D 音源")]
    [SerializeField] private AudioSource footstepSource;

    [Range(0f, 1f)]
    [Tooltip("脚步的整体音量（Sound 源本身为 1，按每次 PlayOneShot 的缩放来调）")]
    [SerializeField] private float footstepVolume = 0.5f;

    [Tooltip("每一步随机音高的下限")]
    [SerializeField] private float footstepPitchMin = 0.97f;

    [Tooltip("每一步随机音高的上限")]
    [SerializeField] private float footstepPitchMax = 1.04f;

    [Tooltip("Jog 动画一个循环内两次落脚的相位（0~1）。当前 Jog_Lfoot 约 0.93 秒，实测落脚约在 0.10 与 0.60")]
    [SerializeField] private float[] footstepPhases = { 0.10f, 0.60f };

    [Tooltip("脚步音源的最远可听距离（米）")]
    [SerializeField] private float footstepMaxDistance = 24f;

    private Renderer[] renderers;
    private Material[][] originalMaterials;
    private Material[][] fadeMaterials;
    private Color[][] baseColors;
    private bool initialized;
    private bool shown;
    private bool frozen;
    private bool dispersing;
    private float disperseLeft;
    private float disperseTotal;
    private float lastFootstepPhase = -1f;
    private int lastFootstepIndex = -1;

    /// <summary>模型当前是否显示。</summary>
    public bool IsShown { get { return shown; } }

    /// <summary>模型是否正在被瞪消散的淡出过程中。</summary>
    public bool IsDispersing { get { return dispersing; } }

    private void Awake()
    {
        Init();
    }

    private void Init()
    {
        if (initialized) return;
        initialized = true;

        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        originalMaterials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) originalMaterials[i] = renderers[i].sharedMaterials;
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;          // 它只瞬移，不能靠 root motion 自己走
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = false;
        }

        if (footstepPhases == null || footstepPhases.Length == 0)
            footstepPhases = new[] { 0.10f, 0.60f };

        if (footstepSource == null)
        {
            GameObject sourceGo = new GameObject("BossFootsteps");
            sourceGo.transform.SetParent(transform, false);
            sourceGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            footstepSource = sourceGo.AddComponent<AudioSource>();
        }

        // 脚步走真实 3D 声源：从她所在的位置传来，离得近才清楚。
        footstepSource.playOnAwake = false;
        footstepSource.loop = false;
        footstepSource.spatialBlend = 1f;
        footstepSource.dopplerLevel = 0f;
        footstepSource.spread = 0f;
        footstepSource.rolloffMode = AudioRolloffMode.Linear;
        footstepSource.minDistance = 2f;
        footstepSource.maxDistance = Mathf.Max(1f, footstepMaxDistance);
        footstepSource.volume = 1f;
        footstepSource.priority = 128;
    }

    /// <summary>显示 / 隐藏模型（显隐本身由 PrisonSlender.SetVisible 切换 Renderer）。</summary>
    public void Show(bool on)
    {
        Init();
        shown = on;

        if (!on)
        {
            dispersing = false;
            frozen = false;
            lastFootstepPhase = -1f;
            if (footstepSource != null) footstepSource.Stop();
            RestoreOpaque();
            if (animator != null) animator.enabled = false;
            return;
        }

        RestoreOpaque();
        dispersing = false;
        frozen = false;
        lastFootstepPhase = -1f;
        if (footstepSource != null) footstepSource.Stop();

        if (animator != null)
        {
            animator.enabled = true;
            animator.speed = 1f;
            if (!string.IsNullOrEmpty(chaseStateName)) animator.Play(chaseStateName, 0, 0f);
            animator.Update(0f);
        }
    }

    /// <summary>玩家是否正看着它：看着时连跑步动画一起定格。</summary>
    public void SetFrozen(bool value)
    {
        Init();
        bool wasFrozen = frozen;
        frozen = value;
        if (animator != null && shown && !dispersing)
            animator.speed = frozen ? 0f : 1f;
        if (wasFrozen != frozen)
        {
            lastFootstepPhase = -1f;
            if (frozen && footstepSource != null) footstepSource.Stop();
        }
    }

    /// <summary>被瞪消散：停止动画，并在 duration 秒内把模型淡到全透明。</summary>
    public void BeginDisperse(float duration)
    {
        Init();
        if (!shown || dispersing) return;

        dispersing = true;
        disperseTotal = Mathf.Max(0.05f, duration);
        disperseLeft = disperseTotal;

        if (animator != null) animator.speed = 0f;
        lastFootstepPhase = -1f;
        if (footstepSource != null) footstepSource.Stop();
        BuildFadeMaterials();
        ApplyFade(1f);
    }

    /// <summary>立刻水平转向某个世界坐标（出场 / 瞬移落点后用）。</summary>
    public void FaceToward(Vector3 worldPosition)
    {
        Init();
        Vector3 d = worldPosition - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0f, yawOffset, 0f);
    }

    private void Update()
    {
        TickFootsteps();
        if (!dispersing) return;

        disperseLeft -= Time.deltaTime;
        float k = Mathf.Clamp01(disperseLeft / disperseTotal);
        ApplyFade(k);

        if (disperseLeft <= 0f) dispersing = false;
    }

    /// <summary>
    /// 跟随 Jog 动画的归一化时间，在每圈两个预定相位触发脚步声。
    /// 动画定格时 normalizedTime 不再前进，因此她停住时不会继续「原地踏步」。
    /// </summary>
    private void TickFootsteps()
    {
        if (!shown || frozen || dispersing
            || footstepSource == null || footstepClips == null || footstepClips.Length == 0)
        {
            lastFootstepPhase = -1f;
            return;
        }

        if (animator == null || !animator.enabled || animator.speed <= 0.001f)
        {
            lastFootstepPhase = -1f;
            return;
        }

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.loop)
        {
            lastFootstepPhase = -1f;
            return;
        }

        float now = Mathf.Repeat(state.normalizedTime, 1f);
        float prev = lastFootstepPhase;
        lastFootstepPhase = now;
        if (prev < 0f) return;

        bool wrapped = now < prev;
        for (int i = 0; i < footstepPhases.Length; i++)
        {
            float phase = Mathf.Repeat(footstepPhases[i], 1f);
            bool crossed = wrapped
                ? (phase > prev || phase <= now)
                : (phase > prev && phase <= now);
            if (crossed)
            {
                PlayFootstep();
                break;      // 一帧最多一步，避免卡帧时连续叠音
            }
        }
    }

    private void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0 || footstepSource == null) return;

        int index = Random.Range(0, footstepClips.Length);
        if (footstepClips.Length > 1 && index == lastFootstepIndex)
            index = (index + 1) % footstepClips.Length;

        AudioClip clip = footstepClips[index];
        if (clip == null) return;
        lastFootstepIndex = index;

        float pMin = Mathf.Min(footstepPitchMin, footstepPitchMax);
        float pMax = Mathf.Max(footstepPitchMin, footstepPitchMax);
        footstepSource.pitch = Random.Range(pMin, pMax);
        footstepSource.PlayOneShot(clip, footstepVolume);
    }

    private void LateUpdate()
    {
        if (!shown || dispersing || frozen) return;

        Transform target = PlayerRef.Root;
        if (target == null) return;
        FaceToward(target.position);
    }

    private void OnDestroy()
    {
        ReleaseFadeMaterials();
    }

    // ------------------------------------------------------------------

    private void BuildFadeMaterials()
    {
        if (fadeMaterials != null) return;

        int n = renderers != null ? renderers.Length : 0;
        fadeMaterials = new Material[n][];
        baseColors = new Color[n][];

        for (int i = 0; i < n; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            Material[] src = r.sharedMaterials;
            Material[] copies = new Material[src.Length];
            Color[] colors = new Color[src.Length];

            for (int j = 0; j < src.Length; j++)
            {
                Material m = src[j];
                if (m == null) continue;

                Material c = new Material(m);
                c.name = m.name + " (Dispel Fade)";
                colors[j] = c.HasProperty("_Color") ? c.GetColor("_Color") : Color.white;

                // Standard / Standard Double Sided / 自定义双面 Standard 都暴露了 _Mode 与 _Color
                if (c.HasProperty("_Mode"))
                {
                    c.SetFloat("_Mode", 2f);   // Fade
                    c.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    c.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    c.SetInt("_ZWrite", 0);
                    c.DisableKeyword("_ALPHATEST_ON");
                    c.EnableKeyword("_ALPHABLEND_ON");
                    c.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    c.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }

                copies[j] = c;
            }

            fadeMaterials[i] = copies;
            baseColors[i] = colors;
            r.sharedMaterials = copies;
        }
    }

    private void ApplyFade(float k)
    {
        if (fadeMaterials == null) return;

        for (int i = 0; i < fadeMaterials.Length; i++)
        {
            Material[] copies = fadeMaterials[i];
            if (copies == null) continue;

            for (int j = 0; j < copies.Length; j++)
            {
                Material m = copies[j];
                if (m == null || !m.HasProperty("_Color")) continue;

                Color c = baseColors[i][j];
                c.a *= k;
                m.SetColor("_Color", c);
            }
        }
    }

    private void RestoreOpaque()
    {
        if (fadeMaterials == null) return;

        for (int i = 0; i < fadeMaterials.Length; i++)
        {
            if (renderers != null && renderers[i] != null && originalMaterials != null)
                renderers[i].sharedMaterials = originalMaterials[i];
        }

        ReleaseFadeMaterials();
    }

    private void ReleaseFadeMaterials()
    {
        if (fadeMaterials == null) return;

        for (int i = 0; i < fadeMaterials.Length; i++)
        {
            Material[] copies = fadeMaterials[i];
            if (copies == null) continue;
            for (int j = 0; j < copies.Length; j++)
            {
                if (copies[j] == null) continue;
                if (Application.isPlaying) Destroy(copies[j]);
                else DestroyImmediate(copies[j]);
            }
        }

        fadeMaterials = null;
        baseColors = null;
    }
}
