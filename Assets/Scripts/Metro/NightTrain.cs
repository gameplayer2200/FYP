using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using K = NightTrainControl.Kind;

/// <summary>
/// 03 站台东轨。车内仍属于里站，走原撤离钟、异常物与退票流程。
/// 车门和失物只随本次里站装载存在，行车记录的长期记忆交给 MetroMemory。
/// </summary>
[DisallowMultipleComponent]
public sealed partial class NightTrain : MonoBehaviour
{
    public static NightTrain Active { get; private set; }
    public Transform Cars { get; private set; }
    public bool Inside { get; private set; }
    public bool SeatSolved { get; private set; }
    public bool CaseSolved { get; private set; }
    public bool Complete { get; private set; }
    public Vector3 BoardingPoint => transform.TransformPoint(new Vector3(4.04f, .08f, 24.10f));
    public NightTrainControl Control(string id) => controls.TryGetValue(id, out var key) ? key : null;

    const string Record = "night-train";
    const float DoorSeconds = 1.2f;
    static readonly int[] Sequence = { 0, 2, 1 };
    readonly Dictionary<string, NightTrainControl> controls = new Dictionary<string, NightTrainControl>();
    readonly Transform[,] leaves = new Transform[2, 2];
    readonly GameObject[] cabLit = new GameObject[3];
    readonly float[] opening = new float[2];
    MetroReverse station;
    AudioSource coast, speaker;
    AudioClip boardClip, finalClip, openingClip, closingClip;
    Transform passengers, sleeper, claimTag;
    GameObject boardLight, acceptedSeat, ledger;
    int cursor;
    float arrivalTime, unobserved, nextNoise, completedAt;
    bool arrived, moved, gone, platformHint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        Active = null;
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        var reverse = MetroReverse.Active;
        if (scene.name != MetroReverse.World || !reverse || reverse.gameObject.scene != scene) return;
        if (!reverse.GetComponent<NightTrain>()) reverse.gameObject.AddComponent<NightTrain>();
    }

    void Awake()
    {
        Active = this;
        station = GetComponent<MetroReverse>();
    }

    void Start()
    {
        // 既有东轨挡车板位于 z=22 / 58，东柱内侧 x=8.157，站台护栏 x=5。
        Cars = Node(transform, "零点班次", 6.66f, 0, 22.5f);
        Cars.localScale = new Vector3(.85f, 1, .97f);
        NightTrainArt.Build(Cars);
        Cars.gameObject.SetActive(false);
        BuildFixtures();
        coast = Node(transform, "车内轮轨", 0, 0, 0).gameObject.AddComponent<AudioSource>();
        speaker = coast.gameObject.AddComponent<AudioSource>();
        coast.playOnAwake = speaker.playOnAwake = false;
        coast.loop = true;
        coast.volume = .23f;
        coast.clip = Resources.Load<AudioClip>("MetroAfter/Coast");
        boardClip = Resources.Load<AudioClip>("MetroAfter/Board");
        finalClip = Resources.Load<AudioClip>("MetroAfter/EndOfLine");
        openingClip = Resources.Load<AudioClip>("MetroAfter/DoorOpen");
        closingClip = Resources.Load<AudioClip>("MetroAfter/DoorClose");
    }

    void OnDestroy()
    {
        foreach (var mesh in hardware) if (mesh) Destroy(mesh);
        if (Active == this) Active = null;
    }

    void Update()
    {
        if (!Cars || GamePause.Paused || GameFlow.Switching || GameFlow.RestorePending) return;
        if (!PlayerRef.IsReady || WorldPresence.Current != MetroReverse.World)
        {
            if (Inside) Silence();
            return;
        }
        Vector3 p = (Inside ? Cars : transform).InverseTransformPoint(PlayerRef.Root.position);
        if (!Inside && p.x > 5.04f && p.x < 9f && p.z > 21.53f && p.z < 58.85f && p.y < 3.2f)
        {
            // 车外按里站坐标检查整条东轨，含护栏与车身间隙、车内续档落点及轨沟。
            Place(BoardingPoint, -85);
            HintToast.Show("已退回 03 站台。可以从 00 号门原路回站。", 5);
            return;
        }
        if (!arrived && station.ReadRecord)
        {
            arrived = true;
            Cars.gameObject.SetActive(true);
            passengers = Cars.Find("Passengers");
            if (passengers) sleeper = passengers.Find("Sleeper");
            boardLight.SetActive(true);
            Control("board").label.Text = "零点班次 · 登车";
        }
        if (Complete && !gone && Time.time >= completedAt + 1.2f)
        {
            gone = true;
            if (passengers) passengers.gameObject.SetActive(false);
            coast.Stop();
        }
        if (!Inside)
        {
            // 换线记录在西侧廊桥。等玩家重新走近东轨才给提示，避免覆盖原来的线路答案。
            if (arrived && !platformHint && !station.Transiting && PlayerInputGate.CanAct &&
                Vector3.Distance(PlayerRef.Root.position, BoardingPoint) < 6f)
            {
                platformHint = true;
                HintToast.Show("东轨停着一列车。蓝灯亮着，可以登车。撤离计时仍在走。", 5);
            }
            return;
        }
        if (Mathf.Abs(p.x) > 2.2f || p.z < -.5f || p.z > 36.5f || p.y < -1 || p.y > 4)
        {
            Silence();
            return;
        }
        if (SeatSolved) Slide(0);
        if (CaseSolved) Slide(1);
        if (!moved && sleeper && !Complete && PlayerRef.Camera)
        {
            // 两个座位都离开视野才换座，避免玩家从窗外或余光中看到乘客瞬移。
            var destination = new Vector3(1.32f, .47f, 3.75f);
            if (Visible(sleeper.localPosition) || Visible(destination)) unobserved = 0;
            else if ((unobserved += Time.deltaTime) > .55f)
            {
                moved = true;
                sleeper.localPosition = destination;
                Sound(station.lockerKnock, .41f);
            }
        }
        if (CaseSolved && claimTag && claimTag.localPosition.y < .31f)
        {
            var target = new Vector3(0, .31f, -.185f);
            claimTag.localPosition = Vector3.MoveTowards(claimTag.localPosition, target, .56f * Time.deltaTime);
        }
    }

    bool Visible(Vector3 seat)
    {
        Vector3 v = PlayerRef.Camera.WorldToViewportPoint(Cars.TransformPoint(seat + Vector3.up * .55f));
        return v.z > 0 && v.x > -.22f && v.x < 1.22f && v.y > -.35f && v.y < 1.35f;
    }

    void Slide(int n)
    {
        if (opening[n] >= 1) return;
        opening[n] = Mathf.Min(1, opening[n] + Time.deltaTime / DoorSeconds);
        float offset = .38f + .795f * Mathf.SmoothStep(0, 1, opening[n]);
        for (int i = 0; i < 2; i++)
            leaves[n, i].localPosition = new Vector3(i == 0 ? -offset : offset, 0, n == 0 ? 12 : 24);
    }

    void Place(Vector3 point, float yaw)
    {
        var rotation = Quaternion.Euler(0, yaw, 0);
        if (PlayerRef.Root.TryGetComponent(out PlayerMovement player))
        {
            player.TeleportTo(point, rotation);
            player.SetLook(yaw, 0);
        }
        else PlayerRef.Teleport(point, rotation);
    }

    void Sound(AudioClip clip, float volume = .8f)
    {
        if (clip && speaker) speaker.PlayOneShot(clip, volume);
    }

    void Silence()
    {
        Inside = false;
        coast.Stop();
        speaker.Stop();
    }

    void Board()
    {
        if (!arrived)
        {
            HintToast.Show("东轨没有列车。走橙色廊桥，查风机旁的换线记录。", 5);
            return;
        }
        platformHint = Inside = true;
        arrivalTime = Time.time;
        Place(Cars.TransformPoint(new Vector3(0, .08f, 1.25f)), 0);
        Sound(openingClip, .47f);
        if (!Complete && coast.clip) coast.Play();
        if (!SeatSolved) Sound(boardClip);
        HintToast.Show(Complete ? "行车记录已恢复。乘客都下车了，驾驶台还亮着。" :
            CaseSolved ? "驾驶室在前方。按行车记录的时间、站台顺序复核。" :
            SeatSolved ? "空座 04。去第二节找同号行李。身后的按钮可下车。" :
            "请为左侧空座检票，切勿打扰乘客。身后的按钮可随时下车。", 6);
    }

    void ExitTrain()
    {
        Silence();
        Place(BoardingPoint, -85);
        Sound(closingClip, .45f);
        HintToast.Show("已回到 03 站台。沿箭头反向回失物厅，从 00 号门回表站。", 4);
    }

    void Wrong(NightTrainControl key, string hint)
    {
        if (Time.time < nextNoise) return;
        nextNoise = Time.time + .65f;
        Sound(station.lockerKnock);
        NoiseBus.Emit(key.transform.position, .92f);
        HintToast.Show(hint, 4);
    }

    internal void Use(NightTrainControl key)
    {
        var battery = BatterySystem.Instance;
        if (GamePause.Paused || GameFlow.Switching || GameFlow.RestorePending ||
            !PlayerInputGate.CanAct || station.Transiting || station.Hidden || MetroField.Busy ||
            (battery && (battery.IsDead || battery.IsRecovering))) return;
        switch (key.action)
        {
            case K.Board: Board(); break;
            case K.Exit: ExitTrain(); break;
            case K.Notice:
                HintToast.Show(key.index == 0 ? "请到左侧有检票夹的空座前，替失主检票。" :
                    "检票回执是 04。检查左边架上同号的行李。", 4);
                break;
            case K.Seat:
                if (SeatSolved) { HintToast.Show("04 号空座已检票。行李在第二节。", 4); break; }
                if (key.index != 1) { Wrong(key, "有人在座位下面敲了两声。找左边没人坐的那一张。"); break; }
                SeatSolved = true;
                Control("notice0").gameObject.SetActive(false);
                acceptedSeat.SetActive(true);
                Sound(openingClip);
                HintToast.Show("04 号票打出了两个孔。去第二节找同号行李。", 5);
                break;
            case K.Case:
                if (!SeatSolved) return;
                if (CaseSolved) { HintToast.Show("行车记录 · 02:17，03 站台。到驾驶室按顺序复核。", 5); break; }
                if (key.index != 1) { Wrong(key, "箱子从里面扣上了。再核对一次空座号。"); break; }
                CaseSolved = true;
                Control("notice1").gameObject.SetActive(false);
                Sound(openingClip);
                HintToast.Show("04 号箱吐出行车记录。02:17，03 站台。到驾驶室按顺序复核。", 7);
                break;
            case K.Cab:
                if (CaseSolved) Press(key);
                break;
        }
    }

    void Press(NightTrainControl key)
    {
        if (Complete)
        {
            // 瘫倒会丢弃本趟草稿。再次查阅驾驶台可补记，不能再充电。
            MetroMemory.Remember(Record);
            ExitTrain();
            return;
        }
        if (key.index != Sequence[cursor])
        {
            cursor = 0;
            foreach (var lamp in cabLit) lamp.SetActive(false);
            Wrong(key, "记录重卷。先输发车时间 02:17，再输站台 03。");
            return;
        }
        cabLit[key.index].SetActive(true);
        if (MetroField.Current) Sound(MetroField.Current.latch, .65f);
        if (++cursor < Sequence.Length)
        {
            HintToast.Show(cursor == 1 ? "时 · 02　　请复核分钟。" : "发车时间 · 02:17　　请复核站台。", 4);
            return;
        }

        Complete = true;
        ledger.SetActive(true);
        completedAt = Time.time;
        for (int i = 0; i < 3; i++) Control("cab" + i).label.Text = "司机通道 · 下车";
        speaker.Stop();
        Sound(finalClip);
        bool known = MetroMemory.Knows(Record);
        MetroMemory.Remember(Record);
        // 已充入备用电芯的机体可能超过 100。旧 Recharge 内部使用基础容量上限。
        var power = BatterySystem.Instance;
        float before = power ? power.Battery : 0;
        if (power && before < 100) power.Recharge(20);
        int charged = power ? Mathf.RoundToInt(power.Battery - before) : 0;
        HintToast.Show((known ? "司机又是 noname。" : "行车记录恢复。司机名是 noname。") +
            (charged > 0 ? $"补电 {charged}%。" : "") + "再按驾驶台下车。", 7);
    }

    void OnGUI()
    {
        if (!Inside || GamePause.Paused || Event.current.type != EventType.Repaint) return;
        float t = (Time.time - arrivalTime) / .48f;
        if (t < 1) CrtTheme.Fill(new Rect(0, 0, Screen.width, Screen.height),
            new Color(.01f, .035f, .04f, 1 - Mathf.SmoothStep(0, 1, t)));
    }
}
