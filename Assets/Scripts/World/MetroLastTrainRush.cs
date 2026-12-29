using System.Collections;
using UnityEngine;

/// <summary>
/// Metro 复明后的「末班车撤离冲刺高潮」（World）：
/// 玩家恢复供电、进入尾节车厢并拾取「末班车的行车记录」（Specimen_软盘2）后，
/// 全站供电过载警报拉响：若剩余撤离窗口大于 150 秒则压缩至 150 秒，
/// 隧道灯组按序追闪并触发剧烈震动，将返程打造为紧张的撤离冲刺段。
/// 「每次进站一次」（2026-12-22 重访重武装）：进站时 MetroBlackout.OnVisitBegin 复位本次标记——
/// 异常物还在原位的重访可再次拾取触发；已被带走的重访不再触发，IsRushing 不再粘真。
/// </summary>
public class MetroLastTrainRush : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private ExtractionTimer extractionTimer;
    [Tooltip("尾节车厢内的关键异常物。拾取后 SpecimenPickup 只把它 SetActive(false)（不销毁，丢出时放回世界），所以判「已拾取」看 activeSelf 而不是 null")]
    [SerializeField] private GameObject carriageSpecimen;
    [SerializeField] private AudioSource alarmSource;
    [SerializeField] private AudioClip alarmClip;

    [Header("冲刺参数")]
    [SerializeField] private float rushMaxWindowSeconds = 150f;
    [SerializeField] private float wavePulseDuration = 5.5f;

    /// <summary>本次进站是否已触发冲刺（进站时复位）。</summary>
    public bool Triggered { get { return triggered; } }

    /// <summary>冲刺触发的时刻（Time.time）；本次进站未触发时为负无穷。MetroLastArrival 的拾物宽限读它。</summary>
    public float TriggeredAt { get; private set; } = float.NegativeInfinity;

    /// <summary>进站时异常物在原位：只有这时「异常物不见了」才算本次进站刚被拾取。</summary>
    private bool pickupArmed;
    private bool triggered;

    /// <summary>是否已进入末班撤离冲刺段（暗影存在等可据此在返程苏醒）。</summary>
    public bool IsRushing { get { return triggered && blackout != null && blackout.PlayerInZone; } }

    private void Start()
    {
        pickupArmed = SpecimenInPlace();
    }

    private void OnEnable()
    {
        MetroBlackout.OnVisitBegin += HandleVisitBegin;
    }

    private void OnDisable()
    {
        MetroBlackout.OnVisitBegin -= HandleVisitBegin;
        StopPresentation();
    }

    /// <summary>重访重武装：每次进站一次。异常物已被带走的重访不再触发，IsRushing 不再粘真。</summary>
    private void HandleVisitBegin()
    {
        triggered = false;
        TriggeredAt = float.NegativeInfinity;
        pickupArmed = SpecimenInPlace();
        StopPresentation();   // 上次进站残留的追闪 / 警报不跨进站
    }

    private bool SpecimenInPlace()
    {
        return carriageSpecimen != null && carriageSpecimen.activeSelf;
    }

    /// <summary>停掉冲刺演出残留（追闪协程 / 灯组覆写 / 警报声）。</summary>
    internal void StopPresentation()
    {
        StopAllCoroutines();
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
        if (alarmSource != null) alarmSource.Stop();
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (triggered || !pickupArmed) return;
        if (blackout == null || !blackout.IsRestored || !blackout.PlayerInZone) return;

        // 车厢异常物已被玩家拾取。SpecimenPickup 自 2026-12-16 起只 gameObject.SetActive(false) 不 Destroy
        //（隐藏并记进物品栏，丢出时放回世界）：Unity 的假 null 只对已销毁对象成立，被拾走的对象 != null，
        // 旧判定 == null 在真实游玩里永远等不到（P0-0 末班冲刺断链）。看 activeSelf 而非 activeInHierarchy：
        // 只认它自己的开关，父级暂时未激活不会被误判成「已拾取」。World 只读 GameObject 状态，不碰 Content。
        if (carriageSpecimen == null || !carriageSpecimen.activeSelf) TriggerNow();
    }

    /// <summary>触发末班车撤离冲刺（亦供测试驱动直接调用）。</summary>
    public void TriggerNow()
    {
        if (triggered) return;
        triggered = true;
        TriggeredAt = Time.time;
        MetroPacing.BeginEvacuation();

        if (extractionTimer != null) extractionTimer.CompressWindow(rushMaxWindowSeconds);
        TensionMeter.Add(0.25f);
        if (MetroPacing.Arriving) return;   // 进站期间保留轨排警告，不再叠加警报和追闪
        CameraShake.Impulse(0.085f, 1.2f, 20f);
        int remaining = Mathf.CeilToInt(ExtractionClock.Armed ? ExtractionClock.Remaining : rushMaxWindowSeconds);
        HintToast.Show($"车站供电过载！归途门将在 {remaining / 60:00}:{remaining % 60:00} 后闭合，立刻撤离！", 5f);

        if (alarmSource != null && alarmClip != null) alarmSource.PlayOneShot(alarmClip, 0.9f);
        StartCoroutine(ChaseWaveRoutine());
    }

    private IEnumerator ChaseWaveRoutine()
    {
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl == null || ctrl.GroupCount <= 0) yield break;

        float elapsed = 0f;
        int n = ctrl.GroupCount;
        int cursor = 0;

        // 沿灯组序号制造波浪式骤暗脉冲，结束后完全释放覆写恢复全亮，保证返程可视性
        while (elapsed < wavePulseDuration)
        {
            for (int i = 0; i < n; i++)
                ctrl.SetOverride(this, MetroLightController.PriorityHighScare, i, i != cursor);

            cursor = (cursor + 1) % n;
            yield return new WaitForSeconds(0.22f);
            elapsed += 0.22f;
        }

        ctrl.ClearOverrides(this);
    }
}
