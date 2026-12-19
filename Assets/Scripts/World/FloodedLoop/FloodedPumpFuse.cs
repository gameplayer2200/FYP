using UnityEngine;

/// <summary>
/// 排水泵的保险丝：放在二层北侧房间的工具台上，E 拾取后登记 <see cref="FloodedPumpState.HasFuse"/>。
/// 与 FloodedKeyItem 一样「拾取即消失」；不是异常物、不进收容图鉴、瘫倒也不会丢。
/// </summary>
public class FloodedPumpFuse : MonoBehaviour, IInteractable
{
    [Tooltip("拾取时的提示")]
    [SerializeField] private string pickupHint = "拿到一枚保险丝——去配电箱把它装上";

    [Tooltip("已经拿过再按 E 的提示")]
    [SerializeField] private string alreadyHint = "保险丝已经在你手里了";

    [Tooltip("拾取后是否隐藏本物体")]
    [SerializeField] private bool hideOnPickup = true;

    public float InteractionRange { get { return 2.0f; } }

    public Transform GetInteractionPoint() { return transform; }

    public void Interact(GameObject player)
    {
        if (FloodedPumpState.HasFuse)
        {
            HintToast.Show(alreadyHint);
            return;
        }

        FloodedPumpState.GiveFuse();
        HintToast.Show(pickupHint, 3f);
        if (hideOnPickup) gameObject.SetActive(false);
    }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }

    /// <summary>缓慢自转，提示「这个东西可以拿」。</summary>
    private void Update()
    {
        transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
    }
}
