using UnityEngine;

/// <summary>两分钟滚动记录，只存表站这次到访的动作。读取时既不调用交互物，也不发出游戏噪声。</summary>
public sealed partial class MetroEcho
{
    const int Hz = 12, Capacity = 120 * Hz + 1, Delay = 5 * Hz;
    struct Sample
    {
        public Vector3 position;
        public float yaw, pitch, reach;
        public bool lamp;
    }

    readonly Sample[] path = new Sample[Capacity];
    MaterialPropertyBlock tint;
    MetroEchoRig rig;
    Vector3[] offsets;
    Quaternion[] turns;
    Transform elbow;
    Light lightCone, visor;
    int cursor, samples, lastCount;
    float fraction, reach;
    bool touching;

    bool PrepareRig()
    {
        var root = Node("站务记录 · 机体", transform);
        rig = new MetroEchoRig();
        if (!rig.Build(root, station.echoTemplate))
        {
            Destroy(root.gameObject);
            rig = null;
            return false;
        }
        Body.gameObject.SetActive(false);
        // 姿态存于连续数组，采样和插值不生成临时骨架。蹲伏、转身和翻滚直接来自实际机体。
        offsets = new Vector3[Capacity * rig.Live.Length];
        turns = new Quaternion[offsets.Length];
        foreach (var joint in rig.Copy) if (joint.name == "Right_LowerArm") elbow = joint;
        lightCone = Node("残光", Body).gameObject.AddComponent<Light>();
        lightCone.type = LightType.Spot;
        lightCone.range = 4.8f;
        lightCone.spotAngle = 39;
        lightCone.color = new Color(.85f, .96f, 1);
        lightCone.intensity = 1.8f;
        lightCone.shadows = LightShadows.None;
        lightCone.cullingMask = 1 << Body.gameObject.layer;
        lightCone.enabled = false;
        visor = Node("面甲反光", Body).gameObject.AddComponent<Light>();
        visor.type = LightType.Point;
        visor.shadows = LightShadows.None;
        visor.range = 2.9f;
        visor.intensity = 1.25f;
        visor.cullingMask = lightCone.cullingMask;
        return true;
    }

    void Record(float dt)
    {
        var controller = PlayerRef.Controller;
        if (rig.Preview && controller)
        {
            Vector3 velocity = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
            rig.Preview.SetFloat("Speed", Mathf.Clamp01(velocity.magnitude * .25f), .08f, dt);
            rig.Preview.SetBool("Crouch", controller.height < 1.4f);
            rig.Preview.SetBool("Grounded", controller.isGrounded);
            rig.Preview.SetBool("Backward", Vector3.Dot(velocity, PlayerRef.Root.forward) < -.15f);
        }
        // 只观察已经发生的拾取、面板与仪器操作，不重复读取 E 键。
        bool now = MetroWorkshop.Busy || MetroField.Busy || (CarryMonitor.Active && CarryMonitor.Active.IsOpen);
        int count = Inventory.Instance ? Inventory.Instance.SlotsUsed : 0;
        if (samples > 0 && (count != lastCount || (now && !touching))) reach = .75f;
        touching = now;
        lastCount = count;
        reach = Mathf.Max(0, reach - dt);

        fraction += dt * Hz;
        while (fraction >= 1)
        {
            fraction--;
            cursor = (cursor + 1) % Capacity;
            samples = Mathf.Min(samples + 1, Capacity);
            path[cursor] = new Sample {
                position = PlayerRef.Root.position,
                yaw = PlayerRef.Root.eulerAngles.y,
                pitch = Mathf.DeltaAngle(0, PlayerRef.Camera.transform.eulerAngles.x),
                lamp = PlayerGear.FlashlightOn,
                reach = Mathf.Sin(reach * (Mathf.PI / .75f))
            };
            int start = cursor * rig.Live.Length;
            for (int i = 0; i < rig.Live.Length; i++)
            {
                offsets[start+i] = rig.Live[i].localPosition;
                turns[start+i] = rig.Live[i].localRotation;
            }
        }
    }

    int Index(int ago) => (cursor + Capacity - ago) % Capacity;

    void Replay(int index, float blend, float turn)
    {
        int next = (index + 1) % Capacity;
        var a = path[index];
        var b = path[next];
        // 换乘厅回环会瞬移。绝不在瞬移的两端之间生成一条穿墙路线。
        if ((b.position - a.position).sqrMagnitude > 2.25f) blend = 0;
        var position = Vector3.Lerp(a.position, b.position, blend);
        Vector3 delta = PlayerRef.Root.position - position;
        if (delta.sqrMagnitude < .88f || delta.sqrMagnitude > 400f)
        {
            HideBody();
            return;
        }
        float yaw = Mathf.LerpAngle(a.yaw, b.yaw, blend);
        float pitch = Mathf.Lerp(a.pitch, b.pitch, blend) * (1 - turn);
        float toPlayer = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
        // 签退后先侧身，再转过面甲盯住现在的玩家。即便已经面朝玩家也有偏离动作。
        float glance = Mathf.Sin(turn * Mathf.PI);
        float bodyYaw = Mathf.LerpAngle(yaw, toPlayer, turn) + 32 * glance;
        Body.SetPositionAndRotation(position, Quaternion.Euler(0, bodyYaw, 0));
        if (!Body.gameObject.activeSelf) Body.gameObject.SetActive(true);
        int len = rig.Copy.Length;
        for (int i = 0; i < len; i++)
        {
            rig.Copy[i].localPosition = Vector3.Lerp(offsets[index*len+i], offsets[next*len+i], blend);
            rig.Copy[i].localRotation = Quaternion.Lerp(turns[index*len+i], turns[next*len+i], blend);
        }
        if (rig.Head)
        {
            float lead = Mathf.Clamp(Mathf.DeltaAngle(bodyYaw, toPlayer), -48, 48) * Mathf.Clamp01(turn * 4);
            rig.Head.rotation = Quaternion.AngleAxis(lead, Vector3.up) *
                Quaternion.AngleAxis(Mathf.Clamp(pitch, -32, 32) + turn * 4, Body.right) * rig.Head.rotation;
        }
        float gesture = Mathf.Max(glance, Mathf.Lerp(a.reach, b.reach, blend));
        if (elbow) elbow.rotation = Quaternion.AngleAxis(-52 * gesture, Body.right) * elbow.rotation;
        visor.transform.position = (rig.Head ? rig.Head.position : position + Vector3.up * 1.5f)
            + Body.forward * .86f + Body.right * .37f;
        visor.color = Color.Lerp(new Color(.53f, .87f, 1), new Color(1, .52f, .41f), turn);
        lightCone.enabled = a.lamp && turn < .3f;
        if (lightCone.enabled)
            lightCone.transform.SetPositionAndRotation((rig.Head ? rig.Head.position : position + Vector3.up * 1.5f) +
                Body.forward * .32f, Quaternion.Euler(pitch, bodyYaw, 0));
        tint.SetColor("_EmissionColor", Color.Lerp(new Color(.13f, 1.45f, 1.67f) *
            (a.lamp ? 1.7f : 1f + gesture), new Color(2.55f, .25f, .14f), turn));
        rig.Skin.SetPropertyBlock(tint);
    }

    void HideBody()
    {
        if (Body && Body.gameObject.activeSelf) Body.gameObject.SetActive(false);
    }

    // 再次经过旧路线时，从最早仍在视野中的移动片段开始播放。每秒至多查一次。
    int FindPassage(Vector3 p)
    {
        var eye = PlayerRef.Camera.transform;
        for (int i = samples - 1; i >= 30 * Hz; i -= Hz)
        {
            Vector3 old = path[Index(i)].position;
            if ((old-p).sqrMagnitude < 16 || (old-p).sqrMagnitude > 169 || Mathf.Abs(old.y-p.y) > 2) continue;
            float stride = (old - path[Index(i-Hz)].position).sqrMagnitude;
            if (stride < .36f || stride > 25f) continue;
            Vector3 aim = old + Vector3.up * 1.25f;
            if (Vector3.Dot(eye.forward, (aim-eye.position).normalized) < .45f) continue;
            if (!Physics.Linecast(eye.position, aim, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return i;
        }
        return 0;
    }
}
