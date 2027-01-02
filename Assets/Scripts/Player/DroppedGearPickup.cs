using UnityEngine;

/// <summary>
/// 死亡掉落的探索道具（Player）：在倒地位置生成的可交互物件，捡起后重新登记进 PlayerGear，
/// 物品栏图标/能力组件按原道具恢复。由 PlayerDeathDrop 在瘫倒时生成。
/// </summary>
public class DroppedGearPickup : MonoBehaviour, IInteractable
{
    private int gearKey;
    private string displayName = "道具";

    public float InteractionRange { get { return 1.9f; } }

    public Transform GetInteractionPoint() { return transform; }

    /// <summary>在 drop 位置生成一件掉落道具。</summary>
    public static DroppedGearPickup Spawn(PlayerGear.GearDef def, Vector3 position, Vector3 velocity, int index)
    {
        GameObject go = CreatePrimitiveVisual(def.key, position);

        InteractionLabel label = go.AddComponent<InteractionLabel>();
        label.Text = "拾起" + def.displayName;

        DroppedGearPickup pickup = go.AddComponent<DroppedGearPickup>();
        pickup.gearKey = def.key;
        pickup.displayName = def.displayName;

        if (go.GetComponent<Rigidbody>() == null)
        {
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = 1.2f;
            rb.drag = 0.1f;
            rb.angularDrag = 0.8f;
            rb.velocity = velocity;
            rb.angularVelocity = new Vector3(index * 0.7f, index * 1.1f, index * 0.5f);
        }
        return pickup;
    }

    private static GameObject CreatePrimitiveVisual(int key, Vector3 position)
    {
        PrimitiveType type = PrimitiveType.Cube;
        Vector3 scale = new Vector3(0.16f, 0.08f, 0.22f);
        Color color = new Color(0.45f, 0.4f, 0.25f);

        switch (key)
        {
            case PlayerGear.ItemKeyFlashlight:
                type = PrimitiveType.Cylinder;
                scale = new Vector3(0.04f, 0.14f, 0.04f);
                color = new Color(0.25f, 0.27f, 0.30f);
                break;
            case PlayerGear.ItemKeyMultimeter:
                type = PrimitiveType.Cube;
                scale = new Vector3(0.16f, 0.07f, 0.22f);
                color = new Color(0.58f, 0.45f, 0.14f);
                break;
            case PlayerGear.ItemKeyEmfDetector:
                type = PrimitiveType.Cube;
                scale = new Vector3(0.19f, 0.10f, 0.13f);
                color = new Color(0.16f, 0.42f, 0.46f);
                break;
            case PlayerGear.ItemKeyRecordPanel:
                type = PrimitiveType.Cube;
                // 沿用原任务提示板掉落体的扁平面板轮廓（与预制件外观一致）。
                scale = new Vector3(0.22f, 0.025f, 0.16f);
                color = new Color(0.16f, 0.25f, 0.30f);
                break;
        }

        GameObject go = GameObject.CreatePrimitive(type);
        go.name = "掉落·" + key;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.transform.rotation = Quaternion.Euler(0f, key * 37f, key % 2 == 0 ? 78f : 12f);

        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material.color = color;
            rend.material.SetFloat("_Metallic", 0.35f);
            rend.material.SetFloat("_Glossiness", 0.35f);
        }
        return go;
    }

    public void Interact(GameObject player)
    {
        GameObject who = player != null ? player : (PlayerRef.Root != null ? PlayerRef.Root.gameObject : null);

        switch (gearKey)
        {
            case PlayerGear.ItemKeyFlashlight:
                PlayerGear.AcquireFlashlight();
                PlayerGear.AddHeld(gearKey);
                if (who != null && who.GetComponentInChildren<Flashlight>(true) == null) who.AddComponent<Flashlight>();
                break;
            case PlayerGear.ItemKeyMultimeter:
                PlayerGear.AcquireMultimeter();
                PlayerGear.AddHeld(gearKey);
                break;
            case PlayerGear.ItemKeyEmfDetector:
                PlayerGear.AcquireEmfDetector();
                PlayerGear.AddHeld(gearKey);
                if (who != null && who.GetComponentInChildren<EmfDetector>(true) == null) who.AddComponent<EmfDetector>();
                break;
            case PlayerGear.ItemKeyRecordPanel:
                PlayerGear.AcquireRecordPanel();
                PlayerGear.AddHeld(gearKey);
                break;
        }

        HintToast.Show("捡起「" + displayName + "」", 2f);
        PlayerGear.SelectGear(gearKey);
        Destroy(gameObject);
    }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }
}
