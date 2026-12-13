using System.Collections;
using UnityEngine;

/// <summary>
/// Metro 复明后的「末班车撤离冲刺高潮」（World）：
/// 玩家恢复供电、进入尾节车厢并拾取「末班车的行车记录」（Specimen_软盘2）后，
/// 全站供电过载警报拉响：若剩余撤离窗口大于 150 秒则压缩至 150 秒，
/// 隧道灯组按序追闪并触发剧烈震动，将返程打造为紧张的撤离冲刺段。
/// </summary>
public class MetroLastTrainRush : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private ExtractionTimer extractionTimer;
    [Tooltip("尾节车厢内的关键异常物（拾取后会 Destroy，据此无侵入感知拾取）")]
    [SerializeField] private GameObject carriageSpecimen;
    [SerializeField] private AudioSource alarmSource;
    [SerializeField] private AudioClip alarmClip;

    [Header("冲刺参数")]
    [SerializeField] private float rushMaxWindowSeconds = 150f;
    [SerializeField] private float wavePulseDuration = 5.5f;

    private bool specimenExisted;
    private bool triggered;

    /// <summary>是否已进入末班撤离冲刺段（暗影存在等可据此在返程苏醒）。</summary>
    public bool IsRushing { get { return triggered && blackout != null && blackout.PlayerInZone; } }

    private void Start()
    {
        specimenExisted = carriageSpecimen != null;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
        if (alarmSource != null) alarmSource.Stop();
    }

    private void Update()
    {
        if (triggered) return;
        if (!specimenExisted) return;
        if (blackout == null || !blackout.IsRestored || !blackout.PlayerInZone) return;

        // 车厢异常物已被玩家拾取（Destroy）
        if (carriageSpecimen == null) TriggerNow();
    }

    /// <summary>触发末班车撤离冲刺（亦供测试驱动直接调用）。</summary>
    public void TriggerNow()
    {
        if (triggered) return;
        triggered = true;

        if (extractionTimer != null) extractionTimer.CompressWindow(rushMaxWindowSeconds);
        TensionMeter.Add(0.25f);
        CameraShake.Impulse(0.085f, 1.2f, 20f);
        HintToast.Show("车站供电过载！归途门将在 2 分 30 秒后强制闭合——立刻撤离！", 5f);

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
