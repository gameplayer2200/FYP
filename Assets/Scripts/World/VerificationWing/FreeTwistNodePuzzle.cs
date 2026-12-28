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
    private Vector3[] nodeBaseLocalScale = new Vector3[54];
    private const float TokenLiftMeters = 0.23f; // 行进中的圆片抬离盘面，形成独立上层通道
    private const float TokenTransitScale = 0.70f; // 抬起时略缩小，给静止邻居留出轮廓间隙
    private const float PuckRadius = 0.08f; // 实测圆片外径0.160m
    private int previewCircle = -1;
    // 0=无动画，1=单点未到位弹簧回退，2=已锁定后整环补间
    private int tokenAnim;
    private int animCircle = -1, animNode = -1, animDir = 1;
    private float animFromAngle, animVelocity, animElapsed;
    private const float SpringOmega = 13f;       // 临界阻尼 ω：约0.5秒平稳归位
    private const float RingSettleSeconds = 0.44f;
    private float dragAngularVelocity;
    private int[][] ringOrder;
    private float[][] ringTheta;
    private float animProgressFrom, animProgressVelocity, animDuration = 0.4f;
    private float dragProgress, dragTravel;
    public const float LockRatio = 0.58f;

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
    private const float TopDownMargin = 1.32f; // 正俯视取景余量：盘沿完整入镜，中心玻璃舱清晰可见
    private float netScale;
    private float netRpx;
    private bool ownsDragCursor;

    private static Vector2 NodeScreen(int node) { return new Vector2(NodeX[node], NodeY[node]); }

    private static Vector2 CircleScreenCenter(int circle)
    {
        return new Vector2(CircleX[circle / 3], CircleY[circle / 3]);
    }

    /// <summary>从标准还原态初始化：只施加合法整环转动（每步四组三点换位），记录可逆路径，保证一定可以拧正。</summary>
    private void InitializeNodePuzzle()
    {
        state.Reset();
        for (int i = 0; i < 54; i++) nodeColors[StickerNode[i]] = i / 9;
        BuildRingOrder();
        InitializeRestorationHistory();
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
            nodeBaseLocalScale[node] = t.tr.localScale;
        }
    }

    /// <summary>圆盘正俯视：相机在盘心正上方，严格沿世界−Y看，按FOV/宽高比完整容纳盘面。</summary>
    private void ComputeOverheadPose(out Vector3 position, out Quaternion rotation)
    {
        Vector3 target = new Vector3(overheadPlateCenter.x, overheadPlateTop + 0.08f, overheadPlateCenter.z);
        Camera cam = overheadCamera != null ? overheadCamera : PlayerRef.Camera;
        float halfV = Mathf.Tan(Mathf.Max(20f, cam != null ? cam.fieldOfView : 60f) * 0.5f * Mathf.Deg2Rad);
        float aspect = cam != null ? Mathf.Max(0.5f, cam.aspect) : 1.6f; float halfH = halfV * aspect;
        float distance = Mathf.Max(overheadRadiusX / Mathf.Max(0.05f, halfH), overheadRadiusX / Mathf.Max(0.05f, halfV)) * TopDownMargin;
        position = target + Vector3.up * distance;
        rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
    }

    /// <summary>接入即正俯视；保存第一人称相机本地姿态，退出时原样归还。</summary>
    private void BeginOverheadView()
    {
        Camera cam = PlayerRef.Camera; if (cam == null || mazeRoot == null || consoleRoot == null) return;
        Transform dn = consoleRoot.Find("Console_DiscPlate"); Renderer pr = dn != null ? dn.GetComponent<Renderer>() : null; if (pr == null) return;
        Bounds pb = pr.bounds; overheadPlateCenter = pb.center; overheadPlateTop = pb.max.y; overheadRadiusX = pb.extents.x; overheadWorldScale = Mathf.Abs(consoleRoot.lossyScale.x);
        overheadCamera = cam; savedCameraLocalPos = cam.transform.localPosition; savedCameraLocalRot = cam.transform.localRotation;
        overheadActive = true; overheadReturning = false; overheadBlend = 1f; ApplyOverheadView();
    }

    private void ApplyOverheadView()
    {
        if (!overheadActive || overheadCamera == null) return;
        Vector3 posePos; Quaternion poseRot; ComputeOverheadPose(out posePos, out poseRot);
        overheadCamera.transform.position = posePos; overheadCamera.transform.rotation = poseRot;
    }

    private void EndOverheadView() { EndOverheadNow(); }

    private void EndOverheadNow()
    {
        if (overheadActive && overheadCamera != null) { overheadCamera.transform.localPosition = savedCameraLocalPos; overheadCamera.transform.localRotation = savedCameraLocalRot; }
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
        HideRestoreHint();
        RestoreAllTokenVisuals();
        dragNode = dragCircle = dragTarget = -1; dragDeltaAngle = 0f;
        CancelTokenAnimation();
        EndOverheadView();
        if (!ownsDragCursor) return;
        ownsDragCursor = false;
        UiCursorGate.Release();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static float Wrap360(float d) { while (d < 0f) d += 360f; while (d >= 360f) d -= 360f; return d; }

    private void BuildRingOrder()
    {
        ringOrder = new int[9][]; ringTheta = new float[9][];
        for (int c = 0; c < 9; c++)
        {
            int[] ids = (int[])CircleNodes[c].Clone(); Vector2 cc = CircleScreenCenter(c);
            float[] th = new float[ids.Length]; for (int i = 0; i < ids.Length; i++) th[i] = Mathf.Atan2(NodeY[ids[i]] - cc.y, NodeX[ids[i]] - cc.x) * Mathf.Rad2Deg;
            // 关键：按各环自身圆心的相对角排，而非相对盘面原点；否则三点组和真实弧长全都错。
            float[] key = new float[ids.Length]; for (int i = 0; i < ids.Length; i++) key[i] = Wrap360(th[i]);
            System.Array.Sort(key, ids); for (int i = 0; i < ids.Length; i++) { float v = key[i]; th[i] = v >= 180f ? v - 360f : v; }
            // 从最大缺口之后开始排，使四个三点组成为连续的 i/3 块，不跨数组回绕。
            int cut = 0; float maxGap = 0f; for (int i = 0; i < ids.Length; i++) { int j = (i + 1) % ids.Length; float g = Wrap360(th[j] - th[i]); if (g > maxGap) { maxGap = g; cut = j; } }
            ringOrder[c] = new int[ids.Length]; ringTheta[c] = new float[ids.Length];
            for (int i = 0; i < ids.Length; i++) { int k = (cut + i) % ids.Length; ringOrder[c][i] = ids[k]; ringTheta[c][i] = th[k]; }
        }
    }

    private int RingIndex(int circle, int node) { int[] o = ringOrder[circle]; for (int i = 0; i < o.Length; i++) if (o[i] == node) return i; return 0; }
    private float GapPositive(int circle, int idx, int dir)
    {
        int n = ringOrder[circle].Length; int j = ((idx + dir) % n + n) % n;
        return Wrap360(dir > 0 ? ringTheta[circle][j] - ringTheta[circle][idx] : ringTheta[circle][idx] - ringTheta[circle][j]);
    }

    private int TriadDest(int circle, int idx, int dir)
    {
        int n = ringOrder[circle].Length; int t = idx / 3, m = idx % 3, groups = n / 3;
        int nt = ((t + dir) % groups + groups) % groups; return nt * 3 + m;
    }
    /// <summary>一枚点从当前槽位到下一三点组对应槽位的有向真实圆心角，单位度。+方向为正，-方向为负。</summary>
    private float Travel(int circle, int idx, int dir)
    {
        int dst = TriadDest(circle, idx, dir); return Wrap360((ringTheta[circle][dst] - ringTheta[circle][idx]) * dir) * dir;
    }
    /// <summary>视频实测运动：整圈分四组×3；每组内部保持刚性，四组共享归一化进度但按各自真实弧长前进。</summary>
    private void ApplyRingProgress(int circle, int dir, float progress)
    {
        int[] ord = ringOrder[circle];
        float transit = Mathf.Abs(Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress)));
        float lift = TokenLiftMeters * transit;
        float movingScale = Mathf.Lerp(1f, TokenTransitScale, transit);
        float rMove = PuckRadius * movingScale;
        // 1. 先按视频弧长放好运动圆片（抬升+缩小，互不改变路径）。
        for (int i = 0; i < ord.Length; i++) ApplySingleToken(ord[i], circle, progress * Travel(circle, i, dir), lift, movingScale);
        // 2. 静止圆片按第一人称真实投影动态让位：抬升后的运动圆片在屏幕上可能与较远的静止点重合，
        //    因此用相机投影后的中心距和半径计算，而不是只用盘面平面距离。
        Camera cam = overheadCamera != null ? overheadCamera : PlayerRef.Camera;
        if (cam != null)
        {
            float focal = Screen.height / (2f * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f));
            Vector2[] movP = new Vector2[ord.Length]; float[] movR = new float[ord.Length];
            for (int i = 0; i < ord.Length; i++)
            {
                int a = ord[i]; Vector2 cc = CircleScreenCenter(circle); float ang = progress * Travel(circle, i, dir) * Mathf.Deg2Rad; float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                float dx = NodeX[a] - cc.x, dy = NodeY[a] - cc.y; float rx = cc.x + dx * cs - dy * sn, ry = cc.y + dx * sn + dy * cs;
                Vector3 c = new Vector3(overheadPlateCenter.x - rx * overheadWorldScale, nodePuckCenter[a].y + lift, overheadPlateCenter.z + ry * overheadWorldScale);
                movP[i] = cam.WorldToScreenPoint(c); float depth = Vector3.Dot(c - cam.transform.position, cam.transform.forward); movR[i] = rMove * focal / Mathf.Max(0.1f, depth);
            }
            float fade = Mathf.Clamp01(transit / 0.04f); // 起步/落位末尾极短距离内完成让位过渡，离开后平滑恢复
            for (int j = 0; j < 54; j++)
            {
                if (System.Array.IndexOf(ord, j) >= 0 || nodeTiles[j] == null) continue;
                Vector3 cj = nodePuckCenter[j]; Vector2 pj = cam.WorldToScreenPoint(cj);
                float depthJ = Vector3.Dot(cj - cam.transform.position, cam.transform.forward); float rj = PuckRadius * focal / Mathf.Max(0.1f, depthJ);
                float allowed = 1f;
                for (int i = 0; i < ord.Length; i++) { float D = Vector2.Distance(pj, movP[i]); allowed = Mathf.Min(allowed, Mathf.Clamp01((D - movR[i]) / Mathf.Max(0.01f, rj))); }
                float target = Mathf.Lerp(1f, allowed, fade);
                nodeTiles[j].localScale = Vector3.Scale(nodeBaseLocalScale[j], Vector3.one * target);
                nodeTiles[j].position = cj - Vector3.Scale(cj - nodeBaseWorld[j], Vector3.one * target);
            }
        }
    }

    private void RestoreAllTokenVisuals()
    {
        for (int j = 0; j < 54; j++) RestoreToken(j);
    }

    /// <summary>只移动被选中的一枚色点，其余11枚和另一条共享环完全不动。</summary>
    private void ApplySingleToken(int node, int circle, float angleDeg, float liftMeters = 0f, float visualScale = 1f)
    {
        if (node < 0 || node >= 54 || nodeTiles[node] == null) return;
        Vector2 cc = CircleScreenCenter(circle); float a = angleDeg * Mathf.Deg2Rad; float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
        float dx = NodeX[node] - cc.x, dy = NodeY[node] - cc.y;
        float rx = cc.x + dx * cs - dy * sn, ry = cc.y + dx * sn + dy * cs;
        Vector3 nc = new Vector3(overheadPlateCenter.x - rx * overheadWorldScale, nodePuckCenter[node].y, overheadPlateCenter.z + ry * overheadWorldScale);
        float s = Mathf.Clamp(visualScale, 0.4f, 1f);
        nodeTiles[node].localScale = Vector3.Scale(nodeBaseLocalScale[node], Vector3.one * s);
        // 以包围盒中心为基准缩放并抬升，避免网格枢轴偏移造成圆片横向漂移。
        Vector3 liftedCenter = nc + Vector3.up * liftMeters;
        nodeTiles[node].position = liftedCenter - Vector3.Scale(nodePuckCenter[node] - nodeBaseWorld[node], Vector3.one * s);
    }
    private void RestoreToken(int node) { if (node >= 0 && node < 54 && nodeTiles[node] != null) { nodeTiles[node].position = nodeBaseWorld[node]; nodeTiles[node].localScale = nodeBaseLocalScale[node]; } }
    private void CancelTokenAnimation()
    {
        CancelPalmTurnAnimation();
        RestoreAllTokenVisuals(); // 同时恢复被动态让位的静止圆片
        tokenAnim = 0; animCircle = -1; animNode = -1; animElapsed = 0f;
    }

    private void TickNodeDrag()
    {
        Camera cam = overheadActive ? overheadCamera : null;
        if (!nodePuzzleReady || cam == null || overheadWorldScale <= 0f) return;
        TickRestorationHint();
        if (tokenAnim != 0) { TickTokenAnimation(); return; }
        Vector2 mouse = MouseGui();
        if (dragNode < 0)
        {
            dragAngularVelocity = 0f;
            if (!Input.GetMouseButtonDown(0)) return;
            int pick = -1; float best = CrtTheme.Px(21f);
            for (int i = 0; i < 54; i++) { float d = Vector2.Distance(ProjectedNodeGui(cam, i), mouse); if (d < best) { best = d; pick = i; } }
            if (pick < 0) return;
            dragNode = pick; dragTarget = pick; dragCircle = -1; dragDeltaAngle = 0f;
            dragPosScreen = ProjectedNodeGui(cam, pick); dragPosHudScreen = netCenterScreen + NodeScreen(pick) * netScale;
            return;
        }
        if (!Input.GetMouseButton(0)) { CommitNodeDrag(); return; }
        Vector2 ptr; if (!TryPlatePoint(cam, mouse, out ptr)) return;
        Vector2 rc = new Vector2(overheadPlateCenter.x, overheadPlateCenter.z); float ws = overheadWorldScale;
        int c1 = NodeCircleA[dragNode], c2 = NodeCircleB[dragNode];
        Vector2 sc1 = CircleScreenCenter(c1), sc2 = CircleScreenCenter(c2);
        Vector2 wc1 = new Vector2(rc.x - sc1.x * ws, rc.y + sc1.y * ws), wc2 = new Vector2(rc.x - sc2.x * ws, rc.y + sc2.y * ws);
        float dev1 = Mathf.Abs(Vector2.Distance(ptr, wc1) - CircleRadii[CircleRadiusTier[c1]] * ws);
        float dev2 = Mathf.Abs(Vector2.Distance(ptr, wc2) - CircleRadii[CircleRadiusTier[c2]] * ws);
        int chosen = dev1 <= dev2 ? c1 : c2;
        if (chosen != dragCircle) { if (dragCircle >= 0) RestoreAllTokenVisuals(); dragCircle = chosen; dragDeltaAngle = 0f; dragAngularVelocity = 0f; }
        Vector2 wc = dragCircle == c1 ? wc1 : wc2; Vector2 dir = ptr - wc;
        if (dir.sqrMagnitude < 0.000001f) return;
        float radiusWorld = CircleRadii[CircleRadiusTier[dragCircle]] * ws; Vector2 onRing = wc + dir.normalized * radiusWorld;
        dragPosScreen = WorldToGui(cam, new Vector3(onRing.x, overheadPlateTop, onRing.y));
        Vector2 raw = new Vector2(-(onRing.x - rc.x) / ws, (onRing.y - rc.y) / ws); dragPosHudScreen = netCenterScreen + raw * netScale;
        Vector2 ccRaw = CircleScreenCenter(dragCircle);
        float startAng = Mathf.Atan2(NodeY[dragNode] - ccRaw.y, NodeX[dragNode] - ccRaw.x) * Mathf.Rad2Deg;
        float nowAng = Mathf.Atan2(raw.y - ccRaw.y, raw.x - ccRaw.x) * Mathf.Rad2Deg;
        float rawDelta = Mathf.DeltaAngle(startAng, nowAng);
        int idx = RingIndex(dragCircle, dragNode); int stepDir = rawDelta >= 0f ? 1 : -1;
        float travel = Travel(dragCircle, idx, stepDir); // 抓住的点所在三点组的真实有符号弧长
        float maxTravel = Mathf.Abs(travel); float limited = stepDir > 0 ? Mathf.Min(rawDelta, maxTravel * 1.06f) : Mathf.Max(rawDelta, -maxTravel * 1.06f);
        float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime); float vel = (limited - dragDeltaAngle) / dt; dragAngularVelocity = Mathf.Lerp(dragAngularVelocity, Mathf.Clamp(vel, -2000f, 2000f), 0.35f);
        dragDeltaAngle = limited; dragTravel = travel; dragProgress = limited / travel;
        dragPosScreen = ProjectedNodeGui(cam, dragNode); // 保持 HUD 参考，无需伪预览
        ApplyRingProgress(dragCircle, stepDir, dragProgress); // 四组三枚同步，各走各的真实弧长
    }

    private void CommitNodeDrag()
    {
        int circle = dragCircle, node = dragNode; float raw = dragDeltaAngle, vel = dragAngularVelocity; float progress = dragProgress;
        dragNode = dragCircle = dragTarget = -1; dragDeltaAngle = 0f; dragAngularVelocity = 0f; dragProgress = 0f;
        if (circle < 0 || node < 0) { if (node >= 0) RestoreToken(node); return; }
        int dir = raw >= 0f ? 1 : -1; int idx = RingIndex(circle, node); float travel = Travel(circle, idx, dir);
        if (Mathf.Abs(progress) >= LockRatio)
        {
            // 锁定：四组从当前进度一起平滑补间到1，结束时才整组换位。
            animCircle = circle; animDir = dir; animNode = -1; animElapsed = 0f; tokenAnim = 2;
            animProgressFrom = Mathf.Clamp(progress, 0f, 1.06f); animProgressVelocity = 0f;
            animDuration = Mathf.Max(0.16f, RingSettleSeconds * Mathf.Max(0.15f, 1.03f - animProgressFrom));
            BeginPalmTurnAnimation(dir, animDuration); // 只有真的锁定落位才转动掌心魔方并响一次；阻尼回退不响
        }
        else
        {
            // 未锁定：整个四组编队从当前进度/速度由临界阻尼弹簧一起返回0，组内与组间节奏关系保持。
            if (Mathf.Abs(progress) >= 0.03f) RegisterRestoreFailure(); // 明显拖过但没到半程、松手回弹：记一次失败
            animCircle = circle; animNode = -1; animDir = dir; animProgressFrom = progress; animProgressVelocity = travel != 0f ? vel / travel : 0f; animElapsed = 0f; tokenAnim = 1;
        }
    }

    private void TickTokenAnimation()
    {
        animElapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        if (tokenAnim == 1)
        {
            float w = SpringOmega; float t = animElapsed; float x0 = animProgressFrom; float v0 = animProgressVelocity;
            v0 = Mathf.Clamp(v0, -w * Mathf.Abs(x0) * 0.9f, w * Mathf.Abs(x0) * 0.9f);
            float x = (x0 + (v0 + w * x0) * t) * Mathf.Exp(-w * t);
            if (Mathf.Abs(x) < 0.0008f || t > 0.78f) { CancelTokenAnimation(); return; }
            ApplyRingProgress(animCircle, animDir, x);
        }
        else if (tokenAnim == 2)
        {
            float k = Mathf.Clamp01(animElapsed / Mathf.Max(0.05f, animDuration)); float e = k * k * (3f - 2f * k);
            ApplyRingProgress(animCircle, animDir, Mathf.Lerp(animProgressFrom, 1f, e));
            ApplyPalmTurnProgress(e);
            if (k >= 1f) FinishRingTurn();
        }
    }

    private void FinishRingTurn()
    {
        int circle = animCircle, dir = animDir; int[] ord = ringOrder[circle]; int n = ord.Length;
        CompletePalmTurnAnimation();
        for (int i = 0; i < n; i++) RestoreToken(ord[i]);
        int[] old = new int[n]; for (int i = 0; i < n; i++) old[i] = nodeColors[ord[i]];
        // 每个三点组整体移到下一三点组；同组三枚颜色与成员索引保持对应。
        for (int i = 0; i < n; i++) { int dst = TriadDest(circle, i, dir); nodeColors[ord[dst]] = old[i]; }
        tokenAnim = 0; animCircle = -1; animNode = -1; animElapsed = 0f;
        twistCount++; RecordRestorationMove(circle, dir); SyncStateFromNodes(); RefreshAllTiles(); CheckSolved(true);
        if (!collapsing && !levelComplete) HintToast.Show("三点成组 · 整圈平滑吸附到位 · 校准 " + twistCount + " 次", 2.4f);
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
