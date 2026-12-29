using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>里站失物厅的查票员。守北行中央通道，既不封路，也不接管 00 号门的验票。</summary>
[DisallowMultipleComponent, RequireComponent(typeof(InteractionLabel))]
public sealed class MetroConductor : MonoBehaviour, IInteractable
{
    public enum Mode { Duty, Request, Cleared, Investigate, Chase, Return }
    public static MetroConductor Active { get; private set; }
    public Mode State { get; private set; }
    public string Proof { get; private set; } = "";
    public bool Confronted { get; private set; }

    // 以失物厅为基准，避开巡检车的纵向巡线。车及玩家均可穿过该处。
    static readonly Vector3 Post = new Vector3(.14f, 0, 13.75f);
    static readonly Vector3 Aside = new Vector3(-.19f, 0, 14.86f);
    static readonly Quaternion South = Quaternion.Euler(0, 165, 0);
    MetroReverse station;
    InteractionLabel label;
    ConductorModel model;
    AudioSource speaker;
    AudioClip punch, flip, request;
    Vector3 last, signal, stop;
    bool tracked, stamp, southbound;
    float age, distance, nextStep, nextCall, restUntil;
    readonly RaycastHit[] hits = new RaycastHit[12];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        Active = null;
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        var hall = MetroReverse.Active;
        if (Active || !hall || scene.name != MetroReverse.World || hall.gameObject.scene != scene) return;
        var node = new GameObject("03 · 查票员");
        node.transform.SetParent(hall.transform, false);
        node.layer = hall.gameObject.layer;
        node.AddComponent<MetroConductor>();
    }

    void Awake()
    {
        station = MetroReverse.Active;
        label = GetComponent<InteractionLabel>();
        ResetVisit();
        model = ConductorModel.Build(transform);
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = 1;
        speaker.rolloffMode = AudioRolloffMode.Linear;
        speaker.minDistance = 3.5f;
        speaker.maxDistance = 13;
        punch = Resources.Load<AudioClip>("MetroAfter/Punch");
        flip = Resources.Load<AudioClip>("MetroAfter/Flip");
        request = Resources.Load<AudioClip>("MetroAfter/Request");
    }

    void OnEnable()
    {
        Active = this;
        MetroBlackout.OnVisitBegin += ResetVisit;
        NoiseBus.OnNoise += Listen;
        WorldPresence.OnChanged += Travel;
        InteractionRegistry.Register(this);
    }

    void OnDisable()
    {
        if (Active == this) Active = null;
        InteractionRegistry.Unregister(this);
        WorldPresence.OnChanged -= Travel;
        NoiseBus.OnNoise -= Listen;
        MetroBlackout.OnVisitBegin -= ResetVisit;
        if (speaker) speaker.Stop();
    }

    void ResetVisit()
    {
        Proof = "";
        Confronted = false;
        restUntil = nextCall = 0;
        StationPost();
    }

    void Travel()
    {
        if (WorldPresence.Current != MetroReverse.World) StationPost();
    }

    void StationPost()
    {
        tracked = stamp = false;
        if (speaker) speaker.Stop();
        Set(Proof.Length == 0 ? Mode.Duty : Mode.Cleared);
        transform.localPosition = State == Mode.Duty ? Post : Aside;
        transform.localRotation = South;
    }

    void Set(Mode mode)
    {
        State = mode;
        age = 0;
    }

    bool Live => station && WorldPresence.Current == MetroReverse.World && !station.Transiting &&
        PlayerRef.IsReady && !GamePause.Paused && !GameFlow.Switching && !GameFlow.RestorePending &&
        (!BatterySystem.Instance || (!BatterySystem.Instance.IsDead && !BatterySystem.Instance.IsRecovering));
    bool Emergency => station.Hidden || (ExtractionClock.Armed && ExtractionClock.Remaining <= 25) ||
        (station.trolley && station.trolley.Hunting);
    bool Accepting => State == Mode.Duty || State == Mode.Request;

    // 已阅的取号纸即失物凭条，不新建可丢弃、可结算的第二份凭证。
    string Document()
    {
        var bag = Inventory.Instance;
        if (bag && bag.TryReadSelectedSpecimen(out var entry, out _) && entry.name == MetroReverse.Ticket)
            return "Ticket";
        if (station.ReadReceipt) return "Receipt";
        return (MetroField.TicketArchived || (bag && bag.HasSpecimenNamed(MetroReverse.Ticket))) ? "Ticket" : "";
    }

    public float InteractionRange => 2.65f;
    public Transform GetInteractionPoint()
    {
        if (!Accepting || !Live || Emergency || !PlayerInputGate.CanAct) return null;
        Vector3 p = station.transform.InverseTransformPoint(PlayerRef.Root.position);
        if ((p - Post).sqrMagnitude > 9 || !Visible(p)) return null;
        switch (Document())
        {
            case "Ticket": label.Text = "查票员 · 出示回程票"; break;
            case "Receipt": label.Text = "查票员 · 出示失物凭条"; break;
            default: label.Text = "查票员 · 询问补票"; break;
        }
        return transform;
    }

    public void Interact(GameObject player)
    {
        if (!isActiveAndEnabled || !player || !GetInteractionPoint() || player.transform != PlayerRef.Root ||
            Vector3.Distance(player.transform.position, transform.position) > InteractionRange + .12f) return;
        string proof = Document();
        if (proof == "")
        {
            HintToast.Show("请在玻璃亭正面读取号纸，或从东侧柜列绕行。", 4);
            Play(flip);
            return;
        }
        if (proof == "Ticket") CarryMonitor.TicketPunched();
        Admit(proof);
    }

    void Admit(string proof)
    {
        Proof = proof;
        Set(Mode.Cleared);
        if (speaker) speaker.Stop();
        Stamp();
        HintToast.Show(proof == "Ticket" ? "「您的车票有效。但您已经乘车离站了。」" :
            proof == "Receipt" ? $"「{station.LockerNumber:00} 号柜失主，准予通行。」" :
            "查票员给脚步声打了孔。它把你也算进去了。", 4.5f);
    }

    void Play(AudioClip clip, float gain = .72f)
    {
        if (speaker && clip) speaker.PlayOneShot(clip, gain);
    }

    void Stamp()
    {
        stamp = true;
        Play(punch);
    }

    void Listen(NoiseBus.Noise noise)
    {
        // 只认外放线路的真实脚步。纯铃声、玩家自己的奔跑和落物均不算第二名乘客。
        if ((!Accepting && State != Mode.Chase) || !Live || Emergency || !CarryMonitor.Active ||
            !CarryMonitor.Active.PlayingStepsAt(noise.Position)) return;
        signal = station.transform.InverseTransformPoint(noise.Position);
        signal.y = 0;
        if ((signal - Post).sqrMagnitude > 121) return;
        // 失物亭和转盘间的横道，去能看向声源的位置，停在线外听取回声。
        stop = new Vector3(Mathf.Clamp(signal.x, -4.78f, 5.4f), 0, 11.68f);
        Set(Mode.Investigate);
        speaker.Stop();
        Play(flip);
        HintToast.Show("查票员转向脚步声。趁现在沿中央通道向前走。", 4);
    }

    void Patrol(Vector3 p, bool crossed)
    {
        bool checking = MetroService.Mode != 4 && Time.time >= restUntil;
        bool close = !southbound && p.z >= Post.z - 5.45f && p.z < Post.z && p.x > -.76f && p.x < 2.65f &&
                     Mathf.Abs(p.y) < 1.45f && Visible(p);
        if (State == Mode.Request && checking && crossed)
        {
            Confronted = true;
            Set(Mode.Chase);
            speaker.Stop();
            Stamp();
            HintToast.Show("越线未验票！跑过转盘，或躲进绿灯柜。", 3);
            return;
        }
        if (close && checking && State == Mode.Duty)
        {
            Set(Mode.Request);
            if (Time.time >= nextCall)
            {
                nextCall = Time.time + 11;
                Play(flip, .42f);
                Play(request, .94f);
                HintToast.Show("查票员 · E 出示车票或失物凭条。也可回放脚步，或从东侧绕行。", 5);
            }
        }
        else if (!close && State == Mode.Request) Set(Mode.Duty);
        if (close) Face(p);
        else transform.localRotation = Quaternion.RotateTowards(transform.localRotation, South, 95 * Time.deltaTime);
    }

    void EndChase()
    {
        restUntil = Time.time + 10;
        Set(Mode.Return);
    }

    void Pursue(Vector3 p)
    {
        if (age >= (MetroService.Mode == 2 ? 5 : 3.8f) || p.z >= 20.5f || Mathf.Abs(p.y) > 1.6f ||
            p.z < 10.5f || p.x > 6 || p.x < -4)
        {
            EndChase();
            return;
        }
        if (age < .55f) { Face(p); return; } // 打孔钳先空击一次，留出起跑时间。
        if ((p - transform.localPosition).sqrMagnitude < 1.21f && Visible(p))
        {
            Stamp();
            var battery = BatterySystem.Instance;
            if (battery) battery.Drain(Mathf.Min(8, Mathf.Max(0, battery.Battery - 1)));
            HintToast.Show("「补票完成。」打孔钳在机壳上留下了两个洞。", 3);
            EndChase();
            return;
        }
        // 转盘和东侧柜列间净宽约 1.5 m，拐入前先对齐通道。
        var goal = new Vector3(Mathf.Clamp(p.x, -.12f, 2.34f), 0, Mathf.Clamp(p.z, 11, 15));
        if (transform.localPosition.z > 15.04f && p.z <= 15) goal = new Vector3(1.74f, 0, 14.86f);
        if (p.z > 15)
        {
            goal.x = 1.74f;
            if (transform.localPosition.x > 1.47f) goal.z = Mathf.Min(19.85f, p.z);
        }
        Step(goal, 3.35f);
    }

    void Update()
    {
        if (!Live || !PlayerInputGate.CanAct) { tracked = false; return; }
        Vector3 p = station.transform.InverseTransformPoint(PlayerRef.Root.position);
        // 原路南返不补发查票语音。重新向北走时再检查，仍可主动按 E 出示凭证。
        if (!tracked || p.z < Post.z - 5.45f || p.z > last.z) southbound = false;
        else if (last.z >= Post.z && p.z < Post.z && (p - last).sqrMagnitude < 6.25f) southbound = true;
        bool crossed = tracked && last.z < Post.z && p.z >= Post.z && Mathf.Abs(p.y) < 1.5f &&
                       (p - last).sqrMagnitude < 6.25f;
        if (crossed)
        {
            float x = Mathf.Lerp(last.x, p.x, (Post.z - last.z) / (p.z - last.z));
            crossed = x > -.5f && x < 2.45f;
        }
        tracked = true;
        last = p;
        age += Time.deltaTime;
        if (Emergency)
        {
            if (State == Mode.Chase || State == Mode.Investigate) EndChase();
            if (State == Mode.Request) Set(Mode.Duty);
        }
        switch (State)
        {
            case Mode.Duty:
            case Mode.Request:
                if (!Emergency) Patrol(p, crossed);
                break;
            case Mode.Investigate:
                if (crossed) Admit("Tape");
                else if (age > 8) Set(Mode.Return);
                else if (Step(Approach(stop), 1.84f)) Face(signal);
                break;
            case Mode.Cleared:
                if (age > .46f && Step(Approach(Aside), 1.27f)) Face(p);
                break;
            case Mode.Chase:
                Pursue(p);
                break;
            case Mode.Return:
                if (Step(Approach(Post), 1.65f)) Set(Mode.Duty);
                break;
        }
        model.Animate(distance, State == Mode.Chase ? 1 : State == Mode.Request ? .55f :
            State == Mode.Investigate ? .28f : 0, stamp);
        stamp = false;
    }

    // 两条横道由中央直道相连。先离开转盘侧缝或横道，再回到查票位置。
    Vector3 Approach(Vector3 goal)
    {
        var here = transform.localPosition;
        if (here.z > 15.04f) return new Vector3(1.74f, 0, 14.86f);
        if ((here.x < -.23f || here.x > 2.39f) && goal.z > 12) return new Vector3(.14f, 0, 11.68f);
        if ((goal.x < -.23f || goal.x > 2.39f) && here.z > 11.72f) return new Vector3(.14f, 0, 11.68f);
        return goal;
    }

    void Face(Vector3 point)
    {
        var d = point - transform.localPosition;
        d.y = 0;
        if (d.sqrMagnitude > .001f)
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Quaternion.LookRotation(d),
                (State == Mode.Chase ? 430 : 220) * Time.deltaTime);
    }

    bool Visible(Vector3 player)
    {
        var from = transform.position + Vector3.up * 1.7f;
        var ray = station.transform.TransformPoint(player) + Vector3.up - from;
        int n = Physics.RaycastNonAlloc(from, ray.normalized, hits, ray.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (!hits[i].rigidbody && !hits[i].transform.IsChildOf(PlayerRef.Root)) return false;
        return n < hits.Length;
    }

    bool Step(Vector3 goal, float speed)
    {
        Vector3 here = transform.localPosition;
        if ((here - goal).sqrMagnitude < .001f) return true;
        Face(goal);
        var d = (goal - here).normalized;
        if (Vector3.Dot(d, transform.localRotation * Vector3.forward) < .45f) return false;
        var next = Vector3.MoveTowards(here, goal, speed * Time.deltaTime);
        if (CloserTo(next, here, PlayerRef.Root, .75f) ||
            (station.trolley && CloserTo(next, here, station.trolley.transform, .92f))) return false;
        var feet = transform.position + Vector3.up * .42f;
        int n = Physics.CapsuleCastNonAlloc(feet, feet + Vector3.up * 1.53f, .33f,
            station.transform.TransformDirection(d), hits, (next - here).magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (!hits[i].rigidbody && !hits[i].transform.IsChildOf(PlayerRef.Root)) return false;
        if (n == hits.Length) return false;
        transform.localPosition = next;
        distance += (next - here).magnitude;
        if (distance >= nextStep)
        {
            nextStep = distance + .78f;
            Play(flip, State == Mode.Chase ? .37f : .19f);
        }
        return false;
    }

    bool CloserTo(Vector3 next, Vector3 here, Transform body, float range)
    {
        Vector3 origin = station.transform.InverseTransformPoint(body.position);
        return (next - origin).sqrMagnitude < range * range && (here - origin).sqrMagnitude > (next - origin).sqrMagnitude;
    }
}
