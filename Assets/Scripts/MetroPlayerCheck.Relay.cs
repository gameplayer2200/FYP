#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using K=MetroControl.Kind;

public sealed partial class MetroPlayerCheck
{
    IEnumerator RelayReview(MetroConcourse hall)
    {
        hall.GetComponent<MetroIncidents>().Reviewing=true;
        station03=MetroReverse.Active;
        unit=CarryMonitor.Active;
        var cart=station03.trolley;
        Pose(new Vector3(-46.62f,94.14f,121.41f),-68,6);
        WorldStreamer.NotifyCrossed(Station);
        WorldStreamer.ResetAllCrossBaselines();
        yield return Until(()=>hall.station.PlayerInZone,"metro");
        hall.telephone.GetComponent<SpecimenPickup>().Collect();
        Field.cassette.Collect();
        hall.ticket.GetComponent<SpecimenPickup>().Collect();
        WorldStreamer.NotifyCrossed(MetroReverse.World);
        yield return Operate(K.Record,Here(-7.21f,36.74f,3.53f));
        yield return Operate(K.Shortcut,Here(-7.5f,22.44f));
        Require(station03.Open && station03.ReadRecord,"relay power");
        WorldStreamer.NotifyCrossed(Station);
        yield return TryLines();
        yield return Operate(K.SwitchA,new Vector3(-20.94f,99.12f,128.46f));
        Require(station03.WestRelay,"west");
        yield return Operate(K.SwitchB,new Vector3(-20.94f,99.12f,127.48f));
        Require(!station03.WestRelay && station03.Linked,"east");
        yield return ScreenShot("01-clock");
        WorldStreamer.NotifyCrossed(MetroReverse.World);
        Pose(Here(-5.31f,8.5f),70,3);
        yield return Until(()=>cart.State==RailInspector.Mode.Patrol,"patrol");
        NoiseBus.Emit(PlayerRef.Root.position,.55f);
        SelectSignal(PhoneId);
        yield return new WaitForSeconds(.6f);
        yield return ScreenShot("02-phone");
        unit.ReleaseSignal();
        Require(!unit.IsOpen && Risk(PhoneId).Amount>=.24f,"phone cost");
        yield return Until(()=>cart.State==RailInspector.Mode.Investigate &&
            Vector3.Distance(cart.Destination,Here(5.39f,11.68f))<.3f,"east investigation");
        Note("Phone diverted cart to "+cart.Destination);
        yield return ScreenShot("03-call");
        yield return Until(()=>unit.TestCalling,"callback",13);
        yield return ScreenShot("04-callback");
        yield return TryDoor(station03.LockerNumber);
        Require(station03.Released,"unlock");
        yield return Operate(K.Shelter,Here(5,1.88f));
        yield return Until(()=>cart.FoundCover,"break visual pursuit");
        yield return new WaitForSeconds(7);
        float before=Risk(TapeId).Amount;
        yield return Operate(K.Carousel,Here(-2.17f,14.9f));
        Require(Risk(TapeId).Amount>=Mathf.Min(1,before+.18f),"carousel cost");
        yield return ScreenShot("05-carousel");
        SelectSignal(TapeId);
        yield return new WaitForSeconds(.5f);
        yield return ScreenShot("06-tape");
        Stow();
        yield return Take(station03.umbrella,Here(-2.48f,5.01f));
        Pose(Here(7.5f,11.5f),-65,5);
        Field.ToggleShield();
        yield return Until(()=>station03.Collected && cart.State==RailInspector.Mode.Investigate &&
            Vector3.Distance(cart.Destination,Here(-2.48f,20.24f))<.3f,"carousel investigation",8);
        var start=cart.transform.position;
        Note("Carousel diverted cart from "+start+" to "+cart.Destination);
        yield return new WaitForSeconds(2);
        Require(Vector3.Distance(start,cart.transform.position)>.4f,"cart moved");
        Note("Cart moved to "+cart.transform.position);
        Pose(Here(1.26f,12),0,4);
        yield return null;
        var eye=PlayerRef.Camera.transform;
        var look=Quaternion.LookRotation(cart.transform.position+Vector3.up-eye.position);
        Motor.SetLook(look.eulerAngles.y,Mathf.DeltaAngle(0,look.eulerAngles.x));
        yield return ScreenShot("07-diversion");
        yield return new WaitForSeconds(16);
        Pose(Here(4.63f,8.14f),-70,8);
        yield return new WaitForSeconds(.4f);
        NoiseBus.Emit(PlayerRef.Root.position,.55f);
        SelectSignal(TapeId);
        yield return new WaitForSeconds(.5f);
        yield return ScreenShot("08-delay");
        before=Risk(TapeId).Amount;
        unit.ReleaseSignal();
        Require(!unit.IsOpen && Risk(TapeId).Amount>=Mathf.Min(1,before+.19f),"delay cost");
        var source=PlayerRef.Root.position;
        Pose(Here(-5.31f,8.5f),70,3);
        var node=GameObject.Find("03 · 线路外放").GetComponent<AudioSource>();
        float sent=Time.time;
        yield return new WaitForSeconds(2);
        Require(!node.clip,"no early replay");
        yield return Until(()=>node.clip && cart.State==RailInspector.Mode.Investigate &&
            Vector3.Distance(cart.Destination,source)<.4f,"delayed investigation",5);
        Note("Tape replay from original point "+cart.Destination+" after "+(Time.time-sent)+"s including reaction");
        WorldStreamer.NotifyCrossed(Station);
        yield return null;
        Require(!GameObject.Find("03 · 线路外放") && Bag.SpecimenCount==4,"cleanup and inventory");
        Finish(true,"Unity Metro phase 4");
    }
}
#endif
