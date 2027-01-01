using UnityEngine;

/// <summary>
/// Metro 非人拟人引导者「03:15 车头值班员」（World）：
///   · 非战斗对话 NPC，由复古地铁驾驶室头（03:15 站钟 + EXIT 牌 + 不对称信号眼 + PA 广播下颌）、
///     微缩车厢躯干与不对称车站构件组成；
///   · 动画极简克制：仅 <see cref="Idle"/> 与 <see cref="Talk"/>（温和点头 / PA 微动 / 站钟轻跳）两态切换，双臂稳放不乱挥；
///   · 平时缓慢转向路过玩家；按 E 触发终端风对话，随当前车站进度（停电 / 复电 / 03:15 报时）动态给出怪谈与玩法提示，
///     首次对话自动解锁残档 <c>metro_b9</c>。
/// </summary>
[DisallowMultipleComponent]
public class MetroGuideController : MonoBehaviour, IInteractable
{
    [Header("引用")]
    [SerializeField] private Animator animator;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private InteractionLabel label;
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private MetroClockAnomaly clockAnomaly;

    [Header("交互与转向")]
    [SerializeField] private float interactionRange = 3.2f;
    [SerializeField] private float noticeRadius = 6.5f;
    [SerializeField] private float turnSpeed = 95f;

    private static readonly int TalkingHash = Animator.StringToHash("Talking");

    private bool talking;
    private bool hadLockBefore;
    private float openedAt;
    private float closeCooldownUntil = -10f;
    private int pageIndex;
    private string[] currentPages;
    private string currentStatusTag = "STANDBY // 03:15";
    private bool firstUnlockThisTalk;
    private GUIStyle bodyStyle;
    private GUIStyle footerStyle;
    private GUIStyle subStyle;

    public float InteractionRange { get { return interactionRange; } }

    public Transform GetInteractionPoint()
    {
        return transform;
    }

    public bool IsTalking { get { return talking; } }
    public int PageIndex { get { return pageIndex; } }
    public int PageCount { get { return currentPages != null ? currentPages.Length : 0; } }
    public string CurrentPageText { get { return (currentPages != null && pageIndex >= 0 && pageIndex < currentPages.Length) ? currentPages[pageIndex] : ""; } }

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
        if (label == null) label = GetComponent<InteractionLabel>();
    }

    private void OnEnable()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
        if (label == null) label = GetComponent<InteractionLabel>();
        if (blackout == null) blackout = FindObjectOfType<MetroBlackout>(true);
        if (clockAnomaly == null) clockAnomaly = FindObjectOfType<MetroClockAnomaly>(true);
        EnsureChimeClip();
        // 交互中枢只从登记表选目标，不登记 = 永远按不到 E（走查 2026-12-20 第 1 条）
        InteractionRegistry.Register(this);
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        if (talking) CloseDialogue(true);
    }

    private void Update()
    {
        if (GamePause.Paused) return;

        if (talking)
        {
            // 离站或离得太远自动收起对话并还原输入锁
            if (blackout != null && !blackout.PlayerInZone)
            {
                CloseDialogue(true);
                return;
            }
            var p = PlayerRef.Root;
            if (p != null && Vector3.Distance(p.position, transform.position) > interactionRange + 2.5f)
            {
                CloseDialogue(false);
                return;
            }

            FacePlayer(Time.deltaTime);

            // 打字未完时按 E/Space/Enter 先补全当前页；已补全则 E/Esc 关闭、Space/Enter/1 翻下页
            bool typing = Time.unscaledTime - openedAt < TypingDuration();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
            {
                if (typing && Input.GetKeyDown(KeyCode.E))
                {
                    openedAt = Time.unscaledTime - TypingDuration();
                }
                else
                {
                    CloseDialogue(false);
                }
                return;
            }
            if (!typing && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Alpha1)))
            {
                AdvancePage();
            }
            return;
        }

        // 非对话态：玩家走近安全岛时缓慢转头注视（克制、略带怪异感）
        var player = PlayerRef.Root;
        if (player != null && blackout != null && blackout.PlayerInZone)
        {
            float dist = Vector3.Distance(player.position, transform.position);
            if (dist <= noticeRadius)
                FacePlayer(Time.deltaTime);
        }
    }

    public void Interact(GameObject player)
    {
        if (talking) return;
        if (Time.unscaledTime < closeCooldownUntil) return;
        if (PlayerInputGate.Locked) return;

        OpenDialogue();
    }

    /// <summary>打开对话（同时切换到 Talk 点头动画并解锁残档 metro_b9）。</summary>
    public void OpenDialogue()
    {
        if (talking) return;
        hadLockBefore = PlayerInputGate.Locked;
        talking = true;
        openedAt = Time.unscaledTime;
        pageIndex = 0;
        BuildDialoguePages();
        PlayerInputGate.Set(true);
        SetTalkingAnim(true);
        PlayChime(520f, 0.16f);

        firstUnlockThisTalk = ArchiveLog.MarkRead("metro_b9");
    }

    /// <summary>翻到下一条对话；已到末条则自动结束对话。</summary>
    public void AdvancePage()
    {
        if (!talking) return;
        if (currentPages != null && pageIndex + 1 < currentPages.Length)
        {
            pageIndex++;
            openedAt = Time.unscaledTime;
            PlayChime(640f, 0.10f);
        }
        else
        {
            CloseDialogue(false);
        }
    }

    /// <summary>结束对话并恢复输入闸门与 Idle 动画。</summary>
    public void CloseDialogue(bool silent)
    {
        if (!talking) return;
        talking = false;
        PlayerInputGate.Set(hadLockBefore);
        SetTalkingAnim(false);
        closeCooldownUntil = Time.unscaledTime + 0.25f;
        if (!silent) PlayChime(360f, 0.12f);
    }

    private void EnsureChimeClip()
    {
        if (sfxSource == null) return;
        if (sfxSource.clip != null) return;
        const int sr = 22050;
        int len = Mathf.RoundToInt(sr * 0.14f);
        var data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 24f) * Mathf.Min(1f, t * 160f);
            data[i] = (Mathf.Sin(2f * Mathf.PI * 480f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * 960f * t) * 0.25f) * env * 0.45f;
        }
        var clip = AudioClip.Create("MG_PaChime", len, 1, sr, false);
        clip.SetData(data, 0);
        sfxSource.clip = clip;
    }

    private void SetTalkingAnim(bool value)
    {
        if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled)
            animator.SetBool(TalkingHash, value);
    }

    private void FacePlayer(float dt)
    {
        var p = PlayerRef.Root;
        if (p == null) return;
        Vector3 to = p.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.04f) return;
        Quaternion targetRot = Quaternion.LookRotation(to.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * dt);
    }

    private void BuildDialoguePages()
    {
        bool powerOn = blackout != null && blackout.IsRestored;
        bool clockActive = clockAnomaly != null && clockAnomaly.IsActive;

        if (clockActive)
        {
            currentStatusTag = "ECHO 03:15";
            currentPages = new[]
            {
                "……听见了吗？三点十五分的回声又响了。别跑，千万别在站台上跑。",
                "留在黄线里，慢走或停下，等三秒半。电量不到一半时，钟声能给你补 15 点电。再低头找找，有时会落下一枚铜铃。"
            };
            return;
        }

        if (powerOn)
        {
            currentStatusTag = "LINE LIVE";
            currentPages = new[]
            {
                "滋啦……电路接通了。你把整条站的钢轨都叫醒了，现在踩上去会被电焦的。",
                "沿黄线内侧走，过轨认准板上的双箭头。拍一下【信号继电柱】，花 8 点电能让附近的钢轨接地 15 秒。",
                "北口充电桩旁那台『METRO-OS』街机也通电了。夜班调度员在里面留了《轨箱调度》和《轨道贪吃蛇》，有空可以去试试。"
            };
            return;
        }

        currentStatusTag = "BLACKOUT";
        currentPages = new[]
        {
            "滴……这里是 03:15 站台广播。欢迎来到本站……噢，这条线的末班车其实已经停运十一年了。",
            "先上东侧楼梯，拿万用表、合上副闸。回来沿安全岛往南走，靠左绕过检修线槽。上了钢梯就是 03 主配电室，测好线再合闸。",
            "要是黑暗里有什么东西贴近你，安全岛中段和北段立着【信号继电柱】——拍一下耗 8 点电，频闪能把它直接逼退。"
        };
    }

    private float TypingDuration()
    {
        string s = CurrentPageText;
        return Mathf.Max(0.45f, s.Length / 48f);
    }

    private void PlayChime(float freq, float duration)
    {
        if (sfxSource == null || sfxSource.clip == null) return;
        sfxSource.pitch = Mathf.Clamp(freq / 480f, 0.6f, 1.6f);
        sfxSource.PlayOneShot(sfxSource.clip, 0.45f);
    }

    private void OnGUI()
    {
        if (!talking) return;
        if (bodyStyle == null)
        {
            bodyStyle = CrtTheme.Style(16, CrtTheme.Ink, wrap: true, pixel: false, bold: true);
            subStyle = CrtTheme.Style(12, CrtTheme.Done, wrap: false, pixel: false, bold: true);
            // 底部按键说明要能读：粗体 + 正常墨色（走查 2026-12-20 第 15 条）
            footerStyle = CrtTheme.Style(12, CrtTheme.Ink, wrap: false, pixel: false, bold: true);
        }

        float W = CrtTheme.Px(640f);
        float H = CrtTheme.Px(186f);
        // 底边压在提示条上方：HintToast 固定从屏高 0.74 起（HintToast.cs），原偏移 152 会让两者重叠（走查第 15 条）
        var panel = new Rect((Screen.width - W) * 0.5f, Screen.height * 0.74f - CrtTheme.Px(14f) - H, W, H);

        // 装甲终端对话框：落在提示条之上、准心之下，三者互不遮挡
        var prev = GUI.color;
        CrtChassis.Plate(panel, 10f, 0.94f);
        CrtChassis.Nameplate(new Rect(panel.x, panel.y, panel.width, CrtTheme.Px(28f)),
            "03:15 车头值班员 // PA 广播", "CH-0315 · " + currentStatusTag, CrtTheme.Px(28f), 12f);

        float pad = CrtTheme.Px(20f);
        float x = panel.x + pad;
        float y = panel.y + CrtTheme.Px(36f);
        float w = panel.width - pad * 2f;

        // 副标：当前页码 + 首次收录残档提示（内嵌显示，避免与 HintToast 互相压盖）
        string pageTag = "信号段 " + (pageIndex + 1) + " / " + Mathf.Max(1, PageCount)
            + (firstUnlockThisTalk ? "   ·   已收录残档《03:15 车头值班员》" : "");
        GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)), pageTag, subStyle);
        y += CrtTheme.Px(22f);

        // 打字机逐字显示
        float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / TypingDuration());
        string full = CurrentPageText;
        int shown = Mathf.Clamp(Mathf.RoundToInt(full.Length * t), 0, full.Length);
        GUI.Label(new Rect(x, y, w, CrtTheme.Px(76f)), full.Substring(0, shown), bodyStyle);

        // 底部操作提示
        float fy = panel.yMax - CrtTheme.Px(30f);
        CrtTheme.Rule(new Rect(x, fy - CrtTheme.Px(6f), w, Mathf.Max(1f, Mathf.Round(CrtTheme.Scale))),
            new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.25f));

        bool typing = t < 1f;
        string hint = typing
            ? "[E] 立即显示全文"
            : (pageIndex + 1 < PageCount ? "[Space] 下一段播报    ·    [E / Esc] 结束对话" : "[Space / E / Esc] 结束对话");
        GUI.Label(new Rect(x, fy, w, CrtTheme.Px(24f)), hint, footerStyle);
        GUI.color = prev;
    }
}
