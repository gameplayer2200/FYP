using UnityEngine;

/// <summary>
/// 班次闸门的提示件：只负责「靠近时提示 + 门楣警示灯」，**本身不是可交互物**。
///
/// 早先实现成 IInteractable 挂在闸门根上，结果整片门框都会被准心标成「可互动」，
/// 玩家按 E 只得到一句提示（2026-12-10 用户反馈）。现在改成走近自动提示：
/// 不在交互中枢登记，也不加 InteractionLabel，门框就只是门框。
/// </summary>
public class ShiftBarrierHint : MonoBehaviour
{
    [Tooltip("提示文案")]
    [SerializeField] private string hint = "夜班这道闸门锁死了——换到白班，从敞开的另一侧绕过去";
    [Tooltip("玩家走到多近时提示（米）")]
    [SerializeField] private float triggerRadius = 4f;
    [Tooltip("同一提示的最短重复间隔（秒）")]
    [SerializeField] private float repeatCooldown = 15f;

    private float nextHintAt;

    /// <summary>
    /// 门楣上一盏暗红警示灯：夜里厂房很黑，没有它玩家只会看到"一块黑"，
    /// 分不清是锁死的门还是没加载的区域。
    /// </summary>
    private void Awake()
    {
        var go = new GameObject("barrier_lamp");
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 2.6f, 0.8f);
        var lamp = go.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.range = 10f;
        lamp.intensity = 1.1f;
        lamp.color = new Color(1f, 0.28f, 0.18f);
        lamp.shadows = LightShadows.None;
        lamp.cullingMask = ~0;
    }

    private void Update()
    {
        var root = PlayerRef.Root;
        if (root == null || Time.unscaledTime < nextHintAt) return;
        if (Vector3.Distance(root.position, transform.position) > triggerRadius) return;

        nextHintAt = Time.unscaledTime + repeatCooldown;
        HintToast.Show(hint, 4f);
    }
}
