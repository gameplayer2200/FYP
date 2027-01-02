#if UNITY_EDITOR || FYP_METRO_CHECK
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class MetroPlayerCheck
{
    MetroField Field => FindObjectOfType<MetroField>();
    // 仅在编辑器演示时录制实际 Game 视图，逐段保持固定 24 fps 动画时间。
    IEnumerator Frames(int n)
    {
#if UNITY_EDITOR
        int prior = Time.captureFramerate;
        var path=Path.Combine(output,"Reel");
        Directory.CreateDirectory(path);
        try {
            Time.captureFramerate=24;
            for (int i=0;i<n;i++) {
                yield return new WaitForEndOfFrame();
                var frame = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(path,(frameCount++).ToString("0000")+".jpg"),frame.EncodeToJPG(93));
                Destroy(frame);
            }
        } finally { Time.captureFramerate=prior; }
#else
        yield break;
#endif
    }
#if UNITY_EDITOR
    int frameCount;
#endif
    IEnumerator ScreenShot(string name)
    {
        yield return new WaitForSecondsRealtime(.33f);
        // Windows 的隐藏窗口没有交换链。直接从当前玩家相机读取，界面另由 Unity Game 视图抓取。
        if (!Application.isEditor) { yield return Shot(name); yield break; }
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        Require(image, "HUD image " + name);
        File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());
        Note("HUD frame "+name+" "+image.width+"x"+image.height);
        Destroy(image);
    }
    void Click(int index)
    {
        var f = Field;
        Require(f && MetroField.Busy && PlayerInputGate.Locked, "missing panel "+index);
        for(int i=0;i<index;i++) f.Command(1);
        f.Command(0);
    }
    IEnumerator Inspect(SpecimenPickup p)
    {
        switch(p.SpecimenName)
        {
            case MetroReverse.Ticket:
                yield return Frames(41);
                yield return ScreenShot("field-01-ticket");
                Click(0);
                break;
            case "空席来电":
                Click(0);
                yield return ScreenShot("field-02-line");
                yield return Frames(32);
                Click(1); yield return Frames(18); Click(1);
                yield return Frames(46);
                yield return ScreenShot("field-02-callback");
                Click(2);
                break;
            case "逆走电表":
                yield return Frames(19);
                Click(0); yield return Frames(23); Click(0);
                Require(MetroField.Busy && Field.board.gameObject.activeInHierarchy,"polarity rejection");
                Click(1); yield return Frames(21); Click(2);
                yield return Frames(14);
                Field.Command(1); yield return Frames(12); Field.Command(1);
                yield return Frames(27);
                yield return ScreenShot("field-03-meter");
                Click(0);
                break;
            case "复读磁带":
                var prev=Field.reelL.localRotation;
                Click(0);
                yield return new WaitForSecondsRealtime(.42f);
                Require(Quaternion.Angle(prev,Field.reelL.localRotation)>15,"reel");
                Click(0);
                yield return Frames(50);
                yield return ScreenShot("field-04-tape");
                Click(0);
                yield return Frames(43);
                yield return ScreenShot("field-04-third");
                Click(1);
                break;
            case MetroReverse.Rain:
                yield return Frames(22);
                Click(2); yield return Frames(16); Click(1);
                yield return Frames(18);
                yield return ScreenShot("field-07-rain");
                Click(0);
                break;
        }
        Require(!MetroField.Busy && PlayerInputGate.CanAct,"exit panel");
        Note("Sealed "+p.SpecimenName);
    }
    IEnumerator ValidateTicket(bool first)
    {
        Require(!MetroField.TicketVerified && (MetroField.TicketRecycled || Bag.HasSpecimenNamed(MetroReverse.Ticket)),"ticket stamp");
        var from = first ? new Vector3(-21.05f,99.16f,122.70f) : new Vector3(-20.79f,99.14f,124.2f);
        yield return Operate(MetroControl.Kind.Inbound,from);
        if(first) {
            Click(0);
            Require(!MetroField.TicketVerified && MetroField.Busy && !station03.Transiting,"bad stamp");
            yield return Frames(32);
            yield return ScreenShot("field-05-rejected");
        }
        Click(1); yield return Frames(22); Click(2); yield return Frames(25);
        if(first) yield return ScreenShot("field-05-punch");
        Click(1); yield return Frames(18);
        Require(MetroField.TicketVerified && !MetroField.Busy,"gate");
    }
    IEnumerator TryDoor(int number)
    {
        var key=FindObjectsOfType<MetroControl>().Single(k=>k.LockerNumber==number);
        float x=key.transform.localPosition.x;
        yield return Aim(key.transform,Here(x,8.37f));
        Use(key);
        yield return new WaitForSecondsRealtime(.18f);
    }
    IEnumerator TryLines()
    {
        bool a=station03.Line=="A";
        foreach(bool correct in new[]{false,true}) {
            bool up=a==correct;
            yield return Operate(up ? MetroControl.Kind.SwitchA : MetroControl.Kind.SwitchB,
                new Vector3(-20.94f,99.12f,up?128.46f:127.48f));
            Require(station03.Linked==correct,"switch mismatch");
        }
    }
    IEnumerator Shield()
    {
        Field.ToggleShield();
        Pose(Here(.25f,2.3f),9,4);
        yield return Frames(54);
        yield return new WaitForSecondsRealtime(.42f);
        Require(MetroField.UmbrellaOpen && Motor.ShieldRaised && !station03.trolley.SeesPlayer,"shield");
        yield return ScreenShot("field-08-shield");
        Field.ToggleShield();
        Require(!Motor.ShieldRaised && MetroField.WetTrail,"umbrella drip");
        Note("Inspector "+station03.trolley.State+" umbrella blocks optics; wet="+MetroField.WetTrail);
    }
}
#endif
