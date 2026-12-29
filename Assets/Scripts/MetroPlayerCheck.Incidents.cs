#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using K = MetroIncidents.Kind;

public sealed partial class MetroPlayerCheck
{
    void Mark(string label) => Note("MARK " + frameCount + " " + label);

    IEnumerator IncidentReview(MetroConcourse hall)
    {
        var events = hall.GetComponent<MetroIncidents>();
        events.Reviewing = false;
        Vector3 bench = new Vector3(-46.45f,94.14f,122.26f);
        Pose(bench,-90,12);
        WorldStreamer.NotifyCrossed(Station);
        WorldStreamer.ResetAllCrossBaselines();
        yield return Until(()=>hall.station.PlayerInZone,"entrance");
        yield return new WaitForSecondsRealtime(.85f);
        hall.ticket.GetComponent<SpecimenPickup>().Collect();
        Require(Bag.SpecimenCount==1,"ticket not collected");
        MetroPacing.PowerDip(32,bench);
        yield return Until(()=>events.Current==K.Passenger,"natural outage at bench",27);
        Note("Passenger appeared on local outage at " + PlayerRef.Root.position);
        Pose(bench,-90,12);
        events.Reviewing=true;

        Mark("Knock");
        yield return Frames(56);
        yield return ScreenShot("01-bench");
        int changes=events.SeatChanges;
        Motor.SetLook(90,0);
        yield return Frames(16);
        Require(events.SeatChanges==changes+1,"empty seat relocation");
        Mark("Seats");
        Pose(new Vector3(-47.92f,94.14f,122.26f),-90,24);
        yield return Frames(63);
        yield return ScreenShot("01-stare");
        var slip=events.SeatClue;
        yield return Aim(slip,new Vector3(slip.position.x+.79f,94.14f,slip.position.z));
        Use(slip.GetComponent<MetroSignalControl>());
        Require(events.ClueRead,"seat clue");
        yield return Frames(48);
        yield return ScreenShot("01-slip");
        events.Review(K.None);

        var pole = new Vector3(-46.66f,94.14f,124.84f);
        for (int i=0;i<2;i++) {
            Pose(pole,-96,2);
            yield return new WaitForSecondsRealtime(.3f);
            Mark(i==0?"Cut":"Chime");
            events.Review(K.Broadcast);
            yield return Frames(196);
            Require(events.FalseSignal==(i==0),"broadcast order");
            yield return ScreenShot(i==0?"02-fault":"02-normal");
            yield return Aim(events.Receiver,new Vector3(-48.03f,94.15f,124.5f));
            Use(events.Receiver.GetComponent<MetroSignalControl>());
            Require(events.Confirmed,"broadcast confirmation");
            yield return Frames(34);
            events.Review(K.None);
        }
        Mark("Search");
        Pose(pole,-95,4);
        yield return new WaitForSecondsRealtime(.3f);
        events.Review(K.Recall);
        yield return Frames(101);
        yield return ScreenShot("03-scan");
        yield return Frames(48);
        yield return Until(()=>events.Searching,"search after exposure",8);
        yield return Frames(30);
        yield return ScreenShot("03-search");
        Pose(events.Safety+Vector3.up*.1f,-125,19);
        yield return Frames(41);
        yield return Until(()=>events.Cleared,"evade");
        yield return ScreenShot("03-safe");
        events.Review(K.None);

        Pose(new Vector3(-20.92f,99.14f,126.32f),96,10);
        yield return new WaitForSecondsRealtime(.3f);
        Mark("Double");
        events.Review(K.Double);
        yield return Frames(47);
        Motor.SetLook(104,10);
        yield return Frames(20);
        Motor.SetLook(89,9);
        yield return Frames(47);
        Require(events.DoublePhase==3,"autonomous double");
        yield return ScreenShot("04-double");
        yield return Frames(29);
        Motor.SetLook(-90,0);
        yield return Until(()=>events.DoublePhase==4,"turn away");
        yield return Aim(events.DoubleClue,new Vector3(-20.60f,99.14f,125.87f));
        yield return Frames(31);
        yield return ScreenShot("04-stub");
        Use(events.DoubleClue.GetComponent<MetroTraceMarker>());
        Require(events.Current==K.None,"clue");
        yield return Frames(34);

        yield return Take(GameObject.Find("道具_万用表"),new Vector3(-8.72f,108.94f,160.30f));
        Require(PlayerGear.SelectGear(PlayerGear.ItemKeyMultimeter),"meter");
        yield return Aim(hall.upstream.transform,new Vector3(-6.45f,108.98f,158.98f),.09f);
        Use(hall.upstream);
        yield return Until(()=>hall.upstream.IsClosed,"energise B");
        Pose(new Vector3(-6,108.98f,135.5f),180,8);
        yield return new WaitForSecondsRealtime(.36f);
        Pose(new Vector3(-22.95f,108.98f,110),90,8);
        yield return new WaitForSecondsRealtime(.43f);
        events.Review(K.Loop);
        var intact=events.stationOffice.sharedMesh;
        for(int n=1;n<=4;n++) {
            Mark("Slip"+n);
            Pose(new Vector3(-20.40f,107.97f,110),90,6);
            yield return Until(()=>events.LoopPass==n,"loop step "+n,3);
            yield return Frames(53);
            yield return ScreenShot("05-loop-"+n);
        }
        Pose(new Vector3(-9.3f,108.98f,116.5f),-90,1);
        yield return Until(()=>events.Current==K.None,"walk backwards");
        Require(events.stationOffice.sharedMesh==intact && !events.LoopPoster,"restore hall");
        yield return Frames(27);
        yield return CheckWorkshop(hall);
        Finish(true,"Unity Metro phase 2");
    }

    IEnumerator FollowPatrol(MetroServiceRobot bot, int frames)
    {
        for(int i=0;i<frames;i++) {
            var q=Quaternion.LookRotation(bot.core.transform.position-PlayerRef.Camera.transform.position);
            Motor.SetLook(q.eulerAngles.y,Mathf.DeltaAngle(0,q.eulerAngles.x));
            yield return Frames(1);
        }
    }

    IEnumerator CheckWorkshop(MetroConcourse hall)
    {
        var bot=FindObjectOfType<MetroServiceRobot>();
        var shop=bot.GetComponent<MetroWorkshop>();
        var stand=bot.transform.TransformPoint(.45f,.1f,2.12f);
        yield return Aim(bot.core.transform,stand);
        Mark("Assembly");
        Use(bot.core);
        yield return Frames(49);
        yield return Until(()=>bot.Ready,"assembly");
        yield return Aim(bot.core.transform,stand);
        Use(bot.core);
        Require(MetroWorkshop.Busy,"console");
        yield return Aim(shop.tray,bot.transform.TransformPoint(.68f,.1f,1.89f),.12f);
        Mark("Sample");
        shop.Command(0);
        yield return Frames(77);
        yield return ScreenShot("06-tray");
        shop.Back();
        Require(Bag.AddScrap(1),"supply");
        shop.Command(1);
        shop.Command(0);
        yield return Frames(24);
        yield return ScreenShot("06-quote");
        shop.Command(0);
        Require(MetroWorkshop.Shielded && Bag.ScrapCount==0 && Bag.SpecimenCount==1,"shield and debit");
        shop.Command(1);
        shop.Command(0);
        Require(MetroWorkshop.Assisted,"arm");
        yield return Frames(30);
        shop.Command(1);
        shop.Command(0);
        yield return Frames(31);
        yield return ScreenShot("06-route");
        Mark("Patrol");
        shop.Command(0);
        Require(shop.Travelling && !MetroWorkshop.Busy,"dispatch");
        Pose(bot.transform.TransformPoint(.94f,.1f,2.69f),0,4);
        yield return FollowPatrol(bot,58);
        yield return ScreenShot("06-roll");
        yield return FollowPatrol(bot,73);
        yield return Until(()=>!shop.Travelling,"return",18);
        Require(!string.IsNullOrEmpty(shop.LastReport) && bot.core.enabled,"return slip");
        Note(shop.LastReport);
        yield return Aim(bot.core.transform,stand);
        yield return Frames(40);
        yield return ScreenShot("06-report");
        yield return Aim(hall.meter.transform,new Vector3(-64.41f,94.12f,104.22f));
        Use(hall.meter.GetComponent<SpecimenPickup>());
        Require(!MetroWorkshop.Assisted && MetroField.Busy,"consume once");
        yield return Frames(35);
        yield return ScreenShot("06-claw");
        Click(2);
        yield return Until(()=>Bag.SpecimenCount==2 && !MetroField.Busy,"assisted meter",3);
        Note("Shield debit 1, ticket retained, claw calibrated, samples 2");
    }
}
#endif
