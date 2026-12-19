using System.Collections;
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

    [Tooltip("双手件：占 1 格但 HANDS FULL——选中时不能捡东西（切格与丢下正常）")]
    [SerializeField] private bool twoHanded = false;

    [Tooltip("拾取提示（留空用默认文案）")]
    [SerializeField] private string pickupHint = "";

    [Header("物理拾取 / 丢弃")]
    [Tooltip("拾取音效（空 = 不播）")]
    [SerializeField] private AudioClip pickupClip;
    [Tooltip("落地碰撞音效（空 = 不播）")]
    [SerializeField] private AudioClip impactClip;
    [Tooltip("拾取时物件飞向镜头的时间（秒）")]
    [SerializeField] private float pickupFlyTime = 0.2f;
    [Tooltip("丢下后多久才能再次捡起（秒）")]
    [SerializeField] private float dropInteractDelay = 0.35f;

    private bool picking;
    private float nextInteractAt;
    private bool impactArmed;

    // 杂物散落在厂房里，比精致道具更需要宽容的触及范围：1.6m 要贴脸且低头瞄，
    // 实机几乎捡不到（2026-12-09）。放宽到 2.6m（仍受 InteractionRunner 全局上限 3.2m 约束）。
    public float InteractionRange { get { return 2.6f; } }

    public Transform GetInteractionPoint() { return transform; }

    public void Interact(GameObject player)
    {
        if (picking || Time.time < nextInteractAt) return;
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

        // 物理拾取：先退出交互、关掉碰撞，把物件平滑吸到镜头前再隐藏。
        picking = true;
        InteractionRegistry.Unregister(this);
        foreach (var col in GetComponentsInChildren<Collider>(true))
            if (col != null) col.enabled = false;
        var rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.isKinematic = true; }

        PlayClip(pickupClip != null ? pickupClip : impactClip, transform.position, 0.55f, 1.15f + Random.Range(-0.05f, 0.05f));
        NoiseBus.Emit(transform.position, Mathf.Clamp01(0.25f + weight * 0.02f));
        StartCoroutine(PickupFly(player));
    }

    private IEnumerator PickupFly(GameObject player)
    {
        Transform cam = PlayerRef.Camera != null ? PlayerRef.Camera.transform
            : (player != null ? player.transform : null);
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        Vector3 targetPos = startPos;
        Quaternion targetRot = startRot;
        if (cam != null)
        {
            targetPos = cam.position + cam.forward * 0.55f - cam.up * 0.12f;
            targetRot = cam.rotation;
        }

        float t = 0f;
        float dur = Mathf.Max(0.01f, pickupFlyTime);
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            float e = Mathf.Clamp01(t);
            e = e * e;   // 先慢后快的吸入感
            transform.position = Vector3.Lerp(startPos, targetPos, e);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, e);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    /// <summary>由 Inventory.ReturnToWorld 在丢回世界后调用：复位拾取中途状态并重新登记交互。</summary>
    public void NotifyReturnedToWorld()
    {
        StopAllCoroutines();
        picking = false;
        nextInteractAt = Time.time + dropInteractDelay;
        impactArmed = true;
        foreach (var col in GetComponentsInChildren<Collider>(true))
            if (col != null) col.enabled = true;
        InteractionRegistry.Register(this);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!impactArmed) return;
        float speed = collision.relativeVelocity.magnitude;
        if (speed < 1.2f) return;
        impactArmed = false;

        Vector3 at = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        float loud = Mathf.Clamp01(0.35f + weight * 0.035f);
        PlayClip(impactClip, at, Mathf.Lerp(0.45f, 0.85f, loud), 0.9f + Random.Range(-0.08f, 0.08f));
        NoiseBus.Emit(at, loud);
    }

    private static void PlayClip(AudioClip clip, Vector3 pos, float volume, float pitch)
    {
        if (clip == null) return;
        var go = new GameObject("ScrapSfx");
        go.transform.position = pos;
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 1.5f;
        src.maxDistance = 24f;
        src.volume = volume;
        src.pitch = pitch;
        src.Play();
        Destroy(go, clip.length / Mathf.Max(0.1f, Mathf.Abs(pitch)) + 0.1f);
    }

    private void OnEnable() { if (!picking) InteractionRegistry.Register(this); }
    private void OnDisable() { picking = false; InteractionRegistry.Unregister(this); }
}
