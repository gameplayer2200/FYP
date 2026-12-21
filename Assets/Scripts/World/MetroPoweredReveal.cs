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
        if (on) EnsureEmissionKeywords();
    }

    /// <summary>
    /// 复明显形用的自制自发光材质（轨排带电指示灯的 MC_RailLive 等）在编辑器里一存盘就可能被剥掉 _EMISSION
    ///（AGENTS.md §7 #21）——点亮时兜底开一次，别让指示灯变成黑板。只动关键字，不改颜色。
    /// 只碰 MC_ 开头的材质：复明显形里还有 glb 模型（绝缘子等）带着 glTFast 导入的 MetroWire_*，
    /// 那是和归途门共用的共享材质，开了关键字门就会自发光（2026-12-20 review 发现的回归）。
    /// </summary>
    private void EnsureEmissionKeywords()
    {
        foreach (var t in targets)
        {
            if (t == null) continue;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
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
}
