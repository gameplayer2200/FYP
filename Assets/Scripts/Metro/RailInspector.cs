using UnityEngine;

/// <summary>巡检车只在失物厅平层活动。脚步、落物和水迹提供位置，只有亲眼看到才会锁定玩家。</summary>
public sealed class RailInspector : MonoBehaviour
{
    public enum Mode { Idle, Patrol, Suspicious, Investigate, Chase, Lost, Search, Recover }
    public Mode State { get; private set; }
    public bool Hunting => State == Mode.Chase || State == Mode.Lost;
    public bool FoundCover { get; private set; }
    public Vector3 LastKnownPosition { get; private set; }
    public Vector3 Destination => destination;
    public bool SeesPlayer { get; private set; }

    static readonly int Head = Shader.PropertyToID("_R03Head");
    static readonly int Aim = Shader.PropertyToID("_R03Aim");
    // Indices into the aisle graph. The middle points take us past baggage.
    readonly int[] patrol = { 2, 4, 20, 19, 18, 13, 0, 2, 10, 8, 25, 23, 9 };
    int patrolIndex;
    float elapsed, rethink, stall, hiddenTime, exposure, soundLock, searchYaw;
    Vector3 destination, goal, inspectedDrip;
    bool sawDrip;
    float investigationLimit=7;
    Vector3 Eye => transform.position + Vector3.up * 1.56f;

    static Vector3 P(float x,float z) => new Vector3(x,0,z);
    readonly Vector3[] way = {
        P(1.23f,4.51f), P(1.29f,8), P(1.26f,12), P(1.38f,15.2f), P(2.25f,18.63f),
        P(-5.32f,4.2f), P(-5.31f,8.5f), P(-4.97f,11.68f), P(-4.9f,14.8f),
        P(-2.1f,4.3f), P(-1.4f,11.79f),P(-2.4f,14.92f),P(-1.6f,2.05f),
        P(4.5f,4.82f),P(4.63f,8.14f),P(5.39f,11.6f),P(2.51f,11.6f),P(2.31f,14.66f),
        P(7.57f,4.2f),P(7.5f,11.5f),P(7.5f,18.6f),P(1.94f,1.49f),P(4.7f,1.48f),
        P(-7.56f,4.5f),P(-7.57f,11.7f),P(-7.45f,19.92f),P(-2.48f,20.24f),
        // Two clear turning points behind the carousel and between the west locker banks.
        P(1.60f,20.08f),P(-4.73f,11.86f)
    };
    float[,] cost;
    float[] scores;
    AudioSource wheels;
    readonly RaycastHit[] hits = new RaycastHit[16];

    // Ignore the player and loose objects in the aisle graph. A player's collider must not
    // hide the wall behind it on the first frame when we build the permanent graph.
    bool Clear(Vector3 a, Vector3 b, bool optical = false)
    {
        Vector3 d = b - a;
        float distance = d.magnitude;
        if (distance < .0001f) return true;
        int n = optical
            ? Physics.RaycastNonAlloc(a, d / distance, hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            : Physics.SphereCastNonAlloc(a + Vector3.up * .69f, .38f, d / distance, hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            if (hits[i].rigidbody || hits[i].transform.IsChildOf(PlayerRef.Root)) continue;
            return false;
        }
        return n < hits.Length;
    }

    void Plan()
    {
        int n=way.Length;
        cost=new float[n,n];scores=new float[n];
        for(int i=0;i<n;i++)way[i]=transform.parent.TransformPoint(way[i]);
        for(int i=0;i<n;i++)for(int j=0;j<i;j++)
            cost[i,j]=cost[j,i]=Clear(way[i],way[j])?Vector3.Distance(way[i],way[j]):1e5f;
        for(int k=0;k<n;k++)for(int i=0;i<n;i++)for(int j=0;j<n;j++)
            cost[i,j]=Mathf.Min(cost[i,j],cost[i,k]+cost[k,j]);
    }
    Vector3 Next(Vector3 from, Vector3 to)
    {
        // A sound can land against a cabinet where the axle centre cannot fit.
        // Finish the last half-metre by listening, never by moving through the wall.
        var edge = Vector3.MoveTowards(to, from, .44f);
        if (Clear(from, edge)) return edge;
        float best=1e5f;
        Vector3 next=from;
        for(int j=0;j<way.Length;j++)
            scores[j] = Clear(way[j], Vector3.MoveTowards(to, way[j], .44f))
                ? Vector3.Distance(way[j], to) : 1e5f;
        for(int i=0;i<way.Length;i++){
            float entry=Vector3.Distance(from,way[i]);
            if(entry<.14f || !Clear(from,way[i])) continue;
            for(int j=0;j<way.Length;j++){
                float d=entry+cost[i,j]+scores[j];
                if(d<best){best=d;next=way[i];}
            }
        }
        return next;
    }

    void OnEnable()
    {
        wheels = GetComponent<AudioSource>();
        NoiseBus.OnNoise += Hear;
    }

    void OnDisable()
    {
        NoiseBus.OnNoise -= Hear;
        Disengage();
    }

    void Set(Mode mode)
    {
        State = mode;
        elapsed = rethink = 0;
        if (mode == Mode.Search) searchYaw = transform.eulerAngles.y;
        if (!wheels || !wheels.clip) return;
        if (mode == Mode.Idle || mode == Mode.Recover)
        {
            wheels.Stop();
            return;
        }
        wheels.volume = Hunting ? .49f : mode == Mode.Patrol ? .12f : .27f;
        wheels.pitch = Hunting ? 1 : mode == Mode.Patrol ? .65f : .83f;
        if (!wheels.isPlaying) wheels.Play();
    }

    void Patrol()
    {
        if (cost == null) Plan();
        destination = way[patrol[patrolIndex]];
        Set(Mode.Patrol);
    }

    // The alarm gives the trolley the pickup counter, never the player's hidden coordinates.
    public void Wake()
    {
        if (cost == null) Plan();
        FoundCover = false;
        exposure = stall = 0;
        destination = transform.parent.TransformPoint(P(-2.31f, 4.6f));
        Set(Mode.Chase);
    }

    public void Disengage()
    {
        Set(Mode.Idle);
        FoundCover = SeesPlayer = sawDrip = false;
        hiddenTime = exposure = stall = soundLock = 0;
        Shader.SetGlobalVector(Head, Vector4.zero);
    }

    bool InHall(Vector3 p)
    {
        Vector3 local = transform.parent.InverseTransformPoint(p);
        return Mathf.Abs(local.x) < 9 && local.z >= 0 && local.z < 21 && Mathf.Abs(local.y) < 2.2f;
    }

    void Hear(NoiseBus.Noise noise)
    {
        var station = MetroReverse.Active;
        if (!station || WorldPresence.Current != MetroReverse.World || GamePause.Paused ||
            GameFlow.Switching || station.Transiting || !InHall(noise.Position)) return;
        // Footsteps are .20/.55/1.00 on the shared bus. The scrap source is already registered
        // at impact, unlike a pickup sound. A clatter can lure the cart away from a lost target.
        bool relay = CarryMonitor.Active && CarryMonitor.Active.BroadcastingAt(noise.Position);
        bool impact = !relay && noise.Loudness > .34f && station.RememberImpact(noise.Position);
        if (station.Hidden || SeesPlayer || State == Mode.Idle || State == Mode.Recover ||
            noise.Loudness <= .2f || (soundLock > 0 && !impact && !relay)) return;
        float range = relay ? 26 : impact ? 11 : noise.Loudness * noise.Loudness * 12;
        Vector3 source = noise.Position;
        source.y = transform.position.y;
        if (!Clear(Eye, source + Vector3.up * .85f, true)) range *= relay ? .85f : .65f;
        if ((source - transform.position).sqrMagnitude > range * range) return;
        soundLock = relay ? 1.45f : impact ? 1.9f : .5f;
        Investigate(source,relay);
    }

    void Investigate(Vector3 source,bool relay=false)
    {
        investigationLimit=relay ? 15 : 7;
        if(relay && State==Mode.Investigate && (destination-source).sqrMagnitude>1) elapsed=0;
        destination = source;
        destination.y = transform.position.y;
        if (State != Mode.Suspicious && State != Mode.Investigate) Set(Mode.Suspicious);
    }

    bool InView(Vector3 point, float distance)
    {
        var d = point - transform.position;
        d.y = 0;
        return d.sqrMagnitude <= distance * distance &&
               (d.sqrMagnitude < 1.21f || Vector3.Dot(d.normalized, transform.forward) > .77f) &&
               Clear(Eye, point, true);
    }

    void CheckDrips()
    {
        if (!MetroField.WetTrail) { sawDrip = false; return; }
        var p = MetroField.LastDrip;
        if (sawDrip && (p - inspectedDrip).sqrMagnitude < .5f) return;
        if (!InHall(p) || !InView(p + Vector3.up * .08f, 6)) return;
        inspectedDrip = p;
        sawDrip = true;
        Investigate(p);
    }

    void Sense(bool hidden, float dt)
    {
        var p = PlayerRef.Root.position;
        bool crouch = PlayerRef.Controller && PlayerRef.Controller.height < 1.45f;
        bool lamp = PlayerGear.FlashlightOn;
        float range = lamp ? 9 : crouch ? 2.35f : 5.6f;
        SeesPlayer = !hidden && !MetroField.UmbrellaOpen && Mathf.Abs(p.y-transform.position.y) < .82f &&
            InHall(p) && InView(p + Vector3.up * (crouch ? .57f : 1.08f), range);
        if (!SeesPlayer)
        {
            exposure = 0;
            if (State == Mode.Chase && elapsed > .38f) Set(Mode.Lost);
            if (!hidden && !Hunting && soundLock <= 0) CheckDrips();
            return;
        }

        p.y = transform.position.y;
        LastKnownPosition = destination = p;
        exposure += dt;
        if (Hunting || exposure >= (lamp ? .32f : crouch ? 1.2f : .78f))
        {
            if (!Hunting) HintToast.Show("巡检灯锁定 · 关灯，绕到柜后或躲进避难柜。", 3);
            if (State != Mode.Chase) Set(Mode.Chase);
        }
        else if (State != Mode.Suspicious) Set(Mode.Suspicious);
    }

    void Face(Vector3 direction, float rate)
    {
        if (direction.sqrMagnitude > .001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), rate * Time.deltaTime);
    }

    void Move(float speed)
    {
        Vector3 here = transform.position;
        if ((rethink -= Time.deltaTime) <= 0)
        {
            rethink = .22f;
            goal = Next(here, destination);
        }
        var d = goal - here;
        if (d.sqrMagnitude < .003f) return;
        Face(d, Hunting ? 290 : 170);
        if (Vector3.Dot(d.normalized, transform.forward) < .5f) return;
        var step = Vector3.MoveTowards(here, goal, Time.deltaTime * speed);
        // 遮光只阻断视线。失去目标后仍应在玩家面前停住，不能驶进机体。
        Vector3 delta = step - PlayerRef.Root.position;
        if (Mathf.Abs(delta.y) < .9f && delta.sqrMagnitude < 1.04f &&
            delta.sqrMagnitude < (here-PlayerRef.Root.position).sqrMagnitude)
        {
            if (State == Mode.Lost || State == Mode.Investigate) Set(Mode.Search);
            return;
        }
        if (Clear(here, step)) transform.position = step;
    }

    public void Pursue(bool hidden)
    {
        if (!PlayerRef.Root || GamePause.Paused || WorldPresence.Current != MetroReverse.World) return;
        float dt = Time.deltaTime;
        elapsed += dt;
        soundLock -= dt;
        hiddenTime = hidden ? hiddenTime + dt : 0;
        if (!hidden) FoundCover = false;
        if (hiddenTime >= 3.45f)
        {
            if (!FoundCover)
            {
                FoundCover = true;
                Set(Mode.Recover);
                HintToast.Show("巡检灯熄灭了。可以离开避难柜。", 4);
            }
            elapsed = 0;
            return;
        }
        if (State == Mode.Idle || State == Mode.Recover)
        {
            if (elapsed >= (State == Mode.Idle ? 4f : 2.4f)) Patrol();
            return;
        }
        if ((stall -= dt) > 0) { SeesPlayer = false; return; }
        Sense(hidden, dt);
        bool arrived = (destination - transform.position).sqrMagnitude < .25f;
        switch (State)
        {
            case Mode.Patrol:
                if (arrived || elapsed > 17)
                {
                    patrolIndex = (patrolIndex+1) % patrol.Length;
                    Patrol();
                }
                Move(1.12f);
                break;
            case Mode.Suspicious:
                Face(destination - transform.position, 195);
                if (!SeesPlayer && elapsed >= .46f) Set(Mode.Investigate);
                break;
            case Mode.Investigate:
                if (arrived || elapsed > investigationLimit) Set(Mode.Search);
                else Move(1.95f);
                break;
            case Mode.Chase:
                if (SeesPlayer && (destination - transform.position).sqrMagnitude < 1.12f*1.12f)
                {
                    stall = 2.55f;
                    if (BatterySystem.Instance) BatterySystem.Instance.TakeHit();
                    HintToast.Show("被巡检灯扫中 · 快绕开柜列。", 2.2f);
                }
                else Move(3.14f);
                break;
            case Mode.Lost:
                if (arrived || elapsed > 3.8f) Set(Mode.Search);
                else Move(2.65f);
                break;
            case Mode.Search:
                transform.rotation = Quaternion.Euler(0, searchYaw + 82 * Mathf.Sin(elapsed * 1.85f), 0);
                if (elapsed > 3.4f) Set(Mode.Recover);
                break;
        }
    }

    void LateUpdate()
    {
        if (GamePause.Paused || State == Mode.Idle) return;
        if (State == Mode.Recover)
        {
            Shader.SetGlobalVector(Head, Vector4.zero);
            return;
        }
        var forward = (transform.forward - Vector3.up * .17f).normalized;
        var start = Eye + transform.forward * .34f;
        float range = Hunting ? 9 : State == Mode.Patrol ? 4.5f : 6;
        float len = Physics.Raycast(start, forward, out RaycastHit hit, range,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : range;
        var local = transform.parent.InverseTransformPoint(start);
        Shader.SetGlobalVector(Head, new Vector4(local.x, local.y, local.z, len));
        Shader.SetGlobalVector(Aim, forward);
    }
}
