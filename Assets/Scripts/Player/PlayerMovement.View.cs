using UnityEngine;

public partial class PlayerMovement : IPlayerFovPulse
{
    private readonly RaycastHit[] eyeHits = new RaycastHit[12];

    // Gameplay seconds, independent of frame rate. No offsets survive cancellation.
    private float SlideOnsetWeight()
    {
        const float peak = .09f, end = .54f;
        float t = SlideElapsed;
        if (!IsSliding || t <= 0f || t >= end || !anim || !anim.IsSliding ||
            rolling || IsGesturing || ShieldRaised || anim.Tumbling ||
            GamePause.Paused || PlayerInputGate.Locked || UiCursorGate.Active ||
            UiCursorGate.ScrollCaptured || GameSettings.FovScale < 1f ||
            !controller || !controller.enabled || !isActiveAndEnabled) return 0f;
        var power = BatterySystem.Instance;
        if (power && (power.IsDead || power.IsRecovering || power.IsCharging)) return 0f;
        float u = t < peak ? t / peak : (end - t) / (end - peak);
        return Mathf.SmoothStep(0f, 1f, u);
    }

    float IPlayerFovPulse.WidenDegrees => 3.8f * SlideOnsetWeight();

    // Animate in world space, then read the current pose before the pod and
    // CameraShake adjust the camera. Keep the underlying saved mouse pitch intact.
    private void LateUpdate()
    {
        if (GamePause.Paused || !camTransform || !controller || !controller.enabled) return;
        camTransform.localRotation = Quaternion.Euler(GesturePitch(camPitch), 0f, 0f);
        if (!headBone || (headBone.position - transform.position).sqrMagnitude > 2.2f * 2.2f)
        {
            camTransform.localPosition = baseCamLocalPos;
            return;
        }
        var offset = Vector3.up * .16f + transform.forward * firstPersonForwardOffset;
        if (!body)
        {
            camTransform.position = headBone.position + offset;
            return;
        }

        Vector3 pose = transform.InverseTransformPoint(headBone.position + offset * YFPlayerBody.PlayerScale);
        var battery = BatterySystem.Instance;
        bool down = battery && (battery.IsDead || battery.IsRecovering);
        bool hide = rolling || down || (anim && anim.Tumbling);
        float ceiling = controller.center.y + controller.height * .5f - .10f;
        if (pose.y > ceiling) hide = true;
        pose.y = Mathf.Clamp(pose.y, .16f, ceiling);
        if (hide)
        {
            var flat = Vector2.ClampMagnitude(new Vector2(pose.x, pose.z), .20f);
            pose.x = flat.x;
            pose.z = flat.y;
        }
        else if (IsSliding)
        {
            float u = PlayerSlideTrack.NormalizedTime(SlideElapsed);
            float blend = Mathf.Clamp01(Mathf.Min(u, 1f-u) * 12f);
            pose.z = Mathf.Lerp(pose.z, Mathf.Clamp(pose.z, .08f, .36f), blend);
        }

        // Running, leaning and sliding can push the head past the capsule.
        // Sweep from its axis to preserve hand framing whenever there is room.
        Vector3 axis = transform.TransformPoint(0f, pose.y, 0f);
        Vector3 ray = transform.TransformPoint(pose) - axis;
        float distance = ray.magnitude;
        if (distance > .14f)
        {
            Vector3 direction = ray / distance;
            int count = Physics.SphereCastNonAlloc(axis, .09f, direction, eyeHits, distance,
                                                    Physics.AllLayers, QueryTriggerInteraction.Ignore);
            float allowed = distance;
            for (int i = 0; i < count; ++i)
                if (SlideObstacle(eyeHits[i].collider))
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, eyeHits[i].distance - .008f));
            if (allowed < distance - .055f) hide = true;
            ray = direction * allowed;
        }
        body.EyeObstructed = hide;
        camTransform.position = axis + ray;
    }
}
