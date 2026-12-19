using UnityEngine;

/// <summary>
/// 换班挂钟（工厂提示件，摆在昼夜穿行门旁，昼/夜两场景镜像各一座）。
///
/// 2026-12-10 起改为手动模式：排班钟不再自动推进，指针停在满圈；
/// 只有玩家用怀表（Q）拨班时敲钟并提示。盘面自发光 = 本世界醒着（磷光绿）/ 歇班（暗）。
/// </summary>
public class ShiftClock : MonoBehaviour
{
    [SerializeField] private FactoryShiftController controller;
    [Tooltip("分针（长针，走满一圈=换班；可空）")]
    [SerializeField] private Transform minuteHand;
    [Tooltip("时针（短针，一班=表盘一小格；可空）")]
    [SerializeField] private Transform hourHand;
    [Tooltip("盘面（发光 Renderer；MPB 改自发光，不动共享材质）")]
    [SerializeField] private Renderer face;
    [SerializeField] private Color awakeColor = new Color(0.25f, 1f, 0.45f);
    [SerializeField] private Color dormantColor = new Color(0.05f, 0.09f, 0.07f);
    [Tooltip("换班钟声（可空）")]
    [SerializeField] private AudioSource chime;
    [SerializeField] private string flipToDayHint = "换班了——白班开始";
    [SerializeField] private string flipToNightHint = "换班了——夜班开始";
    [SerializeField] private string lockHint = "排班钟停了——{0}被锁定了";
    [Tooltip("换班预警文案（钟声之后、指针走最后一圈时给）")]
    [SerializeField] private string warnHint = "钟在响——还有 {0} 秒换班";

    private MaterialPropertyBlock mpb;
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private void OnEnable()
    {
        FactoryShift.OnPhaseFlipped += HandleFlip;
        FactoryShift.OnLockChanged += HandleLockChanged;
        FactoryShift.OnPhaseWarning += HandleWarning;
    }

    private void OnDisable()
    {
        FactoryShift.OnPhaseFlipped -= HandleFlip;
        FactoryShift.OnLockChanged -= HandleLockChanged;
        FactoryShift.OnPhaseWarning -= HandleWarning;
    }

    private void HandleWarning()
    {
        if (controller == null || !controller.PlayerInZone) return; // 只提醒玩家所在的世界
        if (chime != null) chime.Play();
        HintToast.Show(warnHint.Replace("{0}", Mathf.CeilToInt(FactoryShift.WarningSeconds).ToString()), 3f);
    }

    private void Update()
    {
        bool reversing = FactoryShift.ClockReversing;
        bool frozen = !reversing && (FactoryShift.PuzzleSolved || FactoryShift.LockedPhase.HasValue);
        float frac = reversing
            ? Mathf.Repeat(Time.time * 1.8f, 1f)
            : (frozen ? 0f : 1f - Mathf.Clamp01(FactoryShift.TimeLeft / Mathf.Max(1f, FactoryShift.ShiftSeconds)));

        float dir = reversing ? 1f : -1f; // 倒走时指针正转（往回拨）
        if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, dir * 360f * frac);
        if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, dir * 30f * frac);

        if (face != null)
        {
            bool awake = controller == null || controller.WorldAwake;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            face.GetPropertyBlock(mpb);
            Color em = reversing
                ? Color.Lerp(awakeColor, new Color(1f, 0.28f, 0.14f), 0.5f + 0.5f * Mathf.Sin(Time.time * 16f)) * 1.9f
                : (awake ? awakeColor * 1.7f : dormantColor);
            mpb.SetColor(EmissionId, em);
            face.SetPropertyBlock(mpb);
        }
    }

    private void HandleFlip()
    {
        if (controller == null || !controller.PlayerInZone) return; // 只提示玩家所在的世界
        if (chime != null) chime.Play();
        HintToast.Show(FactoryShift.Current == FactoryShift.Phase.Day ? flipToDayHint : flipToNightHint, 3.5f);
    }

    private void HandleLockChanged()
    {
        if (controller == null || !controller.PlayerInZone) return;
        if (chime != null) chime.Play();
        string phase = FactoryShift.LockedPhase == FactoryShift.Phase.Day ? "白班" : "夜班";
        HintToast.Show(lockHint.Replace("{0}", phase), 3.5f);
    }
}
