using UnityEngine;

/// <summary>
/// 浸水惩罚：玩家脚底泡在水面之下时
///   ① 电量持续流失（扣到 <see cref="drainFloor"/> 就停，不再往下扣）；
///   ② 移动速度下降（按水深从 1 线性压到 <see cref="deepSpeedFactor"/>）；
///   ③ 周期性提示「水里带电」、并慢慢加张力。
///
/// 为什么用 <c>BatterySystem.Instance.Drain(amount)</c> 自己累加，而不是 SetAmbientDrain：
/// ambientDrain 那条通道被 MetroBlackout 每帧刷成 0（不在 Metro 区域就 SetDrain(0f)），
/// 水淹区里写进去会被立刻覆盖掉。直接 Drain 还能自己控制「每 0.25 秒结算一次」，
/// 避免每帧都触发一次 OnBatteryChanged。
///
/// 减速怎么做到不改共用脚本：PlayerMovement 的速度字段（walkSpeed / runSpeed / crouchSpeed /
/// rollSpeed）是 private [SerializeField]，这里用反射按倍率写回，脱离水面 / 关闭时还原。
/// 与 FloodedDoorLock 反射写 AnywhereDoor.locked 是同一套做法（新代码只留在 FloodedLoop 目录）。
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

    [Tooltip("电量降到这个值后，浸水不再继续扣电")]
    [SerializeField] private float drainFloor = 20f;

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

    [Header("浸水减速")]
    [Tooltip("泡到最深（水深 ≥ maxDepth）时的移动速度倍率（1 = 不减速，0.5 = 半速）")]
    [SerializeField] private float deepSpeedFactor = 0.5f;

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

    // 浸水减速（反射改 PlayerMovement 的私有速度字段）
    private PlayerMovement speedTarget;
    private bool speedCaptured;
    private float speedApplied = 1f;
    private float origWalk, origRun, origCrouch, origRoll;
    private System.Reflection.FieldInfo fWalk, fRun, fCrouch, fRoll;

    private void OnDisable()
    {
        ResetSpeed();
        pendingDamage = 0f;
        applyTimer = 0f;
    }

    private void Update()
    {
        if (water == null) water = FloodedWaterLevel.Instance;
        if (water == null || !water.PlayerHere)
        {
            ResetSpeed();
            return;
        }

        Transform player = PlayerRef.Root;
        if (player == null)
        {
            ResetSpeed();
            return;
        }

        // 「二楼 = 陆地」：上层楼板上 EffectiveDepthAt 返回 0 → 下面所有浸水惩罚全部不生效
        float depth = water.EffectiveDepthAt(player.position);
        if (depth < minDepth)
        {
            pendingDamage = 0f;
            applyTimer = 0f;
            SetSpeedFactor(1f);
            return;
        }

        float t = Mathf.InverseLerp(minDepth, Mathf.Max(minDepth + 0.05f, maxDepth), depth);
        float clampedT = Mathf.Clamp01(t);
        // 浸水减速：脚踝处几乎不减速，没到腰 / 齐胸按水深压到 deepSpeedFactor
        SetSpeedFactor(Mathf.Lerp(1f, Mathf.Clamp(deepSpeedFactor, 0.05f, 1f), clampedT));

        BatterySystem battery = BatterySystem.Instance;
        if (battery == null || battery.IsDead)
        {
            pendingDamage = 0f;
            applyTimer = 0f;
            return;
        }

        float scale = Mathf.Lerp(minScale, 1f, t);
        // 深水惩罚：超过 maxDepth 后按 deepRamp 过渡到 deepMultiplier（水位涨高淹掉一层时，泡在里面应该撑不了几秒）
        if (depth > maxDepth && deepMultiplier > 1f)
        {
            float deepT = Mathf.Clamp01((depth - maxDepth) / Mathf.Max(0.01f, deepRamp));
            scale *= Mathf.Lerp(1f, deepMultiplier, deepT);
        }
        float dt = Time.deltaTime;

        // 掉电到 drainFloor 就停：只扣「还能扣到下限以上」的那部分
        if (battery.Battery > drainFloor)
        {
            pendingDamage += drainPerSecond * scale * dt;
            applyTimer += dt;
            if (applyTimer >= applyInterval)
            {
                float room = Mathf.Max(0f, battery.Battery - drainFloor);
                float amount = Mathf.Min(pendingDamage, room);
                if (amount > 0f) battery.Drain(amount);
                pendingDamage = 0f;
                applyTimer = 0f;
            }
        }
        else
        {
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

    /// <summary>按倍率改玩家移动速度（1 = 原速）。玩家对象换了会重新取原始速度。</summary>
    private void SetSpeedFactor(float factor)
    {
        Transform player = PlayerRef.Root;
        if (player == null) return;
        PlayerMovement pm = player.GetComponent<PlayerMovement>();
        if (pm == null) return;
        if (!speedCaptured || speedTarget != pm)
        {
            CaptureSpeed(pm);
            if (!speedCaptured) return;
        }
        if (Mathf.Abs(factor - speedApplied) < 0.002f) return;
        speedApplied = factor;
        ApplySpeed(pm, factor);
    }

    private void CaptureSpeed(PlayerMovement pm)
    {
        var flags = System.Reflection.BindingFlags.Instance
                  | System.Reflection.BindingFlags.NonPublic
                  | System.Reflection.BindingFlags.Public;
        if (fWalk == null) fWalk = typeof(PlayerMovement).GetField("walkSpeed", flags);
        if (fRun == null) fRun = typeof(PlayerMovement).GetField("runSpeed", flags);
        if (fCrouch == null) fCrouch = typeof(PlayerMovement).GetField("crouchSpeed", flags);
        if (fRoll == null) fRoll = typeof(PlayerMovement).GetField("rollSpeed", flags);
        if (fWalk == null || fRun == null)
        {
            Debug.LogWarning("[FloodedWaterDamage] 找不到 PlayerMovement 的速度字段，浸水减速不生效");
            speedCaptured = false;
            return;
        }
        speedTarget = pm;
        origWalk = fWalk != null ? (float)fWalk.GetValue(pm) : 0f;
        origRun = fRun != null ? (float)fRun.GetValue(pm) : 0f;
        origCrouch = fCrouch != null ? (float)fCrouch.GetValue(pm) : 0f;
        origRoll = fRoll != null ? (float)fRoll.GetValue(pm) : 0f;
        speedApplied = 1f;
        speedCaptured = true;
    }

    private void ApplySpeed(PlayerMovement pm, float factor)
    {
        if (pm == null) return;
        if (fWalk != null) fWalk.SetValue(pm, origWalk * factor);
        if (fRun != null) fRun.SetValue(pm, origRun * factor);
        if (fCrouch != null) fCrouch.SetValue(pm, origCrouch * factor);
        if (fRoll != null) fRoll.SetValue(pm, origRoll * factor);
    }

    /// <summary>把移动速度还原成原值。</summary>
    private void ResetSpeed()
    {
        if (!speedCaptured)
        {
            speedApplied = 1f;
            return;
        }
        if (speedTarget != null)
        {
            speedApplied = 1f;
            ApplySpeed(speedTarget, 1f);
        }
        speedCaptured = false;
        speedTarget = null;
        speedApplied = 1f;
    }
}
