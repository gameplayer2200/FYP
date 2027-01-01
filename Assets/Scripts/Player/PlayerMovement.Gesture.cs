using UnityEngine;

public partial class PlayerMovement
{
    public bool IsGesturing { get; private set; }

    // 07 has 101 samples at 30 Hz, including both endpoints.
    private const float GestureFps = 30f;
    private const float GestureDuration = 100f / GestureFps;
    private const float GestureRelease = .22f;
    private float gestureStart;
    private float gestureAim;
    private float gestureReleaseStart;
    private float gestureReleaseWeight;

    private bool GestureHandsFree()
    {
        if (ShieldRaised || PlayerGear.SelectedGearKey != 0) return false;
        var hands = GetComponent<IPlayerHandUse>();
        if (hands != null && hands.HandsOccupied) return false;
        var lantern = GetComponent<PlayerCarriedLantern>();
        return !lantern || !lantern.HasLantern;
    }

    private bool GestureAvailable(bool bodyLocked)
    {
        if (bodyLocked || PlayerInputGate.Locked || UiCursorGate.Active || UiCursorGate.ScrollCaptured ||
            Cursor.lockState != CursorLockMode.Locked || !body || !body.head || !anim ||
            !controller || !controller.enabled || !animGrounded || !controller.isGrounded ||
            crouching || rolling || IsSliding || verticalVelocity > .5f ||
            superJumpPressTime >= 0f || Time.time < superJumpBoostUntil ||
            horizontalVel.sqrMagnitude > .0025f || knockbackVel.sqrMagnitude > .0025f)
            return false;

        var battery = BatterySystem.Instance;
        if (battery && (battery.IsCharging || battery.IsDead || battery.IsRecovering)) return false;
        // Yield before a same-frame interaction, inventory switch, or first movement step.
        if (Input.GetMouseButton(1) || Input.GetKeyDown(KeyCode.E) || Input.GetKey(KeyCode.Space) ||
            Input.GetAxisRaw("Vertical") != 0f || Input.GetAxisRaw("Horizontal") != 0f ||
            Input.mouseScrollDelta.y != 0f)
            return false;

        return anim.CanGesture && GestureHandsFree();
    }

    // Called after Move so a jump, slide or loss of ground wins over F.
    private void TickGesture(bool bodyLocked)
    {
        if (GamePause.Paused) return;
        if (!IsGesturing && !Input.GetKeyDown(KeyCode.F)) return;

        if (!GestureAvailable(bodyLocked) || (IsGesturing && (!anim.IsGesturing || Time.time - gestureStart >= GestureDuration)))
        {
            CancelGesture();
            return;
        }

        if (!IsGesturing)
        {
            gestureStart = Time.time;
            gestureAim = Mathf.Clamp(56.69f, pitchMin, pitchMax);
            gestureReleaseWeight = 0f;
            anim.SetGesturing(true);
            IsGesturing = anim.IsGesturing;
            return;
        }

        // Keep the full mouse response during the hold, even if camPitch hit a limit.
        float delta = Input.GetAxis("Mouse Y") * mouseSensitivity * GameSettings.Sensitivity;
        gestureAim = Mathf.Clamp(gestureAim - delta, pitchMin, pitchMax);
    }

    private float GestureWeight()
    {
        if (!IsGesturing)
            return Mathf.SmoothStep(gestureReleaseWeight, 0f, (Time.time - gestureReleaseStart) / GestureRelease);

        float frame = (Time.time - gestureStart) * GestureFps;
        float enter = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 29f, frame));
        float exit = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(69f, 99f, frame));
        return enter * exit;
    }

    // Use only for camera presentation. LookPitch and saves retain the live mouse pitch.
    private float GesturePitch(float pitch)
    {
        return Mathf.Lerp(pitch, gestureAim, GestureWeight());
    }

    private void CancelGesture()
    {
        if (!IsGesturing) return;
        gestureReleaseWeight = GestureWeight();
        gestureReleaseStart = Time.time;
        IsGesturing = false;
        if (anim) anim.SetGesturing(false);
    }
}
