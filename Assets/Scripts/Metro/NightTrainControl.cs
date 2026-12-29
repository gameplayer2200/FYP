using UnityEngine;

/// <summary>交互中枢统一分发 E。轨旁隔离栏两侧可相距不足两米，登车前不能隔窗操作车内机关。</summary>
[RequireComponent(typeof(InteractionLabel))]
public sealed class NightTrainControl : MonoBehaviour, IInteractable, IInteractionPriority
{
    internal enum Kind { Board, Exit, Seat, Case, Cab, Notice }
    internal NightTrain owner;
    internal Kind action;
    internal int index;
    internal InteractionLabel label;
    public float InteractionRange => 2.2f;

    // 三个驾驶键在同一排。瞄准框的滞回半径会重叠，优先选最靠近准心的键。
    public int InteractionPriority
    {
        get
        {
            if (action != Kind.Cab || !PlayerRef.Camera) return 0;
            var eye = PlayerRef.Camera.transform;
            var heading = (transform.position - eye.position).normalized;
            return Mathf.RoundToInt(Vector3.Dot(eye.forward, heading) * 1000) - 1000;
        }
    }

    public Transform GetInteractionPoint()
    {
        if (!owner || WorldPresence.Current != MetroReverse.World ||
            owner.Inside == (action == Kind.Board)) return null;
        return transform;
    }

    void OnEnable() => InteractionRegistry.Register(this);
    void OnDisable() => InteractionRegistry.Unregister(this);

    public void Interact(GameObject player)
    {
        // 交互中枢会短暂保留上一个目标。换侧后即使连按也不能隔墙开锁或反复上下车。
        if (!isActiveAndEnabled || !GetInteractionPoint() || !PlayerRef.IsReady ||
            (PlayerRef.Root.position - transform.position).sqrMagnitude > 2.5f * 2.5f) return;
        owner.Use(this);
    }
}
