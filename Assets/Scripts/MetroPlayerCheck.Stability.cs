#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using UnityEngine;

public sealed partial class MetroPlayerCheck
{
    CarryMonitor unit;
    const string PhoneId="空席来电", MeterId="逆走电表", TapeId="复读磁带";
    SpecimenStability Risk(string name) => unit.TestReading(name);

    void SelectSignal(string name)
    {
        if(!unit.IsOpen) unit.Open();
        Require(unit.IsOpen && PlayerInputGate.Locked,$"instrument availability {name} world={WorldPresence.Current} patrol={station03.trolley.State} input={PlayerInputGate.CanAct} cursor={UiCursorGate.Active} busy={MetroField.Busy}/{MetroWorkshop.Busy}");
        for(int i=0;i<5 && unit.Selected!=name;i++) unit.Choose(1);
        Require(unit.Selected==name,"selected "+name);
    }
    void Stow()
    {
        unit.Close();
        Require(PlayerInputGate.CanAct && !UiCursorGate.Active,"instrument release");
        MetroPacing.SetHandling(true); // isolate this test from unrelated random events
    }
    void CheckDrop(string id,int index,SpecimenPickup item)
    {
        float before=Risk(id).Amount;
        var drop=typeof(Inventory).GetMethod("DropSlot",BindingFlags.Instance|BindingFlags.NonPublic);
        Require((bool)drop.Invoke(Bag,new object[]{index}) && item.gameObject.activeSelf && Risk(id)==null,"drop "+id);
        item.Collect();
        Require(!item.gameObject.activeSelf && Mathf.Abs(Risk(id).Amount-before)<.0001f,"identity "+id);
        Note("Recollected "+id+" without washing risk "+before);
    }

    IEnumerator StabilityReview(MetroConcourse hall)
    {
        var events=hall.GetComponent<MetroIncidents>();
        events.Reviewing=true;
        unit=CarryMonitor.Active;
        station03=MetroReverse.Active;
        Require(unit && unit.gameObject==Bag.gameObject,"monitor belongs to inventory");
        Vector3 seat=new Vector3(-46.62f,94.14f,121.41f);
        Pose(seat,-68,6);
        WorldStreamer.NotifyCrossed(Station);
        WorldStreamer.ResetAllCrossBaselines();
        yield return Until(()=>hall.station.PlayerInZone,"metro");
        MetroPacing.SetHandling(true);
        yield return new WaitForSecondsRealtime(.55f);

        // Fixture uses the actual five source objects and original queue. No write to stability data.
        var phone=hall.telephone.GetComponent<SpecimenPickup>();
        phone.Collect();
        hall.meter.GetComponent<SpecimenPickup>().Collect();
        Field.cassette.Collect();
        hall.ticket.GetComponent<SpecimenPickup>().Collect();
        station03.pickup.Collect();
        yield return null;
        Require(Bag.SpecimenCount==5 && Bag.SlotsFull,"five slots");
        Mark("Inventory");
        yield return Frames(54);
        yield return ScreenShot("01-inventory");
        MetroPacing.PowerDip(65,seat);
        yield return Until(()=>unit.TestDark,"local outage",3);
        Mark("Meter");
        SelectSignal(MeterId);
        yield return Frames(52);
        yield return ScreenShot("02-dial");
        Stow();
        Field.ToggleShield();
        Require(MetroField.UmbrellaOpen,"open canopy");
        Mark("Rain");
        yield return Frames(44);
        for(int i=0;i<10 && (Risk(MeterId).Stage==0 || Risk(MetroReverse.Rain).Stage==0);i++) {
            yield return new WaitForSeconds(2);
            Note($"Exposure {Time.time:F1} meter={Risk(MeterId).Amount:F3} dark={unit.TestDark} rain={Risk(MetroReverse.Rain).Amount:F3} raised={MetroField.UmbrellaOpen} locked={PlayerInputGate.Locked} pos={PlayerRef.Root.position}");
        }
        Require(Risk(MeterId).Stage>=1 && Risk(MetroReverse.Rain).Stage>=1,"meter and canopy");
        Note("Outage and shield "+Risk(MeterId).Amount+" / "+Risk(MetroReverse.Rain).Amount);
        Pose(seat,-68,6);
        SelectSignal(MetroReverse.Rain);
        yield return Frames(45);
        yield return ScreenShot("03-rain");
        unit.Handle();
        Require(!MetroField.UmbrellaOpen && Risk(MetroReverse.Rain).Stage==0,"fasten canopy");
        yield return Frames(27);
        Mark("Time");
        SelectSignal(MeterId);
        yield return Frames(52);
        yield return ScreenShot("04-clock");
        unit.Handle();
        yield return Frames(25);
        yield return ScreenShot("04-zero");
        // Evaluate on the same frame as Enter. A nested coroutine may resume a frame later.
        float end=Time.time+5;
        while (!unit.InBand && Time.time<end) yield return null;
        Require(unit.InBand,"mechanical zero");
        unit.Handle();
        Require(Risk(MeterId).Stage==0,"adjust meter");
        yield return Frames(30);
        Stow();

        Pose(seat,-68,6);
        yield return Until(()=>unit.TestCalling,"natural call",32);
        Mark("Phone");
        yield return Frames(56);
        yield return ScreenShot("05-ring");
        yield return Until(()=>Risk(PhoneId).Stage>=1,"unanswered phone",5);
        yield return Frames(48);
        Require(Risk(TapeId).Amount>=.17f,"phone recorded on tape");
        Pose(seat,-68,6);
        SelectSignal(PhoneId);
        yield return Frames(45);
        yield return ScreenShot("05-phone");
        unit.Handle();
        Require(Risk(PhoneId).Stage==0 && !unit.TestCalling,"answer");
        yield return Frames(37);
        Stow();
        Mark("Echo");
        yield return Frames(59);
        yield return ScreenShot("06-echo");
        float quiet=Risk(TapeId).Amount;
        NoiseBus.Emit(PlayerRef.Root.position+Vector3.right*15,1);
        NoiseBus.Emit(PlayerRef.Root.position,.19f);
        Require(Risk(TapeId).Amount==quiet,"ignore distant and soft sounds");
        for(int i=0;i<42 && Risk(TapeId).Amount<.65f;i++) NoiseBus.Emit(PlayerRef.Root.position,1);
        Require(Risk(TapeId).Stage==2,"unstable by noise");
        CheckDrop(TapeId,2,Field.cassette);
        yield return null;
        Pose(seat,-68,6);
        SelectSignal(TapeId);
        Mark("Tape");
        yield return Frames(55);
        yield return ScreenShot("07-noise");
        Stow();
        for(int i=0;i<18;i++) NoiseBus.Emit(PlayerRef.Root.position,1);
        Require(Risk(TapeId).Stage==3 && !Risk(TapeId).Due,"fresh warning");
        Mark("Critical");
        yield return Frames(51);
        yield return ScreenShot("08-warning");
        SelectSignal(TapeId);
        yield return Frames(47);
        yield return ScreenShot("08-red");
        unit.Handle();
        Require(Risk(TapeId).Amount==0,"stop tape");
        yield return Frames(40);
        yield return ScreenShot("08-clear");
        Stow();
        yield return Until(()=>Risk(TapeId).CooldownRemaining<=0,"rearm");
        for(int i=0;i<60;i++) NoiseBus.Emit(PlayerRef.Root.position,1);
        yield return Until(()=>Risk(TapeId).WarningRemaining<2,"wait for timeout");
        Mark("Release");
        yield return Frames(103);
        yield return Until(()=>Risk(TapeId).CooldownRemaining>0,"one discharge",5);
        Require(Risk(TapeId).Stage==1,"bounded release");
        Note("Timed reaction, fallback risk "+Risk(TapeId).Amount);
        yield return ScreenShot("09-burst");
        yield return StabilityTransit(hall);
    }

    IEnumerator StabilityTransit(MetroConcourse hall)
    {
        hall.station.RestoreAll();
        yield return new WaitForSecondsRealtime(1);
        yield return Operate(MetroControl.Kind.Inbound,new Vector3(-20.79f,99.14f,124.2f));
        Click(1); Click(2); Click(1);
        yield return Until(()=>WorldPresence.Current==MetroReverse.World && !station03.Transiting,"first crossing");
        Pose(Here(.25f,2.3f),9,4);
        Field.ToggleShield(); // avoid a patrol lock while waiting out the first validation
        yield return Until(()=>Risk(MetroReverse.Ticket).CooldownRemaining<=0,"ticket punch cool down");
        Field.ToggleShield();
        Mark("Reverse");
        SelectSignal(MetroReverse.Ticket);
        yield return Frames(53);
        yield return ScreenShot("10-reverse");
        Stow();
        yield return Operate(MetroControl.Kind.Outbound,Here(0,1.58f));
        yield return Until(()=>WorldPresence.Current==Station && !station03.Transiting,"return");
        MetroPacing.SetHandling(true);
        yield return Operate(MetroControl.Kind.Inbound,new Vector3(-20.79f,99.14f,124.2f));
        yield return Until(()=>WorldPresence.Current==MetroReverse.World && !station03.Transiting,"second crossing");
        Pose(Here(.25f,2.3f),9,4);
        Require(Risk(MetroReverse.Ticket).Stage>=1,"ticket crossing counter");
        Note("Transfer pressure "+Risk(MetroReverse.Ticket).Amount);
        Mark("Stamp");
        SelectSignal(MetroReverse.Ticket);
        yield return Frames(57);
        yield return ScreenShot("10-transfer");
        unit.Handle();
        Require(Risk(MetroReverse.Ticket).Amount==0 && MetroField.TicketVerified,"repunch retains passage");
        yield return Frames(37);
        Stow();
        yield return Operate(MetroControl.Kind.Outbound,Here(0,1.58f));
        yield return Until(()=>WorldPresence.Current==Station && !station03.Transiting,"surface");
        MetroPacing.SetHandling(true);

        // Leave the last item (tape) in the world and spend exactly one piece of ordinary scrap.
        var drop=typeof(Inventory).GetMethod("DropSlot",BindingFlags.Instance|BindingFlags.NonPublic);
        Require((bool)drop.Invoke(Bag,new object[]{4}) && Risk(TapeId)==null && Bag.AddScrap(3),"workshop supply");
        CarryMonitor.MissedCall();
        Require(Risk(PhoneId).Stage>=1,"phone pressure");
        var bot=FindObjectOfType<MetroServiceRobot>();
        var work=bot.GetComponent<MetroWorkshop>();
        var stand=bot.transform.TransformPoint(.45f,.1f,2.12f);
        yield return Aim(bot.core.transform,stand);
        Use(bot.core);
        yield return Until(()=>bot.Ready,"assembly");
        yield return Aim(bot.core.transform,stand);
        Use(bot.core);
        Require(MetroWorkshop.Busy,"workbench");
        yield return Aim(work.tray,bot.transform.TransformPoint(.68f,.1f,1.89f),.12f);
        Mark("Workshop");
        work.Command(0);
        yield return Frames(58);
        yield return ScreenShot("11-test");
        work.Back(); work.Command(1); work.Command(0);
        yield return Frames(35);
        work.Command(0);
        Require(Bag.ScrapCount==0 && MetroWorkshop.IsShielded(PhoneId) &&
            Risk(PhoneId).Amount==0 && Bag.SpecimenCount==4,"paid suppression");
        yield return Frames(34);
        yield return ScreenShot("11-suppress");
        work.Back();
        MetroPacing.SetHandling(true);
        CarryMonitor.MissedCall();
        yield return null;
        Require(Risk(PhoneId).Amount==0,"ignore protected call");
        SelectSignal(PhoneId);
        yield return Frames(45);
        yield return ScreenShot("11-locked");
        Stow();
        MetroPacing.SetHandling(false);

        WorldStreamer.NotifyCrossed(GameFlow.HomeSceneName);
        Pose(new Vector3(3.78f,-1023.80f,4.45f),170,0);
        WorldStreamer.ResetAllCrossBaselines();
        yield return new WaitForSecondsRealtime(.6f);
        Require(!MetroWorkshop.Shielded && Bag.SpecimenCount==4,"leave station");
        SelectSignal(PhoneId);
        yield return Frames(32);
        yield return ScreenShot("12-home");
        Stow();
        // Simulate arrival at another resident world's entrance without editing its puzzles.
        var farGate=GameObject.Find("anywhere-door-Factory-A").transform;
        Pose(farGate.position-farGate.forward*1.3f+Vector3.up*.09f,farGate.eulerAngles.y+165,3);
        WorldStreamer.NotifyCrossed("Factory");
        WorldStreamer.ResetAllCrossBaselines();
        yield return new WaitForSeconds(.6f);
        Require(CarryMonitor.Active==unit && Bag.SpecimenCount==4,"persistent owner outside metro");
        yield return Until(()=>Risk(PhoneId).CooldownRemaining<=0,"protected call cool down");
        CarryMonitor.MissedCall();
        yield return new WaitForSeconds(.55f);
        Require(Risk(PhoneId).Stage>=1,"off-station call");
        Mark("Factory");
        SelectSignal(PhoneId);
        yield return Frames(46);
        yield return ScreenShot("13-factory");
        Stow();
        float outside=Risk(PhoneId).Amount;
        WorldStreamer.NotifyCrossed(GameFlow.HomeSceneName);
        Pose(new Vector3(3.78f,-1023.80f,4.45f),170,0);
        WorldStreamer.ResetAllCrossBaselines();
        yield return new WaitForSeconds(.8f);
        Require(Risk(PhoneId).Amount==outside,"lab freezes carried risk");
        Note("Factory to home risk held at "+outside);
        Require(Bag.StageAllSpecimens()==4 && Bag.CommitStaged(out _)>0 && Risk(PhoneId)==null,"deposit clears readings");
        Note("Five original items, 3 links, 4 crossings, suppression, home and deposit");
        Finish(true,"Unity Metro phase 3");
    }
}
#endif
