using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 标准三阶魔方 · 拓扑降维空间异常控制器。
///
/// 玩家身处魔方内部，正中心的台子上有一枚二维展开图盘：
/// - 在盘前按 E 进入盘面操作模式：按住色点沿交联环拖动，过半松手整环换位；
/// - 54 枚实体圆片、六面内墙与台面掌心魔方共用同一份 RubiksCubeState；
/// - 六面各自九格同色 = 还原：掌心魔方升起，拾起收入物品栏即完成核验。
/// HUD 见 FreeTwistMazeHud.cs。无扣分、无失败态。
/// </summary>
public partial class FreeTwistMazeController : MonoBehaviour, IInteractable
{
    [Header("关联")]
    public Transform mazeRoot;            // FYP_FreeTwistMaze.fbx 导入后的根
    public Transform externalCube;        // 掌心魔方道具（空则为本物体），与内部空间同步颜色

    [Header("玩法")]
    public int scrambleSteps = 4;         // 开局轻度打乱步数
    public bool placePlayerInside = true; // 开局把玩家放进魔方内部、站在中心台前
    public Vector3 insideLocalPosition = new Vector3(0f, -1.75f, -2.00f);
    public float rewardRiseDuration = 3.2f; // 复原后掌心魔方从圆盘中心缓慢升起的时长

    [Header("交互")]
    public float interactionRange = 6.5f; // 放大接入范围：站在透明底板上无需挪位置找距离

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
    private readonly Vector3[] faceNormalLocal = new Vector3[6];
    private readonly Vector3[] faceULocal = new Vector3[6];
    private readonly Vector3[] faceVLocal = new Vector3[6];
    private readonly Vector3[] faceCenterLocal = new Vector3[6];
    private readonly Material[] faceMaterials = new Material[6];
    private readonly RubiksCubeState state = new RubiksCubeState();

    public Transform consoleRoot; // 独立圆盘预制件实例，不是巨魔方子对象（场景显式引用）
    private Renderer[] itemRenderers;
    private float cellSize;
    private float tileStep;
    private bool calibrated;
    private bool held;          // 盘面操作模式
    private int interactArmedFrame = -1; // 接入当帧不允许同一个E键立即退出
    private bool collapsing;
    private bool collapsed;     // 空间已坍缩为掌心道具
    private bool exitUnlocked;
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private Transform innerFloor;
    private InteractionLabel label;
    private bool ownsInputLock;
    private bool hadLockBefore;
    private bool ignoreInteractUntilRelease;
    private float innerFloorTopLocalZ;
    private int twistCount;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }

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
        if (placePlayerInside) EnterMaze();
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
        if (collapsed) label.Text = "拾起掌心魔方";
        else label.Text = held ? "离开二维展开盘" : "接入二维展开盘";
    }

    /// <summary>从模型初始几何推导轴、面法线、展开图基向量与材质，不假定轴向</summary>
    private void CalibrateFromMesh()
    {
        if (mazeRoot == null) return;
        if (consoleRoot == null)
        {
            var found = GameObject.Find("CUBE-03_中心圆盘");
            if (found != null) consoleRoot = found.transform;
        }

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

        Transform p000 = byIndex["0,0,0"], p100 = byIndex["1,0,0"];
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

    /// <summary>校准掌心道具的 26 块 ItemCube_ixiyiz，供颜色同步使用</summary>
    private void CalibrateExternalCube()
    {
        Transform root = externalCube != null ? externalCube : transform;
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("ItemCube_") || t.name.Length < 12) continue;
            int ix = t.name[9] - '0', iy = t.name[10] - '0', iz = t.name[11] - '0';
            if (ix < 0 || ix > 2 || iy < 0 || iy > 2 || iz < 0 || iz > 2) continue;
            externalBlocks.Add(new CubeBlock(t, ix, iy, iz));
        }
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
        if (ignoreInteractUntilRelease || GamePause.Paused) return;
        if (collapsing) return;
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
        if (collapsed)
        {
            TickPalmInspection();
            return;
        }
        if (!held || collapsing) return;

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

    /// <summary>把玩家送进魔方正中心台前，并铺一块隐形承载面</summary>
    public void EnterMaze()
    {
        if (mazeRoot == null || !calibrated) return;
        twistCount = 0;
        collapsed = false;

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
        RefreshLabel();
        // 从地铁回实验室会重新预载魔方。后台仍要装好台面和地板，但不能抢走玩家或引导。
        if (gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene() &&
            !string.Equals(WorldPresence.Current, gameObject.scene.name, StringComparison.OrdinalIgnoreCase))
            return;
        AimPlayerAt(extRoot.position);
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
    /// 给 26 个巨块与中心台补碰撞体：玩家在腔底能行走、被台座挡住，
    /// 只加在内部模型上，掌心道具不带碰撞。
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
        if (!solved) return;
        StartCoroutine(RaisePalmCube(announce));
    }
}
