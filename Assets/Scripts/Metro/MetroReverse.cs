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
    public AudioClip lockerKnock;
    public string Line { get; private set; }
    public int LockerNumber { get; private set; }
    public bool ReadReceipt { get; private set; }
    public bool ReadRecord { get; private set; }
    public bool Linked { get; private set; }
    public bool Released { get; private set; }
    public bool WestRelay { get; private set; }
    public bool Open { get; private set; }
    public bool Transiting { get; private set; }
    public bool Hidden => cover;
    public bool Collected { get; private set; }
    public bool Entered { get; private set; }
    Transform cover;
    Vector3 hideAt;
    MetroLockerDoors doors;
    bool informed, echoing, wasBelow;
    float cabinetReady;
    string Claim => $"{LockerNumber:00} 号柜";
    float opacity, warning;
    AudioSource relay;
    static readonly int Alert = Shader.PropertyToID("_R03Alert");
    static readonly int Lamp = Shader.PropertyToID("_R03Lamp");
    bool Below => WorldPresence.Current == World;
    static bool Authorized() => MetroField.TicketRecycled ||
        (Inventory.Instance && Inventory.Instance.HasSpecimenNamed(Ticket));

    void Awake()
    {
        Active = this;
        // Front suitcase on the baked carousel (BlenderSource/MetroReverse/claims.py).
        var box = new GameObject("03 · 行李转盘");
        box.transform.SetParent(transform, false);
        box.layer=gameObject.layer;
        box.transform.localPosition = new Vector3(-2.17f,1.21f,15.91f);
        box.AddComponent<InteractionLabel>().Text = "行李转盘 · 预录脚步 +20%";
        box.AddComponent<MetroControl>().action = K.Carousel;
        CarouselSocket.Install(box.transform);
        relay = GetComponent<AudioSource>();
        pickup.enabled = false;
        // One draw per fresh resident scene, including a save restore. Crossings never reroll.
        var route = Random.Range(0, 6);
        Line = route < 3 ? "A" : "B";
        LockerNumber = route % 3 == 0 ? 9 : route % 3 == 1 ? 17 : 20;
        doors = new MetroLockerDoors(transform, latch);
        latch = doors.Door(LockerNumber);
    }
    void OnDestroy()
    {
        doors?.Dispose();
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
            if (wasBelow) ReturnDroppedTicket();
            wasBelow = false;
            warning = 0;
            if (trolley.State != RailInspector.Mode.Idle) trolley.Disengage();
            if(WorldPresence.Current!="Metro" || Transiting || !PlayerInputGate.CanAct || Entered) return;
            if(!MetroBlackout.PowerRestored) return;
            if(!informed) {
                informed=true;
                Say("站务窗来电 · 带零点回程票到 A 梯旁的 00 号门，按 E 验票。",6);
            }
            return;
        }
        wasBelow = true;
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
            trolley.Disengage(); // Clear any earlier patrol lock before the pickup grace period.
            warning=1.55f;
            Say("红伞已封盒。巡检灯亮了！躲进绿灯柜，或从 00 号门撤回。",5);
            if (relay && relay.clip) relay.Play();
        }
        if(Released) {
            if (latch.localEulerAngles.y < 81f)
                MetroLockerDoors.Turn(latch, Mathf.MoveTowards(latch.localEulerAngles.y, 81, Time.deltaTime*108));
            pane.localScale=Vector3.MoveTowards(pane.localScale,new Vector3(1,.01f,1),Time.deltaTime*1.41f);
            pane.localPosition=Vector3.up*(1-pane.localScale.y)*2.872f;
        }
        if(!Collected) {
            float f = Mathf.Repeat(Time.time*1.35f,1);
            // 水滴上缘在伞尖下方，最宽的水环也在展示玻璃内侧。
            ripple.localScale=new Vector3(.56f+f*.47f,Mathf.Lerp(.96f,.37f,f),.56f+f*.47f);
        }
        if (warning>0) {
            warning-=Time.deltaTime;
            if(warning<=0) trolley.Wake();
        }
        if (warning <= 0 && !Transiting && !GameFlow.RestorePending && PlayerInputGate.CanAct)
            trolley.Pursue(Hidden);
        Shader.SetGlobalFloat(Alert, warning > 0 ? 1 : trolley.Hunting ? .79f : 0);
    }

    public void Use(MetroControl key)
    {
        if (Transiting || MetroField.Busy || GamePause.Paused || !PlayerInputGate.CanAct || GameFlow.Switching ||
            key.gameObject.scene.name!=WorldPresence.Current) return;
        switch(key.action)
        {
            case K.Inbound:
                if(!MetroBlackout.PowerRestored) Say("00 号门无电 · 先合副闸，再到南端接通主闸。");
                else if(!Authorized()) Say("缺少零点回程票 · 先查看旁边站务窗的小托盘。");
                else if (MetroField.TicketVerified) GatePassed();
                else MetroField.StartGate(this, GatePassed);
                break;
            case K.Outbound:
                StartCoroutine(Cross(false,false)); // no softlock if player dropped the ticket
                break;
            case K.SwitchA:
            case K.SwitchB:
                if (!ReadRecord) Say("缺换线记录 · 沿里站检修廊桥找到风机旁的记录牌。");
                else if (Linked && Open)
                {
                    WestRelay = key.action == K.SwitchA;
                    Say((WestRelay ? "A 线 · 西侧柜列" : "B 线 · 东侧走道") + "接收转铃。里站按 H 选择电话。 " + LockerHint(),6);
                }
                else if (Linked) Say($"{Line} 线已接通 · " + LockerHint());
                else if ((key.action == K.SwitchA ? "A" : "B") != Line)
                    Say($"线路没有应答。记录上写着 02:17，{Line} 线。");
                else
                {
                    Linked = true;
                    WestRelay = Line == "A";
                    Say($"{Line} 线收到回电 · " + LockerHint() + (Open ? " 再拨 A / B 选西 / 东，里站 H 选电话，Y 转铃。" : ""),7);
                }
                break;
            case K.Receipt:
                ReadReceipt = true;
                Say(Collected ? "取号纸上多了一行字。伞已归还，失主仍在站内。" :
                    Released ? "玻璃已经不挡雨了。对准红伞把它带回去。" :
                    Linked ? LockerHint() :
                    ReadRecord ? $"取号纸 · {Claim}。回到表站，拨站钟下的 {Line} 线。" :
                    $"取号纸 · 02:17，{Claim}。上橙色廊桥，查风机旁的换线记录。", 6);
                break;
            case K.Record:
                ReadRecord = true;
                Say(Linked ? $"{Line} 线已经接通。{LockerHint()}" :
                    $"02:17　{Line} 线换轨。沿廊桥下楼，开卷帘回 00 号门，拨表站钟下的 {Line} 线。", 7);
                break;
            case K.Locker:
            case K.Decoy:
                TryLocker(key.LockerNumber);
                break;
            case K.Carousel:
                if (CarryMonitor.Active) CarryMonitor.Active.UseCarousel(this);
                break;
            case K.Shortcut:
                if (!Open && transform.InverseTransformPoint(PlayerRef.Root.position).z < 21.17f) Say("卷帘只能从检修道一侧开启。");
                else {Open=true;Say("卷帘开启 · 表站站钟恢复转接。接通后可拨 A / B 选择响铃侧。");}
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

    string LockerHint() => ReadReceipt ? $"{Claim}，失物亭右后方第一排。" : "到失物亭正面读取号纸，核对柜号。";

    void GatePassed()
    {
        if (!this || Transiting || GameFlow.Switching || WorldPresence.Current != "Metro" ||
            !MetroBlackout.PowerRestored || !Authorized()) return;
        StartCoroutine(Cross(true, !Entered));
    }

    void TryLocker(int number)
    {
        if (number != LockerNumber)
        {
            if (echoing || Time.time < cabinetReady) return;
            // Whichever door was drawn, the remaining pair always contains one of each anomaly.
            bool knocks = number == (LockerNumber == 9 ? 17 : 9);
            StartCoroutine(FalseClaim(number, knocks));
            return;
        }
        if (!Linked)
            Say(ReadRecord ? $"{Claim}锁死。先回表站拨 {Line} 线。" : "锁舌没电。到站台廊桥查换线记录。");
        else if (!Released)
        {
            Released = true;
            pickup.enabled = true;
            Say(Inventory.Instance && Inventory.Instance.HasSpecimenNamed("复读磁带")
                ? "失物亭已开。取伞前，可到厅后行李转盘按 E 预录脚步。"
                : $"{Claim}里只有一张空白收据。失物亭的玻璃打开了，去取红伞。", 6);
        }
        else Say(Collected ? "柜子已经空了。" : "回到失物亭正面取伞。");
    }

    public bool Echoing => echoing;
    internal bool RememberImpact(Vector3 point) => doors.RememberImpact(point);

    IEnumerator FalseClaim(int number, bool knocks)
    {
        echoing = true;
        var door = doors.Door(number);
        bool dropped = doors.HasEcho;
        Say(knocks ? "柜子里传来敲门声。巡检车也能听见。" :
            dropped ? "是刚刚丢下的东西……影子却朝上落。" : "柜里倒悬着一把伞，伞尖穿过了柜顶。");
        AudioSource thump = null;
        if (knocks && lockerKnock && !door.TryGetComponent(out thump))
        {
            thump = door.gameObject.AddComponent<AudioSource>();
            thump.playOnAwake = false;
            thump.spatialBlend = 1;
            thump.maxDistance = 12;
            thump.rolloffMode = AudioRolloffMode.Linear;
        }
        float duration = knocks ? 1.65f : 2.75f;
        int beat = 0;
        for (float t = 0; t < duration && Below; t += Time.deltaTime)
        {
            float angle;
            if (knocks)
            {
                if (beat < 3 && t >= beat * .46f)
                {
                    beat++;
                    if (thump) thump.PlayOneShot(lockerKnock, .6f);
                    NoiseBus.Emit(door.position + Vector3.back * .65f, .95f);
                }
                angle = 12 * Mathf.Exp(-9 * (t - (beat-1) * .46f));
            }
            else
            {
                angle = Mathf.SmoothStep(0, 79, Mathf.Min(t, duration-t) / .42f);
            }
            MetroLockerDoors.Turn(door, angle);
            if (!knocks && door.localEulerAngles.y > 68) doors.DrawEcho(door, umbrella, dropped, t);
            yield return null;
        }
        while (Below && !MetroLockerDoors.Turn(door, 0)) yield return null;
        door.localRotation = Quaternion.identity;
        echoing = false;
        cabinetReady = Time.time + .65f;
    }

    // Inventory.DropSlot keeps the original object and its scene. The physical ticket must
    // not remain behind a gate that now requires it, even if the player collapsed in 03.
    bool ReturnDroppedTicket()
    {
        var items = InteractionRegistry.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (!(items[i] is SpecimenPickup ticket) || !ticket || ticket.SpecimenName != Ticket) continue;
            var local = transform.InverseTransformPoint(ticket.transform.position);
            if (Mathf.Abs(local.x) > 50 || Mathf.Abs(local.z) > 100) continue;
            var point = ReturnPoint + new Vector3(.86f, .48f, -.38f);
            ticket.transform.SetPositionAndRotation(point, Quaternion.identity);
            if (ticket.TryGetComponent(out Rigidbody body))
            {
                body.position = point;
                body.rotation = Quaternion.identity;
                body.velocity = body.angularVelocity = Vector3.zero;
                body.WakeUp();
            }
            return true;
        }
        return false;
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
            bool returnedTicket = !enter && ReturnDroppedTicket();
            if(!enter) { wasBelow = false; warning=0; trolley.Disengage(); }
            Say(returnedTicket ? "00 号门退票 · 零点回程票掉在门前了。" : enter?(Linked ? LockerHint() : "取号机在玻璃亭正面。归途要走身后的 00 号门。"):
                (ReadRecord&&!Linked ? $"站钟下拨 {Line} 线，再从 00 号门进站。" : "已回表站 · 到站台归途门撤离。"));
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
