using UnityEngine;

/// <summary>
/// 水淹区·漂浮物：跟着水位浮在水面上（水位涨它也涨、排水后跟着落），带轻微起伏与摇摆。
/// 水位太低（水面还藏在地形下方）时自动隐藏，避免穿到地里。
/// 碰撞体会被关掉（漂浮物是装饰，别在水下挡路/把玩家顶住）。
/// </summary>
public class FloodedFlotsam : MonoBehaviour
{
    [Tooltip("相对水面的高度偏移（米），正数=浮得更高")]
    [SerializeField] private float surfaceOffset = 0f;
    [Tooltip("上下起伏幅度（米）")]
    [SerializeField] private float bobAmplitude = 0.035f;
    [Tooltip("起伏速度")]
    [SerializeField] private float bobSpeed = 0.9f;
    [Tooltip("摇摆幅度（度）")]
    [SerializeField] private float swayAngle = 7f;
    [Tooltip("水位低于这个高度时隐藏（水面还藏在地形下方）")]
    [SerializeField] private float visibleAboveY = 2150.8f;

    private Renderer[] renderers;
    private Collider[] colliders;
    private bool visible = true;
    private float baseYaw;
    private float phase;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null) colliders[i].enabled = false;
        baseYaw = transform.eulerAngles.y;
        phase = (GetInstanceID() & 1023) * 0.05f;
    }

    private void Update()
    {
        FloodedWaterLevel w = FloodedWaterLevel.Instance;
        if (w == null) return;

        float surface = w.CurrentY;
        bool show = surface > visibleAboveY;
        if (show != visible)
        {
            visible = show;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].enabled = show;
        }
        if (!show) return;

        float t = Time.time * bobSpeed + phase;
        Vector3 p = transform.position;
        p.y = surface + surfaceOffset + Mathf.Sin(t) * bobAmplitude;
        transform.position = p;
        transform.rotation = Quaternion.Euler(
            Mathf.Sin(t * 0.7f) * swayAngle * 0.35f,
            baseYaw + Mathf.Sin(t * 0.35f) * swayAngle,
            Mathf.Cos(t * 0.6f) * swayAngle * 0.35f);
    }
}
