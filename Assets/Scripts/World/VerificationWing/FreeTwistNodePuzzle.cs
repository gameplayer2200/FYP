using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// CUBE-03 交联环直接操纵玩法：54 个色点固定在 3 个圆心 × 3 档半径的 9 条圆的交点上。
/// 鼠标按住一枚色点沿任一经过它的环拖动；位置自动投影到环线，松手吸附到最近的12节点之一并交换颜色。
/// 每次交换回写 RubiksCubeState 的54枚贴纸颜色，实体圆盘、六面内墙与掌心魔方保持同源。
/// </summary>
public partial class FreeTwistMazeController
{
    // 以下54节点由9条圆的解析交点生成（与模型 Console_ConcentricRings 完全同参数），不是单帧拟合值。
    // 屏幕坐标 Y 向下；圆的纹理仍用 Y 向上。
    private static readonly float[] NodeX = { 0.1435f, -0.3775f, 0.1419f, -0.4773f, 0.0990f, -0.5612f, 0.2433f, -0.3759f, 0.2563f, -0.4903f, 0.2342f, -0.5950f, 0.3272f, -0.3330f, 0.3610f, -0.4682f, 0.3612f, -0.5952f, -0.0002f, 0.0013f, -0.1018f, -0.1001f, -0.2288f, -0.2270f, 0.1012f, 0.1029f, -0.0005f, 0.0016f, -0.1275f, -0.1253f, 0.2281f, 0.2299f, 0.1264f, 0.1286f, -0.0007f, 0.0018f, -0.1424f, 0.3769f, -0.2422f, 0.3754f, -0.3265f, 0.3329f, -0.1409f, 0.4767f, -0.2552f, 0.4897f, -0.3599f, 0.4677f, -0.0984f, 0.5610f, -0.2332f, 0.5944f, -0.3601f, 0.5946f };
    private static readonly float[] NodeY = { 0.0820f, -0.2178f, 0.1983f, -0.1580f, 0.3203f, -0.0596f, 0.0222f, -0.3341f, 0.1469f, -0.2827f, 0.2808f, -0.1963f, -0.0762f, -0.4561f, 0.0605f, -0.4166f, 0.2073f, -0.3431f, 0.4358f, -0.1649f, 0.4922f, -0.2218f, 0.5158f, -0.2459f, 0.4927f, -0.2213f, 0.5659f, -0.2950f, 0.6134f, -0.3431f, 0.5168f, -0.2449f, 0.6140f, -0.3425f, 0.6871f, -0.4162f, 0.0827f, -0.2174f, 0.0235f, -0.3335f, -0.0740f, -0.4552f, 0.1988f, -0.1582f, 0.1479f, -0.2826f, 0.0622f, -0.4162f, 0.3205f, -0.0607f, 0.2815f, -0.1969f, 0.2086f, -0.3433f };
    private static readonly int[] NodeCircleA = { 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 4, 5, 5, 5, 5, 5, 5 };
    private static readonly int[] NodeCircleB = { 3, 3, 4, 4, 5, 5, 3, 3, 4, 4, 5, 5, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 6, 6, 7, 7, 8, 8, 6, 6, 7, 7, 8, 8, 6, 6, 7, 7, 8, 8, 6, 6, 7, 7, 8, 8, 6, 6, 7, 7, 8, 8 };
    // 原 RubiksCubeState 的54枚贴纸位置索引 → 几何节点；一一对应，无重复。
    private static readonly int[] StickerNode = { 0, 2, 4, 6, 8, 10, 12, 14, 16, 5, 3, 1, 11, 9, 7, 17, 15, 13, 48, 42, 36, 50, 44, 38, 52, 46, 40, 37, 43, 49, 39, 45, 51, 41, 47, 53, 18, 24, 30, 20, 26, 32, 22, 28, 34, 31, 25, 19, 33, 27, 21, 35, 29, 23 };
    private static readonly float[] CircleX = { -0.2337f, -0.0003f, 0.2348f };
    private static readonly float[] CircleY = { 0.1349f, -0.2707f, 0.1360f };
    private static readonly int[] CircleRadiusTier = { 0, 1, 2, 0, 1, 2, 0, 1, 2 };
    private static readonly float[] CircleRadii = { 0.3809f, 0.4901f, 0.5993f };
    private static readonly int[][] CircleNodes =
    {
        new int[] { 22, 20, 18, 4, 2, 0, 19, 21, 23, 1, 3, 5 },
        new int[] { 28, 26, 24, 10, 8, 6, 25, 27, 29, 7, 9, 11 },
        new int[] { 34, 32, 30, 16, 14, 12, 31, 33, 35, 13, 15, 17 },
        new int[] { 1, 40, 38, 36, 0, 6, 12, 37, 39, 41, 13, 7 },
        new int[] { 3, 46, 44, 42, 2, 8, 14, 43, 45, 47, 15, 9 },
        new int[] { 11, 5, 52, 50, 48, 4, 10, 16, 49, 51, 53, 17 },
        new int[] { 42, 48, 18, 24, 30, 49, 43, 37, 31, 25, 19, 36 },
        new int[] { 44, 50, 20, 26, 32, 51, 45, 39, 33, 27, 21, 38 },
        new int[] { 52, 22, 28, 34, 53, 47, 41, 35, 29, 23, 40, 46 },
    };

    private readonly int[] nodeColors = new int[54];
    private bool nodePuzzleReady;
    private int dragNode = -1;
    private int dragCircle = -1;
    private int dragTarget = -1;
    private float dragDeltaAngle;
    private Transform[] nodeTiles = new Transform[54];
    private Vector3[] nodeBaseWorld = new Vector3[54]; // 真实 Transform 枢轴原始世界位置
    private Vector3[] nodePuckCenter = new Vector3[54]; // 包围盒中心原始世界位置（位于环上）
    private int previewCircle = -1;
    private bool ringReturning;
    private float ringReturnFromAngle;
    private float ringReturnElapsed;
    private const float RingStepDegrees = 30f;
    private const float RingReturnSeconds = 0.32f;
    private Vector2 dragPosScreen;       // 俯视实体盘上的指针投影像素（GUI 顶左原点）
    private Vector2 dragPosHudScreen;    // 同一投影换到任务终端附件坐标，供 HUD 预览
    private Vector2 netCenterScreen;
    private bool overheadActive;
    private bool overheadReturning;
    private float overheadBlend;
    private Vector3 overheadStartWorldPos;
    private Quaternion overheadStartWorldRot;
    public const float OverheadMoveSeconds = 1.10f; // 接入/退出运镜，不是瞬切
    private Camera overheadCamera;
    private Vector3 savedCameraLocalPos;
    private Quaternion savedCameraLocalRot;
    private Vector3 overheadPlateCenter;
    private float overheadPlateTop;
    private float overheadRadiusX;       // 仅用于取景的盘面外半径
    private float overheadWorldScale;    // 环线原始坐标 → 世界米：独立圆盘实例真实缩放（2.6），不是盘半径2.444
    private const float OverheadElevationDegrees = 45f; // 玩家侧前上方45°俯角，既看清盘面又能看到巨魔方内壁
    private float netScale;
    private float netRpx;
    private bool ownsDragCursor;

    private static Vector2 NodeScreen(int node) { return new Vector2(NodeX[node], NodeY[node]); }

    private static Vector2 CircleScreenCenter(int circle)
    {
        return new Vector2(CircleX[circle / 3], CircleY[circle / 3]);
    }

    /// <summary>从标准还原态初始化54节点：每个节点继承其所属贴纸面的颜色，然后做可逆的环内交换打乱。</summary>
    private void InitializeNodePuzzle()
    {
        for (int i = 0; i < 54; i++) nodeColors[StickerNode[i]] = i / 9;
        var rng = new System.Random(System.DateTime.Now.Millisecond + 7919);
        int prevCircle = -1, prevA = -1, prevB = -1;
        for (int s = 0; s < Mathf.Max(1, scrambleSteps); s++)
        {
            int circle, ia, ib;
            int guard = 0;
            do
            {
                circle = rng.Next(0, CircleNodes.Length);
                ia = rng.Next(0, 12);
                ib = rng.Next(1, 12);
                if (ib == ia) ib = (ib + 1) % 12;
                guard++;
            } while ((circle == prevCircle && ((ia == prevA && ib == prevB) || (ia == prevB && ib == prevA)) || nodeColors[CircleNodes[circle][ia]] == nodeColors[CircleNodes[circle][ib]]) && guard < 200);
            int a = CircleNodes[circle][ia], b = CircleNodes[circle][ib];
            int tmp = nodeColors[a]; nodeColors[a] = nodeColors[b]; nodeColors[b] = tmp;
            prevCircle = circle; prevA = ia; prevB = ib;
        }
        nodePuzzleReady = true;
        twistCount = 0;
        dragNode = dragCircle = dragTarget = -1;
        SyncStateFromNodes();
    }

    /// <summary>把几何节点颜色写回54枚贴纸；贴纸位置不变，颜色按节点归属刷新。</summary>
    private void SyncStateFromNodes()
    {
        if (!nodePuzzleReady) return;
        for (int i = 0; i < 54; i++) state.stickers[i].color = nodeColors[StickerNode[i]];
    }

    private static Vector2 MouseGui()
    {
        Vector3 m = Input.mousePosition;
        return new Vector2(m.x, Screen.height - m.y);
    }

    /// <summary>把54枚实体彩色圆片从旧的展示位一一搬到严格交点；面/行列仍对应同一枚贴纸，颜色由节点状态驱动。</summary>
    private void LayoutNetTilesOnIntersections()
    {
        if (mazeRoot == null || netTiles == null || netTiles.Count == 0) return;
        Transform dn = consoleRoot != null ? consoleRoot.Find("Console_DiscPlate") : null; if (dn == null) return;
        Renderer pr = dn.GetComponent<Renderer>(); if (pr == null) return;
        Bounds pb = pr.bounds;
        // 关键：环线 Mesh 用局部原始坐标绘制，实例 scale=2.6；FBX 镜像导致世界 X=−原始X×2.6，世界 Z=原始Ydown×2.6。
        float ws = Mathf.Abs(consoleRoot.lossyScale.x);
        if (ws < 0.01f) return;
        foreach (var t in netTiles)
        {
            if (t == null || t.tr == null || t.rend == null) continue;
            int idx = t.face * 9 + t.r * 3 + t.c;
            int node = StickerNode[idx];
            Vector3 cur = t.rend.bounds.center;
            Vector3 want = new Vector3(pb.center.x - NodeX[node] * ws, cur.y, pb.center.z + NodeY[node] * ws);
            t.tr.position += want - cur;
            nodeTiles[node] = t.tr;
            nodeBaseWorld[node] = t.tr.position;
            nodePuckCenter[node] = t.rend.bounds.center;
        }
    }

    /// <summary>接入专用机位：从玩家侧(+Z)前上方倾斜俯看圆盘；按当前FOV/宽高比求能完整容纳盘面的距离。</summary>
    private void ComputeOverheadPose(out Vector3 position, out Quaternion rotation)
    {
        Vector3 target = new Vector3(overheadPlateCenter.x, overheadPlateTop, overheadPlateCenter.z);
        Camera cam = overheadCamera != null ? overheadCamera : PlayerRef.Camera;
        float halfV = Mathf.Tan(Mathf.Max(20f, cam != null ? cam.fieldOfView : 60f) * 0.5f * Mathf.Deg2Rad);
        float aspect = cam != null ? Mathf.Max(0.5f, cam.aspect) : 1.6f;
        float halfH = halfV * aspect;
        float elev = OverheadElevationDegrees * Mathf.Deg2Rad;
        float sin = Mathf.Sin(elev), cos = Mathf.Cos(elev);
        // 倾斜后盘面纵向投影缩短；分别满足左右与上下半角，再留 50% 取景边距让巨魔方同框。
        float needH = overheadRadiusX / Mathf.Max(0.05f, halfH);
        float needV = overheadRadiusX * sin / Mathf.Max(0.05f, halfV);
        float distance = Mathf.Max(needH, needV) * 1.50f; // 留足画幅：圆盘完整入镜，周围巨魔方内壁同时可见
        position = target + new Vector3(0f, sin, cos) * distance;
        rotation = Quaternion.LookRotation(target - position, Vector3.up);
    }

    /// <summary>不再切相机：只绑定玩家当前第一人称相机与盘面几何，供鼠标射线求交。</summary>
    private void BeginOverheadView()
    {
        Camera cam = PlayerRef.Camera;
        if (cam == null || mazeRoot == null || consoleRoot == null) return;
        Transform dn = consoleRoot.Find("Console_DiscPlate");
        Renderer pr = dn != null ? dn.GetComponent<Renderer>() : null; if (pr == null) return;
        Bounds pb = pr.bounds;
        overheadPlateCenter = new Vector3(pb.center.x, pb.center.y, pb.center.z);
        overheadPlateTop = pb.max.y;
        overheadRadiusX = pb.extents.x;
        overheadWorldScale = Mathf.Abs(consoleRoot.lossyScale.x);
        overheadCamera = cam;
        overheadActive = true;
        overheadReturning = false; overheadBlend = 0f;
    }

    // 保留旧空壳给并行部分引用：绝不写相机位置或旋转，第一人称相机完全归 PlayerMovement。
    private void ApplyOverheadView() { }

    private void EndOverheadView() { EndOverheadNow(); }

    private void EndOverheadNow()
    {
        overheadActive = false; overheadReturning = false; overheadBlend = 0f; overheadCamera = null;
    }

    private Vector2 WorldToGui(Camera cam, Vector3 world)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        return new Vector2(sp.x, Screen.height - sp.y);
    }

    private Vector3 NodeWorld(int node)
    {
        return new Vector3(overheadPlateCenter.x - NodeX[node] * overheadWorldScale, overheadPlateTop, overheadPlateCenter.z + NodeY[node] * overheadWorldScale);
    }

    private Vector2 ProjectedNodeGui(Camera cam, int node)
    {
        return WorldToGui(cam, NodeWorld(node));
    }

    /// <summary>把鼠标 GUI 像素变成相机射线，再与圆盘表面平面求交；倾斜透视下仍精确对应真实盘面。</summary>
    private bool TryPlatePoint(Camera cam, Vector2 mouseGui, out Vector2 plateXZ)
    {
        plateXZ = Vector2.zero;
        Ray ray = cam.ScreenPointToRay(new Vector3(mouseGui.x, Screen.height - mouseGui.y, 0f));
        Plane plane = new Plane(Vector3.up, new Vector3(overheadPlateCenter.x, overheadPlateTop, overheadPlateCenter.z));
        float enter;
        if (!plane.Raycast(ray, out enter) || enter < 0f) return false;
        Vector3 hit = ray.GetPoint(enter);
        plateXZ = new Vector2(hit.x, hit.z);
        return true;
    }

    private void AcquireDragCursor()
    {
        if (ownsDragCursor) return;
        ownsDragCursor = true;
        UiCursorGate.Acquire();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BeginOverheadView();
    }

    private void ReleaseDragCursor()
    {
        dragNode = dragCircle = dragTarget = -1; dragDeltaAngle = 0f;
        ResetRingPreview();
        EndOverheadView();
        if (!ownsDragCursor) return;
        ownsDragCursor = false;
        UiCursorGate.Release();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>倾斜俯视下直接在实体盘上拾取：鼠标射线投到盘面，平面内贴圆，再投回屏幕预览。</summary>
    private void TickNodeDrag()
    {
        Camera cam = overheadActive ? overheadCamera : null;
        if (!nodePuzzleReady || cam == null || overheadWorldScale <= 0f) return;
        if (ringReturning) { TickRingReturn(); return; } // 回退期间不再接受新的拖动
        Vector2 mouse = MouseGui();
        if (dragNode < 0)
        {
            if (!Input.GetMouseButtonDown(0)) return;
            int pick = -1; float best = CrtTheme.Px(19f);
            for (int i = 0; i < 54; i++)
            {
                float d = Vector2.Distance(ProjectedNodeGui(cam, i), mouse);
                if (d < best) { best = d; pick = i; }
            }
            if (pick < 0) return;
            dragNode = pick; dragTarget = pick; dragCircle = -1; dragDeltaAngle = 0f;
            dragPosScreen = ProjectedNodeGui(cam, pick);
            dragPosHudScreen = netCenterScreen + NodeScreen(pick) * netScale;
            return;
        }
        if (!Input.GetMouseButton(0))
        {
            CommitNodeDrag();
            return;
        }
        Vector2 ptr;
        if (!TryPlatePoint(cam, mouse, out ptr)) return;
        Vector2 rc = new Vector2(overheadPlateCenter.x, overheadPlateCenter.z);
        float ws = overheadWorldScale;
        int c1 = NodeCircleA[dragNode], c2 = NodeCircleB[dragNode];
        Vector2 sc1 = CircleScreenCenter(c1), sc2 = CircleScreenCenter(c2);
        Vector2 wc1 = new Vector2(rc.x - sc1.x * ws, rc.y + sc1.y * ws);
        Vector2 wc2 = new Vector2(rc.x - sc2.x * ws, rc.y + sc2.y * ws);
        float dev1 = Mathf.Abs(Vector2.Distance(ptr, wc1) - CircleRadii[CircleRadiusTier[c1]] * ws);
        float dev2 = Mathf.Abs(Vector2.Distance(ptr, wc2) - CircleRadii[CircleRadiusTier[c2]] * ws);
        dragCircle = dev1 <= dev2 ? c1 : c2;
        Vector2 wc = dragCircle == c1 ? wc1 : wc2;
        Vector2 dir = ptr - wc;
        if (dir.sqrMagnitude < 0.000001f) { dragTarget = dragNode; return; }
        // 自动校正：盘面内把指针方向投影到理想圆半径，再按真实相机投回屏幕；偏差再大也沿环滑动。
        float radiusWorld = CircleRadii[CircleRadiusTier[dragCircle]] * ws;
        Vector2 onRing = wc + dir.normalized * radiusWorld;
        dragPosScreen = WorldToGui(cam, new Vector3(onRing.x, overheadPlateTop, onRing.y));
        Vector2 raw = new Vector2(-(onRing.x - rc.x) / ws, (onRing.y - rc.y) / ws);
        dragPosHudScreen = netCenterScreen + raw * netScale;
        int nearest = dragNode; float nd = float.MaxValue;
        int[] nodes = CircleNodes[dragCircle];
        for (int k = 0; k < nodes.Length; k++)
        {
            Vector3 np = NodeWorld(nodes[k]);
            float d = Vector2.Distance(ptr, new Vector2(np.x, np.z));
            if (d < nd) { nd = d; nearest = nodes[k]; }
        }
        dragTarget = nearest;
        Vector2 ccRaw = CircleScreenCenter(dragCircle);
        float startAng = Mathf.Atan2(NodeY[dragNode] - ccRaw.y, NodeX[dragNode] - ccRaw.x) * Mathf.Rad2Deg;
        float nowAng = Mathf.Atan2(raw.y - ccRaw.y, raw.x - ccRaw.x) * Mathf.Rad2Deg;
        dragDeltaAngle = Mathf.DeltaAngle(startAng, nowAng);
        ApplyRingPreview(dragCircle, dragDeltaAngle); // 随每帧指针角度连续滑动全部环点
    }

    /// <summary>没转过完整槽位就松手：从当前实际角度缓动回0，绝不一帧切回。</summary>
    private void TickRingReturn()
    {
        ringReturnElapsed += Time.deltaTime;
        float k = Mathf.Clamp01(ringReturnElapsed / RingReturnSeconds);
        float eased = Mathf.SmoothStep(0f, 1f, k);
        ApplyRingPreview(previewCircle, Mathf.Lerp(ringReturnFromAngle, 0f, eased));
        if (k >= 1f) { ringReturning = false; ResetRingPreview(); }
    }

    /// <summary>连续拖动预览：整条环的12枚圆点绕真实圆心按当前指针角度刚性旋转，绝不是松手瞬跳。</summary>
    private void ApplyRingPreview(int circle, float deltaDeg)
    {
        if (circle < 0) return;
        if (previewCircle >= 0 && previewCircle != circle) { ringReturning = false; ResetRingPreview(); }
        previewCircle = circle;
        Vector2 cc = CircleScreenCenter(circle);
        float r = Mathf.DeltaAngle(0f, deltaDeg) * Mathf.Deg2Rad;
        float cs = Mathf.Cos(r), sn = Mathf.Sin(r);
        int[] ns = CircleNodes[circle];
        for (int k = 0; k < ns.Length; k++)
        {
            int j = ns[k]; if (nodeTiles[j] == null) continue;
            float dx = NodeX[j] - cc.x, dy = NodeY[j] - cc.y;
            float rx = cc.x + dx * cs - dy * sn, ry = cc.y + dx * sn + dy * cs;
            Vector3 newCenter = new Vector3(overheadPlateCenter.x - rx * overheadWorldScale, nodePuckCenter[j].y, overheadPlateCenter.z + ry * overheadWorldScale);
            nodeTiles[j].position = nodeBaseWorld[j] + (newCenter - nodePuckCenter[j]);
        }
    }

    private void ResetRingPreview()
    {
        if (previewCircle >= 0) { int[] ns = CircleNodes[previewCircle]; for (int k = 0; k < ns.Length; k++) { int j = ns[k]; if (nodeTiles[j] != null) nodeTiles[j].position = nodeBaseWorld[j]; } }
        previewCircle = -1; ringReturning = false;
    }

    private void CommitNodeDrag()
    {
        int circle = dragCircle; float delta = dragDeltaAngle;
        dragNode = dragCircle = dragTarget = -1; dragDeltaAngle = 0f;
        if (circle < 0) { ResetRingPreview(); return; }
        int[] ns = CircleNodes[circle]; int len = ns.Length;
        int full = Mathf.FloorToInt(Mathf.Abs(delta) / RingStepDegrees);
        if (full <= 0)
        {
            // 未转到位：保留最后预览角度并从那里平滑退回，不是 Reset 硬切。
            ringReturning = true; ringReturnFromAngle = delta; ringReturnElapsed = 0f;
            if (previewCircle != circle) ApplyRingPreview(circle, delta); // 保证从松手瞬间的同一角度开始回退
            if (!collapsing && !levelComplete) HintToast.Show("未转到位 · 圆点正在回退", 1.4f);
            return;
        }
        ringReturning = false;
        ResetRingPreview(); // 只有真正转过完整槽位才吸附到目标节点
        int steps = (delta > 0f ? full : -full) % len;
        int[] old = new int[len]; for (int i = 0; i < len; i++) old[i] = nodeColors[ns[i]];
        for (int i = 0; i < len; i++)
        {
            int dst = ((i + steps) % len + len) % len; // 正向拖动：圆点沿角度增加方向移到下一个槽位
            nodeColors[ns[dst]] = old[i];
        }
        twistCount++;
        SyncStateFromNodes();
        RefreshAllTiles();
        CheckSolved(true);
        if (!collapsing && !levelComplete) HintToast.Show("圆点已沿环滑动并吸附 · 校准 " + twistCount + " 次", 2.4f);
    }

    /// <summary>真实转层完成后，从 RubiksCubeState 的位置颜色反写54节点颜色。</summary>
    private void SyncNodesFromState()
    {
        if (!nodePuzzleReady) return;
        for (int i = 0; i < 54; i++) nodeColors[StickerNode[i]] = state.stickers[i].color;
    }

    /// <summary>当前预览：拖拽中的色点沿环滑动，目标节点在原位显示被交换的色；松手后两色归位到严格节点。</summary>
    private int VisibleNodeColor(int node)
    {
        if (dragNode >= 0 && dragTarget >= 0)
        {
            if (node == dragNode && dragNode != dragTarget) return nodeColors[dragTarget];
            if (node == dragTarget && dragTarget != dragNode) return -1; // 由拖拽中的源色点覆盖
        }
        return nodeColors[node];
    }
}
