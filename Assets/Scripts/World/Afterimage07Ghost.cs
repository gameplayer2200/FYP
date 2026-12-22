using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 电子幽灵 AFTERIMAGE-07 本体行为（World）。
///
/// 规则（design/art/afterimage07-spec.md §2）：
///   R1 玩家视野内看得到它 → 一瘸一拐、很慢地朝玩家靠近（0.5 m/s）；
///   R2 玩家视野内看不到它 → 立刻瞬移到玩家背后视野外（无延迟、无冷却）；
///   R3 玩家在吸取半径内 → 缓慢掉电 + 电量道具全局失效（核心惩罚）；
///   R4/R5 由 Afterimage07State 广播，Director 触发溶解 / 立即销毁。
///
/// 没有任何 Collider / Rigidbody：不推人、不挡路、不能交互、不能攻击。
/// 依赖分层：World → Core / Player / Interaction（单向）。
/// </summary>
[DisallowMultipleComponent]
public class Afterimage07Ghost : MonoBehaviour
{
    [Header("动画（Editor 导入脚本生成）")]
    [SerializeField] private Animator animator;
    [SerializeField] private string idleState = "A07_IDLE";
    [SerializeField] private string limpState = "A07_LIMP";
    [SerializeField] private string reappearState = "A07_REAPPEAR";
    [SerializeField] private string drainState = "A07_DRAIN";
    [SerializeField] private string banishState = "A07_BANISH";

    [Header("规则数值（规格 §3.2 建议初始值）")]
    [Tooltip("被观测时靠近速度（玩家走 2 / 蹲 1 / 跑 4）")]
    [SerializeField] private float approachSpeed = 0.5f;
    [Tooltip("吸取半径，贴身才生效")]
    [SerializeField] private float drainRadius = 3.0f;
    [Tooltip("每秒吸取电量（满电 100 需约 200 秒）")]
    [SerializeField] private float drainPerSecond = 0.5f;
    [Tooltip("瞬移到玩家背后的目标距离（落在吸取半径内，制造背后压迫）")]
    [SerializeField] private float teleportBehindDistance = 2.4f;
    [Tooltip("靠近时的最小间距，避免挡住玩家视线")]
    [SerializeField] private float minKeepDistance = 1.1f;
    [Tooltip("独眼/躯干中点相对根的高度（视锥与遮挡判定用）")]
    [SerializeField] private float eyeHeight = 1.45f;

    [Header("感知（无实体：落点不做任何碰撞 / 地面 / 避让校验，可穿墙穿模）")]
    [SerializeField] private LayerMask sightBlockMask = ~0;

    [Header("漂浮（电子幽灵始终离地悬浮，不落地行走）")]
    [Tooltip("根节点相对地面的悬浮高度（米）；模型最低点在根下约 0.25 m，0.35 m 时离地约 0.10 m")]
    [SerializeField] private float hoverHeight = 0.35f;
    [Tooltip("上下浮动幅度（米）")]
    [SerializeField] private float bobAmplitude = 0.06f;
    [Tooltip("上下浮动频率（Hz），越慢越像失重漂浮")]
    [SerializeField] private float bobFrequency = 0.35f;

    [Header("溶解与反馈")]
    [SerializeField] private float banishDuration = 1.0f;
    [SerializeField] private float reappearAnimDuration = 0.5f;
    [SerializeField] private float powerOffHintCooldown = 8f;
    [SerializeField] private Color drainEdgeColor = new Color(0.16f, 0.82f, 1f, 0.55f);

    private const float FrustumMargin = 0.02f;
    private const float OutsideMargin = 0.07f;

    private readonly RaycastHit[] hits = new RaycastHit[8];
    private bool banishing;
    private bool wasObserved;          // 上一帧是否被玩家观测：R2 只在「刚失去视野」的那一次瞬移
    private float banishUntil;
    private float reappearUntil;
    private float lastPowerOffHint = -100f;
    private string currentAnim;
    private Vector3 groundPosition;    // 逻辑地面落点（不含悬浮高度与浮动）
    private float bobPhase;            // 每个实例的浮动相位，避免多只同步

    // ─────────────────────────────────────────────────────────────
    // 生命周期
    // ─────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        // 无物理体积：连子物体都不该有 Collider / Rigidbody（美术 prefab 已保证，这里兜底）
        var cols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
        groundPosition = transform.position;
        bobPhase = (Mathf.Abs(GetInstanceID()) % 1000) * 0.01f;
    }

    private void OnEnable()
    {
        wasObserved = false;
        groundPosition = transform.position;
        Play(idleState, true);
    }

    private void OnDisable()
    {
        ClearDrain();
        // Active 的唯一写入者是 Director：旧实例销毁不得清掉刚生成的新实例的 Active
    }

    private void Update()
    {
        if (banishing)
        {
            if (Time.time >= banishUntil) Destroy(gameObject);
            return;
        }

        if (!PlayerRef.IsReady || PlayerRef.Camera == null)
        {
            ClearDrain();
            return;
        }

        var cam = PlayerRef.Camera;
        Vector3 playerFeet = PlayerRef.Root.position;
        Vector3 ghostEye = groundPosition + Vector3.up * (eyeHeight + hoverHeight);

        bool observed = IsInPlayerView(cam, ghostEye);
        if (observed)
        {
            // R1：被观测 → 独眼对准玩家，一瘸一拐缓慢靠近（只动逻辑地面位置，悬浮由下方统一施加）
            wasObserved = true;
            FacePlayer(playerFeet);
            Vector3 toPlayer = Vector3.ProjectOnPlane(playerFeet - groundPosition, Vector3.up);
            if (toPlayer.sqrMagnitude > minKeepDistance * minKeepDistance)
            {
                float step = Mathf.Min(approachSpeed * Time.deltaTime, toPlayer.magnitude - minKeepDistance);
                groundPosition += toPlayer.normalized * step;
            }
        }
        else
        {
            // R2：只在「玩家刚失去视野」的那一次立刻瞬移到背后视野外。
            // 瞬移后它已在视野外，原地不动（不再每帧重定位），
            // 直到下一次被观测、再次失去视野时才再瞬移。
            if (wasObserved)
            {
                wasObserved = false;
                Vector3 spot;
                if (TryFindBehindSpot(cam, playerFeet, out spot))
                {
                    groundPosition = spot;
                    reappearUntil = Time.time + reappearAnimDuration;
                }
            }
            FacePlayer(playerFeet);
        }

        // 漂浮：根节点始终离地 hoverHeight，并做缓慢上下浮动（不落地、不贴地行走）
        float bob = hoverHeight + bobAmplitude * Mathf.Sin((Time.time * bobFrequency + bobPhase) * Mathf.PI * 2f);
        transform.position = groundPosition + Vector3.up * bob;

        // R3：吸取半径内持续掉电 + 电量道具禁用（按逻辑地面位置算水平距离）
        bool inDrain = Vector3.Distance(groundPosition, playerFeet) <= drainRadius;
        if (inDrain)
        {
            var battery = BatterySystem.Instance;
            if (battery != null) battery.SetAnomalyDrain(drainPerSecond);
            if (!Afterimage07State.Draining) ForcePowerGearOff();
            Afterimage07State.SetDraining(true);
        }
        else
        {
            ClearDrain();
        }

        // 动画优先级：瞬移凝实 > 溶解 > 吸取 > 瘸步 > 待机
        if (Time.time < reappearUntil) Play(reappearState, false);
        else if (inDrain) Play(drainState, false);
        else if (observed) Play(limpState, false);
        else Play(idleState, false);
    }

    private void OnDestroy()
    {
        ClearDrain();
    }

    // ─────────────────────────────────────────────────────────────
    // 对外：被摆脱（R4 穿门 / R5 读档）
    // ─────────────────────────────────────────────────────────────

    /// <summary>R4 穿门：播自下而上溶解动画后彻底消失。</summary>
    public void BeginBanish()
    {
        if (banishing) return;
        banishing = true;
        banishUntil = Time.time + Mathf.Max(0.05f, banishDuration);
        ClearDrain();
        Play(banishState, true);
    }

    /// <summary>当前是否正在播溶解（Director 用来避免新旧实例重叠）。</summary>
    public bool IsBanishing { get { return banishing; } }

    // ─────────────────────────────────────────────────────────────
    // 感知与选点
    // ─────────────────────────────────────────────────────────────

    private bool IsInPlayerView(Camera cam, Vector3 point)
    {
        Vector3 vp = cam.WorldToViewportPoint(point);
        if (vp.z <= 0f || vp.x < -FrustumMargin || vp.x > 1f + FrustumMargin
            || vp.y < -FrustumMargin || vp.y > 1f + FrustumMargin) return false;

        // 遮挡：从相机到独眼打射线，命中任何非玩家物体即算被遮挡
        Vector3 origin = cam.transform.position;
        Vector3 delta = point - origin;
        float dist = delta.magnitude;
        if (dist <= 0.01f) return true;
        Vector3 dir = delta / dist;
        int n = Physics.RaycastNonAlloc(origin, dir, hits, Mathf.Max(0f, dist - 0.15f), sightBlockMask);
        for (int i = 0; i < n; i++)
        {
            var t = hits[i].transform;
            if (t == null || t.IsChildOf(PlayerRef.Root)) continue;
            return false;
        }
        return true;
    }

    private bool IsOutsideView(Camera cam, Vector3 point)
    {
        Vector3 vp = cam.WorldToViewportPoint(point + Vector3.up * eyeHeight);
        return vp.z <= 0f || vp.x < -OutsideMargin || vp.x > 1f + OutsideMargin
               || vp.y < -OutsideMargin || vp.y > 1f + OutsideMargin;
    }

    /// <summary>
    /// 在玩家背后视野外找瞬移落点：背后 ±50° × 3 圈距离。
    /// 电子幽灵没有实体，可以随便穿墙穿模：不做地面 / 门洞 / 交互物 / 重叠校验，
    /// 唯一硬条件是「不在玩家视野内」。高度沿用玩家的地面高度，再叠加悬浮。
    /// </summary>
    private bool TryFindBehindSpot(Camera cam, Vector3 playerFeet, out Vector3 result)
    {
        Vector3 back = Vector3.ProjectOnPlane(-cam.transform.forward, Vector3.up);
        if (back.sqrMagnitude < 0.0001f) back = -PlayerRef.Root.forward;
        back.Normalize();

        float[] angles = { 0f, 28f, -28f, 52f, -52f, 80f, -80f, 180f };
        float[] distances = { teleportBehindDistance, teleportBehindDistance * 0.78f, teleportBehindDistance * 1.18f };

        for (int d = 0; d < distances.Length; d++)
        {
            for (int a = 0; a < angles.Length; a++)
            {
                Vector3 dir = Quaternion.AngleAxis(angles[a], Vector3.up) * back;
                Vector3 probe = playerFeet + dir * distances[d];
                probe.y = playerFeet.y;
                if (!IsOutsideView(cam, probe)) continue;

                result = probe;
                return true;
            }
        }

        // 兜底：正后方视野外
        result = playerFeet + back * teleportBehindDistance;
        result.y = playerFeet.y;
        return true;
    }

    private void FacePlayer(Vector3 playerFeet)
    {
        Vector3 flat = Vector3.ProjectOnPlane(playerFeet - transform.position, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f) return;
        Quaternion target = Quaternion.LookRotation(flat.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Mathf.Clamp01(Time.deltaTime * 8f));
    }

    // ─────────────────────────────────────────────────────────────
    // 道具禁用与 HUD 反馈
    // ─────────────────────────────────────────────────────────────

    /// <summary>刚进入吸取半径时，强制熄灭正在开启的电量道具并给一次提示。</summary>
    private void ForcePowerGearOff()
    {
        bool changed = false;
        if (PlayerGear.FlashlightOn)
        {
            var fl = FindOnPlayer<Flashlight>();
            if (fl != null) fl.ForceOff(); else PlayerGear.SetFlashlight(false);
            changed = true;
        }
        if (PlayerGear.OrderTerminalOn)
        {
            var ot = FindOnPlayer<OrderTerminal>();
            if (ot != null) ot.ForceOff(); else PlayerGear.SetOrderTerminal(false);
            changed = true;
        }
        if (Time.time - lastPowerOffHint >= powerOffHintCooldown * 0.5f)
        {
            lastPowerOffHint = Time.time;
            HintToast.Show(Afterimage07State.DisabledHint);
        }
    }

    private static T FindOnPlayer<T>() where T : MonoBehaviour
    {
        return PlayerRef.Root != null ? PlayerRef.Root.GetComponentInChildren<T>(true) : null;
    }

    private void ClearDrain()
    {
        if (Afterimage07State.Draining) Afterimage07State.SetDraining(false);
        var battery = BatterySystem.Instance;
        if (battery != null) battery.SetAnomalyDrain(0f);
    }

    private void Play(string state, bool restart)
    {
        if (animator == null || string.IsNullOrEmpty(state)) return;
        if (!restart && currentAnim == state) return;
        currentAnim = state;
        animator.Play(state, 0, 0f);
    }

    /// <summary>吸取中的屏幕边缘冷青扫描噪点（规格 §4 R3 可视化）。</summary>
    private void OnGUI()
    {
        if (!Afterimage07State.Draining || GamePause.Paused) return;
        float t = Time.unscaledTime;
        float band = Mathf.Max(6f, Screen.height * 0.035f);
        Color c = drainEdgeColor;
        c.a *= 0.7f + 0.3f * Mathf.Sin(t * 11f);

        GUI.color = c;
        var tex = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, band), tex);
        GUI.DrawTexture(new Rect(0, Screen.height - band, Screen.width, band), tex);
        GUI.DrawTexture(new Rect(0, 0, band, Screen.height), tex);
        GUI.DrawTexture(new Rect(Screen.width - band, 0, band, Screen.height), tex);

        // 扫描线：每隔几帧在边缘跳一条冷青细线
        float y = (Mathf.Floor(t * 9f) * 137f) % Mathf.Max(1, Screen.height);
        GUI.color = new Color(c.r, c.g, c.b, 0.35f);
        GUI.DrawTexture(new Rect(0, y, Screen.width, 2f), tex);
        GUI.color = Color.white;
    }
}
