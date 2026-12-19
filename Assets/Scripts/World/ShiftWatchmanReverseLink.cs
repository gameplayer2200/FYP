using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 发条更夫「倒班钟」的绑定表现与挂钟倒走联动（World）。
///
/// 平时：慢慢巡夜，头顶钟面左右张望，背后的上弦钥匙缓慢转动。
/// 挂钟倒走（FactoryShift.ClockReversing）期间：表盘指针倒转、钥匙疯狂反转、
/// 头部与顶铃抖动、提灯明灭；同时临时抬高 EnemyGhoul 的追猎属性，
/// 若玩家就在同一层附近会立刻被它「闻到钟声」转入追击。
///
/// 挂钟倒走结束时恢复原属性，指针慢慢走回 17:59。
/// </summary>
[DefaultExecutionOrder(-200)]
[RequireComponent(typeof(EnemyGhoul))]
public class ShiftWatchmanReverseLink : MonoBehaviour
{
    [Header("挂钟倒走 · 属性倍率")]
    [SerializeField] private float reverseChaseMul = 1.22f;
    [SerializeField] private float reversePatrolMul = 1.12f;
    [SerializeField] private float reverseViewMul = 1.20f;
    [SerializeField] private float reverseHearMul = 1.25f;
    [SerializeField] private float reverseDetectMul = 0.55f;
    [Tooltip("倒走开始时，如果玩家在夜班同层的这个距离内，直接触发追击")]
    [SerializeField] private float reverseWakeRadius = 24f;

    [Header("发条表现")]
    [Tooltip("挂钟倒走时表盘指针倒转速度（度/秒）")]
    [SerializeField] private float handSpinSpeed = 620f;
    [Tooltip("指针恢复 17:59 的速度（度/秒）")]
    [SerializeField] private float handResetSpeed = 180f;
    [Tooltip("平时上弦钥匙的慢转速度（度/秒）")]
    [SerializeField] private float keyIdleSpeed = 18f;
    [Tooltip("挂钟倒走时上弦钥匙反转速度（度/秒）")]
    [SerializeField] private float keyReverseSpeed = 460f;
    [Tooltip("被玩家拧紧发条后钥匙飞转速度（度/秒）")]
    [SerializeField] private float keyWoundSpeed = 480f;
    [Tooltip("被拧紧后发条累计转过的圈数（只转两三圈就停，不会整段定身一直狂转）")]
    [SerializeField] private float keyWoundTurns = 2.5f;
    [SerializeField] private float headLookYaw = 24f;
    [SerializeField] private float headLookSpeed = 0.55f;
    [SerializeField] private float headLookPitch = 4f;
    [SerializeField] private float reverseShakeYaw = 9f;
    [SerializeField] private float reverseShakePitch = 4f;
    [SerializeField] private float reverseShakeRoll = 6f;
    [SerializeField] private float reverseShakeSpeed = 13f;

    [Header("提灯")]
    [SerializeField] private Light lanternLight;
    [SerializeField] private float lanternBaseIntensity = 1.6f;

    private EnemyGhoul ghoul;
    private Animator animator;
    private Transform headBone, handHour, handMin, keyBone;

    private Quaternion headRest, hourRest, minRest, keyRest;
    private Vector3 yawAxisInParent;
    private Vector3 pitchAxisInParent;
    private Vector3 rollAxisInParent;
    private Vector3 handAxisInParent;
    private Vector3 keyAxisInParent;

    private float handAngle;
    private float keyAngle;
    private float headTime;
    private bool reversing;
    private float reverseBlend;
    private float woundRemainingDegrees;
    private bool frozen;

    // EnemyGhoul 私有字段反射缓存
    private readonly Dictionary<string, FieldInfo> statFields = new Dictionary<string, FieldInfo>();
    private readonly Dictionary<string, float> baseStats = new Dictionary<string, float>();
    private MethodInfo enterChaseMethod;

    private static readonly string[] StatNames =
    {
        "chaseSpeed", "patrolSpeed", "viewDistance", "hearRange",
        "detectTimeNear", "detectTimeFar", "proximityRadius"
    };

    private void Awake()
    {
        ghoul = GetComponent<EnemyGhoul>();
        animator = GetComponentInChildren<Animator>(true);

        // 工厂场景里还有两只未启用的旧 Ghoul 在白班层；直接把烘焙范围钉在夜班主走廊，
        // 避免 SceneBakeBounds 把白班 / 夜班两层 100 m 的高差平均成一个谁都踩不到的盒子。
        RegisterNightBakeOverride();

        CacheBones();
        CacheStats();
    }

    /// <summary>
    /// 在 EnemyGhoul.Awake 之前（本脚本 DefaultExecutionOrder = -200）设置烘焙范围。
    /// EnemyGhoul.s_bakeOverride 是私有的「场景名 → Bounds」字典。
    /// </summary>
    private void RegisterNightBakeOverride()
    {
        if (!Application.isPlaying) return;
        if (!gameObject.scene.IsValid()) return;
        string sceneKey = gameObject.scene.name;

        const BindingFlags SF = BindingFlags.Static | BindingFlags.NonPublic;
        FieldInfo dictField = typeof(EnemyGhoul).GetField("s_bakeOverride", SF);
        if (dictField == null) return;
        var dict = dictField.GetValue(null) as Dictionary<string, Bounds>;
        if (dict == null || dict.ContainsKey(sceneKey)) return;

        // 夜班主走廊 + 火海 + 深区：z 约 -22 ~ +80，x 约 ±25；地面 y ≈ -12002，层高约 14 m。
        // 巡逻由固定巡逻点限制在火场北侧；被激怒/引诱时可以追进火海与深区（火海会烧它）。
        Vector3 center = new Vector3(transform.position.x, transform.position.y + 4.9f, 29f);
        dict[sceneKey] = new Bounds(center, new Vector3(50f, 14f, 102f));
    }

    private void CacheBones()
    {
        Transform[] all = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in all)
        {
            switch (t.name)
            {
                case "head": headBone = t; break;
                case "hand_hour": handHour = t; break;
                case "hand_min": handMin = t; break;
                case "key": keyBone = t; break;
            }
        }
        if (headBone != null)
        {
            headRest = headBone.localRotation;
            Transform parent = headBone.parent;
            if (parent != null)
            {
                // 模型面向 +Z：左右转 = 绕世界 Y，点头 = 绕世界 X，歪头 = 绕世界 Z。
                yawAxisInParent = parent.InverseTransformDirection(Vector3.up);
                pitchAxisInParent = parent.InverseTransformDirection(Vector3.right);
                rollAxisInParent = parent.InverseTransformDirection(Vector3.forward);
            }
        }
        if (handHour != null)
        {
            hourRest = handHour.localRotation;
            if (handHour.parent != null)
            {
                // 表盘法线 = 角色正前方（+Z，模型面向 +Z）；换算到父骨骼（head）的局部空间。
                handAxisInParent = handHour.parent.InverseTransformDirection(transform.forward);
            }
            else handAxisInParent = Vector3.up;
        }
        if (handMin != null)
        {
            minRest = handMin.localRotation;
        }
        if (keyBone != null)
        {
            keyRest = keyBone.localRotation;
            keyAxisInParent = keyBone.parent != null
                ? keyBone.parent.InverseTransformDirection(keyBone.up)
                : Vector3.up;
        }
    }

    private void CacheStats()
    {
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
        System.Type t = typeof(EnemyGhoul);
        foreach (string name in StatNames)
        {
            FieldInfo f = t.GetField(name, F);
            if (f != null)
            {
                statFields[name] = f;
                baseStats[name] = (float)f.GetValue(ghoul);
            }
        }
        enterChaseMethod = t.GetMethod("EnterChase", F);
    }

    /// <summary>玩家拧紧发条：钥匙按固定圈数飞转（定身本身由 ShiftWatchmanState 管）。</summary>
    public void NotifyWound(float seconds)
    {
        woundRemainingDegrees = Mathf.Max(0f, keyWoundTurns) * 360f;
    }

    /// <summary>跪下 / 停摆后冻结所有骨骼附加动画，提灯保持常亮直到被取走。</summary>
    public void SetFrozen(bool on)
    {
        frozen = on;
        if (!on) return;
        woundRemainingDegrees = 0f;
        if (headBone != null) headBone.localRotation = headRest;
        if (handHour != null) handHour.localRotation = hourRest;
        if (handMin != null) handMin.localRotation = minRest;
        if (keyBone != null) keyBone.localRotation = keyRest;
        if (lanternLight != null) lanternLight.intensity = lanternBaseIntensity;
    }

    private void Update()
    {
        if (frozen) return;
        bool now = FactoryShift.ClockReversing;
        if (now == reversing) return;

        reversing = now;
        if (reversing) EnterReverse();
        else ExitReverse();
    }

    private void EnterReverse()
    {
        foreach (var kv in statFields)
        {
            float b = baseStats[kv.Key];
            float mul = 1f;
            switch (kv.Key)
            {
                case "chaseSpeed": mul = reverseChaseMul; break;
                case "patrolSpeed": mul = reversePatrolMul; break;
                case "viewDistance": mul = reverseViewMul; break;
                case "hearRange": mul = reverseHearMul; break;
                case "detectTimeNear":
                case "detectTimeFar": mul = reverseDetectMul; break;
                default: mul = 1f; break;
            }
            kv.Value.SetValue(ghoul, b * mul);
        }

        // 钟声一响，附近同一层的玩家会被它立刻察觉。
        Transform player = PlayerRef.Root;
        if (player != null && enterChaseMethod != null)
        {
            float dy = Mathf.Abs(player.position.y - transform.position.y);
            Vector3 flat = player.position - transform.position;
            flat.y = 0f;
            if (dy < 8f && flat.magnitude <= reverseWakeRadius)
                enterChaseMethod.Invoke(ghoul, null);
        }
    }

    private void ExitReverse()
    {
        foreach (var kv in statFields)
            kv.Value.SetValue(ghoul, baseStats[kv.Key]);
        // 转了多少圈先折回最近的等价角，再慢慢走回 17:59，避免恢复要等二十多秒。
        handAngle = Mathf.Repeat(handAngle, 360f);
        if (handAngle > 180f) handAngle -= 360f;
    }

    private void LateUpdate()
    {
        if (frozen) return;
        float dt = Time.deltaTime;
        headTime += dt;
        reverseBlend = Mathf.MoveTowards(reverseBlend, reversing ? 1f : 0f, dt * 4f);

        // ── 表盘指针 ────────────────────────────────────────────
        if (reversing)
            handAngle -= handSpinSpeed * dt;
        else
            handAngle = Mathf.MoveTowards(handAngle, 0f, handResetSpeed * dt);

        // 轴量是在父骨骼空间里算的，必须左乘（先绕轴转，再叠 rest），右乘会跑到骨骼本地轴上乱转。
        if (handHour != null)
            handHour.localRotation = Quaternion.AngleAxis(handAngle, handAxisInParent) * hourRest;
        if (handMin != null)
            handMin.localRotation = Quaternion.AngleAxis(handAngle, handAxisInParent) * minRest;

        // ── 上弦钥匙 ────────────────────────────────────────────
        float keyDelta;
        if (reversing)
        {
            keyDelta = -keyReverseSpeed * dt;
        }
        else if (woundRemainingDegrees > 0f)
        {
            // 拧紧后只转固定圈数（默认 2.5 圈），转完自动回到平时的慢转。
            keyDelta = Mathf.Min(keyWoundSpeed * dt, woundRemainingDegrees);
            woundRemainingDegrees -= keyDelta;
        }
        else
        {
            keyDelta = keyIdleSpeed * dt;
        }
        keyAngle += keyDelta;
        if (keyAngle > 360f) keyAngle -= 360f;
        if (keyAngle < -360f) keyAngle += 360f;
        // 绕钥匙圆柱轴（骨骼 Y 轴）在父空间里旋转：左乘轴旋转，不能右乘。
        if (keyBone != null)
            keyBone.localRotation = Quaternion.AngleAxis(keyAngle, keyAxisInParent) * keyRest;

        // ── 头部：平时左右张望，倒走时发疯般抖动 ────────────────
        if (headBone != null)
        {
            float lookYaw = Mathf.Sin(headTime * headLookSpeed * 2f * Mathf.PI * 0.35f) * headLookYaw;
            float lookPitch = Mathf.Sin(headTime * headLookSpeed * 2f * Mathf.PI * 0.55f) * headLookPitch;
            float shYaw = Mathf.Sin(headTime * reverseShakeSpeed * 2f) * reverseShakeYaw;
            float shPitch = Mathf.Sin(headTime * reverseShakeSpeed * 2.7f) * reverseShakePitch;
            float shRoll = Mathf.Sin(headTime * reverseShakeSpeed * 1.7f) * reverseShakeRoll;
            float yaw = Mathf.Lerp(lookYaw, shYaw, reverseBlend);
            float pitch = Mathf.Lerp(lookPitch, shPitch, reverseBlend);
            float roll = Mathf.Lerp(0f, shRoll, reverseBlend);
            headBone.localRotation =
                Quaternion.AngleAxis(yaw, yawAxisInParent)
                * Quaternion.AngleAxis(pitch, pitchAxisInParent)
                * Quaternion.AngleAxis(roll, rollAxisInParent)
                * headRest;
        }

        // ── 提灯明灭 ────────────────────────────────────────────
        if (lanternLight != null)
        {
            float flicker = 0.72f + 0.28f * Mathf.PerlinNoise(headTime * 11f, 0.37f);
            float baseMul = Mathf.Lerp(1f, flicker, reverseBlend);
            lanternLight.intensity = lanternBaseIntensity * baseMul;
        }
    }
}
