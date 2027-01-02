using System.Collections;
using UnityEngine;

/// <summary>
/// Metro「相位隐匿异常残迹」（World）：
///   · 平时肉眼不可拾取，只在原地闪烁极淡的青色相位锚点；本身是电磁信号源（ScanTarget），
///     扫描器靠近时读数升高、蜂鸣变急，用来定位它；
///   · 显形途径：在附近启动 <see cref="MetroSignalRelay"/> 信号强闪，强电磁脉冲把它逼出相位；
///   · 显形后：解锁隐藏残档「metro_b7」，激活高价值废料拾取物「相位干扰核心」（25 点）。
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
    [SerializeField] private string revealHint = "强闪把相位残迹逼了出来——显形出「相位干扰核心」（25 点废料）！";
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
        if (GetComponent<ScanTarget>() == null) gameObject.AddComponent<ScanTarget>();
        ApplyPhaseState(false);
    }

    private void OnEnable()
    {
        ApplyPhaseState(revealed);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private void Start()
    {
        ApplyPhaseState(revealed);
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

    /// <summary>显形为实体废料 + 解锁隐藏残档（继电柱 / 测试脚本调用）。</summary>
    public bool Reveal(string sourceTag = "手动")
    {
        if (revealed) return false;
        revealed = true;
        ApplyPhaseState(true);

        var marker = GetComponent<ScanTarget>();
        if (marker != null) marker.enabled = false;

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

            // 玩家首次靠近 10m 内给一次提示：扫描器读数会飙升；也能拍附近继电柱强闪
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
        if (MetroBlackout.PowerRestored)
            return "空气里有相位畸变的滋滋声——它藏在相位里，复电后信号继电柱不再强闪，只能下次赶在断电时再来。";
        return "空气里有相位畸变的滋滋声——扫描器读数会在这里飙升；拍一下附近的信号继电柱，强闪能把它逼出来。";
    }

    private void ApplyPhaseState(bool solid)
    {
        if (hiddenVisual != null) hiddenVisual.SetActive(!solid);
        if (revealedReward != null) revealedReward.SetActive(solid);
    }
}
