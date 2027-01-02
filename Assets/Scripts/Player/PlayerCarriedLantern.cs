using UnityEngine;

/// <summary>发条提灯。由当前玩家装备，在动画采样和相机更新后处理左手。</summary>
[DefaultExecutionOrder(250)]
public class PlayerCarriedLantern : MonoBehaviour
{
    [SerializeField] private float extendForward = 0.50f;
    [SerializeField] private float extendLeft = 0.23f;
    [SerializeField] private float extendDown = -0.02f;

    [Header("读档补挂（player.prefab 预置引用）")]
    [SerializeField] private GameObject defaultLanternPrefab = null;
    [SerializeField] private float defaultLightIntensity = 2.2f;
    [SerializeField] private float defaultLightRange = 9f;

    private const int FirstPersonLayer = 6;
    private Transform upperArm, lowerArm, hand, drive, lantern, view;
    private YFPlayerBody body;
    private Animator motor;
    private bool bindPending, useYF;
    private readonly Transform[] fingers = new Transform[12];

    // 左腕坐标系。按 0.89 倍机体和 0.78 倍提灯实测，灯的原点在提梁顶部。
    // 食指与中指从提梁中穿过，外指贴环外侧，拇指在另一侧压住提梁。
    private static readonly Vector3 GripOffset = new Vector3(.023f, -.106f, .017f);
    private static readonly Vector3 ThumbAxis = new Vector3(.92f, .38f, .06f).normalized;
    private static readonly string[] DigitNames = { "thumb", "index", "middle", "outer" };
    private static readonly float[] GripAngles = {
        -23f, -4f, -3f, 34.22f, 46.79f, 25.28f, 32.71f, 52.75f, 16.53f, 22.81f, 31.63f, -5.57f
    };

    public static void Equip(GameObject player, GameObject lanternPrefab, float lightIntensity, float lightRange)
    {
        if (!player || !lanternPrefab) return;
        var carrier = player.GetComponent<PlayerCarriedLantern>();
        if (!carrier) carrier = player.AddComponent<PlayerCarriedLantern>();
        carrier.Setup(lanternPrefab, lightIntensity, lightRange);
    }

    public void EquipFromDefaults()
    {
        if (!lantern && defaultLanternPrefab)
            Setup(defaultLanternPrefab, defaultLightIntensity, defaultLightRange);
    }

    public bool HasLantern => lantern != null;
    public GameObject DefaultLanternPrefab => defaultLanternPrefab;

    public void Unequip()
    {
        if (lantern) Destroy(lantern.gameObject);
        lantern = view = upperArm = lowerArm = hand = drive = null;
        motor = null;
        body = null;
        bindPending = useYF = false;
        System.Array.Clear(fingers, 0, fingers.Length);
    }

    private void OnEnable() { PlayerGear.OnLanternReleased += Unequip; }
    private void OnDisable() { PlayerGear.OnLanternReleased -= Unequip; }

    private void Setup(GameObject prefab, float intensity, float range)
    {
        if (lantern) return;
        var go = Instantiate(prefab, transform);
        go.name = "CarriedLantern";
        lantern = go.transform;
        lantern.localPosition = Vector3.zero;
        lantern.localRotation = Quaternion.identity;
        lantern.localScale = Vector3.one * .78f;
        foreach (var lightSource in go.GetComponentsInChildren<Light>(true))
        {
            lightSource.enabled = true;
            lightSource.intensity = intensity;
            lightSource.range = range;
            lightSource.cullingMask = ~0;
        }
        // 读档可能先于 PlayerMovement.Awake。等本帧所有玩家组件就绪再选骨架。
        bindPending = true;
    }

    private void Bind()
    {
        bindPending = false;
        body = GetComponentInChildren<YFPlayerBody>(true);
        useYF = body != null;
        view = PlayerRef.Camera ? PlayerRef.Camera.transform : transform;
        int layer = FirstPersonLayer;
        if (useYF)
        {
            // 有新机体时绝不回搜旧骨架。缺骨或层级不匹配直接沿用镜头兜底。
            if (BindYF())
            {
                motor = body.Motor;
                // 握点距离镜头约 0.23–0.30 m，叠加相机 0.30 m 近裁剪会切掉提梁。
                // 灯和手共用主相机的深度，灯光仍可照到所有原有图层。
                layer = body.shell.gameObject.layer;
            }
            else hand = null;
        }
        else
        {
            var dummy = transform.Find("Mannequin");
            if (!dummy || !dummy.TryGetComponent(out SkinnedMeshRenderer old) || old.enabled)
            {
                foreach (var joint in GetComponentsInChildren<Transform>(true))
                {
                    if (joint.name == "upperarm_l") upperArm = joint;
                    else if (joint.name == "lowerarm_l") lowerArm = joint;
                    else if (joint.name == "hand_l") hand = joint;
                }
                if (hand) lantern.SetParent(hand, false);
            }
        }
        foreach (var t in lantern.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    private bool BindYF()
    {
        if (!body.shell) return false;
        foreach (var bone in body.shell.bones)
        {
            if (!bone || !bone.IsChildOf(body.transform)) continue;
            if (bone.name == "upper.L") upperArm = bone;
            else if (bone.name == "fore.L") lowerArm = bone;
            else if (bone.name == "hand.L") hand = bone;
            else if (bone.name == "drive.L") drive = bone;
        }
        if (!upperArm || !lowerArm || !hand || !drive || lowerArm.parent != upperArm ||
            hand.parent != lowerArm || drive.parent != upperArm.parent) return false;
        for (int i = 0; i < DigitNames.Length; ++i)
        {
            var parent = hand;
            for (int k = 0; k < 3; ++k)
            {
                parent = parent.Find(DigitNames[i] + ".0" + (k + 1) + ".L");
                if (!parent) return false;
                fingers[3 * i + k] = parent;
            }
        }
        return true;
    }

    private void LateUpdate()
    {
        if (!lantern) return;
        if (bindPending) Bind();
        if (!view) view = PlayerRef.Camera ? PlayerRef.Camera.transform : transform;
        Vector3 target = view.position + view.forward * extendForward
            - view.right * extendLeft - view.up * extendDown;
        Quaternion upright = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
        if (upperArm && lowerArm && hand)
        {
            if (useYF)
            {
                if (TryCarry(target, upright)) return;
            }
            else
            {
                SolveLegacy(target, view.position - view.right * .85f - view.forward * .35f - view.up * .55f);
                target = hand.position - view.up * .02f + view.forward * .02f;
            }
        }
        lantern.SetPositionAndRotation(target, upright);
    }

    // 只覆盖移动、待机、跳跃的左臂。其他演出（开门、滑铲、受击、复苏等）保留原动画。
    private static readonly int[] CarryStates = {
        Animator.StringToHash("Idle"), Animator.StringToHash("Walk"), Animator.StringToHash("Run"),
        Animator.StringToHash("Backward"), Animator.StringToHash("CrouchIdle"), Animator.StringToHash("CrouchWalk"),
        Animator.StringToHash("JumpStart"), Animator.StringToHash("JumpLoop"), Animator.StringToHash("JumpLand"),
        Animator.StringToHash("TorchIdle")
    };

    private static bool SupportsGrip(AnimatorStateInfo state) =>
        System.Array.IndexOf(CarryStates, state.shortNameHash) >= 0;

    private float GripWeight()
    {
        if (!body || !body.isActiveAndEnabled || !drive || body.EyeObstructed || !motor ||
            !motor.isActiveAndEnabled || !motor.runtimeAnimatorController || !motor.isInitialized ||
            motor.layerCount == 0) return 0f;
        bool from = SupportsGrip(motor.GetCurrentAnimatorStateInfo(0));
        if (!motor.IsInTransition(0)) return from ? 1f : 0f;
        bool to = SupportsGrip(motor.GetNextAnimatorStateInfo(0));
        if (from == to) return from ? 1f : 0f;
        float t = Mathf.SmoothStep(0f, 1f, motor.GetAnimatorTransitionInfo(0).normalizedTime);
        return to ? t : 1f - t;
    }

    private bool TryCarry(Vector3 fallback, Quaternion upright)
    {
        // 仰视时竖直悬挂的灯会越过眼位。超出腕部可用角度前平滑过渡到原镜头挂点。
        float weight = GripWeight() * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.05f, .35f, view.forward.y));
        if (weight <= 0f) return false;
        // 掌心向下，四指弯过提梁。保持灯竖直，瞄准俯仰只改变手臂的目标点。
        Quaternion palm = upright * Quaternion.LookRotation(Vector3.right, Vector3.back);
        Vector3 offset = palm * GripOffset;
        float lift = Mathf.Lerp(.23f, .11f, Mathf.Clamp01(-view.forward.y / .57f));
        Vector3 aim = fallback + view.right * .077f + view.up * lift - offset;
        Vector3 reach = aim - upperArm.position;
        Vector3 pole = upright * new Vector3(-1f, -.65f, 0f);
        if (reach.sqrMagnitude < .0001f || Vector3.Cross(reach, pole).sqrMagnitude < .0001f) return false;

        // YF 的肘只绕本地 X 轴转。按实际关节偏心和统一缩放求弯角，够不到时限制在行程内。
        Vector3 u = lowerArm.localPosition, v = hand.localPosition;
        float b = u.y * v.y + u.z * v.z, c = u.y * v.z - u.z * v.y;
        float radius = Mathf.Sqrt(b * b + c * c);
        if (radius < .0001f) return false;
        float distance2 = upperArm.parent.InverseTransformVector(reach).sqrMagnitude;
        float cosine = (distance2 - u.sqrMagnitude - v.sqrMagnitude - 2f * u.x * v.x) / (2f * radius);
        float flex = Mathf.Clamp((Mathf.Acos(Mathf.Clamp(cosine, -1f, 1f)) + Mathf.Atan2(c, b))
                                 * Mathf.Rad2Deg, 0f, 110f);
        Quaternion elbow = Quaternion.AngleAxis(-flex, Vector3.right);
        Quaternion shoulder = Quaternion.LookRotation(reach, pole)
            * Quaternion.Inverse(Quaternion.LookRotation(u + elbow * v, u));
        upperArm.rotation = Quaternion.Slerp(upperArm.rotation, shoulder, weight);
        lowerArm.localRotation = Quaternion.Slerp(lowerArm.localRotation, elbow, weight);
        Vector3 d = upperArm.localRotation * u;
        float tilt = Mathf.Atan2(u.y * d.z - u.z * d.y, u.y * d.y + u.z * d.z) * Mathf.Rad2Deg;
        drive.localRotation = Quaternion.AngleAxis(tilt, Vector3.right);
        hand.rotation = Quaternion.Slerp(hand.rotation, palm, weight);
        for (int i = 0; i < fingers.Length; ++i)
        {
            Quaternion curl = Quaternion.AngleAxis(GripAngles[i], i < 3 ? ThumbAxis : Vector3.forward);
            fingers[i].localRotation = Quaternion.Slerp(fingers[i].localRotation, curl, weight);
        }
        // 整臂接管时用真实腕点。交还动画时只混合一次，避免灯跟随尚未抬起的手向脚下折返。
        Vector3 grip = weight >= 1f ? hand.position + offset :
            upperArm.position + shoulder * ((u + elbow * v) * upperArm.lossyScale.x) + offset;
        lantern.SetPositionAndRotation(Vector3.Lerp(fallback, grip, weight), upright);
        return true;
    }

    // 未安装 YF 的旧角色仍用原始的两段 IK。
    private void SolveLegacy(Vector3 target, Vector3 pole)
    {
        Vector3 shoulder = upperArm.position, elbow = lowerArm.position, wrist = hand.position;
        float l1 = Vector3.Distance(shoulder, elbow), l2 = Vector3.Distance(elbow, wrist);
        if (l1 < .01f || l2 < .01f) return;
        Vector3 delta = target - shoulder;
        float distance = Mathf.Clamp(delta.magnitude, .08f, l1 + l2 - .01f);
        Vector3 dir = delta.sqrMagnitude > 1e-6f ? delta.normalized : view.forward;
        Vector3 bend = Vector3.ProjectOnPlane(pole - shoulder, dir);
        if (bend.sqrMagnitude < 1e-5f) bend = -view.right;
        float cosine = Mathf.Clamp((l1 * l1 + distance * distance - l2 * l2) / (2f * l1 * distance), -1f, 1f);
        Vector3 elbowTarget = shoulder + dir * (l1 * cosine) +
            bend.normalized * (l1 * Mathf.Sqrt(Mathf.Max(0f, 1f - cosine * cosine)));
        upperArm.rotation = Quaternion.FromToRotation(elbow - shoulder, elbowTarget - shoulder) * upperArm.rotation;
        elbow = lowerArm.position;
        lowerArm.rotation = Quaternion.FromToRotation(hand.position - elbow, shoulder + dir * distance - elbow) * lowerArm.rotation;
    }
}
