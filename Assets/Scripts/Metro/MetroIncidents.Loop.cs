using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>无限换乘厅。只重置 B 梯局部路径，所有变体与图形资源随事件撤销。</summary>
public sealed partial class MetroIncidents
{
    public MeshFilter stationOffice;
    public ChalkTrail stationChalk;
    public int LoopPass { get; private set; }
    public Transform LoopPoster { get; private set; }

    Transform passageRoot, loopClerk, localDial, wrongPlatform;
    readonly List<Mesh> passageMeshes = new List<Mesh>();
    readonly List<Transform> loopArrows = new List<Transform>();
    Mesh dialOriginal, noDial;
    Renderer originalHands;
    bool cameFromA, hiddenHands;
    float loopGrace;
    const float Balcony = 108.82f;
    static readonly Vector3 EastDoor = new Vector3(-11.85f,108.96f,116.5f);

    void InitPassage() => cameFromA = false;

    void TickPassage(float dt)
    {
        if (!PlayerRef.IsReady) return;
        Vector3 p = PlayerRef.Root.position;
        if (p.y < 102f) cameFromA = false;
        if (p.y > 108.2f && p.x > -7.55f && p.x < -4.50f && p.z > 133.4f && p.z < 137.56f)
            cameFromA = true;
    }

    bool LoopEligible()
    {
        if (!cameFromA || !hall.upstream.IsClosed || !PlayerRef.IsReady) return false;
        Vector3 p = PlayerRef.Root.position;
        return p.x < -11.1f && p.x > -24.85f && p.y > 107f && p.z > 108f && p.z < 119.82f;
    }

    Transform PassageNode(string label, Transform parent)
    {
        var t = new GameObject(label).transform;
        t.SetParent(parent,false);
        t.gameObject.layer = hall.ticket.layer;
        return t;
    }

    // HallTiles 使用原有 1024 像素珐琅图集。只建这次显现的牌面，和场景共用材质。
    Transform Plate(string label,Transform parent,int tile,Vector3 position,float w,float h)
    {
        float u=(tile%4)*.25f;
        float v=tile>=32 ? .375f : tile<28 ? .625f : .5f;
        float dy=tile>=32 ? .25f : .125f;
        if (tile < 24) {
            u=(tile%8)*.125f+.052f;
            v=1f-(tile/8)*.125f-.052f;
            dy=.02f;
        }
        float dx=tile<24 ? .02f : .25f;
        const float edge=.002f;
        Mesh mesh = new Mesh { name=label };
        passageMeshes.Add(mesh);
        float x=w*.5f, y=h*.5f;
        mesh.vertices = new[]{new Vector3(-x,-y),new Vector3(-x,y),new Vector3(x,y),new Vector3(x,-y)};
        mesh.uv = new[]{new Vector2(u+edge,v-dy+edge),new Vector2(u+edge,v-edge),
            new Vector2(u+dx-edge,v-edge),new Vector2(u+dx-edge,v-dy+edge)};
        mesh.triangles = new[]{0,1,2,0,2,3};
        mesh.RecalculateNormals();
        var t=PassageNode(label,parent);
        t.position=position;
        t.rotation=Quaternion.Euler(0,-90,0);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=hall.hands.GetComponent<MeshRenderer>().sharedMaterial;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        return t;
    }

    void HangLamp(Vector3 point, float angle)
    {
        if (!sign || !arrow || !metal) return;
        var lamp=Model("00 · 换乘",sign,passageRoot,passageRoot.InverseTransformPoint(point),-90);
        var mark=Model("错向箭头",arrow,lamp,arrowPivot);
        mark.localRotation=Quaternion.AngleAxis(angle,Vector3.forward);
        loopArrows.Add(mark);
    }

    void BeginLoop()
    {
        LoopPass=0;
        loopGrace=0;
        cameFromA=false;
        passageRoot=PassageNode("换乘厅 · 倒签",hall.transform);
        HangLamp(new Vector3(-14.28f,111.88f,116.54f),90);
        HangLamp(new Vector3(-21.99f,110.91f,114.21f),180);
        HangLamp(new Vector3(-21.99f,110.91f,118.75f),0);
        // 调度室东墙原本是调度铭牌。再次推到同一个位置时只剩一张大得离谱的回程票。
        LoopPoster=Plate("错位海报",passageRoot,34,new Vector3(-14.27f,110.82f,114.34f),1.94f,1.32f);
        LoopPoster.gameObject.AddComponent<MetroTraceMarker>().Bind("检查错位的海报",BreakLoop);
        LoopPoster.gameObject.SetActive(false);
        localDial=Plate("倒走站钟",passageRoot,32,new Vector3(-14.26f,110.92f,118.64f),1.08f,1.08f);
        var pivot=PassageNode("指针",localDial);
        foreach (int i in new[]{0,1}) {
            float len = i==0?.41f:.29f;
            var hand=Plate("针",pivot,i==0?18:22,Vector3.zero,.042f,len);
            hand.localRotation=Quaternion.Euler(0,0,i==0?-102:-68);
            hand.localPosition=hand.localRotation*Vector3.up*(len*.5f)+Vector3.back*.011f;
        }
        loopClerk=Instantiate(hall.attendant,passageRoot,false).transform;
        loopClerk.SetPositionAndRotation(new Vector3(-20.46f,Balcony,116.5f),Quaternion.identity);
        loopClerk.gameObject.SetActive(false);
        wrongPlatform=PassageNode("反向粉笔",passageRoot);
        if (stationChalk) {
            MeshRenderer source=stationChalk.GetComponentInChildren<MeshRenderer>();
            if (source && source.TryGetComponent(out MeshFilter arrowShape)) {
                for(int i=0;i<9;i++) {
                    var chalk=PassageNode("回程标记",wrongPlatform);
                    chalk.position=new Vector3(-8.86f-1.42f*i,Balcony+.061f,116.45f);
                    chalk.rotation=Quaternion.Euler(90,90,0);
                    chalk.localScale=Vector3.one*.63f;
                    chalk.gameObject.AddComponent<MeshFilter>().sharedMesh=arrowShape.sharedMesh;
                    var r=chalk.gameObject.AddComponent<MeshRenderer>();
                    r.sharedMaterial=source.sharedMaterial;
                    r.shadowCastingMode=ShadowCastingMode.Off;
                }
            }
        }
        wrongPlatform.gameObject.SetActive(false);
        HintToast.Show("调度室通知 · 下行列车仍在二楼。",3);
    }

    void HideDials()
    {
        localDial.gameObject.SetActive(false);
        originalHands=hall.hands.GetComponent<Renderer>();
        if (originalHands && originalHands.enabled) {
            hiddenHands=true;
            originalHands.enabled=false;
        }
        if (!stationOffice || !stationOffice.sharedMesh || !stationOffice.sharedMesh.isReadable) return;
        // 只重映射站务窗两面钟的表盘单元，柱体、碰撞、静态光照 UV 完全不变。
        dialOriginal=stationOffice.sharedMesh;
        noDial=Instantiate(dialOriginal);
        passageMeshes.Add(noDial);
        var uv=noDial.uv;
        for(int i=0;i<uv.Length;i++) {
            if (uv[i].x<.25f && uv[i].y<.375f && uv[i].y>.125f) uv[i]=new Vector2(.06f,.94f);
        }
        noDial.uv=uv;
        stationOffice.sharedMesh=noDial;
    }

    void TickLoop(float dt)
    {
        if (!passageRoot || !PlayerRef.IsReady) return;
        Vector3 p=PlayerRef.Root.position;
        if (p.z>121.5f || p.z<107f || p.y<104f || p.x>-.4f) {
            Finish();
            return;
        }
        if (localDial.gameObject.activeSelf) localDial.GetChild(0).Rotate(0,0,dt*22);
        if (LoopPass==4)
        {
            for (int i=0;i<loopArrows.Count;i++)
                loopArrows[i].localRotation=Quaternion.RotateTowards(loopArrows[i].localRotation,
                    Quaternion.Euler(0,0,i==0?-90:i==1?0:180),dt*320f);
        }
        loopGrace-=dt;
        if (loopGrace>0 || !PlayerInputGate.CanAct) return;
        // 顺行一次后，退回走廊东端即可解除。第四次以后也允许直接下楼。
        if (LoopPass>0 && p.x>-9.68f && p.y>108.4f && p.z>113f && p.z<120f) {
            BreakLoop();
            return;
        }
        if (p.z<108.27f || p.z>111.72f || p.x < -20.68f || p.x > -16.4f || p.y>109.55f) return;
        if (LoopPass>=4) { BreakLoop(); return; }
        if (!hall.upstream.IsClosed || !PlayerRef.Root.TryGetComponent(out PlayerMovement move)) { Finish(); return; }
        // 同一世界的开放地板，保留计时、供电与门穿行基准。视向与走廊正轴一致。
        loopGrace=.72f;
        move.TeleportTo(EastDoor,Quaternion.Euler(0,-90,0));
        move.SetLook(-90,4);
        OneShot("Slip");
        switch (++LoopPass) {
            case 1:
                LoopPoster.gameObject.SetActive(true);
                wrongPlatform.gameObject.SetActive(true);
                HintToast.Show("又是二楼。左边的海报变了……检查海报，或逆着粉笔箭头走。",5);
                break;
            case 2:
                HideDials();
                HintToast.Show("站钟不见了，报时还在继续。沿粉笔箭头反向退回。",4);
                break;
            case 3:
                loopClerk.gameObject.SetActive(true);
                HintToast.Show("有人在等下行车。别跟着他走。",4);
                break;
            default:
                HintToast.Show("所有指示牌都指向同一个出口。现在可以走 B 梯了。",5);
                break;
        }
    }

    void BreakLoop()
    {
        if (Current!=Kind.Loop) return;
        Finish();
        OneShot("Chime");
        HintToast.Show("调度记录已校正 · B 梯恢复通行。",3);
    }

    void EndPassage()
    {
        if (hiddenHands && originalHands) originalHands.enabled=true;
        hiddenHands=false;
        if (stationOffice && noDial && stationOffice.sharedMesh==noDial) stationOffice.sharedMesh=dialOriginal;
        if (passageRoot) {
            passageRoot.gameObject.SetActive(false);
            Destroy(passageRoot.gameObject);
        }
        foreach (var mesh in passageMeshes) if (mesh) Destroy(mesh);
        passageMeshes.Clear();
        loopArrows.Clear();
        passageRoot=null;
        noDial=dialOriginal=null;
        LoopPoster=null;
        LoopPass=0;
        ClearDouble();
    }
}
