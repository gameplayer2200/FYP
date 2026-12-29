using UnityEngine;
using UnityEngine.Rendering;

/// <summary>只驱动里站查票员的机械结构。移动、验票、碰撞与声音由 MetroConductor 裁决。</summary>
public sealed class ConductorModel
{
    // 对应 Blender 层级的前序排列，左右肢体各有八个活动轴心。
    enum Joint
    {
        Hip, Torso, Drum, Head, Punch,
        RightThigh, RightShin, RightBoot, RightArm, RightForearm, RightWrist, RightInner, RightOuter,
        LeftThigh, LeftShin, LeftBoot, LeftArm, LeftForearm, LeftWrist, LeftInner, LeftOuter,
        Lead, Tail, Count
    }

    const float Step = .78f;
    const float PressSeconds = .38f;
    static readonly int Power = Shader.PropertyToID("_InstrumentPower");
    static readonly int Search = Shader.PropertyToID("_InstrumentSearch");

    readonly Transform[] bones = new Transform[(int)Joint.Count];
    readonly MaterialPropertyBlock light = new MaterialPropertyBlock();
    readonly Vector3[] rest = new Vector3[(int)Joint.Count];
    MeshRenderer dial, chest;
    float travel, walking, suspicion, press, reach;

    public static ConductorModel Build(Transform anchor)
    {
        var model = new ConductorModel();
        var rig = Resources.Load<ConductorModelRig>("ConductorModelRig");
        if (!rig || !rig.finish || rig.parts == null || rig.parts.Length != model.bones.Length)
        {
            Debug.LogError("[Metro] 查票员机械结构缺失或版本不匹配", anchor);
            return model;
        }
        for (int i = 0; i < rig.parts.Length; ++i)
        {
            var part = rig.parts[i];
            var node = new GameObject(part.mesh.name) { layer = anchor.gameObject.layer };
            var joint = model.bones[i] = node.transform;
            joint.SetParent(part.parent < 0 ? anchor : model.bones[part.parent], false);
            joint.localPosition = model.rest[i] = part.pivot;
            node.AddComponent<MeshFilter>().sharedMesh = part.mesh;
            var surface = node.AddComponent<MeshRenderer>();
            surface.sharedMaterial = rig.finish;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.lightProbeUsage = LightProbeUsage.Off;
            surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (i == (int)Joint.Head) model.dial = surface;
            if (i == (int)Joint.Torso) model.chest = surface;
        }
        model.Animate(0, 0, false);
        return model;
    }

    /// <summary>stride 为累计行走米数，alert 为 0..1，stamp 单帧上升沿触发冲孔。</summary>
    public void Animate(float stride, float alert, bool stamp)
    {
        if (!dial) return;
        float dt = Time.deltaTime;
        float t = Time.time;
        bool moving = stride > travel + .00001f;
        travel = stride;
        walking = Mathf.MoveTowards(walking, moving ? 1 : 0, dt * (moving ? 10 : 4));
        suspicion = Mathf.MoveTowards(suspicion, Mathf.Clamp01(alert), dt * 4.8f);
        if (stamp) press = PressSeconds;
        else press = Mathf.Max(0, press - dt);

        float cycle = 1 - press / PressSeconds;
        float strike = Mathf.SmoothStep(0, 1, (cycle - .13f) / .20f)
            * Mathf.SmoothStep(1, 0, (cycle - .43f) / .49f);
        float request = alert >= .5f || press > 0 ? 1 : 0;
        reach = Mathf.MoveTowards(reach, request, dt * (request > 0 ? 4.8f : 2.6f));
        float phase = Mathf.Repeat(stride / (Step * 2), 1);
        float wave = Mathf.Cos(2 * Mathf.PI * phase);
        float idle = Mathf.Sin(t * 1.82f);
        // 支撑脚相对地面静止，两端换脚时降低髋轴，保证两节 55 cm 连杆始终可达。
        float drop = walking * (.009f + .033f * wave * wave) + .005f * (1 + idle) + .012f * strike;
        bones[(int)Joint.Hip].localPosition = rest[(int)Joint.Hip] - Vector3.up * drop;
        bones[(int)Joint.Torso].localRotation = Quaternion.Euler(
            1.4f * idle + 5f * suspicion + 3f * strike, 4 * wave * walking,
            2.5f * Mathf.Sin(2 * Mathf.PI * phase) * walking);
        bones[(int)Joint.Head].localRotation = Quaternion.Euler(
            5 + 6 * suspicion + 5 * strike + .7f * idle,
            12 * Mathf.Sin(t * .77f) * (1 - reach), 3 * Mathf.Sin(t * 1.13f) - 4 * strike);

        bones[(int)Joint.Punch].localPosition = rest[(int)Joint.Punch] - Vector3.up * (.014f * strike);
        // “TICKET” 翻面至 “PUNCH”，再转回原位。失误追逐也会冲孔，不能显示通行成功。
        float flip = Mathf.SmoothStep(0, 1, cycle / .34f) + Mathf.SmoothStep(0, 1, (cycle - .67f) / .33f);
        Pitch((int)Joint.Drum, 180 * flip);
        Limb((int)Joint.RightThigh, -1, phase, wave, drop, strike);
        Limb((int)Joint.LeftThigh, 1, Mathf.Repeat(phase + .5f, 1), -wave, drop, strike);

        // 破损引线的末段贴地，摆动滞后于接头。垂直段补偿髋轴起伏。
        float sway = 3.8f * walking;
        var cable = bones[(int)Joint.Lead];
        cable.localScale = new Vector3(1, 1 - drop / 1.124f, 1);
        cable.localRotation = Quaternion.Euler(0, sway * wave, 0);
        bones[(int)Joint.Tail].localRotation = Quaternion.Euler(0,
            .8f * idle + 2 * sway * Mathf.Cos(phase * 2 * Mathf.PI - .9f), 0);

        light.SetFloat(Power, .69f + .09f * idle + .48f * suspicion + .65f * strike);
        light.SetFloat(Search, suspicion);
        dial.SetPropertyBlock(light);
        chest.SetPropertyBlock(light);
    }

    void Limb(int baseIndex, int side, float phase, float swing, float drop, float strike)
    {
        float lift = 0;
        float forward;
        if (phase < .5f) forward = Step * (.5f - 2 * phase);
        else
        {
            float progress = phase * 2 - 1;
            forward = Step * (Mathf.SmoothStep(0, 1, progress) - .5f);
            lift = .102f * Mathf.Sin(progress * Mathf.PI);
        }
        forward *= walking;
        float down = 1.14f - .096f - drop - lift * walking;
        float reachRatio = Mathf.Sqrt(down * down + forward * forward) / 1.1f;
        float half = Mathf.Acos(Mathf.Min(reachRatio, 1)) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(forward, down) * Mathf.Rad2Deg;
        Pitch(baseIndex, pitch - half);
        Pitch(baseIndex + 1, 2 * half);
        Pitch(baseIndex + 2, -pitch - half);

        // 左臂递出夹具，右臂保持配重。机械夹在冲孔瞬间咬合。
        bool workingArm = side > 0;
        float extension = workingArm ? reach : 0;
        float counter = swing * walking * (1 - .8f * extension);
        bones[baseIndex + 3].localRotation = Quaternion.Euler(
            (workingArm ? 14 : 18) - 12 * extension + 19 * counter, 0, -6 * side);
        bones[baseIndex + 4].localRotation = Quaternion.Euler(
            (workingArm ? -43 : -33) - 44 * extension + 7 * counter, 0, 3 * side);
        bones[baseIndex + 5].localPosition = rest[baseIndex + 5] -
            Vector3.up * (extension * (.098f + .018f * strike));
        float opening = (9 + extension * 4) * (1 - strike);
        bones[baseIndex + 6].localRotation = Quaternion.AngleAxis(opening, Vector3.forward);
        bones[baseIndex + 7].localRotation = Quaternion.AngleAxis(-opening, Vector3.forward);
    }

    void Pitch(int i, float value) => bones[i].localRotation = Quaternion.AngleAxis(value, Vector3.right);
}
