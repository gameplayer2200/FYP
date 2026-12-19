using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 发条更夫「倒班钟」的受击 / 发条 / 火海 / 跪下 / 提灯状态（World）。
///
/// 物理解法：
/// · 背后发条可被玩家拧紧 → 短暂定身（停 AI、停攻击、停导航），发条飞转；
/// · 站进夜班火海持续掉血（PhaseFanHazard.BurnStrengthAt）；
/// · 血量耗尽 → 单膝跪地（Kneel 定格）、AI 永久停摆；
/// · 跪下后手上的提灯可被拿走，拿走时熄灭本体灯并把一盏常亮不耗电的提灯挂到玩家视角。
/// </summary>
[RequireComponent(typeof(EnemyGhoul))]
public class ShiftWatchmanState : MonoBehaviour
{
    [Header("耐久")]
    [SerializeField] private float maxHealth = 100f;
    [Tooltip("火海满火（fireLevel=1）时每秒伤害")]
    [SerializeField] private float fireDamagePerSecond = 24f;

    [Header("发条")]
    [Tooltip("拧紧发条后怪物无法行动的时间（秒）")]
    [SerializeField] private float windStunSeconds = 3f;

    [Header("倒下")]
    [SerializeField] private string kneelState = "Kneel";
    [Tooltip("跪下动作播放多久后定格（Kneel 全长 1.6 秒；在回卷前停住保持末帧跪姿）")]
    [SerializeField] private float kneelFreezeSeconds = 1.45f;

    [Header("提灯（玩家拾取后）")]
    [Tooltip("带灯模型 + 点光的预制件；留空则只给提示不生成灯")]
    [SerializeField] private GameObject carryLanternPrefab;
    [SerializeField] private Vector3 carryLocalPos = new Vector3(-0.40f, -0.24f, 0.62f);
    [SerializeField] private Vector3 carryLocalEuler = new Vector3(0f, 20f, 0f);
    [SerializeField] private float carryScale = 0.9f;
    [SerializeField] private float carryLightIntensity = 2.2f;
    [SerializeField] private float carryLightRange = 9f;

    private EnemyGhoul ghoul;
    private NavMeshAgent agent;
    private Animator animator;
    private ShiftWatchmanReverseLink reverseLink;
    private Transform lanternBone;
    private PhaseFanHazard[] hazards;
    private FieldInfo currentClipField;
    private FieldInfo attackAnimField;
    private FieldInfo attackStateField;

    private float health;
    private float stunUntil;
    private bool dead;
    private bool lanternTaken;
    private bool aiSuspended;
    private bool agentWasEnabled;

    public bool IsDead { get { return dead; } }
    public bool IsStunned { get { return Time.time < stunUntil; } }
    public bool LanternTaken { get { return lanternTaken; } }
    public float Health { get { return health; } }
    public float MaxHealth { get { return maxHealth; } }

    private void Awake()
    {
        ghoul = GetComponent<EnemyGhoul>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>(true);
        reverseLink = GetComponent<ShiftWatchmanReverseLink>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == "lantern") { lanternBone = t; break; }

        hazards = FindObjectsOfType<PhaseFanHazard>(true);
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
        currentClipField = typeof(EnemyGhoul).GetField("currentClip", F);
        attackAnimField = typeof(EnemyGhoul).GetField("attackAnimUntil", F);
        attackStateField = typeof(EnemyGhoul).GetField("attackStateUntil", F);
        health = maxHealth;
    }

    private void Update()
    {
        if (dead) return;

        if (aiSuspended && Time.time >= stunUntil) ResumeAI();

        // 夜班火海伤害：火被浇灭（fireLevel=0）或白天时 BurnStrengthAt 返回 0。
        if (hazards == null || hazards.Length == 0) return;
        float burn = 0f;
        for (int i = 0; i < hazards.Length; i++)
        {
            if (hazards[i] == null) continue;
            float b = hazards[i].BurnStrengthAt(transform.position);
            if (b > burn) burn = b;
        }
        if (burn > 0f && fireDamagePerSecond > 0f)
        {
            health -= fireDamagePerSecond * burn * Time.deltaTime;
            if (health <= 0f)
            {
                health = 0f;
                EnterKneel();
            }
        }
    }

    /// <summary>玩家拧背后发条：定身一段时间；定身期间不能再次拧。</summary>
    public bool TryWind()
    {
        if (dead || IsStunned) return false;

        stunUntil = Time.time + Mathf.Max(0.1f, windStunSeconds);
        SuspendAI();
        if (reverseLink != null) reverseLink.NotifyWound(windStunSeconds);
        HintToast.Show("发条已上紧", 2.2f);
        return true;
    }

    /// <summary>单膝跪地后取走提灯：隐藏本体提灯，并在玩家视角挂一盏永久常亮、不耗电的提灯。</summary>
    public bool TryTakeLantern(GameObject player)
    {
        if (!dead || lanternTaken) return false;
        lanternTaken = true;

        // 提灯网格整块绑在 lantern 骨骼上：把骨骼缩成 0 就藏掉本体提灯。
        if (lanternBone != null) lanternBone.localScale = Vector3.zero;

        Light enemyLight = null;
        foreach (Light l in GetComponentsInChildren<Light>(true)) { enemyLight = l; break; }
        if (enemyLight != null) Destroy(enemyLight.gameObject);

        GameObject carrierPlayer = player != null ? player : (PlayerRef.Root != null ? PlayerRef.Root.gameObject : null);
        if (carrierPlayer != null)
        {
            PlayerGear.AcquireLantern();
            if (carryLanternPrefab != null)
                PlayerCarriedLantern.Equip(carrierPlayer, carryLanternPrefab, carryLightIntensity, carryLightRange);
        }

        HintToast.Show("取下发条提灯——常亮，不耗电", 3f);
        return true;
    }

    private void SuspendAI()
    {
        if (aiSuspended) return;
        aiSuspended = true;

        if (agent != null)
        {
            agentWasEnabled = agent.enabled;
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
            agent.enabled = false;     // 直接摘下导航代理，定身期间绝不挪窝
        }
        if (animator != null) animator.CrossFade("Idle", 0.12f, 0, 0f);
        if (currentClipField != null) currentClipField.SetValue(ghoul, "Idle");
        if (ghoul != null)
        {
            ghoul.StopAllCoroutines();     // 取消正在前摇的挥击，避免定身后仍结算伤害
            ghoul.enabled = false;
        }
    }

    private void ResumeAI()
    {
        if (!aiSuspended) return;
        aiSuspended = false;

        if (currentClipField != null) currentClipField.SetValue(ghoul, null);
        if (attackAnimField != null) attackAnimField.SetValue(ghoul, 0f);
        if (attackStateField != null) attackStateField.SetValue(ghoul, 0f);
        if (agent != null && agentWasEnabled)
        {
            agent.enabled = true;
            if (agent.isOnNavMesh) agent.isStopped = false;
        }
        if (ghoul != null) ghoul.enabled = true;
    }

    private void EnterKneel()
    {
        if (dead) return;
        dead = true;
        aiSuspended = false;

        if (ghoul != null)
        {
            ghoul.StopAllCoroutines();
            ghoul.enabled = false;
        }
        if (agent != null)
        {
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
            agent.enabled = false;
        }
        if (animator != null)
        {
            animator.speed = 1f;
            animator.Play(kneelState, 0, 0f);
            StartCoroutine(FreezeKneelRoutine());
        }
        if (reverseLink != null) reverseLink.SetFrozen(true);
        HintToast.Show("发条停了", 2.5f);
    }

    /// <summary>Animator 对非循环 clip 也会回卷，所以播到跪稳后把 speed 归零定格。</summary>
    private IEnumerator FreezeKneelRoutine()
    {
        yield return null;
        // 旧预制件里没有这个新字段时反序列化为 0，这里兜底用 1.45 秒。
        float remain = kneelFreezeSeconds > 0.2f ? kneelFreezeSeconds : 1.45f;
        while (remain > 0f)
        {
            remain -= Time.deltaTime;
            yield return null;
        }
        if (animator != null) animator.speed = 0f;
    }
}
