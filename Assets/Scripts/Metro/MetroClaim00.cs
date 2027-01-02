using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>失物登记 0000。调查在表里站互认，柜和识别牌随本次常驻世界销毁。</summary>
[DisallowMultipleComponent]
public sealed partial class MetroClaim00 : MonoBehaviour
{
    public static MetroClaim00 Active { get; private set; }
    public const string Specimen = "失主识别牌";
    const int Bonus = 10;
    const string Book = "claim.register", SeatKey = "claim.seat",
        MirrorKey = "claim.mirror", SerialKey = "claim.duplicate";
    public MetroClaim00Point Register { get; private set; }
    public MetroClaim00Point Seat { get; private set; }
    public MetroClaim00Point Mirror { get; private set; }
    public MetroClaim00Point Duplicate { get; private set; }
    public MetroClaim00Point Cabinet { get; private set; }
    public MetroClaim00Point Recorder { get; private set; }
    public bool InspectedThisVisit { get; private set; }
    public bool Opened { get; private set; }
    public bool CanReveal => MetroMemory.Recognized && MetroMemory.Knows(Book) &&
        MetroMemory.Knows(SeatKey) && MetroMemory.Knows(MirrorKey) && HasSerial;
    static bool HasSerial => MetroMemory.Knows(SerialKey) || MetroMemory.Knows("claim.echo");

    MetroReverse station;
    MetroIncidents incidents;
    MetroWorkshop workshop;
    MetroClaim00Point plate;
    Transform anchor, door;
    AudioSource lockAudio;
    AudioClip latch, voice;
    Mesh paper;
    float elapsed, voiceAt, nextCheck;
    bool announced, introduced, recall, doorObstructed;
    float nextKnock;
    int knocks;
    int shown = -1;
    int Result => Inventory.Instance && Inventory.Instance.HasRecycled(Specimen) ? 1 : MetroMemory.Outcome;
    bool Below => WorldPresence.Current == MetroReverse.World && !station.Transiting &&
        !station.Hidden && !GameFlow.Switching && !GameFlow.RestorePending &&
        PlayerRef.IsReady && (!BatterySystem.Instance ||
        (!BatterySystem.Instance.IsDead && !BatterySystem.Instance.IsRecovering));
    bool Pursuit => (station.trolley && station.trolley.Hunting) ||
        (MetroConductor.Active && MetroConductor.Active.State == MetroConductor.Mode.Chase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Listen()
    {
        Active = null;
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        var reverse = MetroReverse.Active;
        if (scene.name == MetroReverse.World && reverse && reverse.gameObject.scene == scene &&
            !reverse.GetComponent<MetroClaim00>()) reverse.gameObject.AddComponent<MetroClaim00>();
    }

    void OnEnable()
    {
        Active = this;
        station = GetComponent<MetroReverse>();
        Inventory.OnDeposit += Deposited;
    }

    void OnDisable()
    {
        Inventory.OnDeposit -= Deposited;
        Close();
        if (Active == this) Active = null;
    }

    void OnDestroy()
    {
        if (paper) Destroy(paper);
        if (recorderFace) Destroy(recorderFace);
    }

    void ObserveSurface()
    {
        var field = MetroField.Current;
        if (!field || !field.hall) return;
        if (!incidents) incidents = field.hall.GetComponent<MetroIncidents>();
        if (incidents && incidents.ClueRead && incidents.Current == MetroIncidents.Kind.Passenger &&
            !MetroMemory.Knows(SeatKey)) MetroMemory.Remember(SeatKey);
        if (HasSerial) return;
        if (!workshop) workshop = field.hall.transform.root.GetComponentInChildren<MetroWorkshop>(true);
        if (workshop && workshop.LastReport != null && workshop.LastReport.Contains("同一编号"))
            MetroMemory.Remember(SerialKey);
    }

    void Update()
    {
        if (GamePause.Paused) return;
        if (panel != Page.Off)
        {
            if (!Below || Pursuit || !Inventory.Instance || !reading ||
                (reading.position - PlayerRef.Root.position).sqrMagnitude > 10f) Close();
            else ReadInput();
        }
        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + .25f;
            if (WorldPresence.Current == "Metro" && !GameFlow.Switching && !GameFlow.RestorePending)
                ObserveSurface();
            if (Below) Refresh();
        }
        if (!Below)
        {
            if (voiceAt > 0) voiceAt = 0;
            if (lockAudio && lockAudio.isPlaying) lockAudio.Stop();
            if (WorldPresence.Current != MetroReverse.World)
            {
                knocks = 0;
                if (Opened && door)
                {
                    Opened = false;
                    elapsed = 0;
                    door.localRotation = Quaternion.identity;
                    Cabinet.Label = "开启 00 号失物柜";
                }
            }
            if (WorldPresence.InHome) { introduced = false; recall = false; InspectedThisVisit = false; }
            return;
        }
        if (knocks > 0 && Time.time >= nextKnock && station.trolley &&
            station.trolley.State != RailInspector.Mode.Idle && PlayerInputGate.CanAct)
        {
            nextKnock = Time.time + 1.25f;
            knocks--;
            if (station.lockerKnock) lockAudio.PlayOneShot(station.lockerKnock, .92f);
            NoiseBus.Emit(Cabinet.transform.position + Vector3.left * .68f, 1);
        }
        if (Opened && !Busy && (Cabinet.transform.position - PlayerRef.Root.position).sqrMagnitude > 12.25f)
        {
            Opened = false;
            Cabinet.Label = "开启 00 号失物柜";
        }
        if ((Opened && elapsed < 1) || (!Opened && elapsed > 0))
        {
            float next = Mathf.MoveTowards(elapsed, Opened ? 1 : 0, Time.deltaTime / .91f);
            if (MetroLockerDoors.Turn(door, 105 * Mathf.SmoothStep(0, 1, next)))
            {
                elapsed = next;
                doorObstructed = false;
            }
            else if (!doorObstructed)
            {
                doorObstructed = true;
                HintToast.Show("挡住柜门了，后退一步。", 2);
            }
        }
        if (voiceAt > 0 && Time.time >= voiceAt)
        {
            voiceAt = 0;
            if (voice) lockAudio.PlayOneShot(voice, .9f);
        }
    }

    void Refresh()
    {
        if (!MetroMemory.Recognized) return;
        if (!Register) MakeForms();
        if (!introduced && !MetroMemory.Knows(Book) && PlayerInputGate.CanAct && !Pursuit &&
            (Register.transform.position - PlayerRef.Root.position).sqrMagnitude < 7f)
        {
            introduced = true;
            HintToast.Show("取号机左边多了张登记表。认领人落款是 noname。", 4);
        }
        bool registered = MetroMemory.Knows(Book);
        bool visible = CanReveal || Result > 0 || plate;
        if (Seat.gameObject.activeSelf != registered)
        {
            Seat.gameObject.SetActive(registered);
            Mirror.gameObject.SetActive(registered);
            Duplicate.gameObject.SetActive(registered);
        }
        if (!visible)
        {
            if (anchor && anchor.gameObject.activeSelf)
            {
                Recorder.gameObject.SetActive(false);
                Register.Label = "失物登记 0000";
                anchor.gameObject.SetActive(false);
                Opened = false;
                door.localRotation = Quaternion.identity;
                elapsed = 0;
                shown = -1;
            }
            return;
        }
        if (!anchor || !anchor.gameObject.activeSelf)
        {
            // 恢复快照时玩家可能正站在上次尚未出现的柜位。等人走开再放碰撞。
            var p = transform.InverseTransformPoint(PlayerRef.Root.position) - CabinetPosition;
            if (Mathf.Abs(p.x) < .82f && Mathf.Abs(p.z) < 1.06f) return;
            if (!anchor) MakeCabinet();
            anchor.gameObject.SetActive(true);
        }
        if (shown != Result)
        {
            shown = Result;
            ClaimCabinet.SetRestored(anchor, shown == 3);
            ClaimCabinet.SetTagVisible(anchor, shown != 1 && !plate);
            Recorder.gameObject.SetActive(shown == 3);
            Register.Label = shown == 2 ? "失物亭 · 失主回电" : "失物登记 0000";
            Cabinet.Label = Opened ? "核对机体编号" : "开启 00 号失物柜";
        }
    }

    void Examine(MetroClaim00Point target)
    {
        if (!Below || !MetroMemory.Recognized || UiCursorGate.Active || !Inventory.Instance) return;
        if (target == Register)
        {
            if (Pursuit) { HintToast.Show("先脱离追踪，再查登记。"); return; }
            if (!MetroMemory.Knows(Book)) MetroMemory.Remember(Book);
            Refresh();
            Show(Page.Register, target);
            return;
        }
        if (target == Cabinet)
        {
            InspectedThisVisit = true;
            if (!Opened)
            {
                Opened = true;
                target.Label = "核对机体编号";
                if (latch) lockAudio.PlayOneShot(latch);
                NoiseBus.Emit(target.transform.position, .76f);
                if (!announced)
                {
                    announced = true;
                    voiceAt = Time.time + 1.1f;
                    HintToast.Show("柜内机体的腕部缺了一截。胸前刻着 noname。", 4.6f);
                }
                return;
            }
            if (elapsed < 1) return;
            if (Pursuit) { HintToast.Show("先脱离追踪，再检查机体。"); return; }
            if (Result == 0 && !plate) Show(Page.Choice, target);
            else HintToast.Show(Result == 3 ? "机体的目光移向右手边。沿东墙找黑匣子。" :
                Result == 2 ? "认领人已签收。失物亭的线路接通了。" :
                Result == 1 ? "识别牌已回收。柜里仍有呼吸声。" :
                "空扣。识别牌已经取下，须带回实验室回收。", 5);
            return;
        }
        if (target == Recorder)
        {
            if (Pursuit) HintToast.Show("先脱离追踪，再读黑匣子。");
            else if (Result == 3) Show(Page.Log, target);
            return;
        }
        string key, note;
        if (target == Seat)
        {
            key = SeatKey;
            note = "空座凭条 · 「失主请亲自认领。」座位号那栏，是你的重量。";
        }
        else if (target == Mirror)
        {
            key = MirrorKey;
            note = "镜像票根 · 「本人已领回。」隔着玻璃，签名才是正的。";
        }
        else
        {
            key = SerialKey;
            note = "重复编号 · 02:17，同一机体刷了两次。一次进站，一次入柜。";
        }
        if (!MetroMemory.Knows(key)) MetroMemory.Remember(key);
        Refresh();
        HintToast.Show(note + "  " + Lead(), 6);
    }

    string Lead()
    {
        if (!MetroMemory.Knows(SeatKey)) return "查失物亭左侧的凭条。";
        if (!HasSerial) return "查失物亭背面的记录。";
        if (!MetroMemory.Knows(MirrorKey)) return "查失物亭右侧的票根。";
        return "沿第一排编号柜右侧找东墙的 00 号柜。";
    }

    public void Choose(int option)
    {
        if (panel != Page.Choice || !Below || GamePause.Paused || Pursuit ||
            !Inventory.Instance || Result != 0 || plate || option < 0 || option > 3) return;
        var bag = Inventory.Instance;
        switch (option)
        {
            case 0: Close(); return;
            case 1:
                if (bag.SlotsFull || CarryLoad.HandsFull || bag.HasSpecimenNamed(Specimen))
                { notice = "先腾出一格，空出双手，再来取牌。"; return; }
                var card = Form("取回失主识别牌", Vector3.zero, 0, .48f);
                card.gameObject.SetActive(false);
                card.OnRead = Reclaim;
                card.gameObject.AddComponent<BoxCollider>().size = new Vector3(.44f,.31f,.044f);
                if (!Store(card))
                {
                    Destroy(card.gameObject);
                    notice = "封盒失败。识别牌仍在柜内。";
                    return;
                }
                plate = card;
                ClaimCabinet.SetTagVisible(anchor, false);
                HintToast.Show("识别牌已封盒。送至收容台合盖回收，入账后另获 " + Bonus + " 点。", 5);
                break;
            case 2:
                MetroMemory.Outcome = 2;
                HintToast.Show("「谢谢你把自己还给我。」失物亭登记处可向东墙转播敲击声。", 6);
                break;
            case 3:
                if (!bag.TryGetWorkshopMaterial(out var part) || !bag.SpendWorkshopMaterial(part))
                { notice = "需要一件普通废料。灭火器不可用于修复。"; return; }
                MetroMemory.Outcome = 3;
                HintToast.Show("腕部重新通电。沿东墙找发亮的黑匣子，读出开柜前的记录。", 6);
                break;
        }
        Close();
        Refresh();
    }

    bool Store(MetroClaim00Point card) => Inventory.Instance.AddSpecimen(new Inventory.SpecimenEntry {
        name = Specimen, flavor = "取自 03 站台的 00 号柜。正反两面都印着 noname，只有磨损方向相反。", points = 20
    }, card.gameObject);

    void Reclaim(MetroClaim00Point card)
    {
        if (!Inventory.Instance || Result != 0 || card != plate) return;
        if (CarryLoad.HandsFull || !Store(card)) { HintToast.Show("先腾出一格并空出双手。"); return; }
        card.gameObject.SetActive(false);
        HintToast.Show("失主识别牌已重新封盒。");
    }

    void Deposited(System.Collections.Generic.IReadOnlyList<string> names)
    {
        // 交付章出现在第二次按 E 的结算段。放入、扫描和进实验室均不能提前获益。
        if (!plate || WorldPresence.Current != GameFlow.HomeSceneName || !Inventory.Instance ||
            !Inventory.Instance.HasRecycled(Specimen)) return;
        Destroy(plate.gameObject);
        plate = null;
        MetroMemory.Outcome = 1;
        SalvageLedger.AwardBonusPoints(Bonus);
    }
}
