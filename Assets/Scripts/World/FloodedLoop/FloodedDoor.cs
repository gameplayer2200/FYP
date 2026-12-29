using UnityEngine;

/// <summary>
/// 水淹区的普通门：按 E 绕合页（本物体枢轴，本地 Y 轴）平滑开合。
/// 门板网格的本地 X 从「-宽..≈0」（枢轴在门边），所以直接绕本物体本地 Y 轴旋转即可；
/// 打开时按玩家所在一侧选择摆向（往远离玩家的一侧甩开，避免门板拍脸）。
/// 传送门（anywhere-door-*）自带 AnywhereDoor，不挂本组件。
/// </summary>
public class FloodedDoor : MonoBehaviour, IInteractable
{
    [Header("开合参数")]
    [Tooltip("门打开时绕本地 Y 轴旋转的角度（度）：正值把门板甩向本地 +Z，负值甩向 -Z")]
    [SerializeField] private float openAngle = 90f;
    [Tooltip("开合动画时长（秒）")]
    [SerializeField] private float duration = 0.55f;
    [Tooltip("交互距离（米）——全局上限 InteractionRunner.maxInteractionRange 还会再截断")]
    [SerializeField] private float interactionRange = 2.8f;

    [Header("提示文案")]
    [SerializeField] private string openHint = "开门";
    [SerializeField] private string closeHint = "关门";

    private Quaternion closedRot;
    private bool hasClosedRot;
    private bool isOpen;
    private float currentT;
    private float targetT;
    private float openSign = 1f;
    private InteractionLabel label;
    private Transform interactionPoint;

    [Tooltip("交互锚点在门底以上多高（米）——太低/太高会让准心角度判定跑偏")]
    [SerializeField] private float interactionHeight = 1.1f;

    public bool IsOpen { get { return isOpen; } }

    private void Awake() { CaptureClosed(); EnsurePoint(); }

    private void OnEnable()
    {
        CaptureClosed();
        EnsurePoint();
        InteractionRegistry.Register(this);
        RefreshLabel();
    }

    private void EnsurePoint()
    {
        if (interactionPoint != null) return;
        var t = transform.Find("__InteractPoint");
        if (t == null)
        {
            var go = new GameObject("__InteractPoint");
            t = go.transform;
            t.SetParent(transform, false);
        }
        t.localPosition = new Vector3(0f, interactionHeight, 0f);
        t.localRotation = Quaternion.identity;
        interactionPoint = t;
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
    }

    private void CaptureClosed()
    {
        if (hasClosedRot) return;
        closedRot = transform.localRotation;
        hasClosedRot = true;
    }

    private void Update()
    {
        if (Mathf.Approximately(currentT, targetT)) return;
        currentT = Mathf.MoveTowards(currentT, targetT, Time.deltaTime / Mathf.Max(0.05f, duration));
        float k = currentT * currentT * (3f - 2f * currentT); // smoothstep
        transform.localRotation = closedRot * Quaternion.Euler(0f, openAngle * openSign * k, 0f);
    }

    private void RefreshLabel()
    {
        if (label == null) label = GetComponent<InteractionLabel>();
        if (label == null) label = gameObject.AddComponent<InteractionLabel>();
        if (label != null) label.Text = isOpen ? closeHint : openHint;
    }

    public Transform GetInteractionPoint() { return interactionPoint != null ? interactionPoint : transform; }

    public float InteractionRange { get { return interactionRange; } }

    public void Interact(GameObject player)
    {
        isOpen = !isOpen;
        if (isOpen)
        {
            Vector3 pos = player != null ? player.transform.position : transform.position;
            Vector3 local = transform.InverseTransformPoint(pos);
            // 玩家在本地 +Z 侧 → 门板甩向 -Z（负角）；反之甩向 +Z
            openSign = local.z > 0f ? -1f : 1f;
        }
        targetT = isOpen ? 1f : 0f;
        RefreshLabel();
    }
}
