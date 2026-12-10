using UnityEngine;

/// <summary>
/// 可回收废料拾取物：**没有任何功能**，唯一用途是带回收容台兑换成回收点数。
///
/// 与既有拾取物的差别：
///   · <see cref="HeldItem"/> 授予能力（手电筒/万用表/探测器/提示板）；
///   · <see cref="SpecimenPickup"/> 是异常物，带图鉴档案；
///   · 本组件只是「杂物」——金属罐、工具、碎料一类，捡起来计一件随身废料，
///     到收容台（SpecimenDeposit）一起兑换点数。图鉴里不留档。
///
/// 拾取范围与其它拾取物一致（贴近才提示）；准心瞄准高亮由 InteractionRunner 按
/// 类型名含 "Pickup" 自动识别，无需额外接线。
/// </summary>
public class ScrapPickup : MonoBehaviour, IInteractable
{
    [Tooltip("显示名——提示里用，例如「锈蚀铁罐」「断裂扳手」")]
    [SerializeField] private string scrapName = "废料";

    [Tooltip("单件兑换点数（到收容台回收时才结算）")]
    [SerializeField] private int pointValue = 5;

    [Tooltip("物品栏图标键（Resources/UI/Icons 下的文件名，如 scrap）")]
    [SerializeField] private string iconName = "scrap";

    [Tooltip("拾取提示（留空用默认文案）")]
    [SerializeField] private string pickupHint = "";

    // 杂物散落在厂房里，比精致道具更需要宽容的触及范围：1.6m 要贴脸且低头瞄，
    // 实机几乎捡不到（2026-12-09）。放宽到 2.6m（仍受 InteractionRunner 全局上限 3.2m 约束）。
    public float InteractionRange { get { return 2.6f; } }

    public Transform GetInteractionPoint() { return transform; }

    public void Interact(GameObject player)
    {
        var inv = Inventory.Instance;
        if (inv == null) return;

        if (!inv.AddScrap(iconName, scrapName, pointValue))
        {
            HintToast.Show("随身废料已满（" + inv.ScrapCapacity + " 件）——先回收再捡");
            return;
        }

        HintToast.Show(string.IsNullOrEmpty(pickupHint)
            ? "拾取「" + scrapName + "」——带回收容台兑换点数"
            : pickupHint);
        Destroy(gameObject);
    }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }
}
