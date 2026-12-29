using UnityEngine;
using System.Collections;

using K = MetroControl.Kind;

/// <summary>One resident trip. The ticket authorizes a crossing, it isn't consumed or spawned again.</summary>
public sealed class MetroReverse : MonoBehaviour
{
    public const string World = "MetroReverse", Ticket = "零点回程票", Rain = "逆雨红伞";
    public static MetroReverse Active { get; private set; }
    public Transform shutter, ripple, latch, pane;
    public GameObject umbrella;
    public SpecimenPickup pickup;
    public RailInspector trolley;
    public bool ReadRecord { get; private set; }
    public bool Linked { get; private set; }
    public bool Released { get; private set; }
    public bool Open { get; private set; }
    public bool Transiting { get; private set; }
    public bool Hidden => cover;
    public bool Collected { get; private set; }
    public bool Entered { get; private set; }
    Transform cover;
    Vector3 hideAt;
    bool informed;
    float opacity, warning;
    AudioSource relay;
    static readonly int Alert = Shader.PropertyToID("_R03Alert");
    static readonly int Lamp = Shader.PropertyToID("_R03Lamp");
    bool Below => WorldPresence.Current == World;
    static bool Authorized()
    {
        var bag = Inventory.Instance;
        if (!bag) return false;
        if (bag.HasSpecimenNamed(Ticket)) return true;
        // Archive copies are valid after delivery. The log acts as a retained ticket imprint.
        var log = bag.Archive;
        for (int i=0;i<log.Count;i++) if (log[i].name == Ticket) return true;
        return false;
    }
    void Awake()
    {
        Active = this;
        relay = GetComponent<AudioSource>();
        pickup.enabled = false;
    }
    void OnDestroy()
    {
        if (Active != this) return;
        Active=null;
        Shader.SetGlobalFloat(Alert,0);
        Shader.SetGlobalFloat(Lamp,0);
    }
    public static readonly Vector3 ReturnPoint = new Vector3(-21.19f,99.12f,124.27f);
    void Say(string s,float t=4.5f) => HintToast.Show(s,t);

    void Update()
    {
        if (!PlayerRef.IsReady || GamePause.Paused || GameFlow.Switching) return;
        if(Open) shutter.localPosition = Vector3.MoveTowards(shutter.localPosition,
            new Vector3(-7.5f,4.63f,21.17f),Time.deltaTime*2.6f);
        if (!Below)
        {
            Shader.SetGlobalFloat(Alert,0);
            Shader.SetGlobalFloat(Lamp,0);
            cover=null;
            if (trolley.Hunting) trolley.Disengage();
            if(WorldPresence.Current!="Metro" || Transiting || !PlayerInputGate.CanAct || Entered) return;
            if(!MetroBlackout.PowerRestored) return;
            if(!informed) {
                informed=true;
                Say("站务窗来电 · 带零点回程票到 A 梯旁的 00 号门。",6);
            }
            var p = PlayerRef.Root.position;
            if(p.x > -21.13f && p.x < -19.29f && Mathf.Abs(p.z-124.2f)<.93f && Mathf.Abs(p.y-99)<.73f && Authorized())
                StartCoroutine(Cross(true,true));
            return;
        }
        if(!Entered && !Transiting && !GameFlow.RestorePending) {
            // An in-world continuation resets puzzles. Avoid putting the controller inside the shutter.
            Entered=true;
            var here=transform.InverseTransformPoint(PlayerRef.Root.position);
            if (here.x < -5.84f && Mathf.Abs(here.z-21.17f)<.75f) {
                Open=true;
                shutter.localPosition=new Vector3(-7.5f,4.63f,21.17f);
            }
            Say("站内记录已重置。00 号门可以原路回站，复电后再来。",6);
        }
        Shader.SetGlobalFloat(Lamp,PlayerGear.FlashlightOn?1:0);
        if (cover && Vector3.Distance(hideAt,PlayerRef.Root.position)>.63f) LeaveCover();
        if (Released && !Collected && !umbrella.activeSelf)
        {
            Collected=true;
            ripple.gameObject.SetActive(false);
            warning=1.55f;
            Say("红伞已封盒。巡检灯亮了！躲进绿灯柜，或从 00 号门撤回。",5);
            if (relay && relay.clip) relay.Play();
        }
        if(Released) {
            latch.localRotation=Quaternion.RotateTowards(latch.localRotation,Quaternion.Euler(0,81,0),Time.deltaTime*108);
            pane.localScale=Vector3.MoveTowards(pane.localScale,new Vector3(1,.01f,1),Time.deltaTime*1.41f);
            pane.localPosition=Vector3.up*(1-pane.localScale.y)*2.872f;
        }
        if(!Collected) {
            float f = Mathf.Repeat(Time.time*1.35f,1);
            ripple.localScale=new Vector3(.56f+f*.47f,2.25f-f*1.88f,.56f+f*.47f);
        }
        if (warning>0) {
            warning-=Time.deltaTime;
            if(warning<=0) trolley.Wake();
        }
        Shader.SetGlobalFloat(Alert,warning>0?1:trolley.Hunting ? .79f:0);
        trolley.Pursue(Hidden);
    }

    public void Use(MetroControl key)
    {
        if (Transiting || GamePause.Paused || !PlayerInputGate.CanAct || GameFlow.Switching ||
            key.gameObject.scene.name!=WorldPresence.Current) return;
        switch(key.action)
        {
            case K.Inbound:
                if(!MetroBlackout.PowerRestored) Say("00 号门无电 · 先合副闸，再到南端接通主闸。");
                else if(!Authorized()) Say("缺少零点回程票 · 先查看旁边站务窗的小托盘。");
                else StartCoroutine(Cross(true,!Entered));
                break;
            case K.Outbound:
                StartCoroutine(Cross(false,false)); // no softlock if player dropped the ticket
                break;
            case K.SwitchA:
            case K.SwitchB:
                if (!ReadRecord) Say("缺换线记录 · 沿里站检修廊桥找到风机旁的记录牌。");
                else if (Linked) Say("B 线已接通 · 沿 00 号门回站，找 17 号柜。");
                else if (key.action==K.SwitchA) Say("A 线没有应答。检修记录记的是 B 线。");
                else {Linked=true;Say("B 线收到回电 · 00 号门内，17 号柜可以开了。");}
                break;
            case K.Receipt:
                Say(Collected?"取号纸上多了一行字。伞已归还，失主仍在站内。":
                    Released?"玻璃已经不挡雨了。对准红伞把它带回去。":
                    Linked?"失物登记 · 17 号柜，就在亭子右后方的第一排。":
                    ReadRecord?"回到表站，拨站钟下的 B 线。":
                    "取号纸 · 02:17 停运。穿过失物厅，上橙色廊桥，查风机旁的换线记录。",6);
                break;
            case K.Record:
                ReadRecord=true;
                Say("02:17　B 线寄存 17 号。沿廊桥下楼，开卷帘回 00 号门，拨表站钟下的 B 线。",7);
                break;
            case K.Locker:
                if(!Linked) Say(ReadRecord?"17 号柜锁死。先回表站拨 B 线。":"锁舌没电。到站台廊桥查换线记录。");
                else if(!Released){
                    Released=true;
                    pickup.enabled=true;
                    Say("17 号柜里只有一张空白收据。失物亭的玻璃打开了，去取红伞。",5);
                } else Say(Collected?"柜子已经空了。":"回到失物亭正面取伞。");
                break;
            case K.Decoy: Say("没有对应的寄存单。查廊桥上的记录。"); break;
            case K.Shortcut:
                if (!Open && transform.InverseTransformPoint(PlayerRef.Root.position).z < 21.17f) Say("卷帘只能从检修道一侧开启。");
                else {Open=true;Say("卷帘开启 · 穿过失物厅，从 00 号门回表站。");}
                break;
            case K.Shelter:
                if(cover) LeaveCover();
                else {
                    cover=key.transform;hideAt=PlayerRef.Root.position;
                    Say("屏息 · 站定等巡检灯熄灭。移动或再按 E 离开。");
                }
                break;
        }
    }

    void LeaveCover(){cover=null; Say("已离开避难柜。",2);}
    IEnumerator Cross(bool enter,bool story)
    {
        string destination=enter?World:"Metro";
        if (!WorldStreamer.IsWorldReady(destination)) { Say("另一侧尚未接通。"); yield break; }
        Transiting=true;
        if(story){
            Say("站内通知 · 零点班次已停运。请失主前往 03 站台认领。",3);
            yield return new WaitForSeconds(1.65f);
        }
        for(float t=0;t<.4f;t+=Time.deltaTime){opacity=Mathf.SmoothStep(0,1,t/.4f);yield return null;}
        if (PlayerRef.IsReady && PlayerInputGate.CanAct && !GameFlow.Switching &&
            WorldPresence.Current==(enter?"Metro":World) && WorldStreamer.IsWorldReady(destination))
        {
            Vector3 pos=enter?transform.TransformPoint(new Vector3(.17f,.09f,2.12f)):ReturnPoint;
            float yaw=enter?-10:64;
            PlayerRef.Teleport(pos,Quaternion.Euler(0,yaw,0));
            PlayerRef.Root.GetComponent<PlayerMovement>().SetLook(yaw,0);
            WorldStreamer.NotifyCrossed(destination);
            WorldStreamer.ResetAllCrossBaselines();
            Entered=true;
            if(!enter) { warning=0; trolley.Disengage(); }
            Say(enter?(Linked?"17 号柜 · 失物亭右后方第一排。":"取号机在玻璃亭正面。归途要走身后的 00 号门。"):
                (ReadRecord&&!Linked?"核对站钟下方的线路，再用回程票进站。":"已回表站 · 到站台归途门撤离。"));
        }
        for(float t=0;t<.54f;t+=Time.deltaTime){opacity=1-Mathf.SmoothStep(0,1,t/.54f);yield return null;}
        opacity=0;Transiting=false;
    }
    void OnGUI()
    {
        if (opacity<=0 && !Hidden) return;
        if (GamePause.Paused || Event.current.type!=EventType.Repaint) return;
        var old=GUI.color;
        GUI.color=new Color(0,.011f,.014f,opacity>0?opacity:.91f);
        if (opacity>0) GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        else for(int i=0;i<8;i++)
            GUI.DrawTexture(new Rect(0,Screen.height*i/8f,Screen.width,Screen.height*.088f),Texture2D.whiteTexture);
        GUI.color=old;
    }
}
