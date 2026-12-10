using System.Reflection;
using UnityEngine;

/// <summary>
/// 敌人昼夜相位档案（World）：让同一只敌人在白班/夜班有不同"行动模式"，
/// 使昼夜切换具备战术意义。默认取向：**夜凶日缓**（夜里猎杀、白天迟缓且不开攻击）。
///
/// 为什么不改 EnemyGhoul：那个脚本已经 77KB（远超单文件预算），而这里的差异只是
/// 若干数值的缩放。用反射在相位切换时改它的私有序列化字段（视距/听觉/速度/贴身半径/
/// 发现耗时/是否攻击），并在禁用时还原——零侵入，EnemyGhoul 一行不用动。
/// 同类先例：FloodedDoorLock 也是反射改门脚本的私有字段。
///
/// 相位源是工厂自己的排班钟 <see cref="FactoryShift"/>（工厂昼夜是双层真实换世界）。
/// 本组件只挂在需要差异化的敌人身上；不适用的敌人不挂即可（"部分敌人"）。
/// </summary>
[DisallowMultipleComponent]
public class EnemyPhaseProfile : MonoBehaviour
{
    [Header("夜班——更凶（猎杀）")]
    [SerializeField] private float nightViewMul = 1.35f;
    [SerializeField] private float nightHearMul = 1.30f;
    [SerializeField] private float nightSpeedMul = 1.15f;
    [SerializeField] private float nightProximityMul = 1.20f;
    [Tooltip("发现耗时倍率：<1 = 更快锁定")]
    [SerializeField] private float nightDetectMul = 0.70f;
    [SerializeField] private bool nightAttack = true;

    [Header("白班——更缓（迟缓）")]
    [SerializeField] private float dayViewMul = 0.75f;
    [SerializeField] private float dayHearMul = 0.60f;
    [SerializeField] private float daySpeedMul = 0.60f;
    [SerializeField] private float dayProximityMul = 0.60f;
    [Tooltip("发现耗时倍率：>1 = 更慢锁定")]
    [SerializeField] private float dayDetectMul = 2.00f;
    [SerializeField] private bool dayAttack = false;

    private MonoBehaviour enemy;
    private FieldInfo fView, fHear, fChase, fPatrol, fProx, fDetNear, fDetFar, fAttack;

    private float bView, bHear, bChase, bPatrol, bProx, bDetNear, bDetFar;
    private bool bAttack;
    private bool captured;

    private void Awake()
    {
        // 直接取同程序集里的 EnemyGhoul（World）；取不到就静默停用，不影响敌人本身。
        enemy = GetComponent<EnemyGhoul>();
        if (enemy == null) { enabled = false; return; }

        var t = enemy.GetType();
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
        fView = t.GetField("viewDistance", F);
        fHear = t.GetField("hearRange", F);
        fChase = t.GetField("chaseSpeed", F);
        fPatrol = t.GetField("patrolSpeed", F);
        fProx = t.GetField("proximityRadius", F);
        fDetNear = t.GetField("detectTimeNear", F);
        fDetFar = t.GetField("detectTimeFar", F);
        fAttack = t.GetField("attackEnabled", F);

        CaptureBase();
        FactoryShift.OnPhaseFlipped += HandleFlip;
        Apply(FactoryShift.Current);
    }

    private void OnDisable()
    {
        FactoryShift.OnPhaseFlipped -= HandleFlip;
        Restore();
    }

    private void HandleFlip() { Apply(FactoryShift.Current); }

    /// <summary>按相位套用一组倍率（公开供测试直接驱动）。</summary>
    public void Apply(FactoryShift.Phase phase)
    {
        if (!captured) return;
        bool night = phase == FactoryShift.Phase.Night;

        SetFloat(fView, bView * (night ? nightViewMul : dayViewMul));
        SetFloat(fHear, bHear * (night ? nightHearMul : dayHearMul));
        SetFloat(fChase, bChase * (night ? nightSpeedMul : daySpeedMul));
        SetFloat(fPatrol, bPatrol * (night ? nightSpeedMul : daySpeedMul));
        SetFloat(fProx, bProx * (night ? nightProximityMul : dayProximityMul));
        SetFloat(fDetNear, bDetNear * (night ? nightDetectMul : dayDetectMul));
        SetFloat(fDetFar, bDetFar * (night ? nightDetectMul : dayDetectMul));
        if (fAttack != null) fAttack.SetValue(enemy, night ? nightAttack : dayAttack);
    }

    private void CaptureBase()
    {
        bView = GetFloat(fView);
        bHear = GetFloat(fHear);
        bChase = GetFloat(fChase);
        bPatrol = GetFloat(fPatrol);
        bProx = GetFloat(fProx);
        bDetNear = GetFloat(fDetNear);
        bDetFar = GetFloat(fDetFar);
        bAttack = fAttack != null && (bool)fAttack.GetValue(enemy);
        captured = true;
    }

    private void Restore()
    {
        if (!captured) return;
        SetFloat(fView, bView);
        SetFloat(fHear, bHear);
        SetFloat(fChase, bChase);
        SetFloat(fPatrol, bPatrol);
        SetFloat(fProx, bProx);
        SetFloat(fDetNear, bDetNear);
        SetFloat(fDetFar, bDetFar);
        if (fAttack != null) fAttack.SetValue(enemy, bAttack);
    }

    private void SetFloat(FieldInfo f, float v) { if (f != null) f.SetValue(enemy, v); }
    private float GetFloat(FieldInfo f) { return f != null ? (float)f.GetValue(enemy) : 0f; }
}
