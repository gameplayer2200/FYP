using System.Collections.Generic;
using UnityEngine;

public sealed partial class MetroClaim00
{
    static readonly Vector3 CabinetPosition = new Vector3(8.47f,0,11.8f);

    Transform Node(string label, Vector3 local, float yaw, Transform parent)
    {
        var go = new GameObject(label);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent,false);
        go.transform.SetLocalPositionAndRotation(local, Quaternion.Euler(0,yaw,0));
        return go.transform;
    }

    MetroClaim00Point Connect(Transform t, string label)
    {
        var p = t.gameObject.AddComponent<MetroClaim00Point>();
        p.Label = label;
        p.OnRead = Examine;
        return p;
    }

    MetroClaim00Point Form(string label, Vector3 local, float yaw, float scale = 1)
    {
        var t = Node(label, local, yaw, transform);
        t.localScale = Vector3.one * scale;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = paper;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
            station.trolley.GetComponent<MeshRenderer>().sharedMaterial;
        return Connect(t, label);
    }

    void MakeForms()
    {
        paper = PrintForm(false);
        // 贴在失物亭玻璃外面。取号机、原有 09 / 17 / 20 号柜和红伞保留各自的交互点。
        // The counter supports the register even when the front pane retracts.
        Register = Form("失物登记 0000", new Vector3(-3.18f,1.263f,5.968f),0,1.24f);
        Seat = Form("核对空座凭条", new Vector3(-4.379f,1.4f,8.1f),90);
        Duplicate = Form("检查重复编号", new Vector3(-2,1.4f,10.279f),180);
        Mirror = Form("核对镜像票根", new Vector3(.379f,1.4f,8.1f),-90);
        Recorder = Form("黑匣子 · 读取机体记录", new Vector3(8.87f,1.44f,10.55f),90,1.27f);
        recorderFace = PrintForm(true);
        Recorder.GetComponent<MeshFilter>().sharedMesh = recorderFace;
        Recorder.gameObject.SetActive(false);
    }

    void MakeCabinet()
    {
        anchor = Node("失物招领 · 00", CabinetPosition, 90, transform);
        door = ClaimCabinet.Build(anchor);
        var box = anchor.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0,1.2f,0);
        box.size = new Vector3(1.2f,2.4f,.8f);
        Cabinet = Connect(Node("00 · 锁舌", new Vector3(0,1.25f,-.43f),0,anchor), "开启 00 号失物柜");
        // 锁舌保留独立的瞄准范围，门扇碰撞随铰链转动。
        var aim = Cabinet.gameObject.AddComponent<BoxCollider>();
        aim.isTrigger = true;
        aim.size = new Vector3(.89f,1.12f,.09f);
        lockAudio = Cabinet.gameObject.AddComponent<AudioSource>();
        lockAudio.playOnAwake = false;
        lockAudio.spatialBlend = 1;
        lockAudio.minDistance = 2;
        lockAudio.maxDistance = 20;
        lockAudio.rolloffMode = AudioRolloffMode.Linear;
        latch = Resources.Load<AudioClip>("MetroAfter/Cabinet");
        if (!latch) latch = station.lockerKnock;
        voice = Resources.Load<AudioClip>("MetroAfter/CabinetVoice");
    }

    // 共用一份薄板、票纸与 0000 编号网格。里站材质用顶点 alpha=1 标记灯条。
    Mesh recorderFace;
    static Mesh PrintForm(bool recorder)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        var colors = new List<Color32>();
        var ink = new Color32(26,40,44,6);
        var steel = new Color32(94,122,120,0);
        var ivory = new Color32(224,221,192,6);
        var mint = new Color32(108,242,221,1);
        var red = new Color32(174,58,38,0);
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 tint)
        {
            int first = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i=0; i<4; i++) colors.Add(tint);
            indices.Add(first); indices.Add(first+1); indices.Add(first+2);
            indices.Add(first); indices.Add(first+2); indices.Add(first+3);
        }
        void Recto(float x, float y, float depth, float w, float h, Color32 tint)
        {
            // 世界 X 约为 -25000。各印刷层留足浮点间隔，避免侧窗正面的条码闪烁。
            Vector3 o = new Vector3(x-w/2,y-h/2,-.013f-(depth-.013f)*3), u = Vector3.up*h, r = Vector3.right*w;
            Face(o,o+u,o+u+r,o+r,tint);
        }
        var edges = new [] { new Vector3(-.22f,-.155f,-.013f), new Vector3(-.22f,.155f,-.013f),
            new Vector3(.22f,.155f,-.013f), new Vector3(.22f,-.155f,-.013f) };
        var z = Vector3.forward*(recorder ? .073f : .026f);
        for (int i=0;i<4;i++)
        {
            Vector3 a=edges[i], b=edges[(i+1)%4];
            Face(a,a+z,b+z,b,steel);
        }
        Face(edges[3]+z,edges[2]+z,edges[1]+z,edges[0]+z,steel);
        Recto(0,0,.013f,.44f,.31f,ink);
        if (recorder)
        {
            Recto(0,0,.014f,.427f,.295f,steel);
            Recto(0,0,.015f,.403f,.275f,ink);
            Recto(0,.064f,.016f,.35f,.093f,new Color32(7,18,23,6));
            for (int i=0; i<32; i++)
            {
                float h = .013f + .053f*Mathf.Abs(Mathf.Sin(i*.58f)*Mathf.Cos(i*.43f));
                Recto(-.155f+i*.01f,.064f,.017f,.005f,h,mint);
            }
            for (int i=0; i<9; i++) Recto(-.091f,-.013f-i*.012f,.016f,.173f,.005f,steel);
            for (int i=0; i<3; i++)
            {
                float x=.043f+i*.057f;
                Recto(x,-.059f,.016f,.047f,.09f,steel);
                Recto(x,-.048f,.017f,.035f,.055f,ink);
                Recto(x,-.089f,.017f,.024f,.008f,i==0 ? red : mint);
            }
        }
        else
        {
        Recto(0,-.01f,.014f,.4f,.25f,ivory);
        Recto(0,.132f,.015f,.32f,.011f,mint);
        Recto(-.124f,.073f,.015f,.11f,.034f,red);
        for (int i=0;i<4;i++)
        {
            float x = .017f + i*.044f;
            Recto(x,.059f,.016f,.033f,.067f,ink);
            Recto(x,.059f,.017f,.015f,.045f,ivory);
        }
        for (int i=0;i<3;i++) Recto(-.007f,.003f-.023f*i,.015f,.346f,.006f,steel);
        for (int i=0;i<30;i++) Recto(-.175f+.008f*i,-.093f,.015f,
            .002f+((i*i+5*i)%7)*.0008f,.041f,ink);
        Recto(.135f,-.09f,.015f,.086f,.047f,red);
        Recto(.135f,-.09f,.016f,.073f,.033f,ivory);
        }
        var mesh = new Mesh { name = recorder ? "03 · 机体黑匣子" : "03 · 失物登记副联" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
