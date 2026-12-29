using UnityEngine;
using UnityEngine.Rendering;

/// <summary>站务窗外的双人签退。I 板记录，II 板等五秒前的自己。附加调查不占物品栏。</summary>
[DisallowMultipleComponent]
public sealed partial class MetroEcho : MonoBehaviour
{
    public static readonly Vector3 PadA = new Vector3(-22.3f, 99.14f, 126.2f);
    public static readonly Vector3 PadB = new Vector3(-22.3f, 99.14f, 122.35f);
    public bool InSync { get; private set; }
    public bool Read { get; private set; }
    public Transform Body => rig?.Body;
    public Transform Slip { get; private set; }

    MetroIncidents station;
    Transform boards;
    MeshRenderer plateA, plateB;
    AudioSource speaker;
    AudioClip response, latch;
    bool visiting, briefed, ready;
    float stood, hold, cueAfter, lastA, armedAt, completedAt, nextCheck, showUntil;
    int passage, stopped;

    void Awake()
    {
        station = GetComponent<MetroIncidents>();
        tint = new MaterialPropertyBlock();
        current = new MaterialPropertyBlock();
    }

    Transform Node(string label, Transform parent)
    {
        var node = new GameObject(label).transform;
        node.SetParent(parent, false);
        node.gameObject.layer = station.hall.ticket.layer;
        return node;
    }

    void Install()
    {
        boards = Node("双人签退", transform);
        plateA = Plate(PadA, false);
        plateB = Plate(PadB, true);
        speaker = plateA.gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = 1;
        speaker.rolloffMode = AudioRolloffMode.Linear;
        speaker.minDistance = 3.5f;
        speaker.maxDistance = 12;
        response = Resources.Load<AudioClip>("MetroAfter/Echo");
        foreach (var clip in station.clips)
        {
            if (!clip) continue;
            if (clip.name == "Latch") latch = clip;
            if (!response && clip.name == "Duplicate") response = clip;
        }
        var ticket = station.hall.ticket;
        Slip = Node("两个人的签退联", boards);
        Slip.gameObject.AddComponent<MeshFilter>().sharedMesh = ticket.GetComponent<MeshFilter>().sharedMesh;
        var print = Slip.gameObject.AddComponent<MeshRenderer>();
        print.sharedMaterial = ticket.GetComponent<MeshRenderer>().sharedMaterial;
        print.shadowCastingMode = ShadowCastingMode.Off;
        Slip.localScale = Vector3.one * 1.4f;
        Slip.gameObject.AddComponent<MetroTraceMarker>().Bind("翻看双人签退联", Inspect);
        Slip.gameObject.SetActive(false);
        boards.gameObject.SetActive(false);
    }

    void Inspect()
    {
        if (!InSync || !visiting) return;
        Read = true;
        MetroMemory.Remember("claim.echo");
        if (latch) speaker.PlayOneShot(latch, .5f);
        HintToast.Show("02:17  双人签退 · 交班人 noname，接班人 noname。失物已送往 03 站台。", 7);
    }

    static bool OnPlate(Vector3 position, Vector3 center)
    {
        Vector3 d = position - center;
        return Mathf.Abs(d.y) < .28f && Mathf.Abs(d.x) < .69f && Mathf.Abs(d.z) < .69f;
    }

    void LateUpdate()
    {
        if (GamePause.Paused) return;
        var battery = BatterySystem.Instance;
        if (!station || !station.isActiveAndEnabled || !station.hall || !station.hall.station.PlayerInZone ||
            WorldPresence.Current != "Metro" || GameFlow.Switching || GameFlow.RestorePending || !PlayerRef.IsReady || !PlayerRef.Camera ||
            (battery && (battery.IsDead || battery.IsRecovering)))
        {
            Leave();
            return;
        }

        if (!visiting)
        {
            if (rig == null && !PrepareRig()) { enabled = false; return; }
            if (!boards) Install();
            visiting = true;
            lastA = armedAt = -100;
            if (rig.Preview) rig.Preview.enabled = true;
            nextCheck = Time.time + 30;
            fraction = 1;
        }

        float dt = Time.deltaTime;
        Record(dt);
        if (!boards.gameObject.activeSelf)
        {
            if (!MetroMemory.Recognized && !MetroMemory.Knows("claim.mirror")) return;
            boards.gameObject.SetActive(true);
            cueAfter = Time.time + (MetroMemory.Recognized ? 0 : 5f);
        }

        Vector3 p = PlayerRef.Root.position;
        bool busy = !PlayerInputGate.CanAct || MetroIncidents.Occupied ||
            (MetroReverse.Active && MetroReverse.Active.Transiting) ||
            (ExtractionClock.Armed && ExtractionClock.Remaining <= 24);
        bool near = (p - PadA).sqrMagnitude < 49 && Mathf.Abs(p.y - PadA.y) < 1.4f;
        if (InSync) FloatSlip(p);
        if (busy)
        {
            HideBody();
            hold = stood = 0;
            ready = false;
            if (!InSync) SetLights(false, false);
            passage = 0;
            return;
        }
        if (!near || (InSync && Time.time > completedAt + 4f))
        {
            stood = hold = 0;
            ready = false;
            if (!near && !InSync) briefed = false;
            if (!InSync) SetLights(false, false);
            if (!near) Recall(p);
            else HideBody();
            return;
        }

        passage = 0;
        if (InSync)
        {
            Replay(stopped, 0, Mathf.SmoothStep(0, 1, (Time.time - completedAt) * .8f));
            return;
        }

        bool a = OnPlate(p, PadA), b = OnPlate(p, PadB);
        if (!briefed && Time.time >= cueAfter && (p - PadA).sqrMagnitude < 20)
        {
            briefed = true;
            HintToast.Show("站务窗外 · 在一条亮杠上站两秒，再去两条亮杠上等五秒前的自己。", 6);
        }
        if (a)
        {
            lastA = Time.time;
            stood += dt;
            if (!ready && stood >= 1.55f)
            {
                ready = true;
                if (latch) speaker.PlayOneShot(latch, .6f);
                HintToast.Show("第一块感应板已记录。沿灯带去第二块，回头等它。", 4);
            }
            if (ready) armedAt = Time.time;
        }
        else
        {
            stood = 0;
            ready = false;
        }

        bool replay = samples > Delay && Time.time - lastA < 9;
        int old = Index(Delay);
        bool first = replay && OnPlate(path[old].position, PadA);
        if (replay) Replay(old, fraction, 0);
        else HideBody();
        SetLights(a || first, b);
        hold = b && first && Time.time - armedAt < 5.5f ? hold + dt : 0;
        if (hold >= .5f)
        {
            stopped = old;
            completedAt = Time.time;
            InSync = true;
            SetLights(true, true);
            FloatSlip(p);
            Slip.gameObject.SetActive(true);
            if (response) speaker.PlayOneShot(response, .8f);
            HintToast.Show("双人签退成功。它没有跟过来，第一块板前多了一张签退联。", 5);
        }
        else if (b && Time.time - armedAt >= 5.5f && Time.time >= cueAfter)
        {
            cueAfter = Time.time + 8;
            HintToast.Show("还差一个人。先在一条亮杠上站两秒，再回来等它。", 4);
        }
    }

    void FloatSlip(Vector3 p)
    {
        float age = Time.time - completedAt;
        Slip.position = PadA + Vector3.back * .65f + Vector3.right * .37f +
            Vector3.up * (.16f + .96f * Mathf.SmoothStep(0, 1, age) + .03f * Mathf.Sin(age * 3));
        float yaw = Mathf.Atan2(p.x - Slip.position.x, p.z - Slip.position.z) * Mathf.Rad2Deg;
        Slip.rotation = Quaternion.Euler(0, yaw + 180, 0) * Quaternion.Euler(-90, 0, -8);
    }

    void Recall(Vector3 player)
    {
        if (!MetroPacing.CarryWindow || Time.time >= showUntil)
        {
            passage = 0;
            HideBody();
            if (Time.time < nextCheck || !MetroPacing.CarryWindow) return;
            nextCheck = Time.time + 1;
            passage = FindPassage(player);
            if (passage == 0) return;
            showUntil = Time.time + 8;
            nextCheck = Time.time + 65;
        }
        if (passage == 0) { HideBody(); return; }
        float drift = Time.time - (showUntil - 2);
        if (drift < 0) stopped = Index(passage);
        Replay(stopped, drift < 0 ? fraction : 0, Mathf.SmoothStep(0, 1, drift));
    }

    void Leave()
    {
        if (WorldPresence.Current != MetroReverse.World && InSync)
        {
            Read = InSync = false;
            if (Slip) Slip.gameObject.SetActive(false);
        }
        if (!visiting) return;
        visiting = briefed = ready = false;
        samples = cursor = passage = 0;
        stood = hold = reach = 0;
        HideBody();
        if (boards) boards.gameObject.SetActive(false);
        if (rig?.Preview) rig.Preview.enabled = false;
    }

    void OnDisable() => Leave();

    void OnDestroy()
    {
        if (plateA) Destroy(plateA.GetComponent<MeshFilter>().sharedMesh);
        if (plateB) Destroy(plateB.GetComponent<MeshFilter>().sharedMesh);
    }
}
