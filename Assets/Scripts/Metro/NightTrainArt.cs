using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 东轨上的三节车厢。单位是米。车厢全部使用列车的本地坐标，
/// 不移动 03 站台、不改站台材质或世界光照。每节车厢各合并车身和玻璃。
/// </summary>
[DisallowMultipleComponent]
public sealed partial class NightTrainArt : MonoBehaviour
{
    // RGB follows 03's porcelain, enamel and weathering atlas. Alpha selects a finish.
    static Color32 Paint(int rgb, byte finish=0) =>
        new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,finish);
    static readonly Color32
        graphite=Paint(0x16232A), rubber=Paint(0x0C1419,3), blue=Paint(0x334850),
        jade=Paint(0x28615E), ivory=Paint(0xDDDBBE), porcelain=Paint(0x9DACA4),
        steel=Paint(0x9AB2AF,2), iron=Paint(0x55696B,2), brass=Paint(0xB28B5A,2),
        orange=Paint(0xCA5331), deck=Paint(0x47575A,4), pane=Paint(0x80ADA5,5),
        cyan=Paint(0x8CF6E6,1), red=Paint(0xFF4225,1), warm=Paint(0xFFC191,1),
        violet=Paint(0xC4BBFE,1), tunnel=Paint(0x10212D,6);
    static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
    static readonly int[] Sides={-1,1};

    readonly List<Mesh> owned = new List<Mesh>(6);
    Material skin, glass;
    Transform occupants, sleeper;
    Batch body, panes;
    int layer;

    public static void Build(Transform root)
    {
        if (!root || root.GetComponent<NightTrainArt>()) return;
        var car=root.gameObject.AddComponent<NightTrainArt>();
        car.Assemble();
    }

    void Assemble()
    {
        var station=GetComponentInParent<MetroReverse>();
        if (!station) station=MetroReverse.Active;
        var enamel=station && station.latch ? station.latch.GetComponent<MeshRenderer>() : null;
        layer=enamel ? enamel.gameObject.layer : gameObject.layer;
        skin=new Material(Resources.Load<Shader>("VFX/NightTrainArt")) { name="03 · 夜班车漆" };
        if (enamel && enamel.sharedMaterial) {
            skin.SetTexture("_Wear",enamel.sharedMaterial.GetTexture("_Wear"));
            skin.mainTexture=enamel.sharedMaterial.mainTexture;
            if(enamel.sharedMaterial.HasProperty("_SignPrint"))
                skin.SetTexture("_SignPrint",enamel.sharedMaterial.GetTexture("_SignPrint"));
        }
        glass=new Material(skin) { name="03 · 逆雨车窗", renderQueue=(int)RenderQueue.Transparent };
        glass.SetInt("_Depth",0);
        glass.SetInt("_Src",(int)BlendMode.SrcAlpha);
        glass.SetInt("_Dst",(int)BlendMode.OneMinusSrcAlpha);
        glass.SetOverrideTag("RenderType","Transparent");

        // One continuous contact plane at the two thresholds, even with non-uniform scale.
        Solid(0,-.12f,18, 3.44f,.24f,36.2f);
        Solid(0,2.77f,18, 3.44f,.18f,36.2f);
        foreach (int s in Sides) Solid(s*1.675f,1.34f,18, .13f,2.68f,36);
        Solid(0,1.34f,-.065f, 3.38f,2.68f,.13f);
        Solid(0,1.34f,36.065f, 3.38f,2.68f,.13f);
        body=new Batch(56000);
        panes=new Batch(160);
        for (int car=0;car<3;car++) {
            Shell(car);
            if (car==0) PassengerSaloon();
            if (car==1) Baggage();
            if (car==2) Cab();
            string title=car==0 ? "01 · 座席" : car==1 ? "02 · 失物" : "03 · 驾驶室";
            Mount(body,title,skin);
            Mount(panes,title+" · 车窗",glass);
        }
        body=panes=null;

        occupants=Child(transform,"Passengers");
        sleeper=Child(occupants,"Sleeper");
        sleeper.localPosition=new Vector3(1.32f,.47f,7.60f);
        // During additive deployment 03 can awaken before the surface station.
        if (!SeatPassengers()) SceneManager.sceneLoaded+=StationLoaded;
    }

    void StationLoaded(Scene scene,LoadSceneMode mode)
    {
        if (scene.name=="Metro" && SeatPassengers()) SceneManager.sceneLoaded-=StationLoaded;
    }

    bool SeatPassengers()
    {
        // Reuse the authored, seated Blender meshes. Never copy a live incident,
        // its interaction target, or the screen attached to the back of the bench.
        var source=FindFirstObjectByType<MetroIncidents>(FindObjectsInactive.Include);
        if (!source || !source.bench || !source.passenger || !source.head) return false;
        var bench=source.bench.GetComponent<MeshFilter>().sharedMesh;
        foreach (int s in Sides)
        foreach (float z in new[]{3.425f,8.575f}) {
            var t=Draw(transform,"四联座",bench,source.metal);
            t.localPosition=new Vector3(s*1.32f,0,z);
            t.localRotation=Quaternion.Euler(0,s*90,0);
            t.localScale=new Vector3(1.04f,.47f/.45f,1);
        }

        void Rider(int s,float z,float pitch,float yaw,Transform pivot=null)
        {
            if (!pivot) {
                pivot=Child(occupants,"候车人");
                pivot.localPosition=new Vector3(1.32f*s,.47f,z);
            }
            var coat=Draw(pivot,"制服",source.passenger,source.metal);
            coat.localPosition=-Y*.013f;
            coat.localRotation=Quaternion.Euler(0,s*90,0);
            var hat=Draw(coat,"面孔",source.head,source.metal);
            hat.localPosition=source.neck;
            hat.localRotation=Quaternion.Euler(pitch,yaw,0);
        }
        Rider(-1,3.10f,-27,13);
        Rider(-1,8.25f,-8,38);
        Rider(1,7.60f,-32,0,sleeper);
        Rider(1,8.90f,-19,-17);
        return true;
    }

    Transform Child(Transform parent,string title)
    {
        var t=new GameObject(title).transform;
        t.SetParent(parent,false);
        t.gameObject.layer=layer;
        return t;
    }

    Transform Draw(Transform parent,string title,Mesh mesh,Material finish)
    {
        var t=Child(parent,title);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=finish;
        r.receiveShadows=false;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return t;
    }

    void Mount(Batch batch,string title,Material finish)
    {
        var mesh=batch.Bake(title);
        owned.Add(mesh);
        Draw(transform,title,mesh,finish);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded-=StationLoaded;
        foreach (var m in owned) Destroy(m);
        if (skin) Destroy(skin);
        if (glass) Destroy(glass);
    }

    void Solid(float x,float y,float z,float w,float h,float d)
    {
        var b=gameObject.AddComponent<BoxCollider>();
        b.center=new Vector3(x,y,z);
        b.size=new Vector3(w,h,d);
    }

    sealed class Batch
    {
        readonly List<Vector3> p,n;
        readonly List<Color32> colors;
        readonly List<Vector2> uv;
        readonly List<int> index;
        public Batch(int count)
        {
            p=new List<Vector3>(count); n=new List<Vector3>(count);
            colors=new List<Color32>(count); uv=new List<Vector2>(count);
            index=new List<int>(count*3/2);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint)
        {
            int i=p.Count;
            p.Add(a); p.Add(b); p.Add(c); p.Add(d);
            Vector3 normal=Vector3.Cross(b-a,c-a);
            normal/=Mathf.Max(1e-10f,normal.magnitude);
            for(int j=0;j<4;j++) { n.Add(normal); colors.Add(tint); }
            uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
            index.Add(i); index.Add(i+1); index.Add(i+2);
            index.Add(i); index.Add(i+2); index.Add(i+3);
        }
        public void Cap(Vector3 a,Vector3 b,Vector3 c,Vector3 normal,Color32 tint)
        {
            int i=p.Count;
            p.Add(a); p.Add(b); p.Add(c);
            for (int j=0;j<3;j++) { n.Add(normal); colors.Add(tint); uv.Add(Vector2.zero); index.Add(i+j); }
        }
        public Mesh Bake(string title)
        {
            var m=new Mesh { name=title };
            if (p.Count>65535) m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(p); m.SetNormals(n); m.SetColors(colors);
            m.SetUVs(0,uv); m.SetTriangles(index,0);
            m.UploadMeshData(true);
            p.Clear(); n.Clear(); colors.Clear(); uv.Clear(); index.Clear();
            return m;
        }
    }

    // Axes carry half-extents. Use a single quad for surface marks, not a thin solid.
    void Face(Vector3 p,Vector3 u,Vector3 v,Color32 c)
    {
        var b=c.a==5 ? panes : body;
        b.Quad(p-u-v,p-u+v,p+u+v,p+u-v,c);
    }

    void Plate(Vector3 centre,Vector3 right,float w,float h,int tile) =>
        Face(centre,right*(w*.5f),Y*(h*.5f),Paint(0xFFFFFF,(byte)(10+tile)));

    void Block(Vector3 p,Vector3 x,Vector3 y,Vector3 z,Color32 c)
    {
        Face(p-z,x,y,c); Face(p+z,-x,y,c);
        Face(p-x,-z,y,c); Face(p+x,z,y,c);
        Face(p-y,x,-z,c); Face(p+y,x,z,c);
    }

    void Box(float x,float y,float z,float w,float h,float d,Color32 c) =>
        Block(new Vector3(x,y,z),X*(w*.5f),Y*(h*.5f),Z*(d*.5f),c);

    void Bar(Vector3 a,Vector3 b,float width,float depth,Color32 c)
    {
        var d=b-a;
        var v=Vector3.Cross(d,Mathf.Abs(d.normalized.z)>.95f ? X : Z).normalized;
        var u=Vector3.Cross(v,d).normalized;
        Block((a+b)*.5f,v*(width*.5f),d*.5f,u*(depth*.5f),c);
    }

    void Pipe(Vector3 a,Vector3 b,float r,Color32 c,int count=8)
    {
        var axis=(b-a).normalized;
        var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f ? X : Y).normalized*r;
        var v=Vector3.Cross(axis,u);
        var last=u;
        for (int i=1;i<=count;i++) {
            float angle=i*(2*Mathf.PI/count);
            var next=Mathf.Cos(angle)*u+Mathf.Sin(angle)*v;
            body.Quad(a+last,a+next,b+next,b+last,c);
            if (r>.038f) {
                body.Cap(a,a+next,a+last,-axis,c);
                body.Cap(b,b+last,b+next,axis,c);
            }
            last=next;
        }
    }
}
