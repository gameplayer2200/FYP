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

    [Tooltip("重量（kg）：越重移速越慢（CarryLoad；满 30kg 移速 0.55 倍）")]
    [SerializeField] private float weight = 5f;

    [Tooltip("双手件：占 1 格但 HANDS FULL——不能切格、不能捡东西，先丢下")]
    [SerializeField] private bool twoHanded = false;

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

        // 双手件占满（HANDS FULL，2026-12-16 第 2 批）：先丢下手里的东西才能捡
        if (CarryLoad.HandsFull)
        {
            HintToast.Show("双手占着——先丢下手里的东西");
            return;
        }

        // 全域共用 5 格、一格一件、同类按图标只 1 件（2026-12-16 定，照致命公司 Item Bar）。
        if (inv.HasScrapWithIcon(iconName))
        {
            HintToast.Show("同类废料只能带一件——先回收再捡");
            return;
        }
        if (inv.SlotsFull)
        {
            HintToast.Show("格子已满（" + inv.SlotCapacity + " 格）——先回收再捡");
            return;
        }
        if (!inv.AddScrap(iconName, scrapName, pointValue, gameObject, weight, twoHanded))
        {
            HintToast.Show("拿不下——先回收再捡");
            return;
        }

        // 价值显示（2026-12-16 第 2 批）：拾取提示里带上价值 / 重量 / 双手标记
        string baseHint = string.IsNullOrEmpty(pickupHint)
            ? "拾取「" + scrapName + "」"
            : pickupHint;
        HintToast.Show(baseHint + " · 价值 " + pointValue + " 点 · 重量 " + weight.ToString("0.#") + "kg"
            + (twoHanded ? " · 双手" : ""));
        // 不销毁：隐藏并记进物品栏，长按右键丢出时原样放回世界（拾取物物理化）。
        gameObject.SetActive(false);
    }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }
}
