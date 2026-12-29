#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>Production components and real Game view, isolated save directory. No input injection.
/// The camera moves between checkpoints; shots and footage are captured before exiting Play Mode.</summary>
public sealed partial class MetroPlayerCheck
{
    const string RouteKey="FYP.Metro.LastService";
    static int RoutePart => UnityEditor.SessionState.GetInt(RouteKey,0);

    void ChangeStop(string world,Vector3 where,float yaw,float pitch=0)
    {
        Pose(where,yaw,pitch);
        WorldStreamer.NotifyCrossed(world);
        WorldStreamer.ResetAllCrossBaselines();
    }

    void FacePoint(Vector3 point)
    {
        Vector3 delta=point-PlayerRef.Camera.transform.position;
        if(delta.sqrMagnitude<.001f) return;
        var rotation=Quaternion.LookRotation(delta).eulerAngles;
        Motor.SetLook(rotation.y,Mathf.DeltaAngle(0,rotation.x));
    }

    IEnumerator Still(string id,int frames=0)
    {
        yield return ScreenShot(id);
        if(frames>0 && RoutePart==0) {
            Note($"Reel {frameCount:D4} {id}");
            yield return Frames(frames);
        }
    }

    IEnumerator LastServiceReview(MetroConcourse hall)
    {
        Require(!SaveSystem.IsBound && Path.GetFullPath(output).StartsWith(Path.GetFullPath("Library/SaveTests")+Path.DirectorySeparatorChar),
            "isolated save directory");
        SaveSystem.Bind(Slot);
        station03=MetroReverse.Active;
        hall.GetComponent<MetroIncidents>().Reviewing=true;
        var home=PlayerRef.Root.position;
        var o=MetroOrders.Active;
        Require(o && !MetroMemory.Recognized,"fresh visit");
        MetroService.ReviewMode(3);
        Pose(new Vector3(3.78f,-1023.92f,2.8f),0,10);
        yield return new WaitForSeconds(1.25f);
        yield return Still("06-service",26);
        yield return new WaitForSecondsRealtime(4.5f);
        Require(o.Open(),"open orders");
        o.Select(0);
        Require(o.Accept(),"signed order");
        yield return Still("06-briefing",36);
        o.Close();
        var north=new Vector3(-46.62f,94.14f,121.41f);
        ChangeStop(Station,north,-68,6);
        yield return Until(()=>hall.station.PlayerInZone,"enter Metro");
        Note("Arrival "+MetroMemory.Visit+", service "+MetroService.Mode);
        hall.telephone.GetComponent<SpecimenPickup>().Collect();
        Field.cassette.Collect();
        yield return new WaitForSeconds(6.6f);
        Require(o.Ready && o.Progress==2,"two carried originals");
        ChangeStop(Lab,home,0);
        yield return new WaitForSeconds(.4f);
        Require(o.PendingReward==16,"pending order");
        int points=SalvageLedger.Points;
        var desk=FindObjectOfType<SpecimenDeposit>();
        var drop=desk.GetInteractionPoint();
        yield return Aim(drop,new Vector3(drop.position.x,-1023.86f,drop.position.z+1.23f),.59f);
        Use(desk);
        yield return new WaitForSeconds(.6f);
        Require(Bag.StagedTotalCount==2 && SalvageLedger.Points==points,"no credit on staging");
        Use(desk);
        yield return Until(()=>Bag.StagedTotalCount==0,"settle");
        Require(Bag.StoredSpecimenCount==2 && o.LastReward==16 &&
                SalvageLedger.Points==points+o.LastReward+o.LastBonus,"unique payout");
        Note("Order +"+o.LastReward+" quality +"+o.LastBonus);
        yield return new WaitForSecondsRealtime(3.7f);
        Require(o.Open(),"receipt");
        yield return Still("06-receipt",32);
        o.Close();
        Require(SaveSystem.Write(),"safe return save");
        ChangeStop(Station,north,0);
        yield return Until(()=>MetroMemory.Recognized && hall.station.PlayerInZone,"return visit");
        Note("Return visit "+MetroMemory.Visit+", service "+MetroService.Mode);
        hall.station.RestoreAll();
        hall.ticket.GetComponent<SpecimenPickup>().Collect();
        yield return new WaitForSeconds(.6f);
        if(RoutePart==0 || RoutePart==5) yield return EchoReview();
        ChangeStop(MetroReverse.World,Here(.45f,11.52f),-8,8);
        yield return new WaitForSeconds(.75f);
        if(RoutePart==0 || RoutePart==6) yield return PunchReview();
        if(RoutePart==0 || RoutePart==5) yield return ClaimReview();
        if(RoutePart==0 || RoutePart==7) yield return CarReview();
        ChangeStop(Station,north,0);
        yield return null;
        ChangeStop(Lab,home,0);
        yield return new WaitForSeconds(.45f);
        Require(SaveSystem.Write() && !File.Exists(SaveSystem.SlotPath(1)) && !File.Exists(SaveSystem.SlotPath(2)),"save isolation");
        Require(MetroMemory.Visit==3,"two returns");
        if(RoutePart==0) {
            int earned=SalvageLedger.Points;
            Require(MetroMemory.Outcome==3 && GameFlow.LoadSavedGame(Slot),"load isolated save");
            yield return null;
            yield return Until(()=>!GameFlow.Switching && PlayerRef.IsReady && !GameFlow.RestorePending &&
                PlayerInputGate.CanAct && WorldStreamer.CurrentWorld==Lab && !station03 && MetroReverse.Active &&
                MetroReverse.Active.gameObject.scene.isLoaded,"reload",90);
            Require(MetroMemory.Visit==3 && MetroMemory.Outcome==3 && MetroMemory.Knows("station.stub") &&
                MetroMemory.Knows("claim.echo") && SalvageLedger.Points==earned,"restore memory and credits");
            Require(MetroReverse.Active && !MetroReverse.Active.ReadRecord && !MetroReverse.Active.Linked,"mechanisms reset");
            Note("Restored visit 3, outcome 3, trace and echo. Credits "+earned+". Route puzzles reset.");
        }
        Note("End. Original slots untouched. Frames "+frameCount);
        Finish(true,"Metro 05-07 part="+RoutePart);
    }

    IEnumerator EchoReview()
    {
        yield return Until(()=>MetroMemory.Trace,"memory trace",6);
        var trace=MetroMemory.Trace;
        Require(trace,"recognition tag");
        yield return Aim(trace,new Vector3(-48.38f,94.05f,121.32f));
        Use(trace.GetComponent<MetroTraceMarker>());
        Require(MetroMemory.Knows("station.stub"),"read trace");
        yield return new WaitForSeconds(.4f);
        yield return Still("05-memory",24);
        var echo=FindObjectOfType<MetroEcho>();
        Require(echo,"echo actor");
        Pose(MetroEcho.PadA,180,12);
        yield return new WaitForSeconds(2.5f);
        for(float t=0;t<1.3f;t+=Time.deltaTime) {
            Pose(Vector3.Lerp(MetroEcho.PadA,MetroEcho.PadB,t/1.3f),0,12);
            yield return null;
        }
        Pose(MetroEcho.PadB,0,10);
        yield return Until(()=>echo.InSync,"echo synchronization",10);
        Note("Echo synchronized");
        if(RoutePart==0) yield return Frames(17);
        yield return Still("05-echo",23);
        yield return Until(()=>echo.Slip && echo.Slip.gameObject.activeInHierarchy,"echo receipt");
        yield return new WaitForSeconds(.9f);
        yield return Aim(echo.Slip,new Vector3(-22.3f,99.14f,123.96f));
        Use(echo.Slip.GetComponent<MetroTraceMarker>());
        yield return new WaitForSecondsRealtime(1);
        Require(echo.Read,"read echo");
        yield return Still("05-slip",20);
    }

    IEnumerator PunchReview()
    {
        var agent=MetroConductor.Active;
        Require(agent,"conductor");
        yield return Still("06-conductor",42);
        Note("Conductor "+agent.State+" accepts "+agent.Proof);
        Note("E target "+Target);
        Use(agent);
        if(RoutePart==0) yield return Frames(12);
        yield return Still("06-punch",34);
        Require(agent.Proof=="Ticket" && agent.State==MetroConductor.Mode.Cleared && Bag.HasSpecimenNamed(MetroReverse.Ticket),"punch ticket without consumption");
        Pose(Here(3.92f,8.08f),0,-16);
        yield return new WaitForSeconds(.2f);
        Pose(Here(1.55f,5.2f),27,-13);
        yield return new WaitForSeconds(.42f);
        yield return Still("06-stack",20);
        MetroService.ReviewMode(5);
        Pose(Here(1.35f,3.01f),0,4);
        yield return new WaitForSeconds(.5f);
        yield return Still("06-rain",24);
        MetroService.ReviewMode(3);
    }

    IEnumerator Investigate00(IInteractable item,Vector3 from)
    {
        Require(item!=null,"missing claim clue");
        yield return Aim(item.GetInteractionPoint(),from);
        Note("Claim clue "+item.GetInteractionPoint().name+" / "+(Target==item));
        Use((Component)item);
        yield return new WaitForSeconds(.25f);
    }

    IEnumerator ClaimReview()
    {
        // Lingering in the rain can attract the patrol. Use the same shelter as the player.
        yield return Operate(MetroControl.Kind.Shelter,Here(5,1.88f));
        yield return Until(()=>station03.trolley.FoundCover,"lose inspection");
        yield return Operate(MetroControl.Kind.Shelter,Here(5,1.88f));
        Require(!station03.Hidden && !station03.trolley.Hunting,"leave shelter");
        var claim=MetroClaim00.Active;
        Require(claim,"registry");
        yield return Investigate00(claim.Register,Here(-3.18f,4.4f));
        Require(claim.Busy,"read registry");
        yield return Still("05-registry",42);
        claim.Close();
        yield return Investigate00(claim.Seat,Here(-5.84f,8.1f));
        yield return Investigate00(claim.Mirror,Here(1.7f,8.1f));
        yield return Investigate00(claim.Duplicate,Here(-2,11.75f));
        Require(claim.CanReveal && claim.Cabinet,"three clues");
        Require(Bag.AddScrap("scrap","检修零件",2),"spare");
        Pose(Here(6.45f,11.8f),90,9);
        yield return new WaitForSeconds(1.15f);
        yield return Still("05-closed",18);
        Use(claim.Cabinet);
        if(RoutePart==0) yield return Frames(32);
        else yield return new WaitForSeconds(1.3f);
        yield return Still("05-cabinet",36);
        Use(claim.Cabinet);
        Require(claim.Busy,"read cabinet choices");
        claim.Select(3);
        yield return Still("05-choice",40);
        claim.Choose(3);
        yield return new WaitForSeconds(1.3f);
        Require(MetroMemory.Outcome==3 && Bag.ScrapCount==0,"repair noname");
        yield return Still("05-repaired",30);
        yield return Investigate00(claim.Recorder,Here(7.4f,10.32f));
        Require(claim.Busy,"read black box");
        claim.Select(2);
        yield return Still("05-recorder",26);
        claim.Close();
        Note("Resolved 00 with a single spare and read the black box");
    }

    IEnumerator CarReview()
    {
        yield return Operate(MetroControl.Kind.Record,Here(-7.21f,36.74f,3.53f));
        Require(station03.ReadRecord,"read record");
        var train=NightTrain.Active;
        Require(train,"last service");
        yield return Aim(train.Control("board").transform,Here(3.48f,24.30f));
        yield return new WaitForSeconds(.5f);
        yield return Still("07-boarding",32);
        Use(train.Control("board"));
        yield return Until(()=>train.Inside,"board");
        yield return new WaitForSeconds(.8f);
        var cab=train.Cars;
        Vector3 Deck(float z,float x=0) => cab.TransformPoint(x,.08f,z);
        var yaw=cab.eulerAngles.y;
        Pose(Deck(1.25f),yaw,5);
        yield return Still("07-seats",50);
        yield return Aim(train.Control("seat1").GetInteractionPoint(),Deck(4.4f));
        Use(train.Control("seat1"));
        yield return new WaitForSeconds(.62f);
        yield return Still("07-seat",24);
        Require(train.SeatSolved,"empty seat");
        yield return new WaitForSeconds(1.3f);
        Pose(Deck(11.1f),yaw,6);
        yield return Walk(6.66f,22.5f+.97f*12.65f);
        yield return new WaitForSeconds(.65f);
        yield return Still("07-luggage",40);
        yield return Aim(train.Control("case1").GetInteractionPoint(),Deck(18,.35f));
        Use(train.Control("case1"));
        yield return new WaitForSeconds(.7f);
        yield return Still("07-case",30);
        Require(train.CaseSolved,"matched luggage");
        yield return new WaitForSeconds(1.3f);
        Pose(Deck(23),yaw,5);
        yield return Walk(6.66f,22.5f+.97f*25f);
        Pose(Deck(31.4f),yaw,7);
        yield return new WaitForSeconds(.75f);
        yield return Still("07-cab",44);
        Pose(Deck(33.85f),yaw,23);
        foreach(int key in new[]{0,2,1}) {
            yield return null;
            FacePoint(train.Control("cab"+key).GetInteractionPoint().position);
            yield return new WaitForSeconds(.22f);
            FacePoint(train.Control("cab"+key).transform.position);
            yield return new WaitForSeconds(.38f);
            Use(train.Control("cab"+key));
            if(RoutePart==0) yield return Frames(14);
            else yield return new WaitForSeconds(.5f);
        }
        yield return Until(()=>train.Complete,"cab sequence");
        Pose(Deck(33.37f),yaw,13);
        yield return new WaitForSeconds(.85f);
        yield return Still("07-end",35);
        yield return new WaitForSeconds(1.3f);
        yield return Aim(train.Control("exit").transform,Deck(1.25f));
        Use(train.Control("exit"));
        yield return Until(()=>!train.Inside,"unboard");
        Require(WorldPresence.Current==MetroReverse.World,"return to 03");
        Note("Seat, case, 021, return to 03");
    }
}
#endif
