using System.Collections;
using UnityEngine;

/// <summary>
/// 别墅二层的排水泵手轮：水淹区水位涨到淹没一层之后，玩家被赶到这里。
/// 按 E 转动手轮 → <see cref="FloodedWaterLevel.Lower"/>，水面按 drainSpeed 降到低水位，
/// 温室（保险箱 / 锁孔 / 传送门）与别墅一层（任务道具）才重新露出水面。
///
/// 设计约束：
/// - 只读 FloodedWaterLevel，不碰共用脚本；
/// - 一次性启动：转起来后手轮会锁住，避免反复按 E 把水位来回切；
/// - 排水到底后再按 E 只给提示。
/// </summary>
public class FloodedDrainValve : MonoBehaviour, IInteractable
{
    [Header("引用")]
    [Tooltip("水位组件；留空则运行时找 FloodedWaterLevel.Instance")]
    [SerializeField] private FloodedWaterLevel water;

    [Tooltip("手轮（可选）。交互成功后会绕它的本地 Z 轴转几圈")]
    [SerializeField] private Transform wheel;

    [Tooltip("手轮转动速度（度/秒）")]
    [SerializeField] private float wheelSpinSpeed = 420f;

    [Tooltip("手轮匀速转多少秒")]
    [SerializeField] private float wheelSpinTime = 1.6f;

    [Header("文案")]
    [Tooltip("启动排水的提示")]
    [SerializeField] private string activateHint = "手轮咬合着转了几圈，排水泵启动了——水位开始下降";

    [Tooltip("已经启动过再按 E 的提示")]
    [SerializeField] private string alreadyHint = "排水泵已经在转了";

    [Tooltip("水位已经降到底时的提示")]
    [SerializeField] private string drainedHint = "水位已经见底了";

    [Tooltip("排水泵没电时（FloodedPumpState.PowerOn 为假）的提示")]
    [SerializeField] private string noPowerHint = "手轮空转——排水泵没电，得先把配电箱修好";

    [Tooltip("旁通阀还没关时（FloodedPumpState.BypassClosed 为假）的提示")]
    [SerializeField] private string bypassOpenHint = "手轮咬不动——管路还在泄压，先关掉旁通阀";

    private bool started;
    private bool spinning;

    public float InteractionRange { get { return 2.2f; } }

    public Transform GetInteractionPoint() { return transform; }

    public void Interact(GameObject player)
    {
        if (water == null) water = FloodedWaterLevel.Instance;
        if (water == null)
        {
            HintToast.Show("手轮空转——排水泵没接上");
            return;
        }

        if (started)
        {
            HintToast.Show(water.CurrentY <= water.LowY + 0.05f ? drainedHint : alreadyHint);
            return;
        }

        // 多步解密闸门：保险丝 → 配电箱合闸 → 旁通阀关死 → 手轮才转得动
        if (!FloodedPumpState.PowerOn)
        {
            HintToast.Show(noPowerHint, 3f);
            return;
        }
        if (!FloodedPumpState.BypassClosed)
        {
            HintToast.Show(bypassOpenHint, 3f);
            return;
        }

        if (water.CurrentY <= water.LowY + 0.05f)
        {
            started = true;
            FloodedPumpState.MarkPumpStarted();
            HintToast.Show(drainedHint);
            return;
        }

        started = true;
        FloodedPumpState.MarkPumpStarted();
        water.Lower();
        HintToast.Show(activateHint, 3.5f);
        if (wheel != null && !spinning) StartCoroutine(SpinWheel());
    }

    private IEnumerator SpinWheel()
    {
        spinning = true;
        float t = 0f;
        while (t < wheelSpinTime)
        {
            t += Time.deltaTime;
            wheel.Rotate(0f, 0f, wheelSpinSpeed * Time.deltaTime, Space.Self);
            yield return null;
        }
        spinning = false;
    }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }
}
