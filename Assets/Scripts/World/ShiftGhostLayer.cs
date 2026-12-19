using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 换班·双层同显（World）：换班落地后，把「刚离开的那一层」叠回画面，0.8 秒淡出。
///
/// 为什么需要它：<see cref="FactoryTimeSwap"/> 换班本身只做两件事——改一次 Y 坐标、换一次
/// 层掩码。零加载、零成本，同时也**零观感**：玩家眼前一闪，世界已经换了，读起来就是「传送
/// 了一次」，而不是「两个时间层短暂地叠在一起」（对照泰坦陨落2《因果》）。
/// 本组件补上那一段表现：副相机在几何上真实存在的对面层再渲染一遍，叠加到主画面上。
///
/// 三个约束（都是硬性的）：
///   ① 偏移**只改 Y**。两层的几何在世界 XZ 上是重合的，只有层根节点错位（见
///      <see cref="FactoryTimeSwap"/> 188–202 行的说明）。沿用三轴根节点差值会让幽灵层
///      在 Z 上偏出十几米，玩家直接看到墙外。
///   ② 观感不得污染判定。组件只读玩家相机的位姿、只写自己的 RT 和材质，
///      不碰 <see cref="FactoryTimeSwap"/> 的任何判定与坐标。
///   ③ 待机零成本。不在演出窗口内时 <c>enabled = false</c>，<c>OnRenderImage</c> 根本不进。
///
/// 失败即降级：材质/RT 建不起来时静默禁用并打一条 warning，换班本身照常发生。
///
/// 挂在玩家相机上（<see cref="FactoryTimeSwap"/> 在预警期自动挂载）。写法与
/// <see cref="ScanWaveOverlay"/> 同一条管线：OnRenderImage + Graphics.Blit。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class ShiftGhostLayer : MonoBehaviour
{
    [Header("着色器")]
    [SerializeField] private string shaderName = "FYP/ShiftSpectre";

    [Header("配色（被叠回去的那一层染成什么色）")]
    [Tooltip("离开的是白班 → 用暖琥珀，读作「白班的余温还在」")]
    [SerializeField] private Color dayTint = new Color(1f, 0.86f, 0.62f, 1f);

    [Tooltip("离开的是夜班 → 用冷蓝")]
    [SerializeField] private Color nightTint = new Color(0.55f, 0.72f, 1f, 1f);

    [Header("包络")]
    [Tooltip("整段演出时长（秒）。落点当帧起算，没有前置淡入——前置淡入必须推迟 Teleport 并重跑净空检测")]
    [SerializeField] private float duration = 0.8f;

    [Tooltip("起手爬到峰值用多久")]
    [SerializeField] private float fadeIn = 0.15f;

    [Tooltip("幽灵层峰值权重。越高对面层越实，但越容易看出两层光照不一致")]
    [Range(0f, 2f)]
    [SerializeField] private float peakWeight = 0.75f;

    [Tooltip("主画面压暗到多少（1 = 不压）。让幽灵浮起来，同时掩盖全局雾/环境光对不上")]
    [Range(0f, 1f)]
    [SerializeField] private float veil = 0.92f;

    [Tooltip("幽灵层的红蓝分离量。兼作两层轻微重影的遮羞布")]
    [Range(0f, 0.02f)]
    [SerializeField] private float edgeRift = 0.0016f;

    [Header("幽灵相机")]
    [Tooltip("幽灵相机的远裁面（米）。主相机是 1000，这里刻意裁近：只叠出周边轮廓，不把整个对面工厂摊开")]
    [SerializeField] private float ghostFarClip = 70f;

    [Tooltip("部分图形 API 渲到 RT 是上下颠倒的。叠加后若上下镜像，把这里关掉")]
    [SerializeField] private bool flipGhostY = true;

    private Camera cam;
    private Camera ghostCam;
    private RenderTexture rt;
    private Material mat;

    private bool ready;
    private bool playing;

    private float elapsed;
    private float offsetY;
    private Color tint = Color.white;
    private int ghostMask;
    private readonly List<Renderer> hiddenEnemyRenderers = new List<Renderer>();

    /// <summary>演出是否在进行中（Testing / 调试用）。</summary>
    public bool IsPlaying => playing;

    /// <summary>取玩家相机上的本组件，没有就挂上去。</summary>
    public static ShiftGhostLayer Ensure()
    {
        Camera c = PlayerRef.Camera != null ? PlayerRef.Camera : Camera.main;
        if (c == null) return null;

        ShiftGhostLayer g = c.GetComponent<ShiftGhostLayer>();
        if (g == null) g = c.gameObject.AddComponent<ShiftGhostLayer>();
        return g;
    }

    /// <summary>预警期预建资源（RT / 材质 / 副相机），把首次开销从换班当帧挪走。</summary>
    public static void WarmUp()
    {
        ShiftGhostLayer g = Ensure();
        if (g != null) g.Warm();
    }

    /// <summary>换班落地的当帧调用。<paramref name="from"/> = 换班前位置，<paramref name="landed"/> = 实际落点。</summary>
    public static void PlayOn(Vector3 from, Vector3 landed)
    {
        ShiftGhostLayer g = Ensure();
        if (g != null) g.Play(from, landed);
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        Warm();
    }

    /// <summary>幂等预热。任一步失败都只是让演出缺席，不影响换班。</summary>
    public void Warm()
    {
        if (ready) return;

        Shader sh = Shader.Find(shaderName);
        if (sh == null)
        {
            Debug.LogWarning("[ShiftGhostLayer] 找不到着色器 " + shaderName + "——双层同显不会出现，换班照常。");
            return;
        }

        mat = new Material(sh)
        {
            name = "ShiftGhostLayer (Runtime)",
            hideFlags = HideFlags.DontSave
        };
        mat.SetTexture("_MainTex", Texture2D.whiteTexture);

        GameObject go = new GameObject("ShiftGhostCam");
        go.hideFlags = HideFlags.DontSave;
        go.transform.SetParent(transform, false);

        ghostCam = go.AddComponent<Camera>();
        ghostCam.enabled = false;                         // 只手动 Render()，不参与自动渲染
        ghostCam.clearFlags = CameraClearFlags.SolidColor; // 纯黑清屏：未覆盖的像素加 0，背景自然消失
        ghostCam.backgroundColor = Color.black;
        ghostCam.cullingMask = 0;
        ghostCam.depth = -100;
        ghostCam.nearClipPlane = cam.nearClipPlane;
        ghostCam.farClipPlane = Mathf.Max(ghostFarClip, cam.nearClipPlane + 1f);
        ghostCam.allowHDR = false;
        ghostCam.allowMSAA = false;
        ghostCam.useOcclusionCulling = true;

        // 音频听者只能有一个，副相机不挂。
        AudioListener listener = go.GetComponent<AudioListener>();
        if (listener != null) Destroy(listener);

        ready = true;
        enabled = false;   // 待机不跑 OnRenderImage
    }

    /// <summary>起演。</summary>
    public void Play(Vector3 from, Vector3 landed)
    {
        if (!ready) Warm();
        if (!ready) return;

        // 偏移 = 两层在此 XZ 上的真实高差。换班只改 Y，所以直接相减就是精确值，不用估算。
        offsetY = from.y - landed.y;

        // 换班后 Current 已经是新班次 ⇒ 被留在身后的是相反那一层。
        bool leftDay = FactoryShift.Current == FactoryShift.Phase.Night;
        tint = leftDay ? dayTint : nightTint;
        ghostMask = leftDay ? (1 << 8) : (1 << 9);

        elapsed = 0f;
        playing = true;
        enabled = true;
    }

    private void Update()
    {
        if (!playing) return;

        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= duration)
        {
            playing = false;
            enabled = false;   // 收工：OnRenderImage 不再进，副相机也不渲
        }
    }

    private void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (!ready || !playing || mat == null || ghostCam == null || src == null)
        {
            Graphics.Blit(src, dst);
            return;
        }

        EnsureTarget(src);

        // 跟随主相机的位姿，只加 Y 偏移 —— 两层图片一起抖（CameraShake 作用于主相机，
        // 副相机跟着走），否则独立抖动读作「重影」而不是「两层空间」。
        Transform ct = cam.transform;
        ghostCam.transform.SetPositionAndRotation(
            ct.position + new Vector3(0f, offsetY, 0f), ct.rotation);
        ghostCam.fieldOfView = cam.fieldOfView;
        ghostCam.cullingMask = ghostMask;
        ghostCam.farClipPlane = Mathf.Max(ghostFarClip, cam.nearClipPlane + 1f);
        ghostCam.targetTexture = rt;

        // 幽灵层只叠环境：把离开那一层的敌人临时隐藏，否则换班时怪物会像跟着切到了新班次。
        HideGhostEnemies(true);
        ghostCam.Render();
        HideGhostEnemies(false);

        mat.SetTexture("_GhostTex", rt);
        mat.SetColor("_Tint", tint);
        mat.SetFloat("_Weight", Evaluate(elapsed));
        mat.SetFloat("_Peak", peakWeight);
        mat.SetFloat("_Veil", veil);
        mat.SetFloat("_EdgeRift", edgeRift);
        mat.SetFloat("_Flip", flipGhostY ? 1f : 0f);

        Graphics.Blit(src, dst, mat);
    }

    /// <summary>临时隐藏/恢复幽灵相机要渲染那一层的敌人渲染器（避免怪物残影叠在换班后的世界）。</summary>
    private void HideGhostEnemies(bool hide)
    {
        if (hide)
        {
            hiddenEnemyRenderers.Clear();
            EnemyGhoul[] enemies = FindObjectsOfType<EnemyGhoul>(true);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] == null) continue;
                Renderer[] rs = enemies[i].GetComponentsInChildren<Renderer>(false);
                for (int j = 0; j < rs.Length; j++)
                {
                    Renderer r = rs[j];
                    if (r == null || !r.enabled) continue;
                    if ((ghostMask & (1 << r.gameObject.layer)) == 0) continue;
                    r.enabled = false;
                    hiddenEnemyRenderers.Add(r);
                }
            }
        }
        else
        {
            for (int i = 0; i < hiddenEnemyRenderers.Count; i++)
                if (hiddenEnemyRenderers[i] != null) hiddenEnemyRenderers[i].enabled = true;
            hiddenEnemyRenderers.Clear();
        }
    }

    /// <summary>包络：起手爬到峰值，其余线性落回 0。</summary>
    private float Evaluate(float t)
    {
        float total = Mathf.Max(0.01f, duration);
        float rise = Mathf.Clamp(fadeIn, 0f, total);

        if (rise > 0.0001f && t < rise)
            return Mathf.Lerp(0f, peakWeight, t / rise);

        float fall = Mathf.Max(0.0001f, total - rise);
        return Mathf.Lerp(peakWeight, 0f, Mathf.Clamp01((t - rise) / fall));
    }

    /// <summary>RT 尺寸对齐当前画面（分辨率/窗口变化时重建）。</summary>
    private void EnsureTarget(RenderTexture src)
    {
        int w = Mathf.Max(16, src.width);
        int h = Mathf.Max(16, src.height);

        if (rt != null && rt.width == w && rt.height == h) return;

        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }

        rt = new RenderTexture(w, h, 24, RenderTextureFormat.Default)
        {
            name = "ShiftGhostLayer",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        rt.Create();
    }

    private void OnDestroy()
    {
        playing = false;

        if (ghostCam != null)
        {
            ghostCam.targetTexture = null;
            Destroy(ghostCam.gameObject);
            ghostCam = null;
        }

        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        if (mat != null)
        {
            Destroy(mat);
            mat = null;
        }
    }
}
