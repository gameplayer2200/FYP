using UnityEngine;

/// <summary>
/// 发条更夫提灯的交互点：只在它血量耗尽跪下且提灯未被拿走时登记；按 E 取走提灯。
/// </summary>
public class ShiftWatchmanLanternPoint : MonoBehaviour, IInteractable
{
    [SerializeField] private float interactionRange = 2.6f;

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
        bool ok = state != null && state.IsDead && !state.LanternTaken;
        if (ok == registered) return;
        registered = ok;
        if (ok) InteractionRegistry.Register(this);
        else InteractionRegistry.Unregister(this);
    }

    public void Interact(GameObject player)
    {
        if (state != null) state.TryTakeLantern(player);
    }
}
