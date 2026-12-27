using UnityEngine;

/// <summary>
/// 水淹区·水下全屏后处理组件（挂在玩家相机对象上，由 FloodedUnderwaterView 运行时补挂）。
/// 用 <see cref="FloodedUnderwater"/> 着色器做：青绿偏色 + 视距水雾 + 轻扰动 + 悬浮颗粒 + 暗角。
/// 不是常驻组件：没入水时 <see cref="SetState"/> 会把 enabled 关掉、零开销。
/// 范式同 ScanWaveOverlay（OnRenderImage + Graphics.Blit(src, dst, mat)）。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class FloodedUnderwaterFx : MonoBehaviour
{
    private const string ShaderName = "FYP/FloodedUnderwater";

    [SerializeField] private Color tint = new Color(0.90f, 1.00f, 0.95f, 1f);
    [SerializeField] private Color deepColor = new Color(0.10f, 0.21f, 0.22f, 1f);
    [Tooltip("清晰区终点（米）：这个距离内只看得到轻微偏色")]
    [SerializeField] private float fogStart = 8.0f;
    [Tooltip("可视距离（米）：到这个距离完全融进水雾（默认 20 m ≈ 一栋楼的长度）")]
    [SerializeField] private float fogEnd = 20f;
    [Tooltip("每深 1 米可视距离缩短多少米（深水更浑）")]
    [SerializeField] private float depthFogShrink = 0.35f;
    [SerializeField] private float wobble = 1f;
    [SerializeField] private float specks = 1f;

    private Camera cam;
    private Material mat;
    private bool ready;
    private float intensity;
    private float depthBelow;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogWarning("[FloodedUnderwaterFx] 找不到着色器 " + ShaderName + "，水下滤镜不生效", this);
            enabled = false;
            return;
        }
        mat = new Material(shader) { name = "FloodedUnderwater (Runtime)", hideFlags = HideFlags.DontSave };
        if (cam != null) cam.depthTextureMode |= DepthTextureMode.Depth;
        ready = true;
        enabled = false;
    }

    /// <summary>
    /// 由 FloodedUnderwaterView 每帧推送。intensity01 = 入水/出水过渡 0..1；depthBelowMeters = 水面到相机的垂直距离（米）。
    /// </summary>
    public void SetState(float intensity01, float depthBelowMeters)
    {
        intensity = Mathf.Clamp01(intensity01);
        depthBelow = Mathf.Max(0f, depthBelowMeters);
        bool on = ready && intensity > 0.001f;
        if (enabled != on) enabled = on;
    }

    private void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (!ready || mat == null || intensity <= 0.001f)
        {
            Graphics.Blit(src, dst);
            return;
        }
        mat.SetColor("_Tint", tint);
        mat.SetColor("_DeepColor", deepColor);
        mat.SetFloat("_FogStart", fogStart);
        // 越深越浑：可视距离随水深略微收短
        mat.SetFloat("_FogEnd", Mathf.Max(fogStart + 0.5f, fogEnd - depthBelow * depthFogShrink));
        mat.SetFloat("_Wobble", wobble);
        mat.SetFloat("_Specks", specks);
        mat.SetFloat("_Intensity", intensity);
        Graphics.Blit(src, dst, mat);
    }

    private void OnDestroy()
    {
        if (mat != null) Destroy(mat);
    }
}
