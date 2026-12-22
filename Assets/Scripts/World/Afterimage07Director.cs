using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 电子幽灵 AFTERIMAGE-07 的出没导演（World，常驻自动创建）。
///
/// 职责只有三件：
///   1. 订阅 Afterimage07State.OnSpawnRequested（累计完全穿门满 4 次）→ 在门附近生成一次；
///   2. 订阅 OnBanished（R4 穿门 / R5 读档）→ 让当前幽灵溶解或立即销毁；
///   3. 保证同一时刻最多一只幽灵。
///
/// 不放在任何场景里：通过 RuntimeInitializeOnLoadMethod 自动挂到 DontDestroyOnLoad 对象，
/// 因此 Additive 多世界装卸、读档切场景都不会漏掉穿门计数与读档重置。
/// </summary>
public class Afterimage07Director : MonoBehaviour
{
    public static Afterimage07Director Instance { get; private set; }

    [Tooltip("资源配置在 Resources 下的路径（配置里持有 Assets/Prefab/Enemy/AFTERIMAGE07_GHOST.prefab 的引用）")]
    [SerializeField] private string configResourcePath = "Afterimage07Config";
    [Tooltip("兜底：旧版放在 Resources 下的 prefab 名（新结构下配置可用时不会走到这里）")]
    [SerializeField] private string prefabResourcePath = "AFTERIMAGE07_GHOST";

    [Header("生成选点（规格 §3.1：门附近 3–8 m，玩家视野外或侧后方；无实体可穿模，不做地面/避让校验）")]
    [SerializeField] private float[] spawnDistances = { 4.2f, 5.8f, 7.2f };
    [SerializeField] private float[] spawnAngles = { 0f, 32f, -32f, 58f, -58f, 90f, -90f, 180f };
    [SerializeField] private float maxDistanceToDoor = 11f;

    [Header("音效（留空静音，与 EnemyGhoul 一致）")]
    [SerializeField] private AudioClip appearClip;
    [SerializeField] private AudioClip banishClip;
    [SerializeField] private AudioClip drainLoop;

    private Afterimage07Ghost current;
    private AudioSource fxSource;
    private AudioSource drainSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var existing = FindObjectOfType<Afterimage07Director>();
        if (existing != null) { Instance = existing; return; }
        var go = new GameObject("Afterimage07Director");
        go.AddComponent<Afterimage07Director>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        Afterimage07State.OnSpawnRequested += HandleSpawn;
        Afterimage07State.OnBanished += HandleBanish;
    }

    private void OnDisable()
    {
        Afterimage07State.OnSpawnRequested -= HandleSpawn;
        Afterimage07State.OnBanished -= HandleBanish;
    }

    private void Update()
    {
        // 域重载后静态引用会清空，组件活着就自愈（不依赖 Awake 重跑）
        if (Instance != this) Instance = this;

        // 域重载 / 场景切换后收养仍存活的非溶解实例；确实一只都没有才清 Active
        if (current == null)
        {
            var alive = FindObjectOfType<Afterimage07Ghost>();
            if (alive != null && !alive.IsBanishing) current = alive;
            else if (Afterimage07State.Active) Afterimage07State.SetActive(false);
        }

        // 吸取音景：进入半径淡入，离开淡出，并发上限 1（独立循环源，不抢一次性音效）
        if (drainLoop != null)
        {
            if (drainSource == null)
            {
                drainSource = gameObject.AddComponent<AudioSource>();
                drainSource.clip = drainLoop;
                drainSource.loop = true;
                drainSource.volume = 0f;
                drainSource.playOnAwake = false;
            }
            bool want = Afterimage07State.Draining;
            if (want && !drainSource.isPlaying) drainSource.Play();
            float target = want ? 0.65f : 0f;
            drainSource.volume = Mathf.MoveTowards(drainSource.volume, target, Time.deltaTime * (want ? 2f : 1.25f));
            if (!want && drainSource.volume <= 0.001f) drainSource.Stop();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 生成 / 消失
    // ─────────────────────────────────────────────────────────────

    private void HandleSpawn(Vector3 doorPos, Vector3 doorForward)
    {
        // 同一时刻只保留一只（上一只若还在溶解，直接清掉）
        KillCurrent();

        // prefab 归位在 Assets/Prefab/Enemy/，由 Resources 下的配置资产持有直接引用
        var config = Resources.Load<Afterimage07Config>(configResourcePath);
        var prefab = config != null ? config.GhostPrefab : null;
        if (prefab == null) prefab = Resources.Load<GameObject>(prefabResourcePath);
        if (prefab == null)
        {
            Debug.LogError("[Afterimage07] 找不到成品 prefab：请检查 Resources/" + configResourcePath
                           + " 是否指向 Assets/Prefab/Enemy/AFTERIMAGE07_GHOST.prefab"
                           + "（可执行菜单 FYP/Afterimage07/Import And Build 重建）");
            return;
        }

        Vector3 spot;
        if (!TryFindSpawnSpot(doorPos, out spot))
        {
            Debug.LogWarning("[Afterimage07] 门附近找不到可站立落点，本次出现取消，计数已清零");
            return;
        }

        var go = Instantiate(prefab, spot, Quaternion.identity);
        go.name = "AFTERIMAGE07_GHOST";
        current = go.GetComponent<Afterimage07Ghost>();
        if (current != null) FacePlayerImmediate(current.transform);
        Afterimage07State.SetActive(true);
        PlayOneShot(appearClip);
        Debug.Log("[Afterimage07] 出现 @ " + spot.ToString("F2") + " 门 @ " + doorPos.ToString("F2"));
    }

    private void HandleBanish(Afterimage07State.BanishReason reason)
    {
        var ghosts = FindObjectsOfType<Afterimage07Ghost>();
        for (int i = 0; i < ghosts.Length; i++)
        {
            if (reason == Afterimage07State.BanishReason.CrossWorld) ghosts[i].BeginBanish();
            else Destroy(ghosts[i].gameObject);
        }
        current = null;
        PlayOneShot(banishClip);
    }

    private void KillCurrent()
    {
        // 连同正在播溶解的旧实例一起清掉，保证同一时刻最多一只
        var ghosts = FindObjectsOfType<Afterimage07Ghost>();
        for (int i = 0; i < ghosts.Length; i++)
            Destroy(ghosts[i].gameObject);
        current = null;
    }

    /// <summary>
    /// 沿玩家背后扇面在门附近 3–8 m 内挑一个视野外的落点。
    /// 电子幽灵没有实体、可以随便穿模：不做地面 / 门洞 / 交互物避让校验，
    /// 高度沿用玩家所站地面高度（之后由 Afterimage07Ghost 统一施加悬浮与浮动）。
    /// </summary>
    private bool TryFindSpawnSpot(Vector3 doorPos, out Vector3 result)
    {
        if (!PlayerRef.IsReady || PlayerRef.Camera == null)
        {
            result = Vector3.zero;
            return false;
        }

        var cam = PlayerRef.Camera;
        Vector3 feet = PlayerRef.Root.position;
        Vector3 back = Vector3.ProjectOnPlane(-cam.transform.forward, Vector3.up);
        if (back.sqrMagnitude < 0.0001f) back = -PlayerRef.Root.forward;
        back.Normalize();

        for (int d = 0; d < spawnDistances.Length; d++)
        {
            for (int a = 0; a < spawnAngles.Length; a++)
            {
                Vector3 dir = Quaternion.AngleAxis(spawnAngles[a], Vector3.up) * back;
                Vector3 probe = feet + dir * spawnDistances[d];
                probe.y = feet.y;
                if (Vector3.Distance(probe, doorPos) > maxDistanceToDoor) continue;
                if (!OutsideView(cam, probe)) continue;

                result = probe;
                return true;
            }
        }

        // 兜底：正后方 4.2 m（仍满足"视野外、门附近"）
        result = feet + back * (spawnDistances.Length > 0 ? spawnDistances[0] : 4.2f);
        result.y = feet.y;
        return true;
    }

    private static bool OutsideView(Camera cam, Vector3 point)
    {
        Vector3 vp = cam.WorldToViewportPoint(point + Vector3.up * 1.45f);
        return vp.z <= 0f || vp.x < -0.07f || vp.x > 1.07f || vp.y < -0.07f || vp.y > 1.07f;
    }

    private static void FacePlayerImmediate(Transform ghost)
    {
        if (!PlayerRef.IsReady) return;
        Vector3 flat = Vector3.ProjectOnPlane(PlayerRef.Root.position - ghost.position, Vector3.up);
        if (flat.sqrMagnitude > 0.0001f) ghost.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (clip == null) return;
        if (fxSource == null) fxSource = gameObject.AddComponent<AudioSource>();
        fxSource.PlayOneShot(clip);
    }
}
