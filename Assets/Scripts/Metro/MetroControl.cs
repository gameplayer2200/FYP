using UnityEngine;

/// <summary>Both ends use the same interaction registry. Surface objects never serialize a cross-scene reference.</summary>
[RequireComponent(typeof(InteractionLabel))]
public sealed class MetroControl : MonoBehaviour, IInteractable
{
    public enum Kind { Inbound, Outbound, SwitchA, SwitchB, Receipt, Record, Locker, Decoy, Shelter, Shortcut }
    public Kind action;
    public float InteractionRange => 2.35f;
    public Transform GetInteractionPoint() => transform;
    void OnEnable() => InteractionRegistry.Register(this);
    void OnDisable() => InteractionRegistry.Unregister(this);
    public void Interact(GameObject player)
    {
        var station = MetroReverse.Active;
        if (station) station.Use(this);
        else HintToast.Show("00 号门离线 · 请从实验室进站");
    }
}
