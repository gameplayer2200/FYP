using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>替身。重放玩家外壳的骨架，窗口和票根均不持有玩家或库存组件。</summary>
public sealed partial class MetroIncidents
{
    public GameObject echoTemplate;
    public int DoublePhase { get; private set; }
    public Transform DoubleClue { get; private set; }
    static readonly Vector3 WindowFloor = new Vector3(-18.43f,99.03f,125.77f);
    static readonly Vector3 WindowSlip = new Vector3(-19.42f,100.91f,125.87f);
    Transform echoBody, echoHead;
    Transform[] liveRig, echoRig;
    Animator previewPose;
    SkinnedMeshRenderer echoSkin;
    MaterialPropertyBlock echoGlow;
    float watched, unseen, sampleAfter, clueTime;
    int cursor;
    const int DelaySteps = 16;
    struct MirrorFrame
    {
        public Vector3[] positions;
        public Quaternion[] rotations;
        public float yaw, pitch, offset;
    }
    MirrorFrame[] history;

    bool DoubleEligible()
    {
        if (!PlayerRef.IsReady || !PlayerRef.Camera) return false;
        Vector3 p = PlayerRef.Root.position;
        return p.x > -26 && p.x < -19.41f && p.z > 121.2f && p.z < 130.8f &&
               p.y > 98.7f && p.y < 101.2f && WindowAttention() > .34f;
    }

    float WindowAttention()
    {
        var view = PlayerRef.Camera.transform;
        return Vector3.Dot(view.forward,(WindowFloor + Vector3.up*1.65f - view.position).normalized);
    }

    void CopyVisualRig(Transform source,Transform parent,Dictionary<Transform,Transform> map)
    {
        var copy = PassageNode(source.name,parent);
        copy.localPosition = source.localPosition;
        copy.localRotation = source.localRotation;
        copy.localScale = source.localScale;
        map.Add(source,copy);
        if (source.name == "Head") echoHead = copy;
        foreach (Transform child in source) CopyVisualRig(child,copy,map);
    }

    // 不 Instantiate 玩家。只复制 noname 的可见骨架与蒙皮，跳过相机、脚本、碰撞和音源。
    bool MakeDouble()
    {
        var shell = PlayerRef.Root.Find("noname_body_rig");
        Dictionary<Transform,Transform> poseRig = null;
        // 从 Metro 单独启动时开发玩家仍用旧模型。取正式预制件的外壳和动画，
        // 在不可见的纯骨架上求姿势，不能把开发模型或玩家逻辑复制到窗口里。
        if (!shell && echoTemplate)
        {
            shell = echoTemplate.transform.Find("noname_body_rig");
            if (!shell || !echoTemplate.TryGetComponent(out Animator template)) return false;
            var skeleton = PassageNode("窗口动作",passageRoot);
            poseRig = new Dictionary<Transform,Transform>();
            CopyVisualRig(shell,skeleton,poseRig);
            previewPose = skeleton.gameObject.AddComponent<Animator>();
            previewPose.avatar = template.avatar;
            previewPose.runtimeAnimatorController = template.runtimeAnimatorController;
            previewPose.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            previewPose.fireEvents = false;
            previewPose.SetBool("Grounded",true);
            previewPose.Update(0);
        }
        if (!shell) return false;
        var source = shell.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (!source || !source.sharedMesh) return false;
        var map = new Dictionary<Transform,Transform>();
        echoBody = PassageNode("noname · 延迟",passageRoot);
        echoBody.SetPositionAndRotation(WindowFloor,Quaternion.Euler(0,-90,0));
        CopyVisualRig(shell,echoBody,map);
        var bones = source.bones;
        for (int i = 0; i < bones.Length; i++)
        {
            if (!bones[i] || !map.TryGetValue(bones[i],out var copy)) return false;
            bones[i] = copy;
        }
        var skin = map[source.transform].gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = source.sharedMesh;
        skin.sharedMaterials = source.sharedMaterials;
        skin.bones = bones;
        if (source.rootBone && map.TryGetValue(source.rootBone,out var root)) skin.rootBone = root;
        skin.localBounds = source.localBounds;
        skin.updateWhenOffscreen = true;
        skin.shadowCastingMode = ShadowCastingMode.Off;
        skin.receiveShadows = false;
        echoSkin = skin;
        echoGlow = new MaterialPropertyBlock();
        liveRig = new Transform[map.Count];
        echoRig = new Transform[map.Count];
        int j = 0;
        foreach (var pair in map)
        {
            liveRig[j] = poseRig == null ? pair.Key : poseRig[pair.Key];
            echoRig[j++] = pair.Value;
        }
        history = new MirrorFrame[DelaySteps+1];
        for (int i = 0; i < history.Length; i++)
        {
            history[i].positions = new Vector3[map.Count];
            history[i].rotations = new Quaternion[map.Count];
        }
        return true;
    }

    void BeginDouble()
    {
        passageRoot = PassageNode("站务窗 · 重影",hall.transform);
        if (!PlayerRef.IsReady || !PlayerRef.Camera || !MakeDouble()) { Finish(); return; }
        DoublePhase = 1;
        watched = unseen = sampleAfter = clueTime = 0;
        cursor = 0;
        RecordFrame();
        PlayFrame(0);
        OneShot("Duplicate");
        HintToast.Show("窗内检测到同编号机体。",3);
    }

    void RecordFrame()
    {
        ref MirrorFrame f = ref history[cursor];
        for (int i = 0; i < liveRig.Length; i++)
        {
            f.positions[i] = liveRig[i].localPosition;
            f.rotations[i] = liveRig[i].localRotation;
        }
        var euler = PlayerRef.Camera.transform.eulerAngles;
        f.pitch = Mathf.Clamp(Mathf.DeltaAngle(0,euler.x),-32,32);
        f.yaw = Mathf.Clamp(Mathf.DeltaAngle(90,euler.y),-46,46);
        f.offset = Mathf.Clamp((PlayerRef.Root.position.z-126.32f)*.41f,-.43f,.35f);
    }

    void PlayFrame(int index)
    {
        MirrorFrame f = history[index];
        for (int i = 0; i < echoRig.Length; i++)
        {
            echoRig[i].localPosition = f.positions[i];
            echoRig[i].localRotation = f.rotations[i];
        }
        float t = Mathf.Max(0,watched-4);
        float stride = Mathf.SmoothStep(0,1,Mathf.PingPong(t*.56f,1));
        float offset = Mathf.Lerp(f.offset,1.29f * stride,Mathf.Clamp01(t*2));
        float turn = Mathf.Lerp(-f.yaw,15*Mathf.Sin(t*3),Mathf.Clamp01(t));
        echoBody.SetPositionAndRotation(WindowFloor+Vector3.forward*offset+
            Vector3.up*(.035f*Mathf.Abs(Mathf.Sin(t*5))),Quaternion.Euler(0,-90+turn,0));
        if (echoHead)
        {
            float shake = PlayerGear.FlashlightOn && t>0 ? 34*Mathf.Sin(t*13) : 0;
            echoHead.rotation = Quaternion.AngleAxis(shake,Vector3.up) *
                Quaternion.AngleAxis(f.pitch,echoBody.right) * echoHead.rotation;
        }
    }

    void TickDouble(float dt)
    {
        if (!PlayerRef.IsReady || !PlayerRef.Camera || !echoBody || !liveRig[0]) { Finish(); return; }
        if (DoublePhase == 4)
        {
            clueTime += dt;
            DoubleClue.position = WindowSlip + Vector3.up*(.028f*Mathf.Sin(clueTime*3));
            return;
        }
        bool looking = WindowAttention()>.54f && Vector3.Distance(PlayerRef.Root.position,WindowFloor)<8;
        unseen = looking ? 0 : unseen + dt;
        if (looking) watched += dt;
        if (DoublePhase == 1 && watched >= 1.7f)
        {
            DoublePhase = 2;
            // 只改变替身面甲和机壳的自发光纹路，避免共用材质把玩家一起染色。
            echoGlow.SetColor("_EmissionColor",new Color(.21f,2.3f,2.52f));
            echoSkin.SetPropertyBlock(echoGlow);
        }
        if (DoublePhase == 2 && watched >= 4f)
        {
            DoublePhase = 3;
            echoGlow.SetColor("_EmissionColor",new Color(3.7f,.42f,.21f));
            echoSkin.SetPropertyBlock(echoGlow);
            OneShot("Knock");
            HintToast.Show("停下。它还在动。试着转过身。",4);
        }
        if ((DoublePhase == 3 && (unseen > .65f || watched > 11)) ||
            (watched > .5f && unseen > 3))
        {
            RevealDoubleClue();
            return;
        }
        if (previewPose && PlayerRef.Controller)
        {
            float speed = Vector3.ProjectOnPlane(PlayerRef.Controller.velocity,Vector3.up).magnitude;
            previewPose.SetFloat("Speed",Mathf.Clamp01(speed*.23f),.08f,dt);
        }
        // 固定约 0.53 秒的回放延迟，不随渲染帧率变长，也不在每帧分配新数组。
        sampleAfter -= dt;
        while (sampleAfter <= 0)
        {
            sampleAfter += 1f/30;
            cursor = (cursor+1)%history.Length;
            RecordFrame();
        }
        PlayFrame(DoublePhase == 1 ? cursor : (cursor+1)%history.Length);
    }

    void RevealDoubleClue()
    {
        echoBody.gameObject.SetActive(false);
        var filter = hall.ticket.GetComponent<MeshFilter>();
        if (!filter || !filter.sharedMesh) { Finish(); return; }
        DoublePhase = 4;
        DoubleClue = Model("反写的票根",filter.sharedMesh,passageRoot,passageRoot.InverseTransformPoint(WindowSlip));
        DoubleClue.rotation = Quaternion.Euler(0,90,0)*Quaternion.Euler(-90,0,0);
        DoubleClue.localScale = new Vector3(-1.28f,1.28f,1.28f);
        DoubleClue.GetComponent<MeshRenderer>().sharedMaterial = hall.ticket.GetComponent<MeshRenderer>().sharedMaterial;
        DoubleClue.gameObject.AddComponent<MetroTraceMarker>().Bind("检查反写的票根",ReadDoubleClue);
        OneShot("Latch");
        HintToast.Show("站务窗外多了一张票。",4);
    }

    void ReadDoubleClue()
    {
        if (Current != Kind.Double || DoublePhase != 4) return;
        Finish();
        OneShot("Chime");
        HintToast.Show("票根内侧印着你的机体编号。失主栏写着「本人已领回」。",5);
    }

    void ClearDouble()
    {
        DoublePhase = 0;
        DoubleClue = echoBody = echoHead = null;
        liveRig = echoRig = null;
        echoSkin = null;
        echoGlow = null;
        previewPose = null;
        history = null;
    }
}
