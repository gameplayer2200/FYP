using UnityEngine;

/// <summary>
/// Metro「复明显形」（World）：复电之后才出现的一批东西——带电指示灯、藏在暗处现在才看得见的补给。
/// 平时整组失活（看不见也拾取不了），<see cref="MetroBlackout.OnPowerRestored"/> 时一次性启用；
/// 世界重载（回实验室再进站）后自然回到失活。只做显隐，不碰拾取逻辑。
/// </summary>
public class MetroPoweredReveal : MonoBehaviour
{
    [Tooltip("复电后才启用的对象（可以是拾取物，也可以是纯装饰）")]
    [SerializeField] private GameObject[] targets;

    /// <summary>是否已经显形（测试读它）。</summary>
    public bool Revealed { get; private set; }

    private void Awake()
    {
        Apply(false);
    }

    private void OnEnable()
    {
        MetroBlackout.OnPowerRestored += HandleRestored;
        if (MetroBlackout.PowerRestored) Apply(true);
    }

    private void OnDisable()
    {
        MetroBlackout.OnPowerRestored -= HandleRestored;
    }

    private void HandleRestored() { Apply(true); }

    /// <summary>测试驱动：直接显形 / 隐去。</summary>
    public void DebugReveal(bool on) { Apply(on); }

    private void Apply(bool on)
    {
        Revealed = on;
        if (targets == null) return;
        foreach (var t in targets) if (t != null && t.activeSelf != on) t.SetActive(on);
    }
}
