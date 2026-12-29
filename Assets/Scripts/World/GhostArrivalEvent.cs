using System.Collections;
using UnityEngine;

/// <summary>
/// 幽灵进站（Metro 专属异常）：有列车进站的全部征兆——轨道风压轰鸣渐强、
/// 灯管异常波动、已熄的死灯自己亮起来闪——但车永远不来。
/// 轰鸣最响时一切骤停，死寂两秒，灯态复原。「应该有车」而车不出现，这就是异常。
/// </summary>
public class GhostArrivalEvent : MonoBehaviour
{
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private LightGroup[] groups;
    [Tooltip("风压声源（循环 Audio，音量由本组件渐强渐弱控制）")]
    [SerializeField] private AudioSource roar;
    [Tooltip("首次事件距玩家进站的最短秒数")]
    [SerializeField] private float firstDelay = 60f;
    [SerializeField] private float minInterval = 180f;
    [SerializeField] private float maxInterval = 300f;
    [Tooltip("轰鸣渐强秒数")]
    [SerializeField] private float rampTime = 9f;
    [Tooltip("最强轰鸣持续秒数")]
    [SerializeField] private float holdTime = 5f;
    [Tooltip("骤停后的死寂秒数")]
    [SerializeField] private float silenceTime = 2.2f;
    [SerializeField] private float roarPeakVolume = 0.9f;
    [SerializeField] private string arrivalHint = "轨道在震——有车要进站？";
    [SerializeField] private string endHint = "……没有车。";

    private float nextIn = -1f;
    internal float NextIn => nextIn < 0f ? firstDelay : nextIn;
    internal bool Running => running;
    private bool running;

    /// <summary>峰值（判定）阶段开始——「黄线规则」（MetroTrackHazard）订阅。</summary>
    public event System.Action OnPeakBegin;
    /// <summary>峰值阶段结束（含中途被打断 / 组件下线）。</summary>
    public event System.Action OnPeakEnd;
    private bool peakActive;

    private void OnDisable() => StopEvent();

    internal void StopEvent()
    {
        StopAllCoroutines();
        EndPeak();
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null)
        {
            ctrl.ClearOverrides(this);
            ctrl.ReleaseEventLock(this);
        }
        if (roar != null) roar.Stop();
        running = false;
    }

    private void BeginPeak()
    {
        if (peakActive) return;
        peakActive = true;
        if (OnPeakBegin != null) OnPeakBegin();
    }

    private void EndPeak()
    {
        if (!peakActive) return;
        peakActive = false;
        if (OnPeakEnd != null) OnPeakEnd();
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (running)
        {
            if (blackout == null || !blackout.PlayerInZone || blackout.IsRestored || MetroPacing.Interrupt)
            {
                StopEvent();
                MetroPacing.Recover();
            }
            return;
        }
        if (blackout == null || !blackout.PlayerInZone || blackout.IsRestored) return;

        if (nextIn < 0f) nextIn = firstDelay + Random.Range(0f, 90f);
        nextIn = Mathf.Max(0f, nextIn - Time.deltaTime);
        if (nextIn <= 0f && MetroPacing.Ready(this, "空隧道传来碾轨声。退到黄线内，别踩轨排。"))
        {
            nextIn = Random.Range(minInterval, maxInterval);
            var ctrl = blackout.LightController;
            if (ctrl != null && !ctrl.TryAcquireEventLock(this))
            {
                nextIn = 22f;
                return;
            }
            StartCoroutine(ArrivalRoutine());
        }
    }

    private IEnumerator ArrivalRoutine()
    {
        running = true;
        var ctrl = blackout != null ? blackout.LightController : null;
        int count = ctrl != null ? ctrl.GroupCount : (groups != null ? groups.Length : 0);

        HintToast.Show(arrivalHint);
        if (roar != null)
        {
            roar.volume = 0f;
            roar.Play();
        }

        // 阶段一：征兆渐强——灯管越来越不安分，死灯开始自己亮
        float t = 0f;
        while (t < rampTime)
        {
            if (blackout != null && blackout.IsRestored) break;
            float k = t / rampTime;
            if (roar != null) roar.volume = Mathf.Lerp(0f, roarPeakVolume, k);
            if (k > 0.55f) CameraShake.Impulse(0.015f * k, 0.28f, 14f);
            for (int i = 0; i < count; i++)
            {
                bool lit = Random.value < 0.2f + 0.45f * k;
                if (ctrl != null) ctrl.SetOverride(this, MetroLightController.PriorityAnomaly, i, lit);
                else if (groups != null && groups[i] != null) groups[i].SetOn(lit, false);
            }
            yield return new WaitForSeconds(0.25f);
            t += 0.25f;
        }

        // 阶段二：最响——高频乱闪
        t = 0f;
        BeginPeak();
        while (t < holdTime)
        {
            if (blackout != null && blackout.IsRestored) break;
            CameraShake.Impulse(0.028f, 0.14f, 20f);
            for (int i = 0; i < count; i++)
            {
                bool lit = Random.value < 0.65f;
                if (ctrl != null) ctrl.SetOverride(this, MetroLightController.PriorityAnomaly, i, lit);
                else if (groups != null && groups[i] != null) groups[i].SetOn(lit, false);
            }
            yield return new WaitForSeconds(0.08f);
            t += 0.08f;
        }
        EndPeak();

        // 阶段三：骤停——声音瞬间消失，灯全灭，死寂
        if (roar != null) roar.Stop();
        if (blackout == null || !blackout.IsRestored)
        {
            TensionMeter.Add(0.10f);
            if (ctrl != null) ctrl.SetAllOverride(this, MetroLightController.PriorityAnomaly, false);
            else if (groups != null) for (int i = 0; i < groups.Length; i++) if (groups[i] != null) groups[i].SetOn(false, false);
            yield return new WaitForSeconds(silenceTime);
        }

        // 清除临时覆写，无条件对齐到 MetroBlackout 当前真实供电状态
        if (ctrl != null)
        {
            ctrl.ClearOverrides(this);
            ctrl.ReleaseEventLock(this);
        }
        if (blackout == null || !blackout.IsRestored) HintToast.Show(endHint);
        MetroPacing.Recover();
        running = false;
    }
}
