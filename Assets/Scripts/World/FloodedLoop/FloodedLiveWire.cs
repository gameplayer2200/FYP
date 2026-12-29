using UnityEngine;

/// <summary>
/// 水淹区环境异常「漏电水域」：配电箱合闸（<see cref="FloodedPumpState.PowerOn"/>）后，
/// 泡在一层水里的线路带电——玩家站进带电水域会持续掉电，有短暂宽限（蹚过去不吃电）和提示；
/// 主手轮转起来（<see cref="FloodedPumpState.PumpStarted"/>）泵一开、线路断电，水也退，异常解除。
///
/// 这正是水淹区「能走二楼就走二楼」的规则来源：带电区都在一层（温室 / Villa1 / Villa2 一楼），
/// 二楼是干的；真要下水也可以，别在水里停。
///
/// 判定用坐标盒而不是 Trigger（与 PhaseFanHazard 同一理由）：玩家是 CharacterController、
/// 没有 Rigidbody，触发体在密集几何里不稳；直接读 <see cref="PlayerRef.Root"/> 的脚底位置最可靠。
///
/// 与泡水的区别：泡水掉电由 <see cref="FloodedWaterDamage"/> 管，漏电由这里管；两者都在
/// 电量 <see cref="drainFloor"/>（默认 20）处停扣——水里不会把人直接扣到瘫倒。
/// 漏电依然比泡水快得多，不想掉电就离开水域。
/// </summary>
public class FloodedLiveWire : MonoBehaviour
{
    [Header("带电水域（世界坐标盒：中心点阵列 + 统一半尺寸）")]
    [Tooltip("每块带电水域的中心点（世界坐标）；x/z 定位、y 只用来做上下判定的中心")]
    [SerializeField] private Vector3[] zoneCenters = new Vector3[0];
    [Tooltip("每块水域的半尺寸（相对中心点），与 zoneCenters 一一对应；数量不足时沿用最后一项")]
    [SerializeField] private Vector3[] zoneHalfExtents = new Vector3[0];
    [Tooltip("半尺寸缺省值（zoneHalfExtents 为空时使用）")]
    [SerializeField] private Vector3 defaultHalfExtents = new Vector3(9f, 4f, 17f);

    [Header("漏电掉电")]
    [Tooltip("站在带电水域里每秒掉电（电量到 drainFloor 就停扣）")]
    [SerializeField] private float drainPerSecond = 9f;
    [Tooltip("电量降到这个值后，漏电也不再继续扣电（与泡水同一个下限）")]
    [SerializeField] private float drainFloor = 20f;
    [Tooltip("踩进水域后的宽限时间（秒）：蹚过一小段不吃电")]
    [SerializeField] private float graceSeconds = 1.0f;
    [Tooltip("提示条最短间隔（秒）")]
    [SerializeField] private float hintCooldown = 6f;

    [Header("生效条件")]
    [Tooltip("脚底水深达到这个值才算「泡在水里」（水不够深不导电）")]
    [SerializeField] private float minWaterDepth = 0.35f;
    [Tooltip("水位低于这个高度时整片水域断电（水退到楼板以下）")]
    [SerializeField] private float minWaterY = 2152.0f;

    [Header("视觉：漏电闪烁灯（可选，水面处冷青白闪）")]
    [SerializeField] private Light[] sparkLights;
    [SerializeField] private float sparkLightIntensity = 1.6f;

    [Header("世界门控")]
    [Tooltip("本世界场景名；留空则取本物体所在场景名")]
    [SerializeField] private string worldName = "";

    private float wetTime;
    private float nextHintAt;
    private bool inWater;

    private string WorldName
    {
        get { return string.IsNullOrEmpty(worldName) ? gameObject.scene.name : worldName; }
    }

    private bool PlayerHere
    {
        get
        {
            string c = WorldPresence.Current;
            return string.IsNullOrEmpty(c) || c == WorldName;
        }
    }

    /// <summary>线路是否带电：已合闸、主手轮还没转起来。</summary>
    public static bool PowerLive
    {
        get { return FloodedPumpState.PowerOn && !FloodedPumpState.PumpStarted; }
    }

    /// <summary>某世界坐标是否在某块带电水域的盒内。</summary>
    public bool InZone(Vector3 p)
    {
        for (int i = 0; i < zoneCenters.Length; i++)
        {
            Vector3 h = zoneHalfExtents != null && zoneHalfExtents.Length > 0
                ? zoneHalfExtents[Mathf.Min(i, zoneHalfExtents.Length - 1)]
                : defaultHalfExtents;
            Vector3 d = p - zoneCenters[i];
            if (Mathf.Abs(d.x) <= h.x && Mathf.Abs(d.z) <= h.z && Mathf.Abs(d.y) <= h.y)
                return true;
        }
        return false;
    }

    private void Update()
    {
        var w = FloodedWaterLevel.Instance;
        bool live = PowerLive && PlayerHere && w != null && w.CurrentY >= minWaterY;
        UpdateLights(live, w);

        if (!live || PlayerRef.Root == null)
        {
            wetTime = 0f;
            inWater = false;
            return;
        }

        Vector3 feet = PlayerRef.Root.position;
        bool standing = w.DepthAt(feet) >= minWaterDepth && InZone(feet);
        if (!standing)
        {
            wetTime = 0f;
            inWater = false;
            return;
        }

        if (!inWater)
        {
            inWater = true;
            wetTime = 0f;
            if (Time.time >= nextHintAt)
            {
                nextHintAt = Time.time + hintCooldown;
                HintToast.Show("水里带电！别停，蹚上岸去", 2.6f);
            }
        }

        wetTime += Time.deltaTime;
        if (wetTime < graceSeconds) return;

        var bat = BatterySystem.Instance;
        if (bat == null || bat.IsDead) return;
        // 掉电到 drainFloor 就停：漏电只扣「下限以上」的那部分，不会把电量扣光
        if (bat.Battery > drainFloor)
        {
            float room = Mathf.Max(0f, bat.Battery - drainFloor);
            float amount = Mathf.Min(drainPerSecond * Time.deltaTime, room);
            if (amount > 0f) bat.Drain(amount);
        }

        if (Time.time >= nextHintAt)
        {
            nextHintAt = Time.time + hintCooldown;
            HintToast.Show("水里带电——快离开水域", 2.6f);
        }
    }

    private void UpdateLights(bool live, FloodedWaterLevel w)
    {
        if (sparkLights == null) return;
        for (int i = 0; i < sparkLights.Length; i++)
        {
            var l = sparkLights[i];
            if (l == null) continue;
            if (!live || zoneCenters.Length == 0)
            {
                if (l.enabled) l.enabled = false;
                continue;
            }
            if (!l.enabled) l.enabled = true;

            Vector3 c = zoneCenters[Mathf.Min(i, zoneCenters.Length - 1)];
            float y = (w != null ? w.CurrentY : c.y) + 0.4f;
            l.transform.position = new Vector3(c.x, y, c.z);
            // 电流闪烁：Perlin 噪声 + 偶发尖峰（越闪越像漏电，不是匀速呼吸灯）
            float t = Time.time * 6.5f + i * 1.7f;
            float flick = Mathf.PerlinNoise(t, i * 0.37f);
            float spike = Mathf.PerlinNoise(t * 3.1f, -i * 0.21f) > 0.72f ? 1.35f : 1f;
            l.intensity = sparkLightIntensity * (0.35f + 0.65f * flick) * spike;
        }
    }
}
