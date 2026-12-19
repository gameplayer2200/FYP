using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 扫描高亮：探测器扫描波扫过时，给「互动点 / 敌人 / 物品」三类目标描一圈边。
///
/// 与 <see cref="ScanTarget"/> 的分工（别混用）：
///   <see cref="ScanTarget"/> + FYP/ScanMatrix = 显形：平时全透明，扫到才看得见。
///     那是解谜用的，会把目标整个主材质换掉，物体原来的样子消失。
///   本组件 = 描边：物体始终正常显示，只把高亮材质追加到材质槽末尾，
///     槽 0 的原材质不动，所以轮廓与贴图都在。两者可以同时存在于同一目标上。
///
/// 为什么挂在相机上：与 ScanWaveOverlay 一致，跟随玩家视角即可，
/// 不需要往每个目标身上加脚本（目标可能是第三方素材，动不得）。
///
/// 为什么靠全局量而不是被 EmfDetector 直接调用：EmfDetector.cs 已超过 20KB
/// 的预提交上限，不该再往里加代码。波前信息以全局量形式每帧下发，这里直接读。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class ScanHighlighter : MonoBehaviour
{
    /// <summary>目标类别。颜色按类别区分，也决定同物体多类别时的优先级。</summary>
    private enum Category { Interactable = 0, Enemy = 1, Item = 2 }

    [Header("开关")]
    [SerializeField] private bool enableHighlight = true;
    [Tooltip("穿墙显示：关掉时被墙挡住的物体不描边（保留恐怖游戏的信息克制）")]
    [SerializeField] private bool seeThroughWalls;
    [Tooltip("只高亮还活着的敌人")]
    [SerializeField] private bool enemyAliveOnly = true;

    [Header("颜色（按类别）")]
    [Tooltip("交互物：青。与场地数字波同调")]
    [SerializeField] private Color interactableColor = new Color(0.30f, 1f, 0.77f, 1f);
    [Tooltip("敌人：红。危险语义")]
    [SerializeField] private Color enemyColor = new Color(1f, 0.30f, 0.30f, 1f);
    [Tooltip("物品：黄。可拾取语义")]
    [SerializeField] private Color itemColor = new Color(1f, 0.82f, 0.30f, 1f);

    [Header("观感")]
    [SerializeField] private float alpha = 2.2f;
    [Tooltip("边缘锐度：越大越贴着轮廓")]
    [SerializeField] private float power = 2.2f;
    [Tooltip("软边宽度（米）。略窄于场地波，视觉上高亮比波前晚一点出现")]
    [SerializeField] private float softness = 0.8f;

    [Tooltip("轮廓外扩（米）。越大那圈亮边越粗越显眼")]
    [SerializeField] private float outlineWidth = 0.045f;

    [Tooltip("内部填充强度。0=只有边缘一圈，0.35=整个物体微微发亮")]
    [SerializeField] private float fillAmount = 0.35f;

    [Tooltip("呼吸速度。0=不呼吸（常亮）。2.4 ≈ 2.6 秒一次呼吸")]
    [SerializeField] private float pulseSpeed = 2.4f;

    [Header("持续时间")]
    [Tooltip("扫描触发后高亮保留多少秒（2026-12-16 由 30 收到 6）。0=只跟随扫描波（波收即灭）")]
    [SerializeField] private float holdSeconds = 6f;

    [Tooltip("最后多少秒开始淡出")]
    [SerializeField] private float fadeSeconds = 2f;
    [Tooltip("半径系数。留 0 则用默认 30（深度扫描的范围）")]
    [SerializeField] private float radiusScale = 30f;

    [Header("性能")]
    [Tooltip("每次收集时最多处理多少个渲染器")]
    [SerializeField] private int maxRenderers = 400;

    private const string ShaderName = "FYP/ScanHighlight";

    private Material[] mats;
    private readonly List<Renderer> swapped = new List<Renderer>();
    private readonly List<Material[]> originals = new List<Material[]>();
    private readonly List<Renderer> targets = new List<Renderer>();
    private readonly List<Category> targetCats = new List<Category>();

    // 扫描触发后独立计时：不跟波走，否则波一收高亮就没了
    private float holdTimer = -1f;
    private float lastSeenFraction;

    // 本轮扫描的球心与半径：只高亮扫到的目标（不再全场景常亮）
    private Vector3 scanCenter;
    private float scanRadius = 12f;
    private bool hasScan;

    private Shader hlShader;
    private bool ready;
    private bool warned;

    private void Awake() { BuildMaterials(); }
    private void OnEnable()
    {
        if (mats == null) BuildMaterials();
        CollectTargets();
    }
    private void OnDisable() { RestoreAll(); }
    private void OnDestroy()
    {
        RestoreAll();
        if (mats == null) return;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i] != null) Destroy(mats[i]);
        mats = null;
    }

    private void BuildMaterials()
    {
        hlShader = Shader.Find(ShaderName);
        if (hlShader == null)
        {
            if (!warned)
            {
                warned = true;
                Debug.LogWarning("[ScanHighlighter] 找不到着色器 " + ShaderName + "，扫描描边不生效");
            }
            ready = false;
            return;
        }
        mats = new Material[3];
        mats[(int)Category.Interactable] = MakeMat("ScanHL_Interactable", interactableColor);
        mats[(int)Category.Enemy]        = MakeMat("ScanHL_Enemy",        enemyColor);
        mats[(int)Category.Item]         = MakeMat("ScanHL_Item",         itemColor);
        ready = true;
    }

    private Material MakeMat(string name, Color c)
    {
        var m = new Material(hlShader);
        m.name = name;
        m.hideFlags = HideFlags.DontSave;
        m.SetColor("_Highlight_Color", c);
        m.SetFloat("_Highlight_Alpha", alpha);
        m.SetFloat("_Power", power);
        m.SetFloat("_Highlight_Softness", softness);
        m.SetFloat("_OutlineWidth", outlineWidth);
        m.SetFloat("_FillAmount", fillAmount);
        m.SetFloat("_PulseSpeed", pulseSpeed);
        m.SetFloat("_WaveCutoff", 1f);
        m.SetFloat("_Highlight_Radius", radiusScale);
        m.renderQueue = 3010;
        return m;
    }

    /// <summary>
    /// 重新收集三类目标。世界是 Additive 加载的，换世界后必须重收，
    /// 否则新世界里的互动点永远不亮。
    /// </summary>
    public void CollectTargets()
    {
        RestoreAll();
        targets.Clear();
        targetCats.Clear();
        if (!ready) return;

        // ① 互动点：走登记表，比物理扫描可靠（密集几何里 OverlapSphere 会被墙填满）
        var items = InteractionRegistry.Items;
        for (int i = 0; i < items.Count && targets.Count < maxRenderers; i++)
        {
            var comp = items[i] as Component;
            if (comp == null) continue;
            AddFrom(comp, Category.Interactable);
        }

        // ② 敌人 + ③ 物品：按类型名判断。
        //    EnemyGhoul 在 FYP.World，本组件在 FYP.Player——依赖方向是 World → Player
        //    （ADR-0004 单向），不能反向引用，只能用名字。
        //    同项目先例：EmfDetector.IsDoorPart 判断 PortalWindow 也是这么做的。
        var all = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true);
        for (int i = 0; i < all.Length && targets.Count < maxRenderers; i++)
        {
            var mb = all[i];
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (n.Contains("Ghoul") || n.Contains("Enemy"))
                AddFrom(mb, Category.Enemy);
            else if (n == "HeldItem" || n.StartsWith("Specimen"))
                AddFrom(mb, Category.Item);
        }
    }

    /// <summary>把一个宿主下的渲染器加入目标表；已存在的按类别优先级去重。</summary>
    private void AddFrom(Component host, Category cat)
    {
        if (cat == Category.Enemy && enemyAliveOnly)
        {
            var mb = host as MonoBehaviour;
            if (mb != null && (!mb.enabled || !mb.gameObject.activeInHierarchy)) return;
        }

        var rs = host.GetComponentsInChildren<Renderer>(true);
        // 拾取物组件常挂在「拾取点」子物体上（如 换班怀表_落地钟/拾取点），模型 Renderer 在父级
        // 或同级——只收子体会一个都收不到，这是「扫描到钟表没有高光」的根因。
        // 宿主自己一个 Renderer 都没有时往父级退一层，收父级整棵子树（2026-12-16 核对：全场景只有钟表这一例）。
        if (rs.Length == 0 && host.transform.parent != null)
            rs = host.transform.parent.GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < rs.Length; i++)
        {
            var r = rs[i];
            if (r == null || !IsDrawable(r)) continue;
            if (targets.Count >= maxRenderers) return;
            if (BelongsToPlayer(r) || IsDoorPart(r)) continue;

            int exist = targets.IndexOf(r);
            if (exist >= 0)
            {
                if ((int)cat < (int)targetCats[exist]) targetCats[exist] = cat;
                continue;
            }
            targets.Add(r);
            targetCats.Add(cat);
        }
    }

    private static bool IsDrawable(Renderer r)
    {
        return r is MeshRenderer || r is SkinnedMeshRenderer;
    }

    private static bool BelongsToPlayer(Renderer r)
    {
        var root = PlayerRef.Root;
        return root != null && r.transform.IsChildOf(root);
    }

    /// <summary>
    /// 门的一部分。门洞内板挂的是实时投影屏（mainTexture 是对面世界的 RenderTexture），
    /// 给它描边会让取景变脏。按类型名向上找，理由同 CollectTargets 里的注释。
    /// </summary>
    private static bool IsDoorPart(Renderer r)
    {
        var t = r.transform;
        while (t != null)
        {
            var comps = t.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
                if (comps[i] != null && comps[i].GetType().Name == "PortalWindow") return true;
            t = t.parent;
        }
        return false;
    }

    private void LateUpdate()
    {
        if (!enableHighlight || !ready || mats == null) { RestoreAll(); return; }

        float fraction = Shader.GetGlobalFloat("_Global_Highlight_Value");

        // 波一开始扩散就记录「这一轮扫描发生过」，之后由 holdTimer 独立计时。
        // 不直接跟波走的原因：短按脉冲波只存在 2.5 秒，高亮会一闪就没；
        // 现在扫一次呼吸闪烁 6 秒（2026-12-16 由 30 秒收短），够记住位置又不糊屏。
        if (fraction > 0.01f && lastSeenFraction <= 0.01f)
        {
            if (holdSeconds > 0.01f) holdTimer = holdSeconds;
            // 每轮扫描重新取球心/半径：只保留这一波实际扫到的目标
            scanCenter = Shader.GetGlobalVector("_Global_Effect_center");
            scanRadius = EmfDetector.CurrentScanRadius;
            hasScan = true;
            RestoreAll();
        }
        lastSeenFraction = fraction;

        float strength;
        if (holdSeconds <= 0.01f)
        {
            // 退化为「只跟随波」：波在就有，波收就灭
            strength = fraction > 0.01f ? 1f : 0f;
        }
        else
        {
            if (holdTimer > 0f)
            {
                holdTimer -= Time.deltaTime;
                // 最后 fadeSeconds 秒线性淡出，避免硬切
                strength = fadeSeconds > 0.01f
                    ? Mathf.Clamp01(holdTimer / fadeSeconds)
                    : (holdTimer > 0f ? 1f : 0f);
            }
            else
            {
                strength = 0f;
            }
        }

        if (strength <= 0.001f)
        {
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null) mats[i].SetFloat("_Highlight_Alpha", 0f);
            RestoreAll();
            hasScan = false;
            return;
        }

        float effRadius = radiusScale > 0.01f ? radiusScale : 30f;
        float pulse = alpha * strength;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] == null) continue;
            mats[i].SetFloat("_Highlight_Radius", effRadius);
            mats[i].SetFloat("_Highlight_Alpha", pulse);
        }

        // 计时模式下不能依赖全局波前量（波早就收了）。
        // 各材质单独置 _WaveCutoff=1 让裁切恒通过，可见性完全由 strength 决定。
        for (int i = 0; i < mats.Length; i++)
            if (mats[i] != null) mats[i].SetFloat("_WaveCutoff", 1f);

        Apply();
        PruneDestroyed();
    }

    private void Apply()
    {
        for (int i = 0; i < targets.Count; i++)
        {
            var r = targets[i];
            if (r == null) continue;

            // 只给这一轮扫描半径内的目标描边；范围外的不显示
            if (hasScan)
            {
                Vector3 closest = r.bounds.ClosestPoint(scanCenter);
                if ((closest - scanCenter).sqrMagnitude > scanRadius * scanRadius) continue;
            }

            if (swapped.Contains(r)) continue;

            // 运行时才死掉的敌人：这里兜住
            if (enemyAliveOnly && targetCats[i] == Category.Enemy)
                if (!r.gameObject.activeInHierarchy) continue;

            var mat = mats[(int)targetCats[i]];
            if (mat == null) continue;

            var cur = r.sharedMaterials;
            var next = new Material[cur.Length + 1];
            System.Array.Copy(cur, next, cur.Length);
            next[cur.Length] = mat;     // 追加到末尾，槽 0 不动 → 原外观保留
            swapped.Add(r);
            originals.Add(cur);
            r.sharedMaterials = next;
        }
    }

    /// <summary>目标可能在扫描途中被销毁：清掉空项并还原。</summary>
    private void PruneDestroyed()
    {
        for (int i = swapped.Count - 1; i >= 0; i--)
        {
            if (swapped[i] != null) continue;
            swapped.RemoveAt(i);
            originals.RemoveAt(i);
        }
    }

    private void RestoreAll()
    {
        for (int i = 0; i < swapped.Count; i++)
        {
            var r = swapped[i];
            if (r != null) r.sharedMaterials = originals[i];
        }
        swapped.Clear();
        originals.Clear();
    }

    /// <summary>供外部（关卡脚本/调试）临时关掉描边。</summary>
    public void SetEnabled(bool on)
    {
        enableHighlight = on;
        if (!on) RestoreAll();
    }
}
