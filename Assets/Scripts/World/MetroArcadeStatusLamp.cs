using UnityEngine;

/// <summary>
/// Metro 街机机柜的状态灯（World）：机柜面板上那根青色灯条本身就是状态灯——
/// 停电 = 暗红（待机：机器在，没电），复电 = 材质原本的冷青（可玩）。
/// 走查 2026-12-20 第 19 条：复电前只有走近按 E 才知道没电；而灯条原来常亮冷青，和"没电"自相矛盾。
/// 只改这一台渲染器的 _EmissionColor（属性块），不动共享材质 MC_LampCyan、不加真灯（灯预算）。
/// 由编辑器工具 MetroSceneDev（Review20261220）幂等挂到灯条节点上。
/// </summary>
[DisallowMultipleComponent]
public class MetroArcadeStatusLamp : MonoBehaviour
{
    [Tooltip("暗红待机色的强度倍率")]
    [SerializeField] private float standbyBoost = 1f;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly Color StandbyColor = new Color(0.45f, 0.05f, 0.03f);

    private MaterialPropertyBlock block;

    private void OnEnable()
    {
        MetroBlackout.OnPowerRestored += HandleRestored;
        Apply();
    }

    private void OnDisable()
    {
        MetroBlackout.OnPowerRestored -= HandleRestored;
    }

    private void HandleRestored() { Apply(); }

    private void Apply()
    {
        var r = GetComponent<Renderer>();
        if (r == null) return;
        if (MetroBlackout.PowerRestored)
        {
            // 复电：撤掉属性块，让材质自己的冷青自发光透出来（与原版一模一样）
            r.SetPropertyBlock(null);
            return;
        }
        if (block == null) block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor(EmissionColor, StandbyColor * standbyBoost);
        r.SetPropertyBlock(block);
    }
}
