using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 交互中枢：挂 player。遍历可交互物登记表，选最近的为当前目标；
/// 按 E 只通知它一个——E 键单点分发，任何新交互物实现接口并自注册即可接入，无需改本类。
/// 不做物理扫描：密集几何场景里 OverlapSphere 缓冲区会被静态碰撞体填满，交互物反而被挤出结果。
///
/// 准心判定：只有准心落在交互物上才提示、才可交互（requireAim）。
/// 用"屏幕中心射线是否打进交互物包围盒"为主判定，角度容差兜底——
/// 不能只用物理射线命中：拾取物（探测器/手电筒）没有 Collider，射线会直接漏过它们。
/// </summary>
public class InteractionRunner : MonoBehaviour
{
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private float scanInterval = 0.2f; // 扫描节流（不必每帧）

    [Header("准心交互")]
    [Tooltip("只有准心落在交互物上才显示提示、才响应 E。关掉则退回旧的纯距离判定。")]
    [SerializeField] private bool requireAim = true;
    [Tooltip("全局交互距离上限（米）。取它与各交互物自身范围的较小值——\n场景里已序列化的 interactionRange 不必逐个改。")]
    [SerializeField] private float maxInteractionRange = 3.2f;
    [Tooltip("准心容差角（度）：包围盒内未命中时的兜底，吸收门的旋转 AABB 误差")]
    [SerializeField] private float aimTolerance = 7f;
    [Tooltip("已选中目标的额外容差倍数：提示一旦出现就黏住，避免准心微颤导致提示闪烁")]
    [SerializeField] private float stickyFactor = 2.2f;
    [Tooltip("连续多少次扫描都瞄不准才释放目标。必须 ≥2：单次抖动不该让提示消失")]
    [SerializeField] private int releaseAfterMisses = 3;
    [Tooltip("距离滞回（米）：已选中的目标允许多出这么远才释放。\n玩家在有效距离边界来回微动时，没有它会疯狂闪")]
    [SerializeField] private float rangeHysteresis = 0.6f;

    [Tooltip("打印每次按键选中的目标，排查交互失灵时开。")]
    /// <summary>cube 关卡的掌心交互物目标很小：只在该场景运行时放宽距离与角度，不影响其它交互物自身范围。</summary>
    public void RelaxAimForCube(float range, float tolerance) { maxInteractionRange = Mathf.Max(maxInteractionRange, range); aimTolerance = Mathf.Max(aimTolerance, tolerance); }

    [SerializeField] private bool verbose;

    [Header("拾取物瞄准高亮")]
    [Tooltip("准心瞄准可拾取物时，给它叠一圈暖色微光。与探测器扫描的青色描边区分：这是「这能捡」的常驻提示。")]
    [SerializeField] private bool aimHighlight = true;
    [Tooltip("微光颜色：暖琥珀。与探测器扫描的青绿刻意拉开")]
    [SerializeField] private Color aimHighlightColor = new Color(1f, 0.78f, 0.32f, 1f);
    [Tooltip("整体亮度。过高会糊成色块，0.85 左右既有存在感又不糊")]
    [SerializeField] private float aimHighlightAlpha = 0.85f;
    [Tooltip("内部底色（0~0.5）：0 = 只有边缘微光，越大整个物体越亮")]
    [SerializeField] private float aimFillAmount = 0.08f;
    [Tooltip("边缘锐度：越大亮边越贴着轮廓")]
    [SerializeField] private float aimPower = 3f;

    // 瞄准微光用专用着色器（单 Pass、不外扩）；扫描描边另用一个，二者互不复用材质。
    private const string AimShaderName = "FYP/AimHighlight";
    private const string ScanShaderName = "FYP/ScanHighlight";

    private Material aimMat;
    private readonly List<Renderer> aimRenderers = new List<Renderer>();
    private readonly List<Material[]> aimOriginals = new List<Material[]>();
    private IInteractable aimTarget;

    private readonly List<IInteractable> nearby = new List<IInteractable>();
    private float nextScan;
    private IInteractable current;
    private string currentLabel = "交互";
    private int missStreak;   // 连续未命中的扫描次数（抑制提示闪烁）

    // 目标框的投影点：缓存到"换了一个目标"为止。
    // 门的交互锚点在门根（贴地/门轴），直接投影会把框画到门槛上，所以这里改用模型包围盒中心。
    // 每 0.25s 复算一次：门开合会转门板，中心跟着走，但不逐帧重算（省掉每帧的渲染器数组分配）。
    private IInteractable markTarget;
    private Vector3 markPoint;
    private float markNext;

    /// <summary>当前选中的交互物（供提示 UI 读取；可能为 null）。</summary>
    public IInteractable Current { get { return current; } }

    private void OnGUI()
    {
        if (current == null || PlayerInputGate.Locked || GamePause.Paused) return;

        var cam = PlayerRef.Camera;
        if (!ReferenceEquals(current, markTarget) || Time.unscaledTime >= markNext)
        {
            markTarget = current;
            markPoint = MarkPoint(current);
            markNext = Time.unscaledTime + 0.25f;
        }
        Vector3 world = markPoint;
        float dist = PlayerRef.Root != null ? Vector3.Distance(PlayerRef.Root.position, world) : 0f;

        Vector3 sp = cam != null ? cam.WorldToScreenPoint(world) : Vector3.zero;
        float sx = sp.x;
        float sy = Screen.height - sp.y;
        bool onScreen = cam != null && sp.z > 0.1f
            && sx > CrtTheme.Px(48f) && sx < Screen.width - CrtTheme.Px(48f)
            && sy > CrtTheme.Px(80f) && sy < Screen.height - CrtTheme.Px(90f);

        if (onScreen) DrawTarget(sx, sy, dist);
        else DrawCenterPrompt(dist);
    }

    /// <summary>
    /// 目标框与距离读数的世界锚点：优先用交互物及其子物体渲染器的包围盒中心（门就是门板中心），
    /// 没有渲染器时退回交互锚点，最后退回归属物体位置。
    /// </summary>
    private static Vector3 MarkPoint(IInteractable target)
    {
        var host = target as Component;
        if (host == null)
        {
            var ip0 = target.GetInteractionPoint();
            return ip0 != null ? ip0.position : Vector3.zero;
        }

        var rs = host.GetComponentsInChildren<Renderer>();
        if (rs != null && rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++)
                if (rs[i] != null) b.Encapsulate(rs[i].bounds);
            if (b.size.sqrMagnitude > 0.0001f) return b.center;
        }

        var ip = target.GetInteractionPoint();
        return ip != null ? ip.position : host.transform.position;
    }

    /// <summary>
    /// 目标框选：被视觉系统识别到的交互物——四角括号 + 中心十字 + 连到右侧的距离读数。
    /// 这是"机器人在看东西"最直接的表达：框会跟着物体在屏幕上的位置走。
    /// </summary>
    private void DrawTarget(float sx, float sy, float dist)
    {
        float half = CrtTheme.Px(26f);
        float arm = CrtTheme.Px(10f);
        float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));
        var c = new Color(CrtTheme.Done.r, CrtTheme.Done.g, CrtTheme.Done.b, 0.82f);

        float x0 = Mathf.Round(sx - half);
        float y0 = Mathf.Round(sy - half);
        float x1 = Mathf.Round(sx + half);
        float y1 = Mathf.Round(sy + half);

        CrtTheme.Fill(new Rect(x0, y0, arm, t), c);
        CrtTheme.Fill(new Rect(x0, y0, t, arm), c);
        CrtTheme.Fill(new Rect(x1 - arm, y0, arm, t), c);
        CrtTheme.Fill(new Rect(x1 - t, y0, t, arm), c);
        CrtTheme.Fill(new Rect(x0, y1 - t, arm, t), c);
        CrtTheme.Fill(new Rect(x0, y1 - arm, t, arm), c);
        CrtTheme.Fill(new Rect(x1 - arm, y1 - t, arm, t), c);
        CrtTheme.Fill(new Rect(x1 - t, y1 - arm, t, arm), c);

        CrtTheme.Fill(new Rect(sx - CrtTheme.Px(3f), sy, CrtTheme.Px(6f), t), c);
        CrtTheme.Fill(new Rect(sx, sy - CrtTheme.Px(3f), t, CrtTheme.Px(6f)), c);

        // 标签：默认挂在框右侧；贴到屏幕右边时改挂左侧
        float labelW = CrtTheme.Px(230f);
        bool right = x1 + CrtTheme.Px(16f) + labelW < Screen.width - CrtTheme.Px(20f);
        float lx = right ? x1 + CrtTheme.Px(16f) : x0 - CrtTheme.Px(16f) - labelW;
        CrtTheme.Fill(new Rect(right ? x1 + CrtTheme.Px(2f) : lx + labelW + CrtTheme.Px(2f), sy,
            CrtTheme.Px(12f), t), c);

        var mainStyle = CrtTheme.Style(13, CrtTheme.Ink, false, false, TextAnchor.MiddleLeft, false, true);
        var subStyle = CrtTheme.Style(10, CrtTheme.InkDim, false, true, TextAnchor.MiddleLeft);
        CrtTheme.Label(new Rect(lx, Mathf.Round(sy - CrtTheme.Px(20f)), labelW, CrtTheme.Px(20f)),
            "[E] " + currentLabel, mainStyle);
        CrtTheme.Label(new Rect(lx, Mathf.Round(sy + CrtTheme.Px(2f)), labelW, CrtTheme.Px(16f)),
            dist.ToString("F1") + " m", subStyle);
    }

    /// <summary>目标不在画面内（例如贴脸 / 被挡）：退回屏幕中下部的提示条。</summary>
    private void DrawCenterPrompt(float dist)
    {
        var style = CrtTheme.Style(14, CrtTheme.Ink, false, false, TextAnchor.MiddleCenter);
        var content = new GUIContent("[E] " + currentLabel + "  ·  " + dist.ToString("F1") + " m");
        float w = style.CalcSize(content).x + CrtTheme.Px(36f);
        float h = CrtTheme.Px(28f);
        var box = new Rect(Mathf.Round((Screen.width - w) * 0.5f), Mathf.Round(Screen.height * 0.62f), w, h);
        CrtTheme.Panel(box);
        GUI.Label(box, content, style);
    }

    private void Update()
    {
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + scanInterval;
            ScanNearest();
        }
        if (Input.GetKeyDown(interactKey))
        {
            // 开局部署期间不许交互：否则玩家能在"加载中"按 E 触发开门，
            // 跟装载器抢世界激活，正是我们要从开局里排除掉的那类尖峰。暂停期间同理。
            if (!PlayerInputGate.CanAct || GamePause.Paused) return;
            if (verbose)
                Debug.Log("[Interact] 选中=" + (current != null ? ((Component)current).gameObject.name : "无目标")
                          + " 范围内=" + nearby.Count);
            if (current != null) current.Interact(gameObject);
        }
    }

    private void ScanNearest()
    {
        nearby.Clear();
        IInteractable best = null;
        float bestDist = float.MaxValue;
        int bestPri = int.MinValue;
        var pos = transform.position;

        // 准心基准：玩家相机。未就绪（世界 Additive 加载的空窗帧）时跳过准心判定，
        // 只按距离走，避免交互整体失灵。
        Transform cam = PlayerRef.Camera != null ? PlayerRef.Camera.transform : null;

        var items = InteractionRegistry.Items;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            var it = items[i];
            // 已销毁的残留项顺手清出登记表
            if (!IsAlive(it))
            {
                InteractionRegistry.RemoveAt(i);
                continue;
            }

            var point = it.GetInteractionPoint();
            if (point == null) continue;

            nearby.Add(it);

            float d = Vector3.Distance(pos, point.position);
            // 有效距离 = 自身范围与全局上限的较小值（上限一处可调，不必改场景里的序列化值）。
            // 已选中的目标再放宽 rangeHysteresis：玩家站在边界上微动时，没有它就会反复闪。
            bool isCurrent0 = ReferenceEquals(it, current);
            float allow = Mathf.Min(it.InteractionRange, maxInteractionRange) + (isCurrent0 ? rangeHysteresis : 0f);
            if (d > allow) continue;

            // 准心必须落在它身上。已选中的目标放宽容差（滞回），否则准心微颤就让提示闪烁。
            if (requireAim && cam != null)
            {
                bool isCurrent = ReferenceEquals(it, current);
                float tol = isCurrent ? aimTolerance * stickyFactor : aimTolerance;
                if (!IsAimedAt(it, point, cam, tol)) continue;
            }

            // 优先级：容器类在内容物可取时会让位（见 IInteractionPriority）。
            // 优先级不同就与距离无关——不然箱子包住道具时，箱子永远更近而抢走提示。
            int pri = PriorityOf(it);
            if (pri > bestPri || (pri == bestPri && d < bestDist))
            {
                bestDist = d; bestPri = pri; best = it;
            }
        }

        // 滞回：一次没瞄准不算丢失，必须连续 miss 满 releaseAfterMisses 次才放手。
        // 用"计数"而不是"时长"——时长容易被扫描间隔吞掉（保持期小于扫描间隔时永远不生效）。
        if (best != null)
        {
            missStreak = 0;
        }
        else if (current != null && IsAlive(current) && nearby.Contains(current))
        {
            missStreak++;
            if (missStreak < Mathf.Max(2, releaseAfterMisses)) best = current;
            else { current = null; missStreak = 0; }
        }
        else
        {
            missStreak = 0;
        }

        current = best;
        currentLabel = "交互";
        if (best != null)
        {
            // 挂了 InteractionLabel 的交互物用自定义提示文案
            var c = best as Component;
            if (!ReferenceEquals(c, null))
            {
                var label = c.GetComponent<InteractionLabel>();
                if (label != null) currentLabel = label.Text;
            }
        }

        UpdateAimHighlight();
    }

    private void OnDisable() { ClearAimHighlight(); }
    /// <summary>交互物已退出玩法（例如掌心魔方被收走）：不等下一次扫描粘滞衰减，立即清掉当前目标、文字和描边。</summary>
    public void ForgetInteractionTarget(IInteractable target)
    {
        if (!ReferenceEquals(current, target)) return;
        current = null; currentLabel = ""; missStreak = 0; UpdateAimHighlight();
    }
    private void OnDestroy()
    {
        ClearAimHighlight();
        if (aimMat != null) { Destroy(aimMat); aimMat = null; }
    }

    /// <summary>
    /// 瞄准高亮：当前目标若是可拾取物，就给它叠一圈暖色微光。
    /// 只在「目标变化」时增删材质，稳定后每帧零开销。
    /// 与 ScanHighlighter 共存：若物体已被扫描描边（材质里已含同着色器），则跳过，避免重复追加；
    /// 还原时也只在自己追加的材质仍位于末位时才回退，绝不误删别人追加的高亮。
    /// </summary>
    private void UpdateAimHighlight()
    {
        if (!aimHighlight) { ClearAimHighlight(); return; }
        if (ReferenceEquals(current, aimTarget)) return;   // 目标没变，不重复增删

        ClearAimHighlight();
        aimTarget = current;
        if (aimTarget == null) return;
        if (!IsPickupLike(aimTarget)) { aimTarget = null; return; }

        var comp = aimTarget as Component;
        if (ReferenceEquals(comp, null)) { aimTarget = null; return; }
        if (aimMat == null) BuildAimMaterial();
        if (aimMat == null) { aimTarget = null; return; }

        var rs = comp.GetComponentsInChildren<Renderer>(false);
        for (int i = 0; i < rs.Length; i++)
        {
            var r = rs[i];
            if (r == null || !r.enabled) continue;
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;

            var cur = r.sharedMaterials;
            if (ContainsHighlight(cur)) continue;   // 已被扫描描边，让扫描那份负责

            var next = new Material[cur.Length + 1];
            System.Array.Copy(cur, next, cur.Length);
            next[cur.Length] = aimMat;

            aimRenderers.Add(r);
            aimOriginals.Add(cur);
            r.sharedMaterials = next;
        }
    }

    private void ClearAimHighlight()
    {
        for (int i = 0; i < aimRenderers.Count; i++)
        {
            var r = aimRenderers[i];
            if (r == null) continue;
            var mats = r.sharedMaterials;
            // 只有我们自己追加的那份还在末位时才回退；被扫描追加过就交给扫描还原，别误删
            if (mats.Length > 0 && ReferenceEquals(mats[mats.Length - 1], aimMat))
                r.sharedMaterials = aimOriginals[i];
        }
        aimRenderers.Clear();
        aimOriginals.Clear();
        aimTarget = null;
    }

    private void BuildAimMaterial()
    {
        var shader = Shader.Find(AimShaderName);
        if (shader == null)
        {
            Debug.LogWarning("[InteractionRunner] 找不到着色器 " + AimShaderName + "，瞄准微光不生效");
            return;
        }
        aimMat = new Material(shader);
        aimMat.name = "AimHighlight";
        aimMat.hideFlags = HideFlags.DontSave;
        aimMat.SetColor("_Color", aimHighlightColor);
        aimMat.SetFloat("_Intensity", aimHighlightAlpha);
        aimMat.SetFloat("_Power", aimPower);
        aimMat.SetFloat("_Fill", aimFillAmount);
        aimMat.renderQueue = 3009;
    }

    /// <summary>材质数组里是否已有高亮（扫描描边或瞄准微光追加的那份）——避免重复叠加。</summary>
    private static bool ContainsHighlight(Material[] mats)
    {
        for (int i = 0; i < mats.Length; i++)
        {
            var m = mats[i];
            if (m == null || m.shader == null) continue;
            string n = m.shader.name;
            if (n == ScanShaderName || n == AimShaderName) return true;
        }
        return false;
    }

    /// <summary>可拾取物：只按类型名判断（不能跨程序集引用 HeldItem/SpecimenPickup 等）。</summary>
    private static bool IsPickupLike(IInteractable it)
    {
        var c = it as Component;
        if (ReferenceEquals(c, null)) return false;
        string n = c.GetType().Name;
        if (n == "HeldItem") return true;
        if (n == "FloodedKeyItem") return true;
        return n.Contains("Pickup");
    }

    /// <summary>
    /// 准心是否落在该交互物上：屏幕中心射线打进它的包围盒即算命中；
    /// 未命中时用"包围球张角 + 容差角"兜底（吸收旋转带来的 AABB 膨胀误差）。
    /// 没有包围盒可量（纯 C# 实现 / 无网格）时退回纯角度容差。
    /// tolerance 由调用方给：已选中的目标用放大后的容差做滞回，避免提示闪烁。
    /// </summary>
    private bool IsAimedAt(IInteractable it, Transform point, Transform cam, float tolerance)
    {
        Vector3 camPos = cam.position;
        Vector3 to = point.position - camPos;
        float dist = to.magnitude;
        if (dist < 0.01f) return true;          // 贴在脸上，必中

        Vector3 fwd = cam.forward;
        float angle = Vector3.Angle(fwd, to);

        var comp = it as Component;
        Bounds b;
        if (!ReferenceEquals(comp, null) && TryGetBounds(comp, out b))
        {
            // 主判定：准心射线穿过包围盒
            if (b.IntersectRay(new Ray(camPos, fwd))) return true;
            // 兜底：包围球在屏幕上的张角
            float angularRadius = Mathf.Atan2(b.extents.magnitude, dist) * Mathf.Rad2Deg;
            return angle <= angularRadius + tolerance;
        }

        return angle <= tolerance;
    }

    /// <summary>
    /// 交互物的世界包围盒：自身及子物体的碰撞体 + 渲染器。
    /// 刻意不向父链查找——门的父链是门框/房间，取上去会得到一个巨大的盒子，
    /// 准心随便指哪都算命中。
    /// </summary>
    private static bool TryGetBounds(Component comp, out Bounds bounds)
    {
        bounds = default(Bounds);
        bool any = false;

        var cols = comp.GetComponentsInChildren<Collider>(false);
        for (int i = 0; i < cols.Length; i++)
        {
            var col = cols[i];
            if (col == null || !col.enabled) continue;
            if (!any) { bounds = col.bounds; any = true; }
            else bounds.Encapsulate(col.bounds);
        }

        if (!any)
        {
            var rs = comp.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < rs.Length; i++)
            {
                var r = rs[i];
                if (r == null || !r.enabled) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
        }

        return any;
    }

    /// <summary>
    /// 交互物优先级。未实现 <see cref="IInteractionPriority"/> 的一律按 0 处理，
    /// 因此既有交互物行为不变；只有显式声明让位的容器（工具箱/收容台）会被压低。
    /// </summary>
    private static int PriorityOf(IInteractable it)
    {
        var p = it as IInteractionPriority;
        return p != null ? p.InteractionPriority : 0;
    }

    /// <summary>
    /// 判活。注意不能用 `it as Component == null`：`as` 不走 Unity 重载的 ==，
    /// 已销毁的 MonoBehaviour 转换结果并非 null。必须用 ReferenceEquals 区分
    /// "不是 Unity 对象"和"是 Unity 对象但已销毁"两种情况。
    /// </summary>
    private static bool IsAlive(IInteractable it)
    {
        if (ReferenceEquals(it, null)) return false;
        var c = it as Component;
        if (ReferenceEquals(c, null)) return true; // 纯 C# 实现
        return c != null;                          // Unity 对象：重载的 == 能识别已销毁
    }
}
