using System.Collections;
using UnityEngine;

/// <summary>
/// 挂钟倒走（工厂夜班异常）：夜班显形期偶发——挂钟指针倒转、挂钟发出倒放般的低鸣，
/// 这段时间怀表拨不动（FactoryShift.ClockReversing）。等钟停下再换班。
/// 只在夜班显形期活动（锁夜/解谜完成后平息，与 GhostProduction / PatrolBeam 同一门槛）。
/// </summary>
public class ReverseClockAnomaly : MonoBehaviour
{
    [Tooltip("夜班控制器；留空则在 Awake 自动找 World == Night 的 FactoryShiftController")]
    [SerializeField] private FactoryShiftController controller;
    [SerializeField] private float firstDelay = 40f;
    [SerializeField] private float minInterval = 110f;
    [SerializeField] private float maxInterval = 180f;
    [Tooltip("挂钟倒走持续秒数（= 怀表失灵时长）")]
    [SerializeField] private float duration = 6f;
    [SerializeField] private string startHint = "挂钟在倒着走——这阵子怀表拨不动";
    [SerializeField] private string endHint = "钟摆回来了——怀表恢复";

    private float nextIn;
    private bool running;

    private void Awake()
    {
        if (controller != null) return;
        foreach (var c in FindObjectsOfType<FactoryShiftController>(true))
            if (c.World == FactoryShift.Phase.Night) { controller = c; break; }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (running)
        {
            FactoryShift.EndClockReverse();
            running = false;
        }
    }

    private void Update()
    {
        if (running) return;
        if (controller == null || !controller.PlayerInZone) return;
        if (!FactoryShift.AnomaliesActive) return;

        if (nextIn <= 0f) nextIn = firstDelay;
        nextIn -= Time.deltaTime;
        if (nextIn <= 0f)
        {
            nextIn = Random.Range(minInterval, maxInterval);
            StartCoroutine(RunRoutine());
        }
    }

    private IEnumerator RunRoutine()
    {
        running = true;
        HintToast.Show(startHint, 3.5f);
        FactoryShift.JamFlip(duration);
        TensionMeter.Add(0.08f);

        float t = 0f;
        while (t < duration)
        {
            CameraShake.Impulse(0.012f, 0.3f, 12f);
            yield return new WaitForSeconds(1.1f);
            t += 1.1f;
        }

        FactoryShift.EndClockReverse();
        HintToast.Show(endHint, 2.5f);
        running = false;
    }
}
