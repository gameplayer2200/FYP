using UnityEngine;

/// <summary>Both ends use the same interaction registry. Surface objects never serialize a cross-scene reference.</summary>
[RequireComponent(typeof(InteractionLabel))]
public sealed class MetroControl : MonoBehaviour, IInteractable
{
    // Serialized names describe the original fixed puzzle. Any of the three doors may now be correct.
    public enum Kind { Inbound, Outbound, SwitchA, SwitchB, Receipt, Record, Locker, Decoy, Shelter, Shortcut, Carousel }
    public Kind action;
    public int LockerNumber => action == Kind.Locker ? 17 :
        action == Kind.Decoy ? (transform.localPosition.x < 3.64f ? 9 : 20) : 0;
    public float InteractionRange => 2.35f;
    public Transform GetInteractionPoint() => transform;

    void OnEnable()
    {
        if (LockerNumber != 0)
            GetComponent<InteractionLabel>().Text = $"检查 {LockerNumber:00} 号柜";
        InteractionRegistry.Register(this);
    }
    void OnDisable() => InteractionRegistry.Unregister(this);
    public void Interact(GameObject player)
    {
        var station = MetroReverse.Active;
        if (station) station.Use(this);
        else HintToast.Show("00 号门离线 · 请从实验室进站");
    }
}
