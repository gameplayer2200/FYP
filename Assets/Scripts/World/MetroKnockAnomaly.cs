using System.Collections;
using UnityEngine;

/// <summary>
/// Metro 异常「归途敲击」（World）：
/// 当玩家在 Metro 站且归途门关闭时，门板背后偶尔传来三下沉闷的 3D 敲门声与门板微抖；
/// 若在随后 30 秒空间错位窗口内穿门回实验室，玩家落点会被 CharacterController 温和侧推约 1.8m
/// （零修改 PortalWindow / AnywhereDoor 核心代码）。
/// </summary>
public class MetroKnockAnomaly : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private MetroBlackout blackout;
    [SerializeField] private AnywhereDoor targetDoor;
    [SerializeField] private AudioSource knockSource;
    [SerializeField] private AudioClip knockClip;

    [Header("触发节奏")]
    [SerializeField] private float firstDelay = 65f;
    [SerializeField] private float minInterval = 105f;
    [SerializeField] private float maxInterval = 185f;
    [SerializeField] private float minTriggerDist = 3.0f;
    [SerializeField] private float maxTriggerDist = 34.0f;
    [SerializeField] private float shiftWindowSeconds = 30f;
    [SerializeField] private float lateralNudgeMeters = 1.8f;

    private float nextIn;
    private float windowUntil = -1f;
    private bool knocking;
    private bool wasInHome;
    private bool nudging;

    public bool IsWindowActive { get { return Time.time <= windowUntil; } }

    private void Awake()
    {
        ResolveDoor();
    }

    private void OnEnable()
    {
        ResolveDoor();
        wasInHome = WorldPresence.InHome;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        knocking = false;
        nudging = false;
    }

    private void ResolveDoor()
    {
        if (targetDoor != null) return;
        var myScene = gameObject.scene;
        foreach (var d in FindObjectsOfType<AnywhereDoor>(true))
        {
            if (d.gameObject.scene != myScene) continue;
            var pw = d.GetComponentInParent<PortalWindow>();
            if (pw != null && pw.name.IndexOf("Metro", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                targetDoor = d;
                return;
            }
        }
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (targetDoor == null) ResolveDoor();

        // 检测从 Metro 穿门回实验室的上升沿：若仍在错位窗口内，执行温和侧推
        bool inHome = WorldPresence.InHome;
        if (inHome && !wasInHome && Time.time <= windowUntil && !nudging)
        {
            windowUntil = -1f;
            StartCoroutine(LateralNudgeRoutine());
        }
        wasInHome = inHome;

        if (knocking || blackout == null || !blackout.PlayerInZone || targetDoor == null) return;
        if (targetDoor.IsOpen) return;

        var player = PlayerRef.Root;
        if (player == null) return;
        float dist = Vector3.Distance(player.position, targetDoor.transform.position);
        if (dist < minTriggerDist || dist > maxTriggerDist) return;

        if (nextIn <= 0f) nextIn = firstDelay + Random.Range(0f, 35f);
        nextIn -= Time.deltaTime;
        if (nextIn <= 0f)
        {
            nextIn = Random.Range(minInterval, maxInterval);
            TriggerNow();
        }
    }

    /// <summary>立刻触发一次三连敲门（也供 Play 测试直接驱动）。</summary>
    public void TriggerNow()
    {
        if (knocking || targetDoor == null || targetDoor.IsOpen) return;
        StartCoroutine(KnockRoutine());
    }

    private IEnumerator KnockRoutine()
    {
        knocking = true;
        Transform leaf = targetDoor.transform;

        // 把声源摆到门后方 0.6m，营造「门对面有人在敲」的空间感
        if (knockSource != null)
        {
            var portalRoot = targetDoor.GetComponentInParent<PortalWindow>();
            Transform refT = portalRoot != null ? portalRoot.transform : leaf;
            knockSource.transform.position = refT.position + refT.forward * 0.6f + Vector3.up * 1.3f;
        }

        float[] gaps = { 0f, 0.42f, 0.50f };
        for (int i = 0; i < gaps.Length; i++)
        {
            if (gaps[i] > 0f) yield return new WaitForSeconds(gaps[i]);
            if (targetDoor == null || targetDoor.IsOpen) break;

            if (knockSource != null && knockClip != null) knockSource.PlayOneShot(knockClip, 0.95f);
            NoiseBus.Emit(leaf.position, 0.6f);

            // 仅在关门态做极短微抖，随后立刻复原，绝不干扰 AnywhereDoor 旋转基准
            Quaternion baseRot = leaf.localRotation;
            float elapsed = 0f;
            const float shakeDur = 0.14f;
            while (elapsed < shakeDur && !targetDoor.IsOpen)
            {
                elapsed += Time.deltaTime;
                float k = 1f - elapsed / shakeDur;
                float jitter = Mathf.Sin(elapsed * 90f) * 1.6f * k;
                leaf.localRotation = baseRot * Quaternion.Euler(0f, 0f, jitter);
                yield return null;
            }
            if (!targetDoor.IsOpen) leaf.localRotation = baseRot;
        }

        windowUntil = Time.time + shiftWindowSeconds;
        TensionMeter.Add(0.10f);

        var player = PlayerRef.Root;
        if (player != null && Vector3.Distance(player.position, leaf.position) <= 20f)
            HintToast.Show("……归途门后面，刚才有人敲了三下？", 3.2f);

        knocking = false;
    }

    private IEnumerator LateralNudgeRoutine()
    {
        nudging = true;
        yield return null; // 等传送后的首帧稳定
        var cc = PlayerRef.Controller;
        var root = PlayerRef.Root;
        if (cc != null && root != null && cc.enabled)
        {
            Vector3 side = root.right;
            side.y = 0f;
            if (side.sqrMagnitude < 0.001f) side = Vector3.right;
            side.Normalize();
            if (Random.value < 0.5f) side = -side;

            const float dur = 0.32f;
            float e = 0f;
            while (e < dur)
            {
                float dt = Time.deltaTime;
                e += dt;
                float step = (lateralNudgeMeters / dur) * dt;
                if (cc != null && cc.enabled) cc.Move(side * step);
                yield return null;
            }
            CameraShake.Impulse(0.05f, 0.35f, 18f);
            HintToast.Show("门后的空间好像错开了半步……", 3f);
        }
        nudging = false;
    }
}
