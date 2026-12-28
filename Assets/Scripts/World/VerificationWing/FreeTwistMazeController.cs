using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 标准三阶魔方 · 拓扑降维空间异常控制器。
///
/// 玩家身处魔方内部，正中心的台子上有一枚二维展开图盘：
/// - 在盘前按 E 进入操作模式：1/2/3 选三轴，A/D 选层，空格拧 90°（Shift 反向）；
/// - 26 个立体块、六面内墙与台面 54 格二维图同步换位（平面上即一条 12 格环带循环移位）；
/// - 玩家若在拧动层内，位置与朝向跟着空间一起翻转；
/// - 六面各自九格同色 = 还原：三维魔方坍缩成掌心道具落在台面上，玩家拾起即完成核验。
/// - 传送门由关卡作者自行摆放；当前场景不含门，拾起结算不依赖门。HUD 见 FreeTwistMazeHud.cs。
/// 无扣分、无失败态。轴/面/格点基向量均由导入几何自校准。
/// </summary>
public partial class FreeTwistMazeController : MonoBehaviour, IInteractable
{
    [Header("关联")]
    public Transform mazeRoot;            // FYP_FreeTwistMaze.fbx 导入后的根
    public Transform returnDoor;          // 可选：外部通关门
    public Transform externalCube;        // 掌心魔方道具（空则为本物体），与内部空间同步拧动

    [Header("玩法")]
    public int scrambleSteps = 4;         // 开局轻度打乱步数，内外两副魔方一起打乱
    public bool placePlayerInside = true; // 开局把玩家放进魔方内部、站在中心台前
    public Vector3 insideLocalPosition = new Vector3(0f, -1.75f, -2.00f);
    public Transform exitPoint;           // 预留：外部出口
    public float collapsedScale = 0.0015f; // 坍缩比例：15.2m * 2.6 * 0.0015 ≈ 6cm 掌心道具
    public float collapseDuration = 1.15f;
    public float rewardRiseDuration = 3.2f; // 复原后掌心魔方从圆盘中心缓慢升起的时长
    public Light portalLight;             // 还原后才点亮的传送门内光源（可选）

    [Header("交互")]
    public float interactionRange = 6.5f; // 放大接入范围：站在透明底板上无需挪位置找距离
    public float twistAngle = 90f;
    public float twistDuration = 0.38f;

    [Header("离场")]
    public float exitPlaneLocalY = 1.15f; // 光门所在的魔方本地平面（Blender Y）
    public float exitHalfWidth = 0.46f;
    public float exitFadeDuration = 1.25f;

    [Header("入口")]
    public bool requirePortalEntry = true; // 先在腔外走向入口门，穿过后才进入魔方世界
    public GameObject entranceRoot;        // 入口甲板与门体；进入后整组隐藏
    public Transform entranceThreshold;    // 门面变换：forward 指向来客，本地 z 跨过 0 即穿门
    public float entranceHalfWidth = 1.15f;
    public Transform exitPortal; // 挂在 InnerTile_Bottom_01 上的 anywhere-door 预制件根

    private class CubeBlock
    {
        public Transform tr;
        public int ix, iy, iz;
        public CubeBlock(Transform t, int x, int y, int z) { tr = t; ix = x; iy = y; iz = z; }
    }

    private class TileRef
    {
        public Transform tr;
        public Renderer rend;
        public Vector3 meshCenter;
        public int face;
        public int r, c;
    }

    private readonly List<CubeBlock> blocks = new List<CubeBlock>();
    private readonly List<CubeBlock> externalBlocks = new List<CubeBlock>();
    private readonly List<TileRef> innerTiles = new List<TileRef>();
    private readonly List<TileRef> netTiles = new List<TileRef>();
    private readonly Dictionary<string, Vector3> indexLocalPos = new Dictionary<string, Vector3>();
    private readonly Dictionary<string, Vector3> externalIndexLocalPos = new Dictionary<string, Vector3>();
    private readonly Vector3[] axisLocal = new Vector3[3];
    private readonly Vector3[] externalAxisLocal = new Vector3[3];
    private float externalCellSize;
    private readonly Vector3[] faceNormalLocal = new Vector3[6];
    private readonly Vector3[] faceULocal = new Vector3[6];
    private readonly Vector3[] faceVLocal = new Vector3[6];
    private readonly Vector3[] faceCenterLocal = new Vector3[6];
    private readonly Material[] faceMaterials = new Material[6];
    private readonly RubiksCubeState state = new RubiksCubeState();

    private Transform cubeShell;
    public Transform consoleRoot; // 独立圆盘预制件实例，不是巨魔方子对象（场景显式引用）
    private Transform doorGlow;
    private Renderer[] itemRenderers;
    private float cellSize;
    private float tileStep;
    private bool calibrated;
    private bool held;          // 盘面操作模式
    private int interactArmedFrame = -1; // 接入当帧不允许同一个E键立即退出
    private bool twisting;
    private bool collapsing;
    private bool collapsed;     // 空间已坍缩为掌心道具
    private bool holdingItem;
    private bool exitUnlocked;
    private bool playerInside;
    private int axis = 0;       // 0=横(U/D)=逻辑Z  1=竖(R/L)=逻辑X  2=前(F/B)=逻辑Y
    private int layer = 0;      // 0/1/2；脚踩底砖，默认横轴选中最底层
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private Transform innerFloor;
    private InteractionLabel label;
    private Material glowMaterial;
    private Renderer[] shellRenderers;
    private bool ownsInputLock;
    private bool hadLockBefore;
    private bool ignoreInteractUntilRelease;
    private bool exiting;
    private bool levelComplete;
    private float completeAt;
    private float innerFloorTopLocalZ;
    private int twistCount;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }
    public bool ExitUnlocked { get { return exitUnlocked; } }
    public bool IsCalibrated { get { return calibrated; } }
    public bool IsHeld { get { return held; } }
    public bool IsTwisting { get { return twisting; } }
    public bool IsCollapsed { get { return collapsed; } }
    public bool IsHoldingItem { get { return holdingItem; } }
    public bool IsLevelComplete { get { return levelComplete; } }
    public int SelectedAxis { get { return axis; } }
    public int SelectedLayer { get { return layer; } }
    public RubiksCubeState State { get { return state; } }

    private void Awake()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;
        itemRenderers = GetComponentsInChildren<Renderer>(true);
        interactionRange = Mathf.Max(interactionRange, 6.5f); // 场景序列化旧值可能更小，运行时显式抬到足够大的接入范围
        var runner = PlayerRef.Root != null ? PlayerRef.Root.GetComponent<InteractionRunner>() : null; if (runner != null) runner.RelaxAimForCube(7.5f, 22f); // 大幅放宽准心角度，不再要求精确对准掌心
        label = GetComponent<InteractionLabel>();
        if (label == null) label = gameObject.AddComponent<InteractionLabel>();
        RefreshLabel();
        CalibrateFromMesh();
    }

    private void Start()
    {
        if (!calibrated) return;
        LayoutNetTilesOnIntersections(); // 实体圆片也逐一归位：54枚都在严格交点上
        InitializeNodePuzzle(); // 交联环拖拽玩法：54色点落在严格交点，打乱由环内交换生成
        RefreshAllTiles();
        CheckSolved(false);
        EnsureSolidInterior();
        if (requirePortalEntry && entranceRoot != null && entranceThreshold != null) StandAtEntrance();
        else if (placePlayerInside) EnterMaze();
    }

    private void StandAtEntrance()
    {
        playerInside = false;
        held = false;
        collapsed = false;
        ReleaseInputLock();
        Vector3 spawn = entranceThreshold.position + entranceThreshold.forward * 11f;
        spawn.y = entranceThreshold.position.y;
        Quaternion rot = Quaternion.LookRotation(-entranceThreshold.forward, Vector3.up);
        var pm = PlayerRef.Root != null ? PlayerRef.Root.GetComponent<PlayerMovement>() : null;
        if (pm != null)
        {
            pm.TeleportTo(spawn, rot);
            pm.SetLook(rot.eulerAngles.y, -4f); // 略微仰看巨大的魔方外壁与发光门，而不是默认低头
        }
        else if (PlayerRef.Root != null) PlayerRef.Teleport(spawn, rot);
        RefreshLabel();
        HintToast.Show("前方是核验魔方世界的入口 · 走入光门进入内腔", 6f);
    }

    private bool CrossedEntrance()
    {
        if (entranceThreshold == null || PlayerRef.Root == null) return false;
        Vector3 p = entranceThreshold.InverseTransformPoint(PlayerRef.Root.position);
        return p.z <= 0.05f && p.z >= -1.8f && Mathf.Abs(p.x) <= entranceHalfWidth && p.y >= -0.25f && p.y <= 4.2f;
    }

    private void OnEnable() { if (!discInteractionRetired) InteractionRegistry.Register(this); }
    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        ReleaseDragCursor();
        EndOverheadNow(); // 组件禁用/销毁时不能停在运镜中途
        ForceStopPalmInspect();
        if (palmTurnAudio != null) palmTurnAudio.Stop();
        ReleaseInputLock();
    }

    private void AcquireInputLock()
    {
        if (ownsInputLock) return;
        hadLockBefore = PlayerInputGate.Locked;
        ownsInputLock = true;
        PlayerInputGate.Set(true);
    }

    private void ReleaseInputLock()
    {
        if (!ownsInputLock) return;
        ownsInputLock = false;
        PlayerInputGate.Set(hadLockBefore);
    }

    private void RefreshLabel()
    {
        if (discInteractionRetired) { if (label != null) label.Text = ""; return; }
        if (label == null) return;
        if (levelComplete) label.Text = "核验完成";
        else if (collapsed) label.Text = holdingItem ? "放下掌心魔方" : "拾起掌心魔方";
        else label.Text = held ? "离开二维展开盘" : "接入二维展开盘";
    }

    /// <summary>从模型初始几何推导轴、面法线、展开图基向量与材质，不假定轴向</summary>
    private void CalibrateFromMesh()
    {
        if (mazeRoot == null) return;
        cubeShell = mazeRoot.Find("CubeShell");
        if (consoleRoot == null)
        {
            var found = GameObject.Find("CUBE-03_中心圆盘");
            if (found != null) consoleRoot = found.transform;
        }
        if (cubeShell == null) cubeShell = mazeRoot;
        doorGlow = consoleRoot != null ? consoleRoot.Find("Door_Return_Glow") : null;

        var scan = new List<Transform>(mazeRoot.GetComponentsInChildren<Transform>(true));
        if (consoleRoot != null) scan.AddRange(consoleRoot.GetComponentsInChildren<Transform>(true));
        var all = scan.ToArray();
        var byIndex = new Dictionary<string, Transform>();
        foreach (var t in all)
        {
            if (t.name.StartsWith("Cube_") && t.name.Length >= 8)
            {
                int ix = t.name[5] - '0', iy = t.name[6] - '0', iz = t.name[7] - '0';
                if (ix <= 2 && iy <= 2 && iz <= 2)
                {
                    var b = new CubeBlock(t, ix, iy, iz);
                    blocks.Add(b);
                    string key = ix + "," + iy + "," + iz;
                    byIndex[key] = t;
                    indexLocalPos[key] = t.localPosition;
                }
            }
            else if (t.name.StartsWith("Sticker_Cube_") && t.name.Length > "Sticker_Cube_".Length + 4)
            {
                string rest = t.name.Substring("Sticker_Cube_".Length); // 例 "112_Top"
                int us = rest.IndexOf('_');
                if (us == 3)
                {
                    string face = rest.Substring(us + 1);
                    int idx = Array.IndexOf(RubiksCubeState.FaceNames, face);
                    if (idx >= 0)
                    {
                        Vector3Int n = RubiksCubeState.FaceNormals[idx];
                        if (rest[0] - '0' == 1 + n.x && rest[1] - '0' == 1 + n.y
                            && rest[2] - '0' == 1 + n.z)
                        {
                            var r = t.GetComponent<Renderer>();
                            if (r != null) faceMaterials[idx] = r.sharedMaterial;
                        }
                    }
                }
            }
            else if (t.name.StartsWith("InnerTile_") || t.name.StartsWith("NetTile_"))
            {
                var r = t.GetComponent<Renderer>();
                if (r == null) continue;
                bool isNet = t.name.StartsWith("NetTile_");
                int s0 = (isNet ? "NetTile_" : "InnerTile_").Length;
                string face = t.name.Substring(s0, t.name.IndexOf('_', s0) - s0);
                int idx = Array.IndexOf(RubiksCubeState.FaceNames, face);
                string tail = t.name.Substring(t.name.LastIndexOf('_') + 1);
                if (idx >= 0 && tail.Length == 2)
                {
                    int rr = tail[0] - '0', cc = tail[1] - '0';
                    var tile = new TileRef { tr = t, rend = r, face = idx, r = rr, c = cc,
                                             meshCenter = MeshCenter(t) };
                    if (isNet) netTiles.Add(tile); else innerTiles.Add(tile);
                }
            }
        }
        if (blocks.Count < 26) return;

        Transform p000 = byIndex["0,0,0"], p100 = byIndex["1,0,0"],
                  p010 = byIndex["0,1,0"], p001 = byIndex["0,0,1"];
        // Blender → Unity FBX 对手性做了镜像：名称里的 ix 原始顺序被翻到本地 +X→−X。
        // 以实际格心求出的差向量指向「原始 ix 递减」方向；取反后才与 RubiksCubeState
        // 的抽象 +X/+Y/+Z 旋向一一对应，否则六面颜色会朝相反方向转。
        axisLocal[0] = -(p100.localPosition - p000.localPosition).normalized;
        axisLocal[1] = -(p010.localPosition - p000.localPosition).normalized;
        axisLocal[2] = -(p001.localPosition - p000.localPosition).normalized;
        cellSize = Vector3.Distance(p000.localPosition, p100.localPosition);

        for (int f = 0; f < 6; f++)
        {
            string name = RubiksCubeState.FaceNames[f];
            Vector3Int n = RubiksCubeState.FaceNormals[f];
            faceCenterLocal[f] = byIndex[(1 + n.x) + "," + (1 + n.y) + "," + (1 + n.z)].localPosition;
            TileRef t00 = FindInner(name, "00"), t20 = FindInner(name, "20"), t02 = FindInner(name, "02");
            if (t00 != null && t20 != null && t02 != null)
            {
                Vector3 sum = Vector3.zero;
                foreach (var it in innerTiles)
                    if (it.face == f) sum += it.meshCenter;
                faceNormalLocal[f] = -sum.normalized; // 九格平均抵消切向偏移
                // 状态机在原始 Blender 抽象坐标里演算；Unity 本地 X 被镜像，
                // 所以把状态的切向基过一遍 M=(-x,y,z) 再投到实际几何上。
                Vector3Int ua = RubiksCubeState.TangentU(n);
                Vector3Int va = RubiksCubeState.Cross(n, ua);
                faceULocal[f] = new Vector3(-ua.x, ua.y, ua.z).normalized;
                faceVLocal[f] = new Vector3(-va.x, va.y, va.z).normalized;
                tileStep = Vector3.Distance(t00.meshCenter, t20.meshCenter) / 2f;
            }
            else
            {
                faceNormalLocal[f] = faceCenterLocal[f].normalized;
            }
        }
        CalibrateExternalCube();
        calibrated = true;
    }

    /// <summary>校准掌心道具的 26 块 ItemCube_ixiyiz，使其与内部空间同轴同层</summary>
    private void CalibrateExternalCube()
    {
        Transform root = externalCube != null ? externalCube : transform;
        if (root == null) return;
        var byIndex = new Dictionary<string, Transform>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("ItemCube_") || t.name.Length < 12) continue;
            int ix = t.name[9] - '0', iy = t.name[10] - '0', iz = t.name[11] - '0';
            if (ix < 0 || ix > 2 || iy < 0 || iy > 2 || iz < 0 || iz > 2) continue;
            externalBlocks.Add(new CubeBlock(t, ix, iy, iz));
            string key = ix + "," + iy + "," + iz;
            byIndex[key] = t;
            externalIndexLocalPos[key] = t.localPosition;
        }
        if (externalBlocks.Count < 26 || !byIndex.ContainsKey("0,0,0")) return;
        Transform a = byIndex["0,0,0"], b = byIndex["1,0,0"],
                  c = byIndex["0,1,0"], d = byIndex["0,0,1"];
        externalAxisLocal[0] = -(b.localPosition - a.localPosition).normalized;
        externalAxisLocal[1] = -(c.localPosition - a.localPosition).normalized;
        externalAxisLocal[2] = -(d.localPosition - a.localPosition).normalized;
        externalCellSize = Vector3.Distance(b.localPosition, a.localPosition);
    }

    private readonly Material[] palmMaterials = new Material[6];
    private void CachePalmMaterials()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (!r.name.StartsWith("Sticker_ItemCube_") || r.sharedMaterial == null) continue;
            string mn = r.sharedMaterial.name;
            if (mn.EndsWith("White")) palmMaterials[0] = r.sharedMaterial;
            else if (mn.EndsWith("Yellow")) palmMaterials[1] = r.sharedMaterial;
            else if (mn.EndsWith("Red")) palmMaterials[2] = r.sharedMaterial;
            else if (mn.EndsWith("Orange")) palmMaterials[3] = r.sharedMaterial;
            else if (mn.EndsWith("Green")) palmMaterials[4] = r.sharedMaterial;
            else if (mn.EndsWith("Blue")) palmMaterials[5] = r.sharedMaterial;
        }
    }

    /// <summary>把state六面颜色画到掌心魔方26块模型的可见贴纸上；每次圆点运动后颜色立刻同步。</summary>
    private void RefreshPalmCubeVisual()
    {
        if (externalBlocks == null || externalBlocks.Count < 26) return;
        for (int i = 0; i < palmMaterials.Length; i++) if (palmMaterials[i] == null) CachePalmMaterials();
        foreach (var blk in externalBlocks)
        {
            if (blk.tr == null) continue;
            Vector3Int cell = new Vector3Int(blk.ix - 1, blk.iy - 1, blk.iz - 1);
            foreach (var r in blk.tr.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("Sticker_ItemCube_")) continue;
                int us = r.name.LastIndexOf('_'); if (us < 0 || us + 1 >= r.name.Length) continue;
                string dir = r.name.Substring(us + 1);
                int face = System.Array.IndexOf(RubiksCubeState.FaceNames, dir); if (face < 0) continue;
                int color = state.ColorAt(cell, RubiksCubeState.FaceNormals[face]);
                if (color >= 0 && color < 6 && palmMaterials[color] != null) r.sharedMaterial = palmMaterials[color];
            }
        }
    }

    private static Vector3 MeshCenter(Transform t)
    {
        var mf = t.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return Vector3.zero;
        var verts = mf.sharedMesh.vertices;
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < verts.Length; i++) sum += verts[i];
        return verts.Length > 0 ? sum / verts.Length : Vector3.zero;
    }

    private TileRef FindInner(string face, string rc)
    {
        string target = "InnerTile_" + face + "_" + rc;
        foreach (var t in innerTiles)
            if (t.tr.name == target) return t;
        return null;
    }

    public void Interact(GameObject player)
    {
        if (discInteractionRetired) return; // 掌心魔方已收走：圆盘永久退出交互
        if (ignoreInteractUntilRelease || levelComplete || GamePause.Paused) return;
        if (VerificationRuleReader.IsOpen || twisting || collapsing) return;
        if (collapsed) { InteractCollapsedPalm(); return; }
        held = !held;
        if (held)
        {
            interactArmedFrame = Time.frameCount + 1;
            AcquireInputLock();
            AcquireDragCursor();
            HintToast.Show("展开盘已接管：按住色点沿环拖动 · 三点一组同步滑动，过半松手整环换位", 5f);
        }
        else
        {
            ReleaseDragCursor();
            ReleaseInputLock();
            HintToast.Show("已离开盘面。色点停在刚才吸附的交点上。", 2.6f);
        }
        RefreshLabel();
    }

    private void LateUpdate()
    {
        ApplyOverheadView();
        if (inspectingPalm) UpdatePalmInspectPose();
    }

    private void Update()
    {
        if (!Input.GetKey(KeyCode.E)) ignoreInteractUntilRelease = false;
        if (GamePause.Paused) return;
        if (levelComplete)
        {
            if (collapsed && holdingItem) FollowHeldPose(); // 结算淡出时仍让道具平滑飞入掌心
            return;
        }
        if (!playerInside && !collapsed && !twisting && !held && !collapsing)
        {
            if (CrossedEntrance()) EnterMaze();
            return;
        }
        if (collapsed)
        {
            TickPalmInspection();
            return;
        }
        if (!held || twisting || collapsing) return;

        // 操作期间 PlayerInputGate 为 Locked，交互中枢不会再回调 Interact；
        // 因此退出键由本组件亲自监听。抑制标志防同一帧被中枢再次打开。
        if (Input.GetKeyDown(KeyCode.E) && Time.frameCount >= interactArmedFrame)
        {
            held = false;
            ignoreInteractUntilRelease = true;
            ReleaseDragCursor();
            ReleaseInputLock();
            RefreshLabel();
            HintToast.Show("已离开盘面。色点停在刚才吸附的交点上。", 2.6f);
            return;
        }
        TickNodeDrag();
    }

    private void ShowSelection()
    {
        HintToast.Show(AxisName() + " · 第 " + (layer + 1) + " 层 · 空格拧 90°", 1.8f);
    }

    private string AxisName()
    {
        return axis == 0 ? "横（上下层）" : (axis == 1 ? "竖（左右层）" : "纵（前后层）");
    }

    private int LogicAxis { get { return axis == 0 ? 2 : (axis == 1 ? 0 : 1); } }
    private int LogicLayer { get { return layer - 1; } }

    private bool InSelectedLayer(CubeBlock b)
    {
        if (axis == 0) return b.iz == layer;
        // ix 的 FBX 镜像把顺序倒过来了：逻辑左(−X) 是 ix2，逻辑右(+X) 是 ix0。
        if (axis == 1) return b.ix == 2 - layer;
        return b.iy == layer;
    }

    /// <summary>
    /// 空腔里的点（玩家脚底 / 隐形地板 / 台座）不属于任一立方块，必须按空间切片判定。
    /// 三阶只有三层：按物理层的镜像映射到界面上显示的 raw 层号 0..2。
    /// </summary>
    private bool PointInSelectedSlice(Vector3 cubeLocal)
    {
        float signed = Vector3.Dot(cubeLocal, axisLocal[LogicAxis]) / cellSize;
        int v = Mathf.Clamp(Mathf.RoundToInt(signed), -1, 1);
        int slice = axis == 1 ? 1 + v : 1 - v;
        return slice == layer;
    }

    /// <summary>把玩家送进魔方正中心台前，并铺一块隐形承载面</summary>
    public void EnterMaze()
    {
        if (mazeRoot == null || !calibrated) return;
        playerInside = true;
        twistCount = 0;
        collapsed = false;
        holdingItem = false;
        collapsed = false;
        holdingItem = false;
        if (entranceRoot != null && entranceRoot.activeSelf) entranceRoot.SetActive(false);

        // 掌心魔方开局就在圆盘正中心：放大为可辨认的展品，由透明舱罩住，颜色随圆点实时同步。
        Transform extRoot = externalCube != null ? externalCube : transform;
        extRoot.rotation = mazeRoot.rotation;
        extRoot.localScale = Vector3.one * PalmDisplayScale;
        SetItemVisible(true);
        Vector3 center = Vector3.zero;
        Renderer plate = consoleRoot != null ? consoleRoot.Find("Console_DiscPlate")?.GetComponent<Renderer>() : null;
        if (plate != null) center = new Vector3(plate.bounds.center.x, plate.bounds.max.y, plate.bounds.center.z);
        else center = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        Bounds ib = new Bounds(); bool first = true;
        if (itemRenderers != null) foreach (var r in itemRenderers) { if (r == null) continue; if (first) { ib = r.bounds; first = false; } else ib.Encapsulate(r.bounds); }
        float halfH = first ? 0.11f : ib.extents.y;
        extRoot.position = new Vector3(center.x, center.y + halfH + 0.012f, center.z);
        transform.position = extRoot.position; transform.rotation = extRoot.rotation;
        homePosition = extRoot.position; homeRotation = extRoot.rotation;
        EnsurePalmCabin(new Vector3(center.x, extRoot.position.y, center.z), PalmCabinRadius);
        RefreshPalmCubeVisual();
        EnsureInnerFloor();
        AimPlayerAt(extRoot.position);
        SetDoorLit(false);
        RefreshLabel();
        HintToast.Show("交联环已打散 " + scrambleSteps + " 次 · 按 E 俯视圆盘，拖动色点让掌心魔方六面归一", 7f);
    }

    /// <summary>站到台前并让准心正对指定世界点（用于开场引导与坍缩后的回收提示）。</summary>
    private void AimPlayerAt(Vector3 worldTarget)
    {
        Vector3 stand = mazeRoot.TransformPoint(insideLocalPosition);
        if (!PlayerRef.IsReady) return;
        Vector3 flat = worldTarget - stand;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.0001f) flat = transform.forward;
        float yaw = Quaternion.LookRotation(flat.normalized, Vector3.up).eulerAngles.y;
        var movement = PlayerRef.Root.GetComponent<PlayerMovement>();
        if (movement != null) movement.TeleportTo(stand, Quaternion.Euler(0f, yaw, 0f));
        else PlayerRef.Teleport(stand, Quaternion.Euler(0f, yaw, 0f));
        Vector3 eye = PlayerRef.Camera != null ? PlayerRef.Camera.transform.position : stand + Vector3.up * 1.68f;
        Vector3 dir = worldTarget - eye;
        float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
        if (movement != null) movement.SetLook(yaw, pitch);
    }

    /// <summary>隐形地板：在魔方本地空间里沿 Z（竖直轴）有厚度，顶面与脚底齐平。</summary>
    private void EnsureInnerFloor()
    {
        const float thickness = 0.25f;
        if (innerFloor == null)
        {
            var go = new GameObject("[InnerFloor]");
            go.transform.SetParent(mazeRoot, false);
            go.transform.localRotation = Quaternion.identity;
            var col = go.AddComponent<BoxCollider>();
            // 本地 X/Y 是地面两向，Z 才是厚度——FBX 的根带 −90° 旋转，不能按世界轴填 size。
            float span = cellSize * 1.03f;
            col.size = new Vector3(span, span, thickness);
            innerFloor = go.transform;
        }
        innerFloorTopLocalZ = insideLocalPosition.z;
        innerFloor.localPosition = new Vector3(0f, 0f, innerFloorTopLocalZ - thickness * 0.5f);
        innerFloor.gameObject.SetActive(true);
    }

    /// <summary>
    /// 拧动会把地板临时挂到 CubeShell 下随层旋转；坍缩前必须把它归还 mazeRoot 并恢复水平，
    /// 否则它会跟着巨魔方一起缩小，玩家在离场演出中坠入空腔。
    /// </summary>
    private void ParkInnerFloor()
    {
        if (innerFloor == null) return;
        if (innerFloor.parent != mazeRoot) innerFloor.SetParent(mazeRoot, false);
        innerFloor.localRotation = Quaternion.identity;
        innerFloor.localScale = Vector3.one;
        EnsureInnerFloor();
    }

    private IEnumerator Twist(float sign, bool instant)
    {
        twisting = true;
        if (!instant) twistCount++;
        int la = LogicAxis, ll = LogicLayer;
        int s = sign > 0 ? 1 : -1;
        state.Twist(la, ll, s);

        Quaternion localTarget = Quaternion.AngleAxis(twistAngle * s, axisLocal[la]);
        var pivot = new GameObject("[TwistPivot]");
        pivot.transform.SetParent(cubeShell, false);
        pivot.transform.localPosition = Vector3.zero;
        pivot.transform.localRotation = Quaternion.identity;

        // 外部掌心魔方同层同步旋转（用同一 RubiksCubeState，两副魔方始终一致）
        Transform extRoot = externalCube != null ? externalCube : transform;
        GameObject extPivot = null;
        var extPicked = new List<CubeBlock>();
        Quaternion extTarget = Quaternion.AngleAxis(twistAngle * s, externalAxisLocal[la]);
        if (externalBlocks.Count >= 26 && externalCellSize > 0f)
        {
            extPivot = new GameObject("[ExtTwistPivot]");
            extPivot.transform.SetParent(extRoot, false);
            extPivot.transform.localPosition = Vector3.zero;
            extPivot.transform.localRotation = Quaternion.identity;
            foreach (var b in externalBlocks)
            {
                if (!InSelectedLayer(b)) continue;
                b.tr.SetParent(extPivot.transform, true);
                extPicked.Add(b);
            }
        }

        var picked = new List<CubeBlock>();
        foreach (var b in blocks)
        {
            if (!InSelectedLayer(b)) continue;
            b.tr.SetParent(pivot.transform, true);
            picked.Add(b);
        }
        // 透明活动舱属于固定世界惯性系：绝不把承载底板挂到旋转层，也不随层改写玩家位置/朝向。
        // 魔方方块可以绕任意轴转；舱内重力始终沿世界 −Y，玩家脚下始终是固定透明底板。
        // （原实现在此搬运选中层地板与玩家；舱体隔离后两项均不再执行。）

        float t = instant ? twistDuration : 0f;
        while (t < twistDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / twistDuration));
            Quaternion q = Quaternion.Slerp(Quaternion.identity, localTarget, k);
            pivot.transform.localRotation = q;
            if (extPivot != null)
                extPivot.transform.localRotation = Quaternion.Slerp(Quaternion.identity, extTarget, k);
            if (instant) break;
            yield return null;
        }
        pivot.transform.localRotation = localTarget;
        if (extPivot != null) extPivot.transform.localRotation = extTarget;

        foreach (var b in picked)
        {
            b.tr.SetParent(cubeShell, true);
            var nb = ClosestGrid(b.tr.localPosition);
            if (nb.HasValue) { b.ix = nb.Value.x; b.iy = nb.Value.y; b.iz = nb.Value.z; }
        }
        if (Application.isPlaying) UnityEngine.Object.Destroy(pivot);
        else UnityEngine.Object.DestroyImmediate(pivot);

        if (extPivot != null)
        {
            foreach (var b in extPicked)
            {
                b.tr.SetParent(extRoot, true);
                var nb = ClosestExternalGrid(b.tr.localPosition);
                if (nb.HasValue) { b.ix = nb.Value.x; b.iy = nb.Value.y; b.iz = nb.Value.z; }
            }
            if (Application.isPlaying) UnityEngine.Object.Destroy(extPivot);
            else UnityEngine.Object.DestroyImmediate(extPivot);
        }

        SyncNodesFromState(); // 几何转层后的贴纸位置颜色 → 54圆点
        RefreshAllTiles();
        twisting = false;
        if (!instant)
        {
            CameraShake.Impulse(0.016f, 0.2f, 15f);
            CheckSolved(true);
        }
    }

    /// <summary>直接返回最近标准格点索引（不依赖任何块当前字段）</summary>
    private Vector3Int? ClosestGrid(Vector3 localPos)
    {
        Vector3Int? best = null;
        float bestD = float.MaxValue;
        foreach (var kv in indexLocalPos)
        {
            float d = (localPos - kv.Value).sqrMagnitude;
            if (d < bestD)
            {
                bestD = d;
                string[] p = kv.Key.Split(',');
                best = new Vector3Int(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]));
            }
        }
        return bestD < cellSize * cellSize * 0.5f ? best : null;
    }

    private Vector3Int? ClosestExternalGrid(Vector3 localPos)
    {
        Vector3Int? best = null;
        float bestD = float.MaxValue;
        foreach (var kv in externalIndexLocalPos)
        {
            float d = (localPos - kv.Value).sqrMagnitude;
            if (d < bestD)
            {
                bestD = d;
                string[] p = kv.Key.Split(',');
                best = new Vector3Int(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]));
            }
        }
        return bestD < externalCellSize * externalCellSize * 0.5f ? best : null;
    }

    /// <summary>
    /// 给 26 个巨块与中心台补碰撞体：玩家在腔底能行走、被台座挡住，
    /// 也能在还原后沿台座绕到后方走进光门。只加在内部模型上，掌心道具不带碰撞。
    /// </summary>
    private void EnsureSolidInterior()
    {
        if (!calibrated) return;
        foreach (var b in blocks)
        {
            if (b.tr == null || b.tr.GetComponent<Collider>() != null) continue;
            var mf = b.tr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var mc = b.tr.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = false;
        }
        if (consoleRoot == null) return;
        foreach (string name in new[] { "Console_Pedestal", "Console_DiscPlate" })
        {
            Transform t = consoleRoot.Find(name);
            if (t == null || t.GetComponent<Collider>() != null) continue;
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var mc = t.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = false;
        }
    }

    private void ApplyScramble(int steps)
    {
        var rng = new System.Random(DateTime.Now.Millisecond + 7919);
        int oldAxis = axis, oldLayer = layer;
        int prevAxis = -1, prevLayer = -1;
        for (int i = 0; i < steps; i++)
        {
            int a, l;
            do { a = rng.Next(0, 3); l = rng.Next(0, 3); } while (a == prevAxis && l == prevLayer);
            axis = a; layer = l;
            StartCoroutine(Twist(rng.Next(0, 2) == 0 ? 1f : -1f, true));
            prevAxis = a; prevLayer = l;
        }
        axis = oldAxis; layer = oldLayer;
    }

    private void RefreshAllTiles()
    {
        RefreshInnerWalls();
        RefreshNetDisc();
        RefreshPalmCubeVisual(); // 掌心魔方六面颜色与圆点/巨魔方状态同步
    }

    /// <summary>六面内墙按当前绝对方位更新；中心块被拧走时六面墙仍自洽</summary>
    private void RefreshInnerWalls()
    {
        if (!calibrated || tileStep <= 0f) return;
        foreach (var t in innerTiles)
        {
            Vector3 nCur = (t.tr.parent.localRotation * faceNormalLocal[t.face]).normalized;
            int f = t.face;
            float bestDot = -2f;
            for (int i = 0; i < 6; i++)
            {
                float d = Vector3.Dot(nCur, faceNormalLocal[i]);
                if (d > bestDot) { bestDot = d; f = i; }
            }
            Vector3 pCur = mazeRoot.InverseTransformPoint(t.tr.parent.TransformPoint(t.meshCenter));
            Vector3 d2 = pCur - faceCenterLocal[f];
            int r = Mathf.Clamp(Mathf.RoundToInt(Vector3.Dot(d2, faceULocal[f]) / tileStep) + 1, 0, 2);
            int c = Mathf.Clamp(Mathf.RoundToInt(Vector3.Dot(d2, faceVLocal[f]) / tileStep) + 1, 0, 2);
            int color = state.ColorOnFace(RubiksCubeState.FaceNormals[f], r, c);
            if (color >= 0 && color < 6 && faceMaterials[color] != null)
                t.rend.sharedMaterial = faceMaterials[color];
        }
    }

    /// <summary>中心台上的二维展开盘：54 格严格对应 state.FaceGrid</summary>
    private void RefreshNetDisc()
    {
        for (int f = 0; f < 6; f++)
        {
            var grid = state.FaceGrid(f);
            foreach (var t in netTiles)
            {
                if (t.face != f) continue;
                int color = grid[t.r * 3 + t.c];
                if (color >= 0 && color < 6 && faceMaterials[color] != null)
                    t.rend.sharedMaterial = faceMaterials[color];
            }
        }
    }

    private void SetDoorLit(bool lit)
    {
        Renderer r = doorGlow != null ? doorGlow.GetComponent<Renderer>() : null;
        if (r == null && exitPortal != null)
        {
            Transform panel = exitPortal.Find("Cube.001");
            if (panel != null) r = panel.GetComponent<Renderer>();
        }
        if (r != null)
        {
            if (glowMaterial == null) glowMaterial = r.material; // 实例材质，不污染预制件/模型资产
            var m = glowMaterial;
            if (lit)
            {
                m.color = new Color(1f, 0.8f, 0.55f, 1f);
                m.SetColor("_EmissionColor", new Color(1f, 0.56f, 0.22f) * 2.3f);
                m.EnableKeyword("_EMISSION"); // 关键字最后开
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.color = new Color(0.09f, 0.075f, 0.06f, 1f);
                m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
        }
        if (portalLight != null) portalLight.enabled = lit;
    }

    private void SetItemVisible(bool visible)
    {
        if (itemRenderers == null) return;
        foreach (var r in itemRenderers)
            if (r != null) r.enabled = visible;
    }

    private void CheckSolved(bool announce)
    {
        bool solved = state.IsSolved();
        if (solved == exitUnlocked) return;
        exitUnlocked = solved;
        if (!solved)
        {
            var dir = VerificationMazeDirector.Instance;
            if (dir != null) dir.ResetCubeCalibration();
            return;
        }
        var director = VerificationMazeDirector.Instance;
        if (director != null) director.OnCubeCalibrated();
        StartCoroutine(RaisePalmCube(announce));
    }

    /// <summary>还原瞬间的坍缩：巨魔方收成掌心道具落在台面，传送门点亮</summary>
    private IEnumerator CollapseToItem(bool announce)
    {
        collapsing = true;
        held = false;
        ReleaseDragCursor();
        playerInside = false;
        exiting = false;
        AcquireInputLock();

        Transform extRoot = externalCube != null ? externalCube : transform;
        ParkInnerFloor();
        AimPlayerAt(extRoot.position);
        if (shellRenderers == null) shellRenderers = cubeShell.GetComponentsInChildren<Renderer>(true);

        Vector3 startScale = cubeShell.localScale;
        Vector3 startPos = cubeShell.position;
        Vector3 end = Vector3.one * collapsedScale;
        Vector3 endPos = extRoot.position;
        float t = 0f;
        while (t < collapseDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / collapseDuration));
            cubeShell.localScale = Vector3.Lerp(startScale, end, k);
            cubeShell.position = Vector3.Lerp(startPos, endPos, k);
            yield return null;
        }
        cubeShell.localScale = end;
        cubeShell.position = endPos;
        if (shellRenderers != null)
            foreach (var r in shellRenderers)
                if (r != null) r.enabled = false;

        collapsed = true;
        collapsing = false;
        homePosition = extRoot.position;
        homeRotation = extRoot.rotation;
        SetDoorLit(true);
        CameraShake.Impulse(0.028f, 0.8f, 18f);
        ReleaseInputLock();
        RefreshLabel();
        if (announce)
            HintToast.Show("六面归一 · 巨魔方坍缩成掌心道具 · 对准台面按 E 拾起回收", 8f);
    }

    /// <summary>玩家（连同脚底）是否已从正面穿过台上光门的门洞平面。</summary>
    private bool InExitPortal()
    {
        if (exitPortal == null || PlayerRef.Root == null) return false;
        // 预制件门洞面在根空间本地 z=0.862；从正面（本地 +z 侧）跨过去才算穿门。
        Vector3 lp = exitPortal.InverseTransformPoint(PlayerRef.Root.position);
        return lp.z <= 0.862f && lp.z >= -0.45f
            && Mathf.Abs(lp.x) <= 1.02f
            && lp.y >= -0.25f && lp.y <= 3.6f;
    }

    private void BeginExit()
    {
        if (levelComplete) return;
        exiting = true;
        levelComplete = true;
        completeAt = Time.unscaledTime;
        AcquireInputLock();
        RefreshLabel();
        HintToast.Show("掌心魔方已回收 · 核验产物归档中", 3f);
        Debug.Log("[Cube] 核验完成：六面归一，掌心魔方已回收，巨魔方内腔已坍缩。");
    }

    private void FollowHeldPose()
    {
        var cam = PlayerRef.Camera;
        if (cam == null) return;
        Vector3 target = cam.transform.TransformPoint(new Vector3(0.34f, -0.26f, 0.62f));
        float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, target, k);
        transform.rotation = Quaternion.Slerp(transform.rotation,
            cam.transform.rotation * Quaternion.Euler(0f, 12f, 0f), k);
    }
}
