using UnityEngine;

/// <summary>
/// 仅挂在实验室的重启舱。起身动画为平地设计，头骨会先越过靠背再穿出舱盖。
/// 保留原动画、输入和电量时序，限制舱内起身期间的眼位。鼠标照常控制朝向。
/// </summary>
[DisallowMultipleComponent, DefaultExecutionOrder(20)]
[RequireComponent(typeof(HibernationPodDoor))]
public sealed class SpecimenLabPodView : MonoBehaviour
{
    [SerializeField] private Transform restartAnchor;
    [SerializeField, Min(.1f)] private float recoverySeconds = 1.5f;

    private float restartTime = float.NegativeInfinity;
    private YFPlayerBody body;
    private SkinnedMeshRenderer legacyShell;
    private Renderer hiddenShell;
    private Camera hiddenFor;
    private Animator activeRig;
    private AnimatorCullingMode previousCulling;

    private void OnEnable()
    {
        RestartHooks.OnRestartTeleport += HandleRestart;
        Camera.onPreCull += BeforeCamera;
        Camera.onPostRender += AfterCamera;
    }

    private void OnDisable()
    {
        RestartHooks.OnRestartTeleport -= HandleRestart;
        Camera.onPreCull -= BeforeCamera;
        Camera.onPostRender -= AfterCamera;
        RestoreShell();
        ReleaseRig();
        body = null;
        legacyShell = null;
        restartTime = float.NegativeInfinity;
    }

    private void HandleRestart(Transform anchor)
    {
        if (anchor != null && anchor == restartAnchor) restartTime = Time.time;
    }

    private bool InCradle(Transform actor)
    {
        if (actor == null || restartAnchor == null) return false;
        Vector3 d = actor.position - restartAnchor.position;
        return Mathf.Abs(d.y) < .82f && d.x * d.x + d.z * d.z < .56f * .56f;
    }

    private void ReleaseRig()
    {
        if (activeRig != null) activeRig.cullingMode = previousCulling;
        activeRig = null;
    }

    private YFPlayerBody FindBody(Transform actor)
    {
        if (body == null || !body.transform.IsChildOf(actor))
            body = actor.GetComponentInChildren<YFPlayerBody>(true);
        return body;
    }

    private void LateUpdate()
    {
        // 若相机在剔除后停用而漏掉回调，只撤销本组件尚未恢复的隐藏。
        if (!ReferenceEquals(hiddenFor, null)) RestoreShell();
        Transform actor = PlayerRef.Root;
        if (!InCradle(actor))
        {
            if (activeRig != null) ReleaseRig();
            return;
        }

        // 根动画器可能仍在驱动地铁替身的旧骨架，优先保持当前机体的头骨更新。
        var current = FindBody(actor);
        var motor = current != null ? current.Motor : actor.GetComponentInChildren<Animator>();
        if (activeRig != motor)
        {
            ReleaseRig();
            activeRig = motor;
            if (activeRig != null)
            {
                previousCulling = activeRig.cullingMode;
                activeRig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }

        // 只在本舱实际收到回舱事件、且电量系统仍处于起身阶段时接管位置。
        float elapsed = Time.time - restartTime;
        if (elapsed > recoverySeconds || BatterySystem.Instance == null || !BatterySystem.Instance.IsRecovering) return;
        Camera eye = PlayerRef.Camera;
        if (eye == null) return;
        Vector3 pose = actor.InverseTransformPoint(eye.transform.position);
        Vector3 local = RecoveryEye(pose, elapsed / recoverySeconds);
        eye.transform.position = actor.TransformPoint(local);
    }

    // 在最后四分之一段交还头骨控制，避免低帧率时混合到倒地姿势。
    private static Vector3 RecoveryEye(Vector3 pose, float t)
    {
        float height = Mathf.SmoothStep(1.29f, 1.69f, Mathf.InverseLerp(.04f, .91f, t));
        Vector2 flat = Vector2.ClampMagnitude(new Vector2(pose.x, pose.z), .296f);
        Vector3 tracked = new Vector3(flat.x, Mathf.Clamp(pose.y, 1.52f, 1.79f), flat.y);
        float follow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.74f, .995f, t));
        return Vector3.Lerp(new Vector3(0f, height, .26f), tracked, follow);
    }

    private SkinnedMeshRenderer FindLegacyShell(Transform actor)
    {
        if (legacyShell != null && legacyShell.transform.IsChildOf(actor)) return legacyShell;
        foreach (var candidate in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            foreach (var bone in candidate.bones)
            {
                if (bone == null || bone.name != "Head") continue;
                legacyShell = candidate;
                return legacyShell;
            }
        }
        return null;
    }

    // 只记录本次实际隐藏的渲染器，保留各自原有的隐藏状态和 enabled 设置。
    private static Renderer HideForView(Renderer part, Transform actor)
    {
        if (part == null || part.forceRenderingOff || !part.transform.IsChildOf(actor)) return null;
        part.forceRenderingOff = true;
        return part;
    }

    private void BeforeCamera(Camera cam)
    {
        if (cam != PlayerRef.Camera) return;
        RestoreShell();
        var actor = PlayerRef.Root;
        if (!InCradle(actor)) return;

        var current = FindBody(actor);
        if (current && actor.TryGetComponent(out PlayerMovement mover) && mover.IsGesturing) return;
        hiddenFor = cam;
        hiddenShell = HideForView(current != null ? current.shell : FindLegacyShell(actor), actor);
    }

    private void AfterCamera(Camera cam)
    {
        if (cam == hiddenFor) RestoreShell();
    }

    private void RestoreShell()
    {
        if (hiddenShell != null) hiddenShell.forceRenderingOff = false;
        hiddenShell = null;
        hiddenFor = null;
    }
}
