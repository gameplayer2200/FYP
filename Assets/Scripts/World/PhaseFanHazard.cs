using UnityEngine;

/// <summary>
/// 相位风机阵列：白班抽风、夜班停转的走廊危险区。
///
/// 这是「Effect and Cause」式的互补障碍：白班风机在转，气流每 2.5 秒抽一次、
/// 停 1.6 秒；站在风区里会被持续耗电。玩家可以等间歇冲过去，也可以切夜班绕过，
/// 或者上二楼关掉总阀（<see cref="PhaseFanValve"/>）。
///
/// 为什么用位置判定而不是 Trigger：玩家是 CharacterController，没有 Rigidbody，
/// 触发事件在密集几何里不稳；直接用本地坐标盒判定更可靠。
/// </summary>
public class PhaseFanHazard : MonoBehaviour
{
    [Header("视觉")]
    [SerializeField] private GameObject[] fans;

    [Header("风区（本地坐标，相对本物体）")]
    [SerializeField] private Vector3 halfExtents = new Vector3(5.8f, 2.5f, 1.0f);

    [Header("抽风节奏")]
    [SerializeField] private float drainPerSecond = 10f;
    [Tooltip("每次抽风持续秒数")]
    [SerializeField] private float cycleOn = 2.5f;
    [Tooltip("两次抽风之间的间歇秒数")]
    [SerializeField] private float cycleOff = 1.6f;
    [SerializeField] private float hintCooldown = 7f;

    /// <summary>总阀是否已关（跨相位保留；关掉后白班风机也停）。</summary>
    public static bool Stopped { get; private set; }

    private float cycleTimer;
    private float nextHint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot() { Stopped = false; }

    /// <summary>二楼总阀调用：所有风机阵列永久停转。</summary>
    public static void StopAll() { Stopped = true; }

    private bool DayActive
    {
        get { return !Stopped && FactoryShift.Current == FactoryShift.Phase.Day; }
    }

    private bool HazardOn
    {
        get
        {
            if (!DayActive) return false;
            float period = Mathf.Max(0.1f, cycleOn + cycleOff);
            return Mathf.Repeat(cycleTimer, period) < cycleOn;
        }
    }

    private void Update()
    {
        bool day = DayActive;
        if (day) cycleTimer += Time.deltaTime;
        else cycleTimer = 0f;

        for (int i = 0; i < fans.Length; i++)
            if (fans[i] != null && fans[i].activeSelf != day)
                fans[i].SetActive(day);

        if (!HazardOn) return;

        var player = PlayerRef.Root;
        if (player == null) return;

        Vector3 local = transform.InverseTransformPoint(player.position);
        if (Mathf.Abs(local.x) > halfExtents.x) return;
        if (Mathf.Abs(local.z) > halfExtents.z) return;
        if (local.y < -0.2f || local.y > halfExtents.y) return;

        var battery = BatterySystem.Instance;
        if (battery != null && !battery.IsDead)
            battery.Drain(drainPerSecond * Time.deltaTime);

        if (Time.time >= nextHint)
        {
            nextHint = Time.time + hintCooldown;
            HintToast.Show("风机在抽风——等间歇冲过去，或切夜班上二楼关总阀", 4f);
        }
    }
}
