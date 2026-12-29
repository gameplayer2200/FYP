using UnityEngine;

public sealed partial class MetroIncidents
{
    readonly Transform[] riders=new Transform[3];
    readonly Transform[] faces=new Transform[3];
    readonly int[] places={0,1,3};
    readonly float[] vanishUntil=new float[3];
    Transform slip;
    bool seenBench, readSlip, stared;
    float away, seatClick;
    public int SeatChanges {get; private set;}
    public bool ClueRead => readSlip;
    public Transform SeatClue => slip;

    void InitSeats()
    {
        for(int i=0;i<3;i++) {
            var t=riders[i]=Model("候车人 "+(i+1),passenger,bench,Vector3.zero);
            faces[i]=Model("面孔",head,t,neck);
            t.gameObject.SetActive(false);
        }
        slip=Model("空座凭条",hall.ticket.GetComponent<MeshFilter>().sharedMesh,bench,
            new Vector3(.313f,.055f,-.27f),-18);
        slip.localScale=Vector3.one*.70f;
        var p=slip.gameObject.AddComponent<MetroSignalControl>();
        p.owner=this;
        p.index=-1;
        p.GetComponent<InteractionLabel>().Text="翻看椅下凭条";
        slip.gameObject.SetActive(false);
    }
    void PlaceRiders()
    {
        int spare=6;
        for(int i=0;i<3;i++) {
            riders[i].localPosition=new Vector3((places[i]-1.5f)*.625f,.45f,0);
            spare-=places[i];
        }
        slip.localPosition=new Vector3((spare-1.5f)*.625f,.042f,-.296f);
    }
    void BeginSeats()
    {
        seenBench=stared=readSlip=false;
        away=seatClick=SeatChanges=0;
        for(int i=0;i<3;i++) {
            riders[i].gameObject.SetActive(true);
            faces[i].localRotation=Quaternion.Euler(-33,0,0);
            vanishUntil[i]=0;
        }
        PlaceRiders();
        slip.gameObject.SetActive(true);
        OneShot("Knock");
    }
    void TickSeats()
    {
        var cam=PlayerRef.Camera;
        var eye=cam.transform.position;
        float range=Vector3.Distance(eye,bench.position+Vector3.up);
        if (range>18 || (range>10 && Elapsed>10)) { Finish(); return; }
        Vector3 mid=cam.WorldToViewportPoint(bench.position+Vector3.up);
        bool visible=mid.z>.05f && mid.x>-.27f && mid.x<1.27f && mid.y>-.35f && mid.y<1.35f;
        if (visible) { seenBench=true; away=0; }
        else if (seenBench && range>1.9f && (away+=Time.deltaTime)>.42f) {
            seenBench=false;
            for(int i=0;i<3;i++) places[i]=(places[i]+1)%4;
            PlaceRiders();
            SeatChanges++;
            OneShot("Latch");
        }
        bool near=range<2.25f;
        if (!stared && near) {
            stared=true;
            OneShot("Seats");
            HintToast.Show("「这里没有空位。你，刚刚坐过。」",4);
        }
        for(int i=0;i<3;i++) {
            var f=faces[i];
            Vector3 toFace=f.position-eye;
            if (PlayerGear.FlashlightOn && toFace.sqrMagnitude < 81 &&
                Vector3.Dot(cam.transform.forward,toFace.normalized)>.974f) {
                vanishUntil[i]=Elapsed+1.15f;
            }
            bool show=Elapsed>=vanishUntil[i];
            if(riders[i].gameObject.activeSelf!=show) riders[i].gameObject.SetActive(show);
            if (!show) continue;
            bool gaze=near || (i==1 && range<7.8f && Elapsed>.52f);
            var d=bench.InverseTransformDirection(-toFace);
            float yaw=Mathf.Clamp(Mathf.Atan2(-d.x,-d.z)*Mathf.Rad2Deg,-78,78);
            float pitch=Mathf.Clamp(Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-8,27);
            var wanted=gaze ? Quaternion.Euler(pitch,yaw,0) : Quaternion.Euler(-33,0,0);
            f.localRotation=Quaternion.RotateTowards(f.localRotation,wanted,Time.deltaTime*(near?182:48));
        }
        if (readSlip && Elapsed-seatClick>3.8f) Finish();
    }
    void EndSeats()
    {
        foreach (var r in riders) if(r) r.gameObject.SetActive(false);
        if (slip) slip.gameObject.SetActive(false);
    }

    public void UseSignal(int index)
    {
        if (GamePause.Paused || !PlayerInputGate.CanAct || !OnDuty || MetroWorkshop.Busy || MetroField.Busy) return;
        if (index<0 && Current==Kind.Passenger) {
            readSlip=true;
            seatClick=Elapsed;
            OneShot("Latch");
            HintToast.Show("椅下凭条 · 02:17，03 站台。失主请亲自认领。背面写着「听到两声再走」。",6);
        }
        else if (index>=0) InspectSignal(index);
    }
}
