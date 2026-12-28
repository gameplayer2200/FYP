using UnityEngine;

/// <summary>
/// 立式休眠舱舱盖交互：按 E 绕左侧铰链关节（Pod_Canopy_Hinge）平滑开合舱门。
/// 铰链 Empty 的本地 Y 轴 = 竖直转轴，openAngle 为开舱目标角度（0 = 闭合）。
/// </summary>
public class HibernationPodDoor : MonoBehaviour, IInteractable
{
    [Header("关节引用（留空则按名字自动查找子物体）")]
    [SerializeField] private Transform hinge;
    [SerializeField] private Transform interactionPoint;

    [Header("开合参数")]
    [Tooltip("开舱时铰链的本地 Y 轴旋转角度（度），0 为闭合状态")]
    [SerializeField] private float openAngle = -105f;
    [SerializeField] private float duration = 1.4f;
    [SerializeField] private float interactionRange = 3f;

    private float closedY;
    private float currentT;      // 0 = 闭合，1 = 全开
    private float targetT;       // 目标开合插值
    private bool isOpen;
    private InteractionLabel label;

    public bool IsOpen { get { return isOpen; } }

    private void Awake()
    {
        ResolveRefs();
    }

    private void OnEnable()
    {
        ResolveRefs();
        InteractionRegistry.Register(this);
        RefreshLabel();
        RestartHooks.OnRestartTeleport += HandleRestartTeleport;
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        RestartHooks.OnRestartTeleport -= HandleRestartTeleport;
    }

    private void ResolveRefs()
    {
        if (hinge == null)
        {
            var t = FindDeepChild(transform, "Pod_Canopy_Hinge");
            if (t != null) hinge = t;
        }
        if (hinge != null && closedY == 0f && !isOpen)
        {
            Vector3 e = hinge.localEulerAngles;
            closedY = Mathf.Repeat(e.y + 180f, 360f) - 180f;
        }
        if (label == null) label = GetComponent<InteractionLabel>();
        if (label == null) label = gameObject.AddComponent<InteractionLabel>();
    }

    private static Transform FindDeepChild(Transform root, string childName)
    {
        foreach (Transform child in root)
        {
            if (child.name == childName) return child;
            var found = FindDeepChild(child, childName);
            if (found != null) return found;
        }
        return null;
    }

    private void Update()
    {
        if (hinge == null || Mathf.Approximately(currentT, targetT)) return;
        currentT = Mathf.MoveTowards(currentT, targetT, Time.deltaTime / Mathf.Max(0.05f, duration));
        float k = currentT * currentT * (3f - 2f * currentT); // smoothstep
        Vector3 e = hinge.localEulerAngles;
        hinge.localEulerAngles = new Vector3(e.x, closedY + openAngle * k, e.z);
    }

    private void RefreshLabel()
    {
        if (label != null) label.Text = isOpen ? "关闭舱盖" : "打开舱盖";
    }

    public Transform GetInteractionPoint()
    {
        return interactionPoint != null ? interactionPoint : transform;
    }

    public float InteractionRange { get { return interactionRange; } }

    public void Interact(GameObject player)
    {
        isOpen = !isOpen;
        targetT = isOpen ? 1f : 0f;
        RefreshLabel();
    }

    /// <summary>玩家瘫倒后从本舱重启：舱盖复位到闭合（与开局一致）。</summary>
    private void HandleRestartTeleport(Transform anchor)
    {
        if (anchor == null) return;
        if (!anchor.IsChildOf(transform) && anchor.name != "HibernationPod_RestartAnchor") return;
        isOpen = false;
        currentT = 0f;
        targetT = 0f;
        if (hinge != null)
        {
            Vector3 e = hinge.localEulerAngles;
            hinge.localEulerAngles = new Vector3(e.x, closedY, e.z);
        }
        RefreshLabel();
    }
}
