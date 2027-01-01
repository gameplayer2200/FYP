using UnityEngine;

/// <summary>
/// Metro 站钟（World）：平时死停在 03:15 前一点——这座站的时钟停在“末班车永远不来”的那一刻。
/// 末班进站演出开始时由 <see cref="MetroLastArrival"/> 调 <see cref="BeginCountdown"/>，
/// 指针在指定秒数里走到 03:15，并在那一刻停住。模型来自 Blender（Platform03.blend），
/// 时针 / 分针是两个独立节点，枢轴在钟面中心。
/// </summary>
public class MetroStationClock : MonoBehaviour
{
    [SerializeField] private Transform hourHand;
    [SerializeField] private Transform minuteHand;
    [Tooltip("死停时刻（小时，小数表示分钟）")]
    [SerializeField] private float frozenHours = 3f + 12f / 60f;
    [Tooltip("走到的时刻")]
    [SerializeField] private float finalHours = 3f + 15f / 60f;

    /// <summary>指针此刻指的小时数（测试读它）。</summary>
    public float Hours { get; private set; }
    /// <summary>是否正在走。</summary>
    public bool Ticking { get; private set; }

    private float fromHours;
    private float elapsed;
    private float duration;
    private bool reversing;

    private void OnEnable()
    {
        if (!Ticking) SetTime(frozenHours);
    }

    /// <summary>让指针在 seconds 秒内从死停时刻走到 03:15。</summary>
    public void BeginCountdown(float seconds)
    {
        fromHours = frozenHours;
        // A previous anomaly may have left only one clock at 03:15.
        // Set both hands before the first frame of the arrival.
        SetTime(fromHours);
        elapsed = 0f;
        duration = Mathf.Max(0.1f, seconds);
        reversing = false;
        Ticking = true;
    }

    /// <summary>异常报时：让指针倒转抽动 seconds 秒，随后停在 03:15。</summary>
    public void BeginReverseSpin(float seconds)
    {
        fromHours = finalHours;
        elapsed = 0f;
        duration = Mathf.Max(0.2f, seconds);
        reversing = true;
        Ticking = true;
    }

    /// <summary>停止走针并回到默认死停时刻（报时中断 / 离站清理用）。</summary>
    public void StopHands()
    {
        Ticking = false;
        reversing = false;
        SetTime(frozenHours);
    }

    /// <summary>测试 / 调试：直接把指针拨到某个时刻。</summary>
    public void SetTime(float hours)
    {
        Hours = Mathf.Repeat(hours, 12f);
        ApplyHands();
    }

    private void Update()
    {
        if (!Ticking || GamePause.Paused) return;
        elapsed += Time.deltaTime;
        float k = Mathf.Clamp01(elapsed / duration);
        if (reversing)
        {
            float jitter = Mathf.Sin(elapsed * 28f) * 0.03f;
            SetTime(Mathf.Lerp(fromHours, frozenHours, k) + jitter);
        }
        else
        {
            SetTime(Mathf.Lerp(fromHours, finalHours, k));
        }
        if (k >= 1f)
        {
            Ticking = false;
            reversing = false;
            // 倒转从 finalHours 出发，起始值不会大于它。结束时清掉末帧抖动。
            SetTime(finalHours);
        }
    }

    private void ApplyHands()
    {
        float minutes = Hours * 60f;
        // 两台钟的正面都朝本地 +Z。玩家看到的右方是本地 -X，十二点往三点转要用正角。
        if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, Hours * 30f);
        if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, (minutes % 60f) * 6f);
    }
}
