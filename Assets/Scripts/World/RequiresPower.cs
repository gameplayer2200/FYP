using UnityEngine;

/// <summary>
/// 断电门控：挂在 Metro 的充电桩上。停电期间禁用充电桩本体，本组件顶替交互位提示断电；
/// 全站复明（MetroBlackout.OnPowerRestored）后恢复充电桩、自己退场。
/// </summary>
[RequireComponent(typeof(ChargeStation))]
public class RequiresPower : MonoBehaviour, IInteractable
{
    [SerializeField] private float interactionRange = 2.5f;
    [SerializeField] private string powerlessHint = "充电桩没有电——车站恢复供电后可用";
    [SerializeField] private string unpoweredLabel = "充电桩（断电）";
    [SerializeField] private string poweredLabel = "充电桩";
    [Tooltip("可选状态指示灯/屏幕渲染器：断电暗红、复明磷光绿")]
    [SerializeField] private Renderer statusIndicator;
    [SerializeField] private Color unpoweredEmission = new Color(0.85f, 0.10f, 0.08f);
    [SerializeField] private Color poweredEmission = new Color(0.18f, 1.0f, 0.55f);

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private ChargeStation station;
    private InteractionLabel label;
    private MaterialPropertyBlock block;
    private bool powered;

    public float InteractionRange { get { return interactionRange; } }

    public Transform GetInteractionPoint() { return transform; }

    public void Interact(GameObject player)
    {
        if (!powered) HintToast.Show(powerlessHint);
    }

    private void Awake()
    {
        station = GetComponent<ChargeStation>();
        label = GetComponent<InteractionLabel>();
        block = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        InteractionRegistry.Register(this);
        MetroBlackout.OnPowerRestored += HandlePowerRestored;
        if (MetroBlackout.PowerRestored) HandlePowerRestored();
        else
        {
            if (station != null) station.enabled = false; // 停电期间充电桩本体下线
            if (label != null) label.Text = unpoweredLabel;
            ApplyIndicator(false);
        }
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        MetroBlackout.OnPowerRestored -= HandlePowerRestored;
    }

    private void HandlePowerRestored()
    {
        if (powered) return;
        powered = true;
        if (station != null) station.enabled = true;
        if (label != null) label.Text = poweredLabel;
        ApplyIndicator(true);
        enabled = false; // 让出交互位给充电桩
    }

    private void ApplyIndicator(bool on)
    {
        if (statusIndicator == null) return;
        block = block ?? new MaterialPropertyBlock();
        statusIndicator.GetPropertyBlock(block);
        block.SetColor(EmissionColor, on ? poweredEmission : unpoweredEmission);
        statusIndicator.SetPropertyBlock(block);
    }
}
