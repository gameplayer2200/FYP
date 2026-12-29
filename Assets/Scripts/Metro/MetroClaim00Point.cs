using UnityEngine;

/// <summary>登记表、副联、柜门与取下的识别牌均走交互中枢。不会自行读取 E 键。</summary>
[RequireComponent(typeof(InteractionLabel))]
public sealed class MetroClaim00Point : MonoBehaviour, IInteractable, IInteractionPriority
{
    internal System.Action<MetroClaim00Point> OnRead;
    internal string Label { set => GetComponent<InteractionLabel>().Text = value; }
    public Transform GetInteractionPoint() => transform;
    // The black box sits next to the open locker. Its control must be selectable
    // even when the lock is nearer and still inside the aim hysteresis.
    public int InteractionPriority => MetroClaim00.Active && MetroClaim00.Active.Recorder == this ? 1 : 0;
    public float InteractionRange => 2.75f;

    void OnEnable() => InteractionRegistry.Register(this);
    void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        if (PlayerRef.IsReady && PlayerRef.Root.TryGetComponent(out InteractionRunner runner))
            runner.ForgetInteractionTarget(this);
    }

    public void Interact(GameObject player)
    {
        if (!player || !isActiveAndEnabled || !PlayerInputGate.CanAct || GamePause.Paused ||
            GameFlow.Switching || (player.transform.position-transform.position).sqrMagnitude >
                InteractionRange*InteractionRange) return;
        OnRead?.Invoke(this);
    }
}
