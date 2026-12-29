using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>表站持有一份当趟状态。物品始终由原拾取物和五格背包管理。</summary>
[DisallowMultipleComponent]
public sealed partial class MetroField : MonoBehaviour
{
    const string Phone = "空席来电", Meter = "逆走电表", Tape = "复读磁带";
    public MetroConcourse hall;
    public SpecimenPickup cassette;
    public Transform punch, reelL, reelR, board;
    public Mesh canopy;
    public Material metal;
    public AudioClip ring, latch, empty, call, echo, knock;
    public AudioClip[] recordings;

    static MetroField active;
    internal static MetroField Current => active;
    internal bool Ringing => ringing>0 && Has(Phone);
    internal bool LocalDark => hall.station.IsPlayerInDarkSegment(PlayerRef.Root);
    internal void Answer()
    {
        if(ringing>0 && speaker) speaker.Stop();
        ringing=0;
        nextRing=48;
    }

    public static bool TicketArchived => Inventory.Instance && Inventory.Instance.HasDeposited(MetroReverse.Ticket);
    public static bool TicketVerified => active && active.verified;
    public static bool Busy => active && active.panel != Page.Off;
    public static bool UmbrellaOpen => active && active.open;
    public static Vector3 LastDrip => active ? active.drip : default;
    public static bool WetTrail => active && active.wet > 0;
    static bool Inside => WorldPresence.Current == "Metro" || WorldPresence.Current == MetroReverse.World;
    static bool Has(string name) => Inventory.Instance && Inventory.Instance.HasSpecimenNamed(name);
    static bool Alive => PlayerRef.IsReady && (!BatterySystem.Instance || !BatterySystem.Instance.IsDead);

    enum Page { Off, Telephone, Dial, Panel, Wire, Fuse, Needle, Stub, Clock, Platform, Owner, Rain, Deck }
    Page panel;
    SpecimenPickup source;
    Action onPass;
    MetroReverse station;
    HardwareMotion gauge;
    AudioSource speaker;
    Vector3 headAt;
    float punchTime, openedAt, errorEnd, powerUntil;
    bool verified, wasInside, firstDial = true;
    int choice, track, clasps;
    string caption, error;
    readonly HashSet<SpecimenPickup> collected = new HashSet<SpecimenPickup>();

    void Awake()
    {
        active = this;
        headAt = punch.localPosition;
        boardHome = board.localPosition;
        gauge = hall.meter.GetComponent<HardwareMotion>();
        Bind(hall.ticket.GetComponent<SpecimenPickup>(), "核对票根");
        Bind(hall.telephone.GetComponent<SpecimenPickup>(), "接听断线电话");
        Bind(hall.meter.GetComponent<SpecimenPickup>(), "检查逆走电表");
        Bind(cassette, "装入录音机");
    }

    void Bind(SpecimenPickup item, string verb)
    {
        item.Inspect = Inspect;
        if (item.TryGetComponent(out InteractionLabel l)) l.Text = verb + " · " + item.SpecimenName;
    }

    void OnDestroy()
    {
        if (active != this) return;
        Close();
        ResetCarry();
        if (speaker) Destroy(speaker);
        if (shield) Destroy(shield);
        if (dropsMaterial) Destroy(dropsMaterial);
        active = null;
    }

    // 来自 InteractionRunner 的 E 只进入一次面板，方向键和回车只在面板内生效。
    bool Inspect(SpecimenPickup item)
    {
        if (collected.Contains(item)) return false;
        if (Busy || !Inside || !Alive || GamePause.Paused || !PlayerInputGate.CanAct) return true;
        if (!Inventory.Instance || Inventory.Instance.SlotsFull || CarryLoad.HandsFull) {
            HintToast.Show("请腾出一格，并空出双手。"); return true;
        }
        source = item;
        switch (item.SpecimenName)
        {
            case Phone: Open(Page.Telephone); break;
            case Meter:
                if (MetroWorkshop.TryAssist()) {
                    Open(Page.Needle);
                    caption = "夹爪已接通表线并更换熔芯。请调零。";
                } else Open(Page.Panel);
                break;
            case MetroReverse.Ticket: Open(Page.Stub); break;
            case MetroReverse.Rain:
                clasps = MetroWorkshop.TryAssist()?2:0;
                Open(Page.Rain);
                if (clasps==2) caption="夹爪已解开下两扣。请释放伞顶。";
                break;
            case Tape: Open(Page.Deck); break;
            default: source = null; return false;
        }
        return true;
    }

    public static bool StartGate(MetroReverse station, Action onPass)
    {
        if (!active || Busy || !station || GamePause.Paused || !PlayerInputGate.CanAct ||
            WorldPresence.Current != "Metro" || !MetroBlackout.PowerRestored ||
            !(TicketArchived || Has(MetroReverse.Ticket))) return false;
        active.onPass = onPass;
        active.Open(Page.Clock);
        return true;
    }

    void Sound(AudioClip clip, bool replace = false)
    {
        if (!speaker || !clip) return;
        if (!replace) { speaker.PlayOneShot(clip, .62f); return; }
        speaker.Stop();
        speaker.clip = clip;
        speaker.Play();
    }

    void Open(Page p)
    {
        PlayerInputGate.Set(true);
        MetroPacing.SetHandling(true);
        openedAt = Time.time;
        caption = "";
        Sound(latch);
        Select(p);
    }
    void Select(Page next)
    {
        panel = next;
        choice = 0;
        errorEnd = 0;
        bool meter = next >= Page.Wire && next <= Page.Needle;
        board.gameObject.SetActive(meter);
        gauge.Calibration = meter ? -51 : (float?)null;
    }
    void Close()
    {
        if (panel == Page.Off) return;
        if (panel == Page.Deck && speaker) speaker.Stop();
        if (missed) missed.SetActive(false);
        if (board) board.gameObject.SetActive(false);
        if (gauge) gauge.Calibration = null;
        source = null;
        panel = Page.Off;
        onPass = null;
        MetroPacing.SetHandling(false);
        PlayerInputGate.Set(false);
    }
    bool Seal()
    {
        var item = source;
        Close();
        if (!item || !item.isActiveAndEnabled) return false;
        item.Collect();
        if (item.gameObject.activeSelf) return false;
        collected.Add(item);
        if (item.TryGetComponent(out InteractionLabel l)) l.Text = "取回 · " + item.SpecimenName;
        if (item == cassette) {
            var deck = reelL.parent.GetComponent<MetroDeck>();
            if (deck) deck.enabled = false;
        }
        return true;
    }
    void Reject(string line)
    {
        error = line;
        errorEnd = Time.time + 2.2f;
        Sound(knock);
    }
    void Update()
    {
        if (GamePause.Paused) return;
        if (!Inside || GameFlow.Switching || !Alive)
        {
            if (wasInside) {
                Close(); ResetCarry();
                if (speaker) speaker.Stop();
                verified = false;
                wasInside = false;
            }
            return;
        }
        if (station != MetroReverse.Active && MetroReverse.Active) {
            station = MetroReverse.Active;
            station.lockerKnock = knock;
            rippleOrigin = station.ripple.localPosition;
            Bind(station.pickup, "解开伞扣");
        }
        if (!speaker) {
            speaker = PlayerRef.Root.gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.volume = .65f;
        }
        wasInside = true;
        if (punchTime > 0) {
            punchTime = Mathf.Max(0, punchTime - Time.deltaTime);
            punch.localPosition = headAt + Vector3.down * (.055f * Mathf.Sin(punchTime * Mathf.PI / .42f));
        }
        if (panel == Page.Deck && speaker.isPlaying) {
            reelL.Rotate(0,0,-184 * Time.deltaTime);
            reelR.Rotate(0,0,-158 * Time.deltaTime);
        }
        HardwareFeedback();
        TickCarry();
        if (!Busy) return;
        if ((panel >= Page.Clock && panel <= Page.Owner) && (!MetroBlackout.PowerRestored ||
            (!TicketArchived && !Has(MetroReverse.Ticket)))) { Close(); return; }
        if (source && (!source.isActiveAndEnabled ||
            (source.transform.position - PlayerRef.Root.position).sqrMagnitude > 12f)) { Close(); return; }
        if (Input.GetKeyDown(KeyCode.Backspace)) { Close(); return; }
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) Command(-1);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) Command(1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Command(0);
    }

    // Shared by the keyboard and the isolated Windows review player.
    public void Command(int direction)
    {
        if (!Busy || GamePause.Paused || !Alive) return;
        if (direction != 0) {
            int n = Options.Length;
            choice = (choice + n + direction) % n;
            if (panel == Page.Needle) gauge.Calibration = Angles[choice];
            Sound(latch);
            return;
        }
        errorEnd = 0;
        Sound(latch);
        switch (panel)
        {
            case Page.Telephone:
                if (choice == 0) {
                    Sound(empty, true);
                    caption = "「这里是零号窗口。您旁边的座位，还有人吗？」";
                } else if (choice == 1) { Select(Page.Dial); caption = ""; }
                else { speaker.Stop(); Seal(); }
                break;
            case Page.Dial:
                redial = .92f;
                bool real = choice == 1;
                Sound(real ? call : echo, true);
                caption = real ? "「02:17，03 站台。请失主本人来认领。」" : "「不用去失物亭了。你已经在车上了。」";
                firstDial = false;
                Select(Page.Telephone);
                break;
            case Page.Panel:
                if (choice == 0) Select(Page.Wire);
                else if (Seal()) {
                    bool dipped = MetroPacing.PowerDip(12, PlayerRef.Root.position);
                    if (dipped) powerUntil = Time.time + 12;
                    NoiseBus.Emit(PlayerRef.Root.position, .87f);
                    HintToast.Show(dipped ? "强拆引发跳闸 · 附近断电 12 秒" : "表壳脱落 · 巨响沿轨道传开");
                }
                break;
            case Page.Wire:
                if (choice != 1) Reject("极性相反。左端有黑色接地环。");
                else Select(Page.Fuse);
                break;
            case Page.Fuse:
                if (choice != 2) Reject("熔芯不匹配。看铭牌上的额定电流。");
                else Select(Page.Needle);
                break;
            case Page.Needle:
                if (Angles[choice] != 0) Reject("回流未归零。把指针转到中央缺口。");
                else Seal();
                break;
            case Page.Stub: Seal(); break;
            case Page.Clock:
            case Page.Platform:
            case Page.Owner:
                punchTime = .42f;
                if (choice != (panel == Page.Clock ? 1 : panel == Page.Platform ? 2 : 1))
                {
                    MissedTrain();
                    Reject("退票 · 玻璃后多出一张脸。重新核对票根。");
                    break;
                }
                if (panel != Page.Owner) Select(panel == Page.Clock ? Page.Platform : Page.Owner);
                else {
                    var passed = onPass;
                    Close();
                    if (TicketArchived || Has(MetroReverse.Ticket)) {
                        verified = true;
                        CarryMonitor.TicketPunched();
                        passed?.Invoke();
                    }
                }
                break;
            case Page.Rain:
                if (choice != RainOrder[clasps]) { Reject("伞扣弹回。顺着倒流的雨水，从下往上。"); break; }
                choice = 0;
                if (++clasps == 3 && Seal()) blackout = .65f;
                break;
            case Page.Deck:
                if (choice == 1) { Seal(); break; }
                Sound(recordings[track], true);
                caption = Lines[track];
                track = Mathf.Min(track + 1, 2);
                break;
        }
    }
}
