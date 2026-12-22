using System.Collections;
using UnityEngine;

/// <summary>
/// 配电箱：Metro 复明谜题的中枢。
/// 流程：先合上上层检修大厅的副闸（MetroSubBreaker，可选）→ 持万用表按 F 测三根线
/// （每局随机 1 根带电，测后指示灯亮起并接入电闸）→ E 合闸：
/// 接对线全站复明；接错线触发电弧反冲（扣电 + 震动 + 涨张力 + 闸弹回，可重试）。
/// </summary>
public class PowerCabinet : MonoBehaviour
{
    [SerializeField] private PowerWire[] wires;
    [SerializeField] private BreakerSwitch breaker;
    [SerializeField] private MetroBlackout blackout;
    [Tooltip("上游副闸（位于上层大厅 L2；留空则无上游门槛，向后兼容）")]
    [SerializeField] private MetroSubBreaker subBreaker;
    [Tooltip("每局随机带电线；关闭则用 fixedLiveWireIndex")]
    [SerializeField] private bool randomizeLiveWire = true;
    [SerializeField] private int fixedLiveWireIndex;

    [Header("误接惩罚与音效")]
    [Tooltip("接错线合闸时的电弧扣电量")]
    [SerializeField] private float wrongWireBatteryPenalty = 10f;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip arcShockClip;
    [SerializeField] private AudioClip restoreClip;

    private int liveIndex;
    private int selectedIndex = -1;

    public bool HasSelection { get { return selectedIndex >= 0; } }
    public bool HasUpstreamPower { get { return subBreaker == null || subBreaker.IsClosed; } }

    private void OnDisable()
    {
        StopAllCoroutines();
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl != null) ctrl.ClearOverrides(this);
    }

    private void Start()
    {
        int count = wires == null ? 0 : wires.Length;
        liveIndex = randomizeLiveWire
            ? Random.Range(0, count)
            : Mathf.Clamp(fixedLiveWireIndex, 0, count - 1);
        EnsureWireEmissionKeywords();
    }

    /// <summary>
    /// 三色线缆的同色自发光（走查 2026-12-20 第 11 条）：MC_CableRed/Yellow/Blue 的 _EMISSION 关键字在编辑器里
    /// 存盘后可能被剥掉（AGENTS.md §7 #21）——开局兜底开一次，不然线在手电下又分不出颜色。只动关键字，不改颜色。
    /// 只碰本项目自制的 MC_ 材质：宿主圆柱上还挂着 glTFast 导入的 MetroWire_*，那是和归途门共用的共享材质，
    /// 给它开关键字等于让门在黑暗里自发光（2026-12-20 review 发现的回归）。
    /// </summary>
    private void EnsureWireEmissionKeywords()
    {
        if (wires == null) return;
        foreach (var w in wires)
        {
            if (w == null) continue;
            foreach (var r in w.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !m.HasProperty("_EmissionColor")) continue;
                    if (!m.name.StartsWith("MC_", System.StringComparison.Ordinal)) continue;
                    if (m.GetColor("_EmissionColor").maxColorComponent > 0f
                        && System.Array.IndexOf(m.shaderKeywords, "_EMISSION") < 0)
                        m.EnableKeyword("_EMISSION");
                }
            }
        }
    }

    public bool IsLive(int wireIndex)
    {
        return wireIndex == liveIndex;
    }

    /// <summary>PowerWire 调用：把该线接入电闸（测线与接线一次完成）。</summary>
    public string Select(int wireIndex)
    {
        selectedIndex = wireIndex;
        return "已把 " + wires[wireIndex].DisplayName + " 接入电闸";
    }

    /// <summary>BreakerSwitch 调用：合闸验证。</summary>
    public void TryCloseBreaker()
    {
        if (!HasUpstreamPower)
        {
            HintToast.Show("主配电柜无上游电流——先去上层检修大厅合上副闸", 3.5f);
            return;
        }
        if (!HasSelection)
        {
            HintToast.Show("电闸推不上去——滚轮选到万用表，按 F 把一根线接进来");
            return;
        }
        if (selectedIndex == liveIndex)
        {
            if (breaker != null) breaker.SetClosed(true);
            if (blackout != null) blackout.RestoreAll();
            if (sfxSource != null && restoreClip != null) sfxSource.PlayOneShot(restoreClip, 0.9f);
            CameraShake.Impulse(0.045f, 0.4f, 16f);
            HintToast.Show("电闸合上，电流涌过全站");
        }
        else
        {
            if (breaker != null) breaker.Spark();
            if (sfxSource != null && arcShockClip != null) sfxSource.PlayOneShot(arcShockClip, 0.95f);
            if (wrongWireBatteryPenalty > 0f && BatterySystem.Instance != null)
                BatterySystem.Instance.Drain(wrongWireBatteryPenalty);
            CameraShake.Impulse(0.085f, 0.45f, 24f);
            TensionMeter.Add(0.14f);
            NoiseBus.Emit(transform.position, 0.9f);
            StartCoroutine(ArcFlickerRoutine());
            HintToast.Show("电弧反冲！接的是死线（电量 -" + Mathf.RoundToInt(wrongWireBatteryPenalty)
                + "），请用万用表按 F 确认带电线路", 3.6f);
        }
    }

    private IEnumerator ArcFlickerRoutine()
    {
        var ctrl = blackout != null ? blackout.LightController : null;
        if (ctrl == null) yield break;
        int idx = ctrl.FindNearestGroupIndex(transform.position);
        if (idx < 0) yield break;
        for (int i = 0; i < 3; i++)
        {
            ctrl.SetOverride(this, MetroLightController.PriorityHighScare, idx, i % 2 == 0);
            yield return new WaitForSeconds(0.1f);
        }
        ctrl.ClearOverrides(this);
    }
}
