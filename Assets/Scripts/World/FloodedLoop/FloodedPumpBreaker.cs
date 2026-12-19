using System.Collections;
using UnityEngine;

/// <summary>
/// 排水泵配电箱（二层墙上）：先装保险丝，再合闸通电。
///
/// 行为：
/// - 没有保险丝 → 只给提示（不改变状态）；
/// - 有保险丝 → 装上并把闸刀压下去，登记 <see cref="FloodedPumpState.PowerOn"/>；
///   指示灯从红变绿，拨杆翻下（可选，不拖拨杆也能用）。
/// - 已通电再按 → 提示已经合闸。
/// </summary>
public class FloodedPumpBreaker : MonoBehaviour, IInteractable
{
    [Header("部件（都可选）")]
    [Tooltip("闸刀拨杆：合闸时绕它自己的本地 Z 轴翻下去")]
    [SerializeField] private Transform lever;

    [Tooltip("拨杆合闸时转过的角度（本地 Z 轴，度）")]
    [SerializeField] private float leverOnAngle = 42f;

    [Tooltip("拨杆翻下去的用时（秒）")]
    [SerializeField] private float leverTime = 0.25f;

    [Tooltip("指示灯：没电红、通电绿")]
    [SerializeField] private Renderer lamp;

    [SerializeField] private Color lampOffColor = new Color(0.75f, 0.12f, 0.10f);
    [SerializeField] private Color lampOnColor = new Color(0.15f, 0.85f, 0.25f);
    [SerializeField] private float lampEmission = 1.2f;

    [Header("文案")]
    [Tooltip("没有保险丝时")]
    [SerializeField] private string noFuseHint = "配电箱的保险丝槽是空的——得先找一枚保险丝";

    [Tooltip("合闸成功时")]
    [SerializeField] private string powerOnHint = "把保险丝塞进槽里，闸刀一压到底——配电箱的指示灯亮起绿光";

    [Tooltip("已经合过闸再按 E")]
    [SerializeField] private string alreadyHint = "电闸已经合上了";

    private bool leverPlaying;

    public float InteractionRange { get { return 2.2f; } }

    public Transform GetInteractionPoint() { return transform; }

    private void Awake() { ApplyVisuals(); }
    private void OnEnable() { InteractionRegistry.Register(this); ApplyVisuals(); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }

    public void Interact(GameObject player)
    {
        if (FloodedPumpState.PowerOn)
        {
            HintToast.Show(alreadyHint);
            return;
        }

        if (!FloodedPumpState.HasFuse)
        {
            HintToast.Show(noFuseHint, 3f);
            return;
        }

        if (!FloodedPumpState.TryPowerOn()) return;

        ApplyVisuals();
        HintToast.Show(powerOnHint, 3.5f);
        if (lever != null && !leverPlaying) StartCoroutine(FlipLever());
    }

    private IEnumerator FlipLever()
    {
        leverPlaying = true;
        Quaternion from = lever.localRotation;
        Quaternion to = from * Quaternion.Euler(0f, 0f, leverOnAngle);
        float k = 0f;
        float dur = Mathf.Max(0.05f, leverTime);
        while (k < 1f)
        {
            k += Time.deltaTime / dur;
            lever.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, k));
            yield return null;
        }
        lever.localRotation = to;
        leverPlaying = false;
    }

    /// <summary>把指示灯刷成当前状态的颜色（无电红、通电绿）。</summary>
    private void ApplyVisuals()
    {
        if (lamp == null) return;
        Color c = FloodedPumpState.PowerOn ? lampOnColor : lampOffColor;
        Material m = lamp.material;
        m.color = c;
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * lampEmission);
        }
    }
}
