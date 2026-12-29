using UnityEngine;

[RequireComponent(typeof(InteractionLabel))]
public sealed class MetroSignalControl : MonoBehaviour, IInteractable
{
    public MetroIncidents owner;
    public int index;
    public float InteractionRange => index<0 ? 1.85f : 2.45f;
    public Transform GetInteractionPoint() => transform;
    void OnEnable() => InteractionRegistry.Register(this);
    void OnDisable() => InteractionRegistry.Unregister(this);
    public void Interact(GameObject player) { if (owner) owner.UseSignal(index); }
}
