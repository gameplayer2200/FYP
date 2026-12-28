using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 水淹区·水下体验总控。跨场景常驻（<see cref="RuntimeInitializeOnLoadMethodAttribute"/> 自建 DontDestroyOnLoad 单例，
/// 因为真实流程里玩家对象来自实验室场景，不能只把组件挂在水淹区的 player 上）。
/// 三件事：
/// 1) 相机入水判定：脚底在水里（FloodedWaterLevel.IsUnderwaterAt；二楼=陆地）且相机低于当前水位 → 给玩家相机挂 <see cref="FloodedUnderwaterFx"/> 全屏水下滤镜；
/// 2) 音频闷化：给相机（听者所在物体）挂 AudioLowPassFilter，入水后截止频率压到 ~650Hz；
/// 3) 从水下能看到的水面：给水面（WaterPlane 2）补一块翻转的半透明「从下往上看」水面片（原水面材质单面，水下看不见）。
/// 入水/出水都是 0..1 平滑过渡，不跳变。水面对象/相机对象变化时会自动重建。
/// </summary>
[DisallowMultipleComponent]
public class FloodedUnderwaterView : MonoBehaviour
{
    private static FloodedUnderwaterView instance;

    [SerializeField] private float fadeSpeed = 4f;
    [SerializeField] private float submergedThreshold = 0.05f;
    [SerializeField] private float lowpassAir = 22000f;
    [SerializeField] private float lowpassWater = 650f;
    [SerializeField] private float lowpassQ = 1.6f;

    private FloodedUnderwaterFx fx;
    private AudioLowPassFilter lowpass;
    private Material belowMat;
    private Transform belowPlane;
    private float underwaterT;

    /// <summary>当前是否（几乎）完全在水下，0..1 过渡值。</summary>
    public static float UnderwaterAmount
    {
        get { return instance != null ? instance.underwaterT : 0f; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("FloodedUnderwaterView");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FloodedUnderwaterView>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (belowPlane != null) Destroy(belowPlane.gameObject);
        if (belowMat != null) Destroy(belowMat);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        FloodedWaterLevel w = FloodedWaterLevel.Instance;
        Camera cam = PlayerRef.Camera;

        bool submerged = false;
        float depthBelow = 0f;

        // 入水判定：玩家在水淹区、脚底真的在水里（二楼=陆地：IsUnderwaterAt 为 false）、相机低于当前水位。
        // 暂停时不改判定（但渐变收尾）。
        if (w != null && cam != null && w.PlayerHere)
        {
            EnsureSurface(w);
            Vector3 feet = PlayerRef.Root != null ? PlayerRef.Root.position : cam.transform.position;
            float camBelow = Mathf.Max(0f, w.CurrentY - cam.transform.position.y);
            bool inWater = w.IsUnderwaterAt(feet);
            if (!GamePause.Paused)
            {
                depthBelow = camBelow;
                submerged = inWater && camBelow > submergedThreshold;
            }
            else
            {
                depthBelow = camBelow;
                submerged = underwaterT > 0.5f && inWater && camBelow > submergedThreshold;
            }
        }

        AttachToCamera(cam);

        underwaterT = Mathf.MoveTowards(underwaterT, submerged ? 1f : 0f, fadeSpeed * dt);

        if (fx != null) fx.SetState(underwaterT, depthBelow);

        if (lowpass != null)
        {
            bool on = underwaterT > 0.001f;
            if (lowpass.enabled != on) lowpass.enabled = on;
            if (on)
            {
                float k = underwaterT * underwaterT;
                lowpass.cutoffFrequency = Mathf.Lerp(lowpassAir, lowpassWater, k);
                lowpass.lowpassResonanceQ = lowpassQ;
            }
        }
    }

    private void AttachToCamera(Camera cam)
    {
        if (cam == null) return;
        GameObject camGo = cam.gameObject;
        if (fx == null || fx.gameObject != camGo)
        {
            fx = camGo.GetComponent<FloodedUnderwaterFx>();
            if (fx == null) fx = camGo.AddComponent<FloodedUnderwaterFx>();
        }
        if (lowpass == null || lowpass.gameObject != camGo)
        {
            lowpass = camGo.GetComponent<AudioLowPassFilter>();
            if (lowpass == null) lowpass = camGo.AddComponent<AudioLowPassFilter>();
            lowpass.enabled = false;
        }
    }

    /// <summary>给水面对象挂一块翻转 180° 的半透明水面片，让水下能看见水面。</summary>
    private void EnsureSurface(FloodedWaterLevel w)
    {
        Transform src = w.WaterSurface;
        if (src == null) return;
        if (belowPlane != null && belowPlane.parent == src) return;

        if (belowMat == null)
        {
            Shader sh = Shader.Find("FYP/FloodedWaterFromBelow");
            if (sh == null) return;
            belowMat = new Material(sh) { name = "FloodedWaterFromBelow (Runtime)", hideFlags = HideFlags.DontSave };
        }
        var srcFilter = src.GetComponent<MeshFilter>();
        if (srcFilter == null || srcFilter.sharedMesh == null) return;

        var go = new GameObject("WaterSurfaceSeenFromBelow");
        go.transform.SetParent(src, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
        go.transform.localScale = Vector3.one;
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = srcFilter.sharedMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = belowMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        belowPlane = go.transform;
    }
}
