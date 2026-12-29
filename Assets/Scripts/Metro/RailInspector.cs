using UnityEngine;

/// <summary>Wheel-only inspector. A small visibility graph through the baggage aisles avoids a second NavMesh.</summary>
public sealed class RailInspector : MonoBehaviour
{
    public bool Hunting { get; private set; }
    public bool FoundCover { get; private set; }
    float rethink,stall,hiddenTime,unseen;
    Vector3 goal, lastSeen;
    static Vector3 P(float x,float z) => new Vector3(x,0,z);
    readonly Vector3[] way = {
        P(1.23f,4.51f), P(1.29f,8), P(1.26f,12), P(1.38f,15.2f), P(2.25f,18.63f),
        P(-5.32f,4.2f), P(-5.31f,8.5f), P(-4.97f,11.68f), P(-4.9f,14.8f),
        P(-2.1f,4.3f), P(-1.4f,11.79f),P(-2.4f,14.92f),P(-1.6f,2.05f),
        P(4.5f,4.82f),P(4.63f,8.14f),P(5.39f,11.6f),P(2.51f,11.6f),P(2.31f,14.66f),
        P(7.57f,4.2f),P(7.5f,11.5f),P(7.5f,18.6f),P(1.94f,1.49f),P(4.7f,1.48f),
        P(-7.56f,4.5f),P(-7.57f,11.7f),P(-7.45f,19.92f),P(-2.48f,20.24f)
    };
    float[,] cost;
    float[] scores;
    AudioSource wheels;
    bool Clear(Vector3 a,Vector3 b)
    {
        var d=b-a;
        if(d.sqrMagnitude<.005f) return true;
        RaycastHit hit;
        if(!Physics.SphereCast(a+Vector3.up*.69f,.38f,d.normalized,out hit,d.magnitude,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
        return hit.transform.IsChildOf(PlayerRef.Root);
    }
    void Plan()
    {
        int n=way.Length;
        cost=new float[n,n];scores=new float[n];
        for(int i=0;i<n;i++)way[i]=transform.parent.TransformPoint(way[i]);
        for(int i=0;i<n;i++)for(int j=0;j<i;j++)
            cost[i,j]=cost[j,i]=Clear(way[i],way[j])?Vector3.Distance(way[i],way[j]):1e5f;
        for(int k=0;k<n;k++)for(int i=0;i<n;i++)for(int j=0;j<n;j++)
            cost[i,j]=Mathf.Min(cost[i,j],cost[i,k]+cost[k,j]);
    }
    Vector3 Next(Vector3 from,Vector3 to)
    {
        if(Clear(from,to))return to;
        float best=1e5f;
        Vector3 next=from;
        for(int j=0;j<way.Length;j++)
            scores[j]=Clear(way[j],to)?Vector3.Distance(way[j],to):1e5f;
        for(int i=0;i<way.Length;i++){
            float entry=Vector3.Distance(from,way[i]);
            if(entry<.14f || !Clear(from,way[i])) continue;
            for(int j=0;j<way.Length;j++){
                float d=entry+cost[i,j]+scores[j];
                if(d<best){best=d;next=way[i];}
            }
        }
        return next;
    }
    public void Wake()
    {
        Hunting=true;FoundCover=false;
        hiddenTime=unseen=rethink=0;
        stall=.36f;
        lastSeen=transform.parent.TransformPoint(P(-2.31f,4.6f));
        if(cost==null)Plan();
        wheels=GetComponent<AudioSource>();
        if(wheels && wheels.clip)wheels.Play();
    }
    public void Disengage()
    {
        Hunting=false;
        if(wheels)wheels.Stop();
        Shader.SetGlobalVector("_R03Head",Vector4.zero);
    }
    void OnDisable()=>Disengage();
    void LateUpdate()
    {
        if(!Hunting || GamePause.Paused)return;
        var forward=transform.forward-Vector3.up*.17f;
        var start=transform.position+Vector3.up*1.56f+transform.forward*.34f;
        float len=Physics.Raycast(start,forward,out RaycastHit hit,9,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?hit.distance:9;
        var local=transform.parent.InverseTransformPoint(start);
        Shader.SetGlobalVector("_R03Head",new Vector4(local.x,local.y,local.z,len));
        Shader.SetGlobalVector("_R03Aim",forward.normalized);
    }
    public void Pursue(bool hidden)
    {
        if(!Hunting || !PlayerRef.Root)return;
        float dt=Time.deltaTime;
        hiddenTime=hidden?hiddenTime+dt:0;
        if(hiddenTime>3.45f){
            FoundCover=true;Disengage();
            HintToast.Show("巡检灯熄灭了。可以离开，回 00 号门。",4);
            return;
        }
        if((stall-=dt)>0)return;
        Vector3 here=transform.position, p=PlayerRef.Root.position;
        bool floor=Mathf.Abs(p.y-here.y)<.82f;
        p.y=here.y;
        bool sight=floor && !hidden && Clear(here,p);
        unseen=sight?0:unseen+dt;
        if(sight) lastSeen=p;
        if(unseen>14f){Disengage();HintToast.Show("巡检灯已转向。");return;}
        if(!hidden && floor && unseen<5 && !sight)lastSeen=p;
        if(sight && Vector3.Distance(p,here)<1.12f){
            stall=2.55f;
            if(BatterySystem.Instance) BatterySystem.Instance.TakeHit();
            HintToast.Show("被巡检灯扫中 · 快绕开柜列。",2.2f);
            return;
        }
        if((rethink-=dt)<=0){rethink=.23f;goal=Next(here,lastSeen);}
        var dir=goal-here;
        if(dir.sqrMagnitude<.008f)return;
        transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),dt*260);
        var step=Vector3.MoveTowards(here,goal,dt*(hidden?1.36f:3.14f));
        if(Clear(here,here+dir.normalized*.15f))transform.position=step;
    }
}
