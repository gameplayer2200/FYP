using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class MetroIncidents
{
    GameObject beam;
    LineRenderer refuge;
    Material translucent;
    Mesh cone;
    const int Sides=40;
    readonly Vector3[] rim=new Vector3[Sides+1];

    void BuildBeam()
    {
        translucent=new Material(Shader.Find("Sprites/Default"));
        beam=new GameObject("回收扫描",typeof(MeshFilter),typeof(MeshRenderer));
        beam.transform.SetParent(transform,false);
        beam.layer=hall.ticket.layer;
        cone=new Mesh {name="回收扫描锥"};
        cone.MarkDynamic();
        var tris=new int[Sides*3];
        var colors=new Color32[Sides+1];
        colors[0]=new Color32(246,48,23,41);
        for(int i=0;i<Sides;++i) {
            colors[i+1]=new Color32(242,29,15,2);
            tris[3*i]=0;
            tris[3*i+1]=i+1;
            tris[3*i+2]=1+(i+1)%Sides;
        }
        cone.vertices=rim;
        cone.colors32=colors;
        cone.triangles=tris;
        beam.GetComponent<MeshFilter>().sharedMesh=cone;
        var r=beam.GetComponent<MeshRenderer>();
        r.sharedMaterial=translucent;
        r.shadowCastingMode=ShadowCastingMode.Off;
        refuge=new GameObject("巡检盲区").AddComponent<LineRenderer>();
        refuge.transform.SetParent(transform,false);
        refuge.gameObject.layer=beam.layer;
        refuge.loop=true;
        refuge.useWorldSpace=false;
        refuge.widthMultiplier=.072f;
        refuge.numCornerVertices=2;
        refuge.sharedMaterial=translucent;
        refuge.shadowCastingMode=ShadowCastingMode.Off;
        refuge.positionCount=Sides;
        refuge.startColor=refuge.endColor=new Color(.22f,1,.89f,.92f);
        for(int i=0;i<Sides;i++) {
            float a=i*Mathf.PI*2/Sides;
            refuge.SetPosition(i,new Vector3(1.17f*Mathf.Cos(a),0,1.17f*Mathf.Sin(a)));
        }
    }
    void DrawBeam(Transform lens)
    {
        var origin=lens.position-lens.forward*.276f;
        beam.transform.SetPositionAndRotation(origin,lens.rotation);
        for(int i=0;i<Sides;i++) {
            float a=i*Mathf.PI*2/Sides;
            Vector3 dir=new Vector3(.285f*Mathf.Cos(a),.285f*Mathf.Sin(a),-1).normalized;
            float len=9.6f;
            if(Physics.Raycast(origin,lens.TransformDirection(dir),out var hit,len,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(PlayerRef.Root)) len=hit.distance;
            rim[i+1]=dir*len;
        }
        cone.vertices=rim;
        cone.RecalculateBounds();
    }
    void DisposeSignals()
    {
        if(cone) Destroy(cone);
        if(translucent) Destroy(translucent);
    }
}
