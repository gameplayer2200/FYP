using UnityEngine;

/// <summary>
/// 浸水掉电：玩家脚底泡在立面之下就让电量持续流失，并周期性提示「水里带电」。
///
/// 为什么用 <c>BatterySystem.Instance.Drain(amount)</c> 自己累加，而不是 SetAmbientDrain：
/// ambientDrain 那条通道被 MetroBlackout 每帧刷成 0（不在 Metro 区域就 SetDrain(0f)），
/// 水淹区里写进去会被立刻覆盖掉。直接 Drain 还能自己控制「每 0.25 秒结算一次」，
/// 避免每帧都触发一次 OnBatteryChanged。
///
/// 门控：只有当玩家当前世界 == 水面所在世界（或场景名为空 = 单场景直接 Play）时才结算，
/// 否则链式常驻的 Flooded_Grounds 会在实验室里也判定「脚在水下」（y 差 ~2150 米）。
/// </summary>
public class FloodedWaterDamage : MonoBehaviour
{
    [Header("引用")]
    [Tooltip("水位组件；留空则运行时找 FloodedWaterLevel.Instance")]
    [SerializeField] private FloodedWaterLevel water;

    [Header("掉电")]
    [Tooltip("完全浸没时每秒掉多少电（100 电约 80 秒耗尽）")]
    [SerializeField] private float drainPerSecond = 1.25f;

    [Tooltip("水深达到多少米才判定为浸水（脚踝以上）")]
    [SerializeField] private float minDepth = 0.15f;

    [Tooltip("水面与地面高度差（米）：水深从 minDepth 线性升到 maxDepth 时，掉电从 minScale 升到 1")]
    [SerializeField] private float maxDepth = 1.0f;

    [Tooltip("浅水（刚好没过脚踝）时的掉电倍率")]
    [SerializeField] private float minScale = 0.35f;

    [Tooltip("深水（超过 maxDepth，即几乎整人泡在水里）时的额外掉电倍率——被淹掉的一层应该待不住")]
    [SerializeField] private float deepMultiplier = 8f;

    [Tooltip("从 maxDepth 到「超过多少米算最深」的过渡长度（米）")]
    [SerializeField] private float deepRamp = 2f;

    [Tooltip("每隔多少秒把累计掉电结算给 BatterySystem")]
    [SerializeField] private float applyInterval = 0.25f;

    [Header("反馈")]
    [Tooltip("提示文案；留空则不弹提示")]
    [SerializeField] private string submergedHint = "水下有被泡烂的电线——电路在漏电";

    [Tooltip("提示冷却（秒）")]
    [SerializeField] private float hintInterval = 8f;

    [Tooltip("浸水时每秒加多少张力（0 = 不加）")]
    [SerializeField] private float tensionPerSecond = 0.02f;

    private float pendingDamage;
    private float applyTimer;
    private float nextHintAt;

    private void Update()
    {
        if (water == null) water = FloodedWaterLevel.Instance;
        if (water == null || !water.PlayerHere) return;

        Transform player = PlayerRef.Root;
        if (player == null) return;

        BatterySystem battery = BatterySystem.Instance;
        if (battery == null || battery.IsDead)
        {
            pendingDamage = 0f;
            applyTimer = 0f;
            return;
        }

        float depth = water.DepthAt(player.position);
        if (depth < minDepth)
        {
            pendingDamage = 0f;
            applyTimer = 0f;
            return;
        }

        float t = Mathf.InverseLerp(minDepth, Mathf.Max(minDepth + 0.05f, maxDepth), depth);
        float scale = Mathf.Lerp(minScale, 1f, t);
        // 深水惩罚：超过 maxDepth 后按 deepRamp 过渡到 deepMultiplier（水位涨高淹掉一层时，泡在里面应该撑不了几秒）
        if (depth > maxDepth && deepMultiplier > 1f)
        {
            float deepT = Mathf.Clamp01((depth - maxDepth) / Mathf.Max(0.01f, deepRamp));
            scale *= Mathf.Lerp(1f, deepMultiplier, deepT);
        }
        float dt = Time.deltaTime;

        pendingDamage += drainPerSecond * scale * dt;
        applyTimer += dt;
        if (applyTimer >= applyInterval)
        {
            battery.Drain(pendingDamage);
            pendingDamage = 0f;
            applyTimer = 0f;
        }

        if (tensionPerSecond > 0f)
        {
            TensionMeter.Add(tensionPerSecond * dt);
        }

        if (!string.IsNullOrEmpty(submergedHint) && Time.time >= nextHintAt)
        {
            HintToast.Show(submergedHint);
            nextHintAt = Time.time + Mathf.Max(1.5f, hintInterval);
        }
    }
}
