using UnityEngine;

/// <summary>
/// 仅挂在实验室的重启舱。起身动画为平地设计，头骨会先越过靠背再穿出舱盖。
/// 保留原动画、输入和电量时序，限制舱内起身期间的眼位。鼠标照常控制朝向。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(HibernationPodDoor))]
public sealed class SpecimenLabPodView : MonoBehaviour
{
    [SerializeField] private Transform restartAnchor;
    [SerializeField, Min(.1f)] private float recoverySeconds = 1.5f;

    private float restartTime = float.NegativeInfinity;
    private SkinnedMeshRenderer shell;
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

    private void LateUpdate()
    {
        Transform actor = PlayerRef.Root;
        if (!InCradle(actor))
        {
            if (activeRig != null) ReleaseRig();
            return;
        }

        // 隐藏网格时 Animator 默认可略过骨骼更新，旧头骨会把相机留在倒地处。
        // 在舱内继续采样，离舱即恢复玩家原本的剔除策略。
        if (activeRig == null || !activeRig.transform.IsChildOf(actor))
        {
            ReleaseRig();
            activeRig = actor.GetComponentInChildren<Animator>();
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

    // 机体的头和躯干共用一个蒙皮。只在玩家相机绘制舱内视图时略过该网格。
    // 道具、镜头外的机体、其他世界的渲染层均不改动。
    private void BeforeCamera(Camera cam)
    {
        if (cam != PlayerRef.Camera) return;
        RestoreShell();
        var actor = PlayerRef.Root;
        if (!InCradle(actor)) return;
        if (shell == null || !shell.transform.IsChildOf(actor))
        {
            shell = null;
            foreach (var candidate in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                foreach (var bone in candidate.bones)
                {
                    if (bone == null || bone.name != "Head") continue;
                    shell = candidate;
                    break;
                }
                if (shell != null) break;
            }
        }
        if (shell == null || shell.forceRenderingOff) return;
        hiddenFor = cam;
        shell.forceRenderingOff = true;
    }

    private void AfterCamera(Camera cam)
    {
        if (cam == hiddenFor) RestoreShell();
    }

    private void RestoreShell()
    {
        if (!ReferenceEquals(hiddenFor, null) && shell != null) shell.forceRenderingOff = false;
        hiddenFor = null;
    }
}
