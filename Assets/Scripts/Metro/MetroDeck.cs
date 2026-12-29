using UnityEngine;

/// <summary>录音机和磁带共用同一个实体。收走磁带后录音机留在箱面。</summary>
[RequireComponent(typeof(InteractionLabel))]
public sealed class MetroDeck : MonoBehaviour, IInteractable
{
    public SpecimenPickup tape;
    public float InteractionRange => 1.85f;
    public Transform GetInteractionPoint() => transform;
    void OnEnable() => InteractionRegistry.Register(this);
    void OnDisable() => InteractionRegistry.Unregister(this);
    public void Interact(GameObject player)
    {
        if (tape && tape.isActiveAndEnabled) tape.Interact(player);
    }
}
