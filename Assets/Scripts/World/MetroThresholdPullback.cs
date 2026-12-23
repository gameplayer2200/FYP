using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 门阈回拉（P0-1，World）：撤离窗口归零 = 撤离失败的收口，替代「锁门后只能踩轨自残」的软锁。
///
/// 链路：ExtractionClock.OnLocked（Core；与 ExtractionTimer.HandleLocked 同一事件——本脚本不改
/// ExtractionTimer / ExtractionClock / BatterySystem / DoorBeaconLight）→ 玩家在 Metro 时 durationSeconds 秒：
///   ① 归途门信标 DoorBeaconLight（现有 Point 灯，全仓没有第二个写者）颜色从暖橙 lerp 到锈红，
///      明暗闪烁间隔从 0.6 s 渐快到 0.08 s；
///   ② 一行 HintToast「门阈回拉——撤离失败」——比 lockHint 晚 hintDelaySeconds（HintToast 单槽，错峰 ≥1 s）；
///   ③ 结束调 BatterySystem.Drain(当前电量)：公开入口（私有方法 Die 从 World 调不到）→ 现有瘫倒管线
///      （掉落全部随身物在倒地处、回实验室重启、委托作废——canon:32 合规，不另起失败态）。
///
/// 计时全部走 scaled time（WaitForSeconds / Time.time）：GamePause.Set 把 timeScale 归零时回拉随之冻结（AGENTS §7 #15）。
/// 0 新几何 / 0 新灯 / 0 HUD 面板 / 0 共享材质：只改现有信标的 color / intensity，结束或组件下线时还原。
/// </summary>
[DisallowMultipleComponent]
public class MetroThresholdPullback : MonoBehaviour
{
    [Header("引用（留空 = 运行时在本组件所在场景里找）")]
    [Tooltip("渐熄中枢：它的 PlayerInZone 作为「玩家在 Metro」的第二判据")]
    [SerializeField] private MetroBlackout blackout;
    [Tooltip("归途门信标 DoorBeaconLight 的 Point 灯（现役暖橙 1/0.85/0.6，强度 1.3，范围 13）")]
    [SerializeField] private Light beacon;
    [SerializeField] private string beaconName = "DoorBeaconLight";

    [Header("世界判定")]
    [Tooltip("本组件所属世界名（留空 = 当前场景名）。ExtractionClock 是全局唯一的钟（工厂也武装），别家的钟归零不回拉")]
    [SerializeField] private string worldName = "";

    [Header("回拉演出")]
    [SerializeField] private float durationSeconds = 8f;
    [Tooltip("相邻两次明暗切换的间隔：回拉开始时（秒）")]
    [SerializeField] private float blinkIntervalStart = 0.6f;
    [Tooltip("相邻两次明暗切换的间隔：回拉结束时（秒，渐快）")]
    [SerializeField] private float blinkIntervalEnd = 0.08f;
    [Tooltip("暗相亮度 = 原亮度 × 该比例（留一点余烬，别让锈红整个消失）")]
    [SerializeField] private float blinkOffFraction = 0.1f;
    [Tooltip("锈红（与 CrtTheme.Danger 同族）")]
    [SerializeField] private Color rustColor = new Color(0.55f, 0.18f, 0.08f);

    [Header("文案")]
    [Tooltip("比 ExtractionTimer 的 lockHint 晚多少秒弹（HintToast 单槽，错峰 ≥1 s）")]
    [SerializeField] private float hintDelaySeconds = 1f;
    [SerializeField] private float hintDuration = 4.5f;
    [SerializeField] private string hint = "门阈回拉——撤离失败";

    // —— 运行时状态（验收脚本读）——

    /// <summary>回拉协程正在跑。</summary>
    public bool IsRunning { get; private set; }

    /// <summary>本轮回拉已调 BatterySystem.Drain。</summary>
    public bool Fired { get; private set; }

    /// <summary>Drain 之后立刻读到 BatterySystem.IsDead——证明走进的是现有瘫倒管线。</summary>
    public bool CollapseTriggered { get; private set; }

    /// <summary>Drain 之后的电量（应为 0）；-1 = 本轮还没走到。</summary>
    public float BatteryAfterDrain { get; private set; } = -1f;

    /// <summary>本轮回拉开始的 Time.time；-1 = 从未触发。</summary>
    public float StartedAt { get; private set; } = -1f;

    /// <summary>本轮 HintToast.Show 的 Time.time；-1 = 还没弹。</summary>
    public float HintShownAt { get; private set; } = -1f;

    /// <summary>本轮弹出的提示原文。</summary>
    public string LastHint { get; private set; }

    public Light Beacon { get { return beacon; } }

    /// <summary>回拉开始时信标的颜色 / 强度（结束后还原成它）。</summary>
    public Color WarmColor { get; private set; }
    public float WarmIntensity { get; private set; }

    public float DurationSeconds { get { return durationSeconds; } }
    public float HintDelaySeconds { get { return hintDelaySeconds; } }
    public string HintText { get { return hint; } }

    private Coroutine routine;
    private bool beaconCaptured;

    private string WorldName
    {
        get { return string.IsNullOrEmpty(worldName) ? gameObject.scene.name : worldName; }
    }

    /// <summary>
    /// 玩家是否身处本世界（Metro）。ExtractionClock 是全局唯一的钟（工厂也武装它），别家的钟归零不能回拉 Metro。
    /// 两套既有判据取或：WorldPresence.Current == 本世界名（穿门登记）∪ MetroBlackout.PlayerInZone
    /// （ExtractionTimer.HandleLocked 对同一事件的守卫）。
    /// </summary>
    public bool PlayerInMetro
    {
        get
        {
            if (blackout != null && blackout.PlayerInZone) return true;
            string c = WorldPresence.Current;
            return !string.IsNullOrEmpty(c) && c == WorldName;
        }
    }

    // ------------------------------------------------------------------ 生命周期

    private void OnEnable()
    {
        ResolveReferences();
        ExtractionClock.OnLocked += HandleLocked;
    }

    private void OnDisable()
    {
        ExtractionClock.OnLocked -= HandleLocked;
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
        if (IsRunning)
        {
            // 半途下线（世界卸载 / 组件禁用）：回拉作废，信标还原，不扣电
            IsRunning = false;
            RestoreBeacon();
        }
    }

    /// <summary>撤离窗口归零（与 ExtractionTimer.HandleLocked 同一事件）。只响本世界的钟：玩家不在 Metro 就当没听见。</summary>
    private void HandleLocked()
    {
        if (!PlayerInMetro) return;
        Begin();
    }

    /// <summary>
    /// 起一轮门阈回拉（验收脚本可直驱；事件路径经 HandleLocked）。已在跑则忽略，返回是否真的起了。
    /// 显式调用不再查「玩家在不在 Metro」——那道守卫属于事件路径。
    /// </summary>
    public bool Begin()
    {
        if (IsRunning) return false;
        if (!Application.isPlaying || !isActiveAndEnabled)
        {
            Debug.LogWarning("[MetroThresholdPullback] Begin() 需要 Play 模式且组件处于启用状态（未启用的物体上协程起不来）");
            return false;
        }
        ResolveReferences();
        CaptureBeacon();
        IsRunning = true;
        Fired = false;
        CollapseTriggered = false;
        BatteryAfterDrain = -1f;
        HintShownAt = -1f;
        LastHint = null;
        StartedAt = Time.time;
        routine = StartCoroutine(PullbackRoutine());
        Debug.Log("[MetroThresholdPullback] 门阈回拉开始——信标转锈红、闪烁渐快，" + durationSeconds.ToString("F1")
            + " s 后扣光电量（撤离失败）" + (beacon != null ? " beacon=" + beacon.name : " beacon=无（只扣电）"));
        return true;
    }

    private IEnumerator PullbackRoutine()
    {
        float duration = Mathf.Max(0.01f, durationSeconds);
        bool lit = true;
        bool hintDone = hintDelaySeconds <= 0f || hintDelaySeconds >= duration;
        if (hintDone) ShowHint();
        float t = 0f;
        while (t < duration)
        {
            float k = Mathf.Clamp01(t / duration);
            ApplyBeacon(k, lit);

            // 明暗切换间隔 0.6 s → 0.08 s 渐快（scaled time：GamePause 冻结时整段回拉一起停）
            float step = Mathf.Min(Mathf.Lerp(blinkIntervalStart, blinkIntervalEnd, k), duration - t);
            if (!hintDone)
            {
                // 与 lockHint 错峰：ExtractionTimer 那句「归途门锁死了」先留够 hintDelaySeconds，再被本句覆盖
                step = Mathf.Min(step, Mathf.Max(0f, hintDelaySeconds - t));
            }
            yield return new WaitForSeconds(step);
            t = Time.time - StartedAt;
            lit = !lit;
            if (!hintDone && t >= hintDelaySeconds) hintDone = ShowHint();
        }

        // 收尾：还原信标（下次进站仍是正常的暖橙）→ 扣光电量走瘫倒管线
        RestoreBeacon();
        IsRunning = false;
        routine = null;
        FireDrain();
    }

    private bool ShowHint()
    {
        HintShownAt = Time.time;
        LastHint = hint;
        HintToast.Show(hint, hintDuration);
        return true;
    }

    // ------------------------------------------------------------------ 信标

    private void ApplyBeacon(float k, bool lit)
    {
        if (beacon == null) return;
        float s = k * k * (3f - 2f * k);   // smoothstep：色相先慢、中段快、末段收
        beacon.color = Color.Lerp(WarmColor, rustColor, s);
        beacon.intensity = lit ? WarmIntensity : WarmIntensity * Mathf.Clamp01(blinkOffFraction);
    }

    private void CaptureBeacon()
    {
        beaconCaptured = beacon != null;
        if (!beaconCaptured) return;
        WarmColor = beacon.color;
        WarmIntensity = beacon.intensity;
    }

    private void RestoreBeacon()
    {
        if (!beaconCaptured || beacon == null) return;
        beacon.color = WarmColor;
        beacon.intensity = WarmIntensity;
        beaconCaptured = false;
    }

    // ------------------------------------------------------------------ 扣电

    /// <summary>
    /// 回拉结束：扣光当前电量。走 BatterySystem 的公开入口 Drain（私有方法 Die 从 World 调不到）；它内部归零 → 进入瘫倒 → Restart →
    /// CollapsePenalty，即现有的瘫倒管线（掉落全部随身物在倒地处、回实验室重启、委托作废）——本脚本不另起失败态。
    /// </summary>
    private void FireDrain()
    {
        var bs = BatterySystem.Instance;
        if (bs == null)
        {
            Debug.LogWarning("[MetroThresholdPullback] 回拉结束但找不到 BatterySystem.Instance——无法扣电");
            return;
        }
        float before = bs.Battery;
        if (!bs.IsDead) bs.Drain(bs.Battery);
        Fired = true;
        BatteryAfterDrain = bs.Battery;
        CollapseTriggered = bs.IsDead;
        Debug.Log("[MetroThresholdPullback] 回拉结束——电量 " + before.ToString("F1") + " → " + BatteryAfterDrain.ToString("F1")
            + "，瘫倒管线=" + CollapseTriggered);
    }

    // ------------------------------------------------------------------ 引用

    private void ResolveReferences()
    {
        Scene scene = gameObject.scene;
        if (blackout == null) blackout = FindInScene<MetroBlackout>(scene, null);
        if (beacon == null && !string.IsNullOrEmpty(beaconName)) beacon = FindInScene<Light>(scene, beaconName);
    }

    /// <summary>在本组件所在场景里按类型（可选按名）找一个组件。多世界常驻同时装载时 GameObject.Find 会跨世界乱找，所以限定场景。</summary>
    private static T FindInScene<T>(Scene scene, string name) where T : Component
    {
        if (scene.IsValid() && scene.isLoaded)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentsInChildren<T>(true);
                for (int i = 0; i < found.Length; i++)
                    if (string.IsNullOrEmpty(name) || found[i].gameObject.name == name) return found[i];
            }
            return null;
        }
        if (!string.IsNullOrEmpty(name))
        {
            var go = GameObject.Find(name);
            if (go != null) return go.GetComponent<T>();
        }
        return UnityEngine.Object.FindObjectOfType<T>();
    }
}
