using System.Collections;
using UnityEngine;

/// <summary>
/// 电磁风暴（Metro 专属异常）：停电进行中随机触发——灯组乱闪、HUD 乱码抖动。
/// 风暴中不信任仪器，只能靠肉眼与记忆。结束时恢复风暴前的灯态，不打断渐熄进度。
/// </summary>
public class EmfStormAnomaly : MonoBehaviour
{
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private LightGroup[] groups;
    [Tooltip("电流干扰声（可选，无则纯视觉）")]
    [SerializeField] private AudioSource sfx;
    [Tooltip("首次风暴距停电开始的最短秒数")]
    [SerializeField] private float firstDelay = 45f;
    [SerializeField] private float minInterval = 120f;
    [SerializeField] private float maxInterval = 240f;
    [SerializeField] private float duration = 10f;
    [SerializeField] private string stormHint = "EMF 风暴——仪器全在乱跳！";
    [SerializeField] private string calmHint = "风暴过去了……";

    private float nextIn = -1f;
    internal float NextIn => nextIn < 0f ? firstDelay : nextIn;
    internal bool Running => storming;
    private bool storming;

    private void OnDisable() => StopEvent();

    internal void StopEvent()
    {
        // 场景卸载 / 组件禁用兜底清理：绝不把乱码和灯组覆写留在脏状态
        StopAllCoroutines();
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null)
        {
            ctrl.ClearOverrides(this);
            ctrl.SetEmfStorm(this, false);
            ctrl.ReleaseEventLock(this);
        }
        else if (storming)
        {
            EmfStorm.Set(false);
        }
        if (sfx != null) sfx.Stop();
        storming = false;
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (storming)
        {
            if (blackout == null || !blackout.PlayerInZone || blackout.IsRestored || MetroPacing.Interrupt)
            {
                StopEvent();
                MetroPacing.Recover();
            }
            return;
        }
        if (blackout == null || !blackout.PlayerInZone) return;
        if (blackout.IsRestored || blackout.KilledGroups <= 0) return; // 只在停电进行中出现

        if (nextIn < 0f) nextIn = firstDelay + Random.Range(0f, 60f); // 首次排程
        nextIn = Mathf.Max(0f, nextIn - Time.deltaTime);
        if (nextIn <= 0f && MetroPacing.Ready(this, "仪器底噪在升高。电磁风暴将至，暂缓测线。"))
        {
            nextIn = Random.Range(minInterval, maxInterval);
            var ctrl = blackout.LightController;
            if (ctrl != null && !ctrl.TryAcquireEventLock(this))
            {
                nextIn = 18f; // 另一场大异常正在跑，延后重试
                return;
            }
            StartCoroutine(StormRoutine());
        }
    }

    private IEnumerator StormRoutine()
    {
        storming = true;
        var ctrl = blackout != null ? blackout.LightController : null;
        int count = ctrl != null ? ctrl.GroupCount : (groups != null ? groups.Length : 0);

        if (ctrl != null) ctrl.SetEmfStorm(this, true);
        else EmfStorm.Set(true);
        TensionMeter.Add(0.08f);
        HintToast.Show(stormHint);
        if (sfx != null) sfx.Play();

        float t = 0f;
        while (t < duration)
        {
            // 全站复明瞬间立刻终止风暴，不与复明打架
            if (blackout != null && blackout.IsRestored) break;
            for (int i = 0; i < count; i++)
            {
                if (Random.value >= 0.35f) continue;
                bool lit = Random.value < 0.5f;
                if (ctrl != null) ctrl.SetOverride(this, MetroLightController.PriorityAnomaly, i, lit);
                else if (groups != null && groups[i] != null) groups[i].SetOn(lit, false);
            }
            yield return new WaitForSeconds(0.12f);
            t += 0.12f;
        }

        if (ctrl != null)
        {
            ctrl.ClearOverrides(this);
            ctrl.SetEmfStorm(this, false);
            ctrl.ReleaseEventLock(this);
        }
        else
        {
            EmfStorm.Set(false);
        }
        if (sfx != null) sfx.Stop();
        if (blackout == null || !blackout.IsRestored) HintToast.Show(calmHint);
        MetroPacing.Recover();
        storming = false;
    }
}
