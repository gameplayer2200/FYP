using System.Collections;
using UnityEngine;

/// <summary>
/// Metro「相位隐匿异常残迹」（World）：
/// 给探索道具「探测器（EmfDetector）」在 Metro 增加专属寻宝玩法：
///   · 平时肉眼不可拾取，只在原地闪烁极淡的青色相位锚点（靠近 12m 内会听到微弱脉冲提示）；
///   · 两种显形途径（多解法）：
///       1. 玩家装备探测器按 F 发出扫描脉冲（监听 <see cref="ScanPulse.OnPulse"/>），扫描波覆盖即瞬间显形锁定；
///       2. 玩家在附近启动 <see cref="MetroSignalRelay"/> 信号强闪，强电磁脉冲同样可以将其逼出相位！
///   · 显形后：解锁隐藏残档「metro_b7」，激活高价值废料拾取物「相位干扰核心」（25 点），并闪起青金相变光柱。
/// </summary>
public class MetroHiddenAnomaly : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private GameObject hiddenVisual;
    [SerializeField] private GameObject revealedReward;
    [SerializeField] private Renderer moteRenderer;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip revealClip;

    [Header("参数")]
    [SerializeField] private string archiveIdToUnlock = "metro_b7";
    [SerializeField] private float scanRadiusBonus = 1.5f;
    [SerializeField] private string revealHint = "扫描波锁定相位残迹——显形出「相位干扰核心」（25 点废料）！";
    [Tooltip("未显形时青光微芒的 HDR 亮度倍率（走查 2026-12-20 第 14 条：原亮度在暗场景里几乎看不见）")]
    [SerializeField] private float moteBrightness = 2.2f;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock block;
    private bool revealed;
    private bool hintGiven;
    private float hintCooldown;

    public bool IsRevealed { get { return revealed; } }
    public GameObject RevealedReward { get { return revealedReward; } }

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        ApplyPhaseState(false);
    }

    private void OnEnable()
    {
        ScanPulse.OnPulse += HandleScanPulse;
        ApplyPhaseState(revealed);
    }

    private void OnDisable()
    {
        ScanPulse.OnPulse -= HandleScanPulse;
        StopAllCoroutines();
    }

    private void Start()
    {
        ApplyPhaseState(revealed);
    }

    private void HandleScanPulse(Vector3 origin, float radius)
    {
        if (revealed) return;
        float d = Vector3.Distance(origin, transform.position);
        if (d <= radius + scanRadiusBonus)
            Reveal("探测器扫描");
    }

    /// <summary>由信号继电柱强闪广播：向附近隐匿残迹发送相位共振。</summary>
    public static void BroadcastRelayPulse(Vector3 origin, float radius)
    {
        var all = FindObjectsOfType<MetroHiddenAnomaly>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].revealed) continue;
            if (Vector3.Distance(origin, all[i].transform.position) <= radius)
                all[i].Reveal("信号强闪共振");
        }
    }

    /// <summary>显形为实体废料 + 解锁隐藏残档（扫描波 / 继电柱 / 测试脚本调用）。</summary>
    public bool Reveal(string sourceTag = "手动")
    {
        if (revealed) return false;
        revealed = true;
        ApplyPhaseState(true);

        if (!string.IsNullOrEmpty(archiveIdToUnlock))
            ArchiveLog.MarkRead(archiveIdToUnlock);

        if (sfxSource != null && revealClip != null) sfxSource.PlayOneShot(revealClip, 0.9f);
        CameraShake.Impulse(0.04f, 0.25f, 16f);
        TensionMeter.Add(0.05f);
        HintToast.Show(revealHint, 4.2f);
        Debug.Log("[MetroHiddenAnomaly] 显形 (" + sourceTag + ") @ " + transform.position.ToString("F2"));
        return true;
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (hintCooldown > 0f) hintCooldown -= Time.deltaTime;

        if (!revealed)
        {
            // 未显形时：淡青相位锚点低频呼吸闪烁
            if (moteRenderer != null)
            {
                float k = (0.25f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 2.4f))) * moteBrightness;
                // 兜底：Awake 没跑到（脚本热重载 / 旧实例恢复）时 block 可能还是空，不能把 null 传给 GetPropertyBlock
                if (block == null) block = new MaterialPropertyBlock();
                moteRenderer.GetPropertyBlock(block);
                block.SetColor(EmissionColor, new Color(0.18f, 0.95f, 0.82f) * k);
                moteRenderer.SetPropertyBlock(block);
            }

            // 玩家首次靠近 10m 内给一次提示：有探测器教扫描；没有则指向继电柱强闪
            // （复电后继电柱切到接地模式、不再广播强闪，所以复电后不能再指过去）
            if (!hintGiven && hintCooldown <= 0f && PlayerRef.Root != null)
            {
                if (Vector3.Distance(PlayerRef.Root.position, transform.position) <= 10f)
                {
                    hintGiven = true;
                    hintCooldown = 30f;
                    HintToast.Show(BuildApproachHint(), 3.6f);
                }
            }
        }
    }

    private string BuildApproachHint()
    {
        if (PlayerGear.HasEmfDetector)
            return "空气里有相位畸变的滋滋声——切到探测器按 F 扫一扫附近。";
        if (MetroBlackout.PowerRestored)
            return "空气里有相位畸变的滋滋声——没有探测器读不出它，下次从实验室带一台再来。";
        return "空气里有相位畸变的滋滋声——手边没有探测器？拍一下附近的信号继电柱，强闪也能把它逼出来。";
    }

    private void ApplyPhaseState(bool solid)
    {
        if (hiddenVisual != null) hiddenVisual.SetActive(!solid);
        if (revealedReward != null) revealedReward.SetActive(solid);
    }
}
