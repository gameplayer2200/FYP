using UnityEngine;

/// <summary>
/// 监狱里的龙形戒指拾取物。按 E 收下（任务道具，不占背包格），随后物体隐藏并停止交互；
/// 只有没拿过、没交货时才出现在场景里。会缓慢旋转 + 轻微上下浮动，方便玩家在抽屉柜上发现它。
/// </summary>
public class PrisonRingPickup : MonoBehaviour, IInteractable
{
    [Header("交互")]
    [SerializeField] private float interactionRange = 2.0f;
    [Tooltip("拾取后的提示")]
    [SerializeField] private string pickupHint = "拿到了龙形戒指——回去交给囚犯";

    [Header("可拾取时的动画")]
    [SerializeField] private float spinSpeed = 30f;
    [SerializeField] private float bobAmplitude = 0.012f;
    [SerializeField] private float bobSpeed = 1.6f;

    private Renderer[] renderers;
    private Collider[] colliders;
    private Light[] lights;
    private Vector3 basePosition;
    private bool registered;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        lights = GetComponentsInChildren<Light>(true);
        basePosition = transform.position;
    }

    private void OnEnable()
    {
        PrisonRingQuestState.OnChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        PrisonRingQuestState.OnChanged -= Refresh;
        Unregister();
    }

    private void Refresh()
    {
        bool available = !PrisonRingQuestState.HasRing && !PrisonRingQuestState.IsDelivered;

        if (renderers != null)
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].enabled = available;

        if (colliders != null)
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null) colliders[i].enabled = available;

        if (lights != null)
            for (int i = 0; i < lights.Length; i++)
                if (lights[i] != null) lights[i].enabled = available;

        if (available) Register();
        else Unregister();
    }

    private void Register()
    {
        if (registered) return;
        InteractionRegistry.Register(this);
        registered = true;
    }

    private void Unregister()
    {
        if (!registered) return;
        InteractionRegistry.Unregister(this);
        registered = false;
    }

    private void Update()
    {
        if (PrisonRingQuestState.HasRing || PrisonRingQuestState.IsDelivered) return;

        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        Vector3 p = basePosition;
        p.y += Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.position = p;
    }

    public void Interact(GameObject player)
    {
        if (PrisonRingQuestState.IsDelivered)
        {
            HintToast.Show("戒指已经交给他了");
            return;
        }
        if (PrisonRingQuestState.HasRing)
        {
            HintToast.Show("戒指已经在你身上了");
            return;
        }

        if (!PrisonRingQuestState.TakeRing()) return;
        HintToast.Show(pickupHint, 3.2f);
    }
}
