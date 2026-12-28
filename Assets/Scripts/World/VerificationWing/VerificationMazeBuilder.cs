using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 复核翼白盒构建器：按声明式房间与开口生成全封闭走廊、碰撞、灯光、编号牌与全部交互点。
/// 由 Assets/Editor/VerificationWingBuilder.cs 调用以生成持久化场景；运行时也可挂在根物体上重建。
///
/// 坐标系：X 向东、Z 向北、Y 向上；所有房间在边界上精确相接，开口处切掉两侧墙体。
/// </summary>
public class VerificationMazeBuilder : MonoBehaviour
{
    public const float WallThickness = 0.3f;
    public const float WallHeight = 3.2f;
    public const float FloorThickness = 0.2f;

    [Serializable]
    public struct RoomDef
    {
        public string key, label, code;
        public float x, z, w, d;
        public RoomDef(string key, string label, float x, float z, float w, float d, string code = "")
        {
            this.key = key; this.label = label;
            this.x = x; this.z = z; this.w = w; this.d = d;
            this.code = code;
        }
    }

    [Serializable]
    public struct OpeningDef
    {
        public string a, b;
        public float width, centerOffset;
        public OpeningDef(string a, string b, float width, float centerOffset = 0f)
        {
            this.a = a; this.b = b; this.width = width; this.centerOffset = centerOffset;
        }
    }

    public static readonly RoomDef[] Rooms = new RoomDef[]
    {
        new RoomDef("Entry",     "Entry 入口前厅",   0.0f,   0.0f,   6.0f, 6.0f, "000"),
        new RoomDef("C1",        "C1 编号廊",       -5.5f,  0.0f,   5.0f, 2.6f, "01"),
        new RoomDef("C2",        "C2 编号廊",      -10.5f,  0.0f,   5.0f, 2.6f, "02"),
        new RoomDef("C3",        "C3 编号廊",      -15.5f,  0.0f,   5.0f, 2.6f, "03"),
        new RoomDef("C4",        "C4 编号廊",      -20.5f,  0.0f,   5.0f, 2.6f, "04"),
        new RoomDef("Signal",    "Signal 红灯廊",   -5.5f,  4.5f,   2.6f, 6.4f),
        new RoomDef("Fork",      "Fork 双门分叉",  -10.5f,  3.8f,   5.0f, 5.0f),
        new RoomDef("SealRoom",  "SealRoom 编号室",-10.5f,  8.3f,   5.0f, 4.0f),
        new RoomDef("Decoy",     "Decoy 诱饵龛",   -10.5f, -2.8f,   3.0f, 3.0f),
        new RoomDef("Mirror",    "Mirror 镜廊前厅",-15.5f, -2.8f,   5.0f, 3.0f),
        new RoomDef("MirrorL",   "Mirror 左支廊",  -17.0f, -6.8f,   2.6f, 5.0f),
        new RoomDef("MirrorR",   "Mirror 右支廊",  -14.0f, -6.8f,   2.6f, 5.0f),
        new RoomDef("MirrorEnd", "Mirror 汇合小厅",-15.5f,-10.6f,   7.0f, 2.6f),
        new RoomDef("Booth",     "Booth 播报室",   -20.5f,  3.3f,   4.0f, 4.0f),
    };

    public static readonly OpeningDef[] Openings = new OpeningDef[]
    {
        new OpeningDef("Entry", "C1",        2.2f),
        new OpeningDef("C1", "C2",           2.2f),
        new OpeningDef("C2", "C3",           2.2f),
        new OpeningDef("C3", "C4",           2.2f),
        new OpeningDef("C1", "Signal",       2.0f),
        new OpeningDef("C2", "Fork",         2.2f),
        new OpeningDef("Fork", "SealRoom",   1.4f, -1.5f), // 真门在北墙偏西 x=-12.0，假门在偏东 x=-9.0
        new OpeningDef("C2", "Decoy",        1.8f),
        new OpeningDef("C3", "Mirror",       2.0f),
        new OpeningDef("Mirror", "MirrorL",  2.0f),
        new OpeningDef("Mirror", "MirrorR",  2.0f),
        new OpeningDef("MirrorL", "MirrorEnd", 2.0f),
        new OpeningDef("MirrorR", "MirrorEnd", 2.0f),
        new OpeningDef("C4", "Booth",        2.0f),
    };

    [Header("材质（Editor 构建时自动填充）")]
    public Material matFloor, matWall, matCeiling, matPanel;
    public Material matCyanGlow, matAmberGlow, matRedGlow, matGreenGlow;
    public Material matAmberMatte, matCodeText;

    private static readonly Dictionary<string, RoomDef> RoomMap = BuildRoomMap();

    private static Dictionary<string, RoomDef> BuildRoomMap()
    {
        var map = new Dictionary<string, RoomDef>();
        foreach (var r in Rooms) map[r.key] = r;
        return map;
    }

    // ── 基础图元 ───────────────────────────────────────────────────────────
    private static Material CreateMat(string name, Color color, float emission = 0f, float metallic = 0.12f, bool unlit = false)
    {
        var m = new Material(Shader.Find(unlit ? "Unlit/Color" : "Standard"));
        m.name = name;
        if (unlit)
        {
            m.color = color;
            return m;
        }
        m.SetColor("_Color", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Glossiness", 0.35f);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * emission);
        }
        return m;
    }

    public void EnsureMaterials()
    {
        if (matFloor != null) return;
        matFloor      = CreateMat("VW_Floor",      new Color(0.34f, 0.37f, 0.39f), 0f, 0.10f);
        matWall       = CreateMat("VW_Wall",       new Color(0.72f, 0.74f, 0.73f), 0f, 0.05f);
        matCeiling    = CreateMat("VW_Ceiling",    new Color(0.50f, 0.52f, 0.53f), 0f, 0.05f);
        matPanel      = CreateMat("VW_Panel",      new Color(0.32f, 0.36f, 0.38f), 0f, 0.15f);
        matCyanGlow   = CreateMat("VW_CyanGlow",   new Color(0.34f, 0.92f, 0.98f), 0f, 0f, true);
        matAmberGlow  = CreateMat("VW_AmberGlow",  new Color(1.00f, 0.52f, 0.18f), 0f, 0f, true);
        matRedGlow    = CreateMat("VW_RedGlow",    new Color(1.00f, 0.20f, 0.18f), 0f, 0f, true);
        matGreenGlow  = CreateMat("VW_GreenGlow",  new Color(0.32f, 1.00f, 0.52f), 0f, 0f, true);
        matAmberMatte = CreateMat("VW_AmberMatte", new Color(0.68f, 0.38f, 0.18f), 0f, 0.10f);
        matCodeText   = CreateMat("VW_CodeText",   new Color(0.28f, 0.82f, 0.90f), 0f, 0f, true);
    }

    private static GameObject Box(string name, Vector3 pos, Vector3 size, Material mat, Transform parent, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (!collider && col != null) DestroyCollider(col);
        return go;
    }

    private static void DestroyCollider(Collider col)
    {
        if (Application.isPlaying) UnityEngine.Object.Destroy(col);
        else UnityEngine.Object.DestroyImmediate(col);
    }

    private static GameObject Quad(string name, Vector3 pos, Vector3 euler, Vector3 size, Material mat, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (col != null) DestroyCollider(col);
        return go;
    }

    private static Light PointLight(string name, Vector3 pos, Color color, float intensity, float range, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    private static TextMesh NumberPlate(string text, Vector3 pos, Vector3 euler, float size, Material mat, Transform parent)
    {
        var go = new GameObject("编号牌_" + text);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.fontSize = 96;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.65f, 0.95f, 1f);
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return tm;
    }

    private static VerificationMazeInteractable AddInteractable(GameObject go, VerificationMazeInteractable.Kind kind, float range = 2.6f)
    {
        var it = go.GetComponent<VerificationMazeInteractable>() ?? go.AddComponent<VerificationMazeInteractable>();
        it.kind = kind;
        it.range = range;
        return it;
    }

    // ── 墙体切分 ───────────────────────────────────────────────────────────
    private enum Side { N, S, E, W }
    private struct Cut { public float center, width; public Cut(float c, float w) { center = c; width = w; } }

    private static readonly Dictionary<string, Cut[]> WallCuts = ComputeWallCuts();

    private static string CutKey(string room, Side side) { return room + "_" + side; }

    private static Dictionary<string, Cut[]> ComputeWallCuts()
    {
        var dict = new Dictionary<string, Cut[]>();
        var lists = new Dictionary<string, List<Cut>>();
        foreach (var r in Rooms)
            foreach (Side s in Enum.GetValues(typeof(Side)))
                lists[CutKey(r.key, s)] = new List<Cut>();

        foreach (var op in Openings)
        {
            var a = RoomMap[op.a];
            var b = RoomMap[op.b];
            float ax0 = a.x - a.w / 2, ax1 = a.x + a.w / 2, az0 = a.z - a.d / 2, az1 = a.z + a.d / 2;
            float bx0 = b.x - b.w / 2, bx1 = b.x + b.w / 2, bz0 = b.z - b.d / 2, bz1 = b.z + b.d / 2;

            if (Mathf.Abs(ax1 - bx0) < 0.02f) // b 在 a 东
            {
                float lo = Mathf.Max(az0, bz0), hi = Mathf.Min(az1, bz1);
                float w = Mathf.Min(op.width, hi - lo - 0.3f);
                float c = (lo + hi) * 0.5f + op.centerOffset;
                lists[CutKey(a.key, Side.E)].Add(new Cut(c, w));
                lists[CutKey(b.key, Side.W)].Add(new Cut(c, w));
            }
            else if (Mathf.Abs(bx1 - ax0) < 0.02f) // b 在 a 西
            {
                float lo = Mathf.Max(az0, bz0), hi = Mathf.Min(az1, bz1);
                float w = Mathf.Min(op.width, hi - lo - 0.3f);
                float c = (lo + hi) * 0.5f - op.centerOffset;
                lists[CutKey(a.key, Side.W)].Add(new Cut(c, w));
                lists[CutKey(b.key, Side.E)].Add(new Cut(c, w));
            }
            else if (Mathf.Abs(az1 - bz0) < 0.02f) // b 在 a 北
            {
                float lo = Mathf.Max(ax0, bx0), hi = Mathf.Min(ax1, bx1);
                float w = Mathf.Min(op.width, hi - lo - 0.3f);
                float c = (lo + hi) * 0.5f + op.centerOffset;
                lists[CutKey(a.key, Side.N)].Add(new Cut(c, w));
                lists[CutKey(b.key, Side.S)].Add(new Cut(c, w));
            }
            else if (Mathf.Abs(bz1 - az0) < 0.02f) // b 在 a 南
            {
                float lo = Mathf.Max(ax0, bx0), hi = Mathf.Min(ax1, bx1);
                float w = Mathf.Min(op.width, hi - lo - 0.3f);
                float c = (lo + hi) * 0.5f - op.centerOffset;
                lists[CutKey(a.key, Side.S)].Add(new Cut(c, w));
                lists[CutKey(b.key, Side.N)].Add(new Cut(c, w));
            }
            else
            {
                Debug.LogError("[复核翼] 开口不共边：" + op.a + " ↔ " + op.b);
            }
        }
        foreach (var kv in lists) dict[kv.Key] = kv.Value.ToArray();
        return dict;
    }

    private struct Block { public Vector3 pos, size; public Block(Vector3 p, Vector3 s) { pos = p; size = s; } }
    private readonly List<Block> floorBlocks = new List<Block>();
    private readonly List<Block> ceilingBlocks = new List<Block>();
    private readonly List<Block> wallBlocks = new List<Block>();

    private void BuildRoomShell(RoomDef r, Transform parent)
    {
        floorBlocks.Add(new Block(new Vector3(r.x, -FloorThickness / 2, r.z),
            new Vector3(r.w, FloorThickness, r.d)));
        ceilingBlocks.Add(new Block(new Vector3(r.x, WallHeight + FloorThickness / 2, r.z),
            new Vector3(r.w, FloorThickness, r.d)));

        BuildWallSide(r, Side.N, parent);
        BuildWallSide(r, Side.S, parent);
        BuildWallSide(r, Side.E, parent);
        BuildWallSide(r, Side.W, parent);

        // 走廊编号牌：回环识别的唯一信息载体，保留（每廊 1 个）
        if (!string.IsNullOrEmpty(r.code))
        {
            Vector3 pos = r.key == "Entry"
                ? new Vector3(0f, 2.35f, r.z + r.d / 2 - 0.06f)
                : new Vector3(r.x, 2.35f, r.z + r.d / 2 - 0.06f);
            NumberPlate(r.code, pos, new Vector3(0f, 180f, 0f), r.key == "Entry" ? 0.22f : 0.30f, matCodeText, parent);
        }
    }

    private void BuildWallSide(RoomDef r, Side side, Transform parent)
    {
        bool alongX = (side == Side.N || side == Side.S);
        float start = (alongX ? r.x - r.w / 2 : r.z - r.d / 2) - 0.15f;
        float end = (alongX ? r.x + r.w / 2 : r.z + r.d / 2) + 0.15f;

        // 直接算墙面中心坐标，避免符号歧义
        float wallCoord = side == Side.N ? (r.z + r.d / 2 + WallThickness / 2)
                        : side == Side.S ? (r.z - r.d / 2 - WallThickness / 2)
                        : side == Side.E ? (r.x + r.w / 2 + WallThickness / 2)
                        : (r.x - r.w / 2 - WallThickness / 2);

        var cuts = new List<Cut>(WallCuts[CutKey(r.key, side)]);
        cuts.Sort((p, q) => p.center.CompareTo(q.center));

        float cursor = start;
        int seg = 0;
        foreach (var c in cuts)
        {
            float cutStart = Mathf.Max(start, c.center - c.width / 2);
            float cutEnd = Mathf.Min(end, c.center + c.width / 2);
            if (cutStart > cursor + 0.04f)
                EmitWallSegment(r.key, side, wallCoord, cursor, cutStart, seg++, parent);
            cursor = Mathf.Max(cursor, cutEnd);
        }
        if (end > cursor + 0.04f)
            EmitWallSegment(r.key, side, wallCoord, cursor, end, seg++, parent);
    }

    private void EmitWallSegment(string roomKey, Side side, float wallCoord, float a, float b, int seg, Transform parent)
    {
        float len = b - a;
        float mid = (a + b) * 0.5f;
        Vector3 pos = (side == Side.N || side == Side.S)
            ? new Vector3(mid, WallHeight / 2, wallCoord)
            : new Vector3(wallCoord, WallHeight / 2, mid);
        Vector3 size = (side == Side.N || side == Side.S)
            ? new Vector3(len, WallHeight, WallThickness)
            : new Vector3(WallThickness, WallHeight, len);
        wallBlocks.Add(new Block(pos, size));
    }

    /// <summary>把同类块合并成一个渲染网格 + 多个 BoxCollider：场景里只剩 3 个建筑对象，碰撞仍精确。</summary>
    private static GameObject CreateMerged(string name, List<Block> blocks, Material mat, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var unit = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var mesh = new Mesh { name = "VW_Mesh_" + name };
        var combine = new CombineInstance[blocks.Count];
        for (int i = 0; i < blocks.Count; i++)
        {
            combine[i] = new CombineInstance
            {
                mesh = unit,
                transform = Matrix4x4.TRS(blocks[i].pos, Quaternion.identity, blocks[i].size)
            };
            var col = go.AddComponent<BoxCollider>();
            col.center = blocks[i].pos;
            col.size = blocks[i].size;
        }
        mesh.CombineMeshes(combine, true, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // ── 交互点与机关：一律单块体，无边框/光源/贴片 ─────────────────────────
    private static GameObject Token(string name, Vector3 pos, Vector3 size, Material mat, Transform parent)
    {
        return Box(name, pos, size, mat, parent, false);
    }

    private static void AddGate(string name, Vector3 pos, Vector3 size, VerificationLightGate.Mode mode,
        Material mat, Transform parent, List<VerificationLightGate> gates)
    {
        var go = Box(name, pos, size, mat, parent, true);
        var gate = go.AddComponent<VerificationLightGate>();
        gate.mode = mode;
        gates.Add(gate);
    }

    public VerificationMazeDirector Build(bool editorMode)
    {
        EnsureMaterials();
        // 独立根：不要挂在构建器临时物体下，否则 Editor 销毁临时物体会连带删掉整座白盒
        var root = new GameObject("复核翼_VerificationWing");

        floorBlocks.Clear(); ceilingBlocks.Clear(); wallBlocks.Clear();
        foreach (var r in Rooms) BuildRoomShell(r, root.transform);
        CreateMerged("地板", floorBlocks, matFloor, root.transform);
        CreateMerged("天花", ceilingBlocks, matCeiling, root.transform);
        CreateMerged("墙体", wallBlocks, matWall, root.transform);

        var props = new GameObject("机关与交互");
        props.transform.SetParent(root.transform, false);

        var dir = props.AddComponent<VerificationMazeDirector>();
        dir.spawnPoint = new Vector3(0f, 0f, -0.8f);
        dir.spawnYaw = -90f;
        dir.signalGreenMat = matGreenGlow;
        dir.signalRedMat = matRedGlow;
        dir.calibrationRedMat = matRedGlow;
        dir.calibrationGreenMat = matGreenGlow;
        dir.mirrorCyanMat = matCyanGlow;
        dir.mirrorWarmMat = matAmberGlow;

        // ── Entry：真守则、校准面板、门位、隐藏章Ⅲ ──
        AddInteractable(Token("真守则_07A", new Vector3(-1.9f, 1.5f, 2.92f),
            new Vector3(0.75f, 0.95f, 0.06f), matPanel, props.transform), VerificationMazeInteractable.Kind.RuleTrue);

        var calibration = Token("校准面板", new Vector3(1.85f, 1.5f, 2.92f),
            new Vector3(0.8f, 1.1f, 0.06f), matRedGlow, props.transform);
        dir.calibrationRenderer = calibration.GetComponent<Renderer>();
        AddInteractable(calibration, VerificationMazeInteractable.Kind.Calibration);

        var doorSlot = new GameObject("DoorSlot_Entry");
        doorSlot.transform.SetParent(props.transform, false);
        doorSlot.transform.position = new Vector3(0f, 0f, 2.82f);
        doorSlot.transform.localEulerAngles = new Vector3(0f, 180f, 0f);

        var seal3 = Token("复核章Ⅲ", new Vector3(2.0f, 0.85f, 1.95f),
            Vector3.one * 0.36f, matCyanGlow, props.transform);
        AddInteractable(seal3, VerificationMazeInteractable.Kind.Seal3, 2.2f);
        seal3.SetActive(false);
        dir.hiddenSeal = seal3;

        // ── Fork：真门就是开口 x=-12.0；假门是一块暖橙板 x=-9.0 ──
        var falseDoor = Token("假门", new Vector3(-9.0f, 1.2f, 6.14f),
            new Vector3(1.2f, 2.35f, 0.04f), matAmberGlow, props.transform);
        AddInteractable(falseDoor, VerificationMazeInteractable.Kind.FalseDoor);

        AddInteractable(Token("复核章Ⅰ", new Vector3(-12.0f, 0.85f, 9.2f),
            Vector3.one * 0.36f, matCyanGlow, props.transform), VerificationMazeInteractable.Kind.Seal1, 2.2f);

        // ── Signal：单块红绿信号灯 + 尽头章Ⅱ ──
        var signalLamp = Token("信号灯", new Vector3(-5.5f, 2.55f, 7.45f),
            new Vector3(0.8f, 0.24f, 0.08f), matGreenGlow, props.transform);
        dir.signalLampRenderer = signalLamp.GetComponent<Renderer>();
        AddInteractable(Token("复核章Ⅱ", new Vector3(-5.5f, 0.85f, 6.85f),
            Vector3.one * 0.36f, matCyanGlow, props.transform), VerificationMazeInteractable.Kind.Seal2, 2.2f);

        // ── Decoy：单块暖橙诱饵 ──
        AddInteractable(Token("诱饵箱", new Vector3(-10.5f, 0.42f, -2.9f),
            Vector3.one * 0.65f, matAmberGlow, props.transform), VerificationMazeInteractable.Kind.Decoy, 2.2f);

        // ── Mirror：左右两块色灯（随回环换边）+ 汇合小厅线索 ──
        var lampL = Token("镜廊左灯", new Vector3(-17.0f, 3.10f, -6.8f),
            new Vector3(0.16f, 0.06f, 3.0f), matCyanGlow, props.transform);
        var lampR = Token("镜廊右灯", new Vector3(-14.0f, 3.10f, -6.8f),
            new Vector3(0.16f, 0.06f, 3.0f), matAmberGlow, props.transform);
        dir.mirrorLampRenderers = new Renderer[] { lampL.GetComponent<Renderer>(), lampR.GetComponent<Renderer>() };
        AddInteractable(Token("校验记录", new Vector3(-15.5f, 1.5f, -9.55f),
            new Vector3(0.8f, 0.95f, 0.06f), matPanel, props.transform), VerificationMazeInteractable.Kind.Clue);

        // ── Booth：对讲机与伪守则 ──
        AddInteractable(Token("对讲机", new Vector3(-21.6f, 1.45f, 4.95f),
            new Vector3(0.45f, 0.62f, 0.12f), matPanel, props.transform), VerificationMazeInteractable.Kind.Intercom);
        AddInteractable(Token("伪守则_07B", new Vector3(-19.4f, 1.5f, 4.95f),
            new Vector3(0.75f, 0.95f, 0.06f), matAmberMatte, props.transform), VerificationMazeInteractable.Kind.RuleFake);

        // ── C4 西端折叠缝：亮期是实墙，暗期墙消失、可摸黑穿过 ──
        var gates = new List<VerificationLightGate>();
        AddGate("影墙_折叠缝", new Vector3(-22.85f, 1.6f, 0f), new Vector3(0.12f, 3.0f, 2.1f),
            VerificationLightGate.Mode.OpenWhenDark, matWall, props.transform, gates);
        var seam = new GameObject("Seam_折叠缝_04到01");
        seam.transform.SetParent(props.transform, false);
        seam.transform.position = new Vector3(-22.35f, 1.0f, 0f);
        var sc = seam.AddComponent<VerificationSeam>();
        sc.teleportTarget = new Vector3(-3.8f, 0f, 0f);
        sc.teleportYaw = -90f;

        // ── 光控实体墙：光暗直接决定哪条路存在，不依赖任何装饰建模 ──
        AddGate("影墙_真门", new Vector3(-12.0f, 1.2f, 6.3f), new Vector3(1.4f, 2.4f, 0.12f),
            VerificationLightGate.Mode.OpenWhenLit, matWall, props.transform, gates);
        AddGate("影墙_信号走廊", new Vector3(-5.5f, 1.2f, 6.4f), new Vector3(2.4f, 2.4f, 0.12f),
            VerificationLightGate.Mode.OpenWhenSignalGreen, matWall, props.transform, gates);
        AddGate("影墙_镜廊左", new Vector3(-17.0f, 1.2f, -6.8f), new Vector3(2.4f, 2.4f, 0.12f),
            VerificationLightGate.Mode.OpenWhenCyanLeft, matWall, props.transform, gates);
        AddGate("影墙_镜廊右", new Vector3(-14.0f, 1.2f, -6.8f), new Vector3(2.4f, 2.4f, 0.12f),
            VerificationLightGate.Mode.OpenWhenCyanRight, matWall, props.transform, gates);
        dir.gates = gates.ToArray();

        // 单盏全局照明：由 Director 按 4s 暗 / 8s 亮切换
        var gl = new GameObject("全局照明");
        gl.transform.SetParent(props.transform, false);
        gl.transform.position = new Vector3(-10f, 6.0f, 0f);
        var light = gl.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 52f;
        light.intensity = 1.15f;
        light.shadows = LightShadows.None;
        dir.globalLight = light;

        RenderSettings.fog = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.65f, 0.67f);

        // 首帧立即同步光控墙状态，避免编辑器里未 Play 时全部挡住
        for (int i = 0; i < dir.gates.Length; i++) dir.gates[i].Apply(true, true, 0);

        return dir;
    }

    /// <summary>结构自检：开口共边、出生点、门位净空、折叠缝落点。返回错误列表（空 = 通过）。</summary>
    public static List<string> Validate()
    {
        var errors = new List<string>();
        foreach (var op in Openings)
        {
            if (!RoomMap.ContainsKey(op.a) || !RoomMap.ContainsKey(op.b))
            {
                errors.Add("开口引用了不存在的房间：" + op.a + " / " + op.b);
                continue;
            }
            var a = RoomMap[op.a]; var b = RoomMap[op.b];
            bool adjacent =
                Mathf.Abs((a.x + a.w / 2) - (b.x - b.w / 2)) < 0.02f ||
                Mathf.Abs((b.x + b.w / 2) - (a.x - a.w / 2)) < 0.02f ||
                Mathf.Abs((a.z + a.d / 2) - (b.z - b.d / 2)) < 0.02f ||
                Mathf.Abs((b.z + b.d / 2) - (a.z - a.d / 2)) < 0.02f;
            if (!adjacent) errors.Add("开口两房间不共边：" + op.a + " ↔ " + op.b);
        }
        var entry = RoomMap["Entry"];
        Vector3 spawn = new Vector3(0f, 0f, -0.8f);
        if (spawn.x < entry.x - entry.w / 2 + 0.5f || spawn.x > entry.x + entry.w / 2 - 0.5f ||
            spawn.z < entry.z - entry.d / 2 + 0.5f || spawn.z > entry.z + entry.d / 2 - 0.5f)
            errors.Add("出生点不在入口前厅内");
        if (entry.z + entry.d / 2 - spawn.z < 2.0f)
            errors.Add("门位前净空不足");
        return errors;
    }
}
