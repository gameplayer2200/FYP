using UnityEngine;

/// <summary>
/// OfficePack（监狱 / 废弃办公层）的探索 BGM 与「被瘦长鬼影锁定」时的紧张 BGM 交叉淡入淡出。
///
/// <para>探索（默认）：<see cref="explorationClip"/>（horror 4）——缓慢起伏的暗色低频长音。
/// 被锁定时（<see cref="PrisonSlender.IsLocked"/> 且还在场、没在消散）：切到
/// <see cref="threatClip"/>（zombie horror 2）——带脉冲的压迫感。
/// 它被瞪消散 / 退场后自动淡回探索 BGM。</para>
///
/// <para>两个 AudioSource 都是 2D、循环播放；音量由本脚本用 unscaledDeltaTime 推进。
/// 暂停菜单（GamePause）会通过 AudioListener.pause 把声音一起冻结。</para>
/// </summary>
public class PrisonSlenderBgm : MonoBehaviour
{
    [Header("音轨")]
    [Tooltip("探索时的 BGM（默认 horror 4）")]
    [SerializeField] private AudioClip explorationClip;

    [Tooltip("被瘦长鬼影锁定时的 BGM（默认 zombie horror 2）")]
    [SerializeField] private AudioClip threatClip;

    [Header("目标")]
    [Tooltip("留空则自动找场景里的 PrisonSlender")]
    [SerializeField] private PrisonSlender slender;

    [Header("音量与淡入淡出")]
    [Range(0f, 1f)] [SerializeField] private float explorationVolume = 0.25f;
    [Range(0f, 1f)] [SerializeField] private float threatVolume = 0.4f;

    [Tooltip("两首曲子交叉淡化的时长（秒）")]
    [SerializeField] private float fadeSeconds = 1.5f;

    private AudioSource explorationSource;
    private AudioSource threatSource;
    private float explorationMix;
    private float threatMix;

    /// <summary>此刻是否处于「被盯上」（紧张 BGM）状态。</summary>
    public bool IsThreat { get; private set; }

    private void Awake()
    {
        explorationSource = CreateSource("BGM_Explore", explorationClip);
        threatSource = CreateSource("BGM_Threat", threatClip);
        if (slender == null) slender = FindObjectOfType<PrisonSlender>();
    }

    private void Start()
    {
        explorationMix = 1f;
        if (explorationSource.clip != null) explorationSource.Play();
        if (threatSource.clip != null) threatSource.Play();
    }

    private void Update()
    {
        bool threat = slender != null && slender.IsActive && slender.IsLocked && !slender.IsDispelling;
        IsThreat = threat;

        float step = fadeSeconds > 0.001f ? Time.unscaledDeltaTime / fadeSeconds : 1f;
        explorationMix = Mathf.MoveTowards(explorationMix, threat ? 0f : 1f, step);
        threatMix = Mathf.MoveTowards(threatMix, threat ? 1f : 0f, step);
        explorationSource.volume = explorationVolume * explorationMix;
        threatSource.volume = threatVolume * threatMix;
    }

    private AudioSource CreateSource(string childName, AudioClip clip)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        AudioSource source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }
}
