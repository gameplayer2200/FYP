using UnityEngine;

/// <summary>
/// 异常物拾取物：层域中要回收的目标物（记忆核心软盘等）。E 拾取入随身收容，
/// 带回实验室收容台（SpecimenDeposit）入账才算收益。
/// 模型建议：Art/Props/RandomObjects/floppydisk。
/// </summary>
public class SpecimenPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private string pickupHint = "异常物已封盒 · 回实验室收容入档";
    [Tooltip("缓慢自转（已按需求默认关闭：所有拾取物都不做旋转提示）")]
    [SerializeField] private bool spin = false;

    [Header("收容档案（图鉴条目，留空显示\"未登记异常物\"）")]
    [SerializeField] private string specimenName = "";
    [Tooltip("行为记录——一句话环境叙事")]
    [SerializeField] private string flavor = "";

    private bool scanUploaded;   // 扫描上传图鉴只传一次（2026-12-16 第 2 批）

    private void Update()
    {
        if (spin) transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
    }

    // 拾取范围刻意收紧到"贴近才提示"：2.5m 时离得老远就弹 [E]，实机偏早（2026-10-18）。
    [SerializeField] private float reach = 1.5f;
    public float InteractionRange { get { return reach; } }

    public Transform GetInteractionPoint() { return transform; }

    public string SpecimenName => specimenName;
    // 层域可在封盒前接管一次交互。完成时仍走原有容量、双手及同名检查。
    public System.Func<SpecimenPickup, bool> Inspect { get; set; }

    public void Interact(GameObject player)
    {
        if (Inspect != null && Inspect(this)) return;
        Collect();
    }

    public void Collect()
    {
        if (Inventory.Instance == null) return;
        if (CarryLoad.HandsFull)
        {
            HintToast.Show("双手占着——先丢下手里的东西");
            return;
        }
        var arch = new Inventory.SpecimenArch { name = specimenName, flavor = flavor };

        // 一格一件、同名只 1 件、五格已满就捡不了（2026-12-16 定）。
        if (!string.IsNullOrEmpty(specimenName) && Inventory.Instance.HasSpecimenNamed(specimenName))
        {
            HintToast.Show("同名异常物已经在盒里了");
            return;
        }
        if (Inventory.Instance.SlotsFull)
        {
            HintToast.Show("五格已满——先腾出一格", 2.4f);
            return;
        }
        if (!Inventory.Instance.AddSpecimen(arch, gameObject))
        {
            HintToast.Show("异常物盒已经装不下这一件了", 2.2f);
            return;
        }
        HintToast.Show(string.IsNullOrEmpty(specimenName)
            ? pickupHint
            : "异常物「" + specimenName + "」已封盒 · 收容台入档");
        // 不销毁：隐藏并记进物品栏，丢出时原样放回世界（拾取物物理化）。
        gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        InteractionRegistry.Register(this);
        ScanPulse.OnPulse += HandleScanPulse;
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        ScanPulse.OnPulse -= HandleScanPulse;
    }

    /// <summary>
    /// 扫描上传图鉴（2026-12-16 第 2 批，照致命公司）：扫描波扫到本异常物 → 不等收容台入账，
    /// 直接把它记进图鉴（原因：图鉴原本只认收容台入账，扫到新实体也该上传）。
    /// </summary>
    private void HandleScanPulse(Vector3 origin, float radius)
    {
        if (scanUploaded) return;
        if (string.IsNullOrEmpty(specimenName)) return;
        if (Vector3.Distance(transform.position, origin) > radius) return;
        if (Inventory.Instance == null) return;

        if (Inventory.Instance.UploadScanned(new Inventory.SpecimenArch { name = specimenName, flavor = flavor }))
        {
            scanUploaded = true;
            HintToast.Show("扫描上传图鉴：" + specimenName, 3f);
        }
    }
}
