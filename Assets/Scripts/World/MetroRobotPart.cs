using UnityEngine;

/// <summary>Each detachable assembly has its own aim point. Only InteractionRunner reads E.</summary>
[RequireComponent(typeof(InteractionLabel))]
public sealed class MetroRobotPart : MonoBehaviour, IInteractable, IInteractionPriority
{
    public MetroServiceRobot robot;
    public string partName;
    public Vector3 socket;
    public Vector3 parked;
    public bool attached;
    public float InteractionRange => 3.1f;

    public int InteractionPriority
    {
        get
        {
            var cam = PlayerRef.Camera;
            if (!cam) return 0;
            // The modules are close together. Prefer the centre closest to the reticle
            // over whichever module happens to be closest to the player's feet.
            var toPart = (transform.position - cam.transform.position).normalized;
            return Mathf.RoundToInt(Vector3.Dot(cam.transform.forward, toPart) * 10000);
        }
    }

    public Transform GetInteractionPoint()
    {
        if (!robot || !robot.hall || !robot.hall.station.PlayerInZone || !PlayerRef.Root) return null;
        var delta = PlayerRef.Root.position - robot.transform.position;
        if (delta.y < -.5f || delta.y > 1.25f || Vector3.Dot(delta,robot.transform.forward)<.45f)
            return null;
        return transform;
    }

    void OnEnable() { InteractionRegistry.Register(this); }
    void OnDisable() { InteractionRegistry.Unregister(this); }

    public void Interact(GameObject player)
    {
        if (!GamePause.Paused && GetInteractionPoint() != null) robot.Operate(this);
    }
}
