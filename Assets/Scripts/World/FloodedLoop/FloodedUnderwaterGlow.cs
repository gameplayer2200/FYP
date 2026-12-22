using UnityEngine;

/// <summary>
/// 水淹区·水下氛围灯：水位涨到一定高度才亮（表现「泡在水里的光」），水位排干后自动熄灭。
/// 只改 Light.intensity，不动场景里的其它灯。
/// </summary>
[RequireComponent(typeof(Light))]
public class FloodedUnderwaterGlow : MonoBehaviour
{
    [Tooltip("峰值强度")]
    [SerializeField] private float maxIntensity = 1.2f;
    [Tooltip("水位高于这个高度时开始亮")]
    [SerializeField] private float appearAtY = 2154f;
    [Tooltip("从 appearAtY 起再涨多少米亮到满")]
    [SerializeField] private float fadeRange = 2f;

    private Light glow;

    private void Awake()
    {
        glow = GetComponent<Light>();
    }

    private void Update()
    {
        if (glow == null) return;
        FloodedWaterLevel w = FloodedWaterLevel.Instance;
        float k;
        if (w == null)
        {
            k = Application.isPlaying ? 0f : 1f;
        }
        else
        {
            k = Mathf.Clamp01((w.CurrentY - appearAtY) / Mathf.Max(0.01f, fadeRange));
        }
        glow.intensity = maxIntensity * k;
    }
}
