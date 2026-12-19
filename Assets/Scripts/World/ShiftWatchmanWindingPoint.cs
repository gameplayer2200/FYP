using UnityEngine;

/// <summary>
/// 发条更夫背后的上弦钥匙交互点：只有玩家绕到它背后、靠近、还没跪下时才登记为可交互；
/// 按 E 拧紧发条 → ShiftWatchmanState.TryWind 定身。
/// </summary>
public class ShiftWatchmanWindingPoint : MonoBehaviour, IInteractable
{
    [SerializeField] private float interactionRange = 2.4f;
    [Tooltip("玩家方向与怪物背后方向的点积下限（>0 = 在背后，1 = 正后方）")]
    [SerializeField] private float behindDot = 0.10f;
    [Tooltip("玩家与怪物允许的最大垂直高度差（米）")]
    [SerializeField] private float maxHeightDelta = 3f;

    private ShiftWatchmanState state;
    private bool registered;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }

    private void Awake()
    {
        state = GetComponentInParent<ShiftWatchmanState>();
    }

    private void OnDisable()
    {
        if (registered)
        {
            InteractionRegistry.Unregister(this);
            registered = false;
        }
    }

    private void Update()
    {
        bool ok = state != null && !state.IsDead && !state.IsStunned;
        if (ok)
        {
            Transform p = PlayerRef.Root;
            if (p == null)
            {
                ok = false;
            }
            else
            {
                Vector3 to = p.position - state.transform.position;
                float dy = Mathf.Abs(to.y);
                to.y = 0f;
                float dist = to.magnitude;
                Vector3 back = -state.transform.forward;
                ok = dist > 0.05f
                    && dist <= interactionRange + 0.5f
                    && dy <= maxHeightDelta
                    && Vector3.Dot(to / dist, back) >= behindDot;
            }
        }

        if (ok == registered) return;
        registered = ok;
        if (ok) InteractionRegistry.Register(this);
        else InteractionRegistry.Unregister(this);
    }

    public void Interact(GameObject player)
    {
        if (state != null) state.TryWind();
    }
}
