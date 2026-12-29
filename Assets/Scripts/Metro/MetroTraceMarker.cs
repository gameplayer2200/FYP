using UnityEngine;

/// <summary>这两种痕迹只能检查，没有拾取、交付和扫描权。沿用全局 E 键分发。</summary>
[RequireComponent(typeof(InteractionLabel))]
public sealed class MetroTraceMarker : MonoBehaviour, IInteractable, IInteractionPriority
{
    System.Action inspect;
    public int InteractionPriority => 1;
    public float InteractionRange => 2.6f;
    public Transform GetInteractionPoint() => transform;

    public void Bind(string hint, System.Action onInspect)
    {
        inspect = onInspect;
        GetComponent<InteractionLabel>().Text = hint;
    }
    void OnEnable() => InteractionRegistry.Register(this);
    void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        if (PlayerRef.IsReady && PlayerRef.Root.TryGetComponent(out InteractionRunner runner))
            runner.ForgetInteractionTarget(this);
    }
    public void Interact(GameObject player)
    {
        if (isActiveAndEnabled && PlayerInputGate.CanAct && !GamePause.Paused && !GameFlow.Switching &&
            player && WorldPresence.Current == "Metro" && Vector3.Distance(player.transform.position,transform.position) <= InteractionRange)
            inspect?.Invoke();
    }
}
