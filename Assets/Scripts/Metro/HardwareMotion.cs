using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Visuals only. Existing pickup, power, repair, and pursuit components own all state.</summary>
[DisallowMultipleComponent]
public sealed class HardwareMotion : MonoBehaviour
{
    public enum Instrument { Ticket, Telephone, Meter, Optics, Rain, Surveyor }
    public Instrument kind;
    public float DialImpulse { get; set; }
    public float? Calibration { get; set; }
    public Transform spindle;
    public Transform[] wheels;
    public Mesh glints;
    public Material optics;
    public MetroServiceRobot robot;
    public RailInspector inspector;
    static readonly int Power = Shader.PropertyToID("_InstrumentPower");
    static readonly int Search = Shader.PropertyToID("_InstrumentSearch");
    static readonly int ScanZ = Shader.PropertyToID("_ScanZ");
    static readonly Vector3 DialAxis = new Vector3(0, .965926f, -.258819f);
    MaterialPropertyBlock block;
    Renderer[] surfaces;
    Vector3 last, home;
    float roll, activation;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        surfaces = GetComponentsInChildren<MeshRenderer>(true);
        home = spindle.localPosition;
    }

    void OnEnable() => last = transform.position;

    void LateUpdate()
    {
        var player = PlayerRef.Root;
        Vector3 position = transform.position;
        if (!player || (player.position - position).sqrMagnitude > 32 * 32)
        {
            last = position;
            return;
        }
        // Time.time and the shader clock stop together. Keep submitting the still glow during pause.
        if (!GamePause.Paused)
        {
            bool active = (robot && robot.Ready) || (inspector && inspector.Hunting);
            activation = Mathf.MoveTowards(activation, active ? 1 : 0, Time.deltaTime * 2.8f);
            if (inspector)
            {
                Vector3 delta = position - last;
                if (delta.sqrMagnitude < 1)
                    roll = (roll + Vector3.Dot(delta, transform.forward) / .184f * Mathf.Rad2Deg) % 360f;
            }
            Pose(Time.time, activation, roll);
        }
        last = position;
        if (!glints || !optics) return;
        // No colliders or extra renderers for the interaction highlighter to pick up.
        Graphics.DrawMesh(glints, Emitter.localToWorldMatrix, optics, gameObject.layer, null, 0, block,
            ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
    }

    public Transform Emitter => kind == Instrument.Surveyor ? spindle.parent :
        kind == Instrument.Ticket || kind == Instrument.Optics ? spindle : transform;

    void Pose(float t, float engaged, float wheelAngle)
    {
        float energy = .80f + .12f * Mathf.Sin(3.8f * t);
        float scan = -10;
        float alert = 0;
        switch (kind)
        {
            case Instrument.Ticket:
                float dz = .04f * Mathf.Clamp(1.19f * Mathf.Sin(t * 2.43f), -1, 1);
                spindle.localPosition = home + Vector3.forward * dz;
                scan = home.z + dz;
                energy = .6f + .54f * Mathf.Abs(Mathf.Cos(t * 2.43f));
                break;
            case Instrument.Telephone:
                float phase = t % 4.7f;
                float wound = Mathf.SmoothStep(0, 1, phase / .94f);
                float release = Mathf.Max(0, phase - 1.19f);
                float spring = Mathf.Exp(-5.8f * release) * Mathf.Cos(10.7f * release);
                spindle.localRotation = Quaternion.AngleAxis(38 * wound * spring + 124 * Mathf.Sin(DialImpulse * 3.4148f), DialAxis);
                energy += .55f * Mathf.Abs(spring) * wound;
                break;
            case Instrument.Meter:
                float tick = Mathf.Repeat(t * .235f, 1);
                float angle = tick < .92f ? Mathf.Lerp(-62, 62, tick / .92f) :
                    Mathf.SmoothStep(62, -62, (tick - .92f) / .08f);
                spindle.localRotation = Quaternion.AngleAxis((Calibration ?? angle) + .75f * Mathf.Sin(36 * t), Vector3.forward);
                energy += .58f * Mathf.Pow(tick, 10);
                break;
            case Instrument.Optics:
                spindle.localRotation = Quaternion.AngleAxis(engaged * (68 + 16 * Mathf.Sin(t * 2.35f)), Vector3.forward);
                energy = .08f + engaged * (1.01f + .16f * Mathf.Sin(t * 5.1f));
                break;
            case Instrument.Rain:
                spindle.localPosition = home + Vector3.up * (.011f * Mathf.Sin(2.6f * t));
                spindle.localRotation = Quaternion.AngleAxis(t * -34, Vector3.up);
                break;
            case Instrument.Surveyor:
                // Keep the beam aligned with RailInspector's existing ray.
                alert = engaged;
                energy = .17f + engaged * (1.02f + .21f * Mathf.Sin(t * 7.2f));
                spindle.localRotation = Quaternion.AngleAxis(65 * engaged + Mathf.Sin(t * 4.7f) * 12, Vector3.forward);
                foreach (var wheel in wheels)
                    wheel.localRotation = Quaternion.AngleAxis(wheelAngle, Vector3.right);
                break;
        }
        block.SetFloat(Power, energy);
        block.SetFloat(Search, alert);
        block.SetFloat(ScanZ, scan);
        foreach (var r in surfaces) r.SetPropertyBlock(block);
    }
}
