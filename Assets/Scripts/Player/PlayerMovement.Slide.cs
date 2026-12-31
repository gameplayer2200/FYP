using UnityEngine;

public partial class PlayerMovement
{
    public bool IsSliding { get; private set; }
    public float SlideElapsed { get; private set; }

    private AudioSource slideFoley;

    private void Start()
    {
        if (!body || PlayerRef.Root != transform) return;
        var clip = Resources.Load<AudioClip>("Player/Slide");
        if (!clip) return;
        slideFoley = body.gameObject.AddComponent<AudioSource>();
        slideFoley.playOnAwake = false;
        slideFoley.volume = .68f;
        slideFoley.spatialBlend = 0f;
        slideFoley.clip = clip;
    }

    private readonly Collider[] slideCeiling = new Collider[16];
    private readonly RaycastHit[] slideAhead = new RaycastHit[16];

    // 与现有 PlayerAnimator 的 Walk → Run 速度门槛保持一致。
    private const float SlideRunThreshold = .6f;

    private static bool SprintHeld()
    {
        if (GamePause.Paused) return false;
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
    }

    // 主 Update 在暂停检查后调用，覆盖输入锁和常规分支的两处 Move。
    private bool MovementControllerReady()
    {
        if (controller == null || !controller.enabled || !gameObject.activeInHierarchy)
        {
            CancelSlide();
            return false;
        }

        // 若滑到低于蹲姿的屋檐下中断，先保持安全高度。刚能恢复蹲姿就补回，
        // 不必等到能完全站直，也不依赖再次按下 Ctrl。
        if (crouching && !IsSliding && controller.height < crouchHeight)
        {
            float h = Mathf.Clamp(crouchHeight, 2f * controller.radius, standHeight);
            if (SlideHasHeadroom(h)) SetSlideHeight(h);
        }
        return true;
    }

    // 在蹲伏、跳跃、翻滚判定之前调用。暂停由 Update 冻结，其他硬锁立即中止。
    private void StartSlideIfRequested(bool bodyLocked)
    {
        if (GamePause.Paused) return;

        var battery = BatterySystem.Instance;
        if (bodyLocked || PlayerInputGate.Locked || UiCursorGate.Active || UiCursorGate.ScrollCaptured || ShieldRaised ||
            controller == null || !controller.enabled || rolling || !anim || (IsSliding && !anim.IsSliding) ||
            (battery != null && (battery.IsCharging || !battery.SprintEnabled)))
        {
            CancelSlide();
            return;
        }

        if (IsSliding || !Input.GetKeyDown(KeyCode.C) || !SprintHeld() || !Input.GetKey(KeyCode.W))
            return;
        if (!controller.isGrounded || verticalVelocity > .5f || crouching ||
            Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.Space) ||
            superJumpPressTime >= 0f || Time.time < superJumpBoostUntil)
            return;

        float v = Input.GetAxisRaw("Vertical");
        if (v <= 0f || Mathf.Abs(Input.GetAxisRaw("Horizontal")) >= v) return;

        // 有疾跑意图且实际跑起来才可滑铲。负重降速、顶墙空跑都不能触发。
        Vector3 forward = transform.forward;
        float threshold = Mathf.Max(walkSpeed, runSpeed * SlideRunThreshold);
        if (runSpeed * CarryLoad.SpeedFactor <= threshold ||
            Vector3.Dot(horizontalVel, forward) <= threshold ||
            Vector3.Dot(controller.velocity, forward) <= threshold || SlidePathBlocked(forward, 0f))
            return;

        anim.SetSliding(true);
        if (!anim.IsSliding) return;
        CancelGesture();
        lastShiftTapTime = -10f;
        IsSliding = true;
        SlideElapsed = 0f;
        if (slideFoley) slideFoley.Play();
    }

    // 只计算本帧速度。碰撞、重力、击退和传送检测仍走主 Update 的单次 Move。
    private bool TrySlideMotion(bool bodyLocked)
    {
        if (!IsSliding) return false;
        float exitSpeed = 0f;
        if (!GamePause.Paused && Input.GetAxisRaw("Vertical") > 0f && !Input.GetKey(KeyCode.LeftControl))
        {
            bool running = SprintHeld() && Mathf.Abs(Input.GetAxisRaw("Horizontal")) < .5f;
            exitSpeed = running ? PlayerSlideTrack.RunSpeed :
                PlayerSlideTrack.RunSpeed * walkSpeed / Mathf.Max(runSpeed, .01f);
        }
        return AdvanceSlide(bodyLocked, Time.deltaTime, exitSpeed);
    }

    // Integrate the speed curve once. The shared movement loop applies this
    // velocity together with gravity and knockback in one CharacterController.Move.
    private bool AdvanceSlide(bool bodyLocked, float dt, float exitSpeed)
    {
        if (!IsSliding) return false;
        if (GamePause.Paused || !MovementControllerReady() || dt <= 0f) return true;

        // 穿门时控制器会短暂禁用，重新启用后的单帧 isGrounded=false 不应打断动作。
        bool falling = !controller.isGrounded && (!animGrounded || verticalVelocity < -FallVelocity);
        bool blocked = SlideElapsed > 0f && (controller.collisionFlags & CollisionFlags.Sides) != 0 &&
                       horizontalVel.sqrMagnitude > .01f &&
                       Vector3.Dot(controller.velocity, horizontalVel) < .15f * horizontalVel.sqrMagnitude;
        if (bodyLocked || falling || verticalVelocity > .5f)
        {
            CancelSlide();
            return false;
        }

        float next = PlayerSlideTrack.Advance(SlideElapsed, dt);
        float height = Mathf.Clamp(PlayerSlideTrack.HeightAt(next), 2f * controller.radius, standHeight);
        // Keep water and load penalties proportional, while allowing a burst
        // above normal sprint speed. The last 150 ms blend back into the input.
        float scale = CarryLoad.SpeedFactor * runSpeed / PlayerSlideTrack.RunSpeed;
        float distance = PlayerSlideTrack.DeltaDistance(SlideElapsed, next, exitSpeed);
        if (next >= PlayerSlideTrack.Duration)
            distance += Mathf.Max(0f, SlideElapsed + dt - next) * exitSpeed;
        distance *= scale;
        // Late changes of W/Shift should blend out of the slide, even when
        // the new target differs by a full sprint. The authored curve peaks
        // at 35 m/s² in this phase, so steady inputs pass through unchanged.
        if (SlideElapsed >= PlayerSlideTrack.RecoveryTime)
            distance = Mathf.MoveTowards(horizontalVel.magnitude, distance / dt, 36f * scale * dt) * dt;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (blocked || SlidePathBlocked(forward, distance) || !SlideHasHeadroom(height))
        {
            CancelSlide();
            if (anim != null) anim.SetMove(0f, false, crouching, animGrounded);
            return true;
        }
        SetSlideHeight(height);

        // 门另一侧沿新的角色朝向，取本帧累计路程差避免帧率改变滑行距离。
        SlideElapsed = next;
        if (next >= PlayerSlideTrack.Duration) CancelSlide();
        // A natural exit must preserve the last displacement and sprint speed.
        horizontalVel = forward * (distance / dt);
        if (anim != null)
            anim.SetMove(Mathf.Clamp01(horizontalVel.magnitude / runSpeed), false, crouching, animGrounded);
        return true;
    }

    private bool SlideObstacle(Collider hit)
    {
        if (hit == null || hit == controller || hit.isTrigger || hit.transform.IsChildOf(transform))
            return false;
        return !Physics.GetIgnoreLayerCollision(gameObject.layer, hit.gameObject.layer) &&
               !Physics.GetIgnoreCollision(controller, hit);
    }

    private bool SlidePathBlocked(Vector3 forward, float travel)
    {
        // 前脚最远约 1.07m。探测轴长 0.90m，加 0.24m 半径及本帧实际位移。
        // 滑铲后段按原片的第 34–46 帧逐步收回前探范围。
        float retract = Mathf.Clamp01((PlayerSlideTrack.NormalizedTime(SlideElapsed) * 60f - 34f) / 12f);
        float reach = Mathf.Lerp(.90f, .20f, retract);
        const float radius = .24f;
        Vector3 sole = transform.TransformPoint(standCenter - Vector3.up * (standHeight * .5f));
        Vector3 low = sole + Vector3.up * (radius + .035f);
        Vector3 high = sole + Vector3.up * .53f;
        int count = Physics.CapsuleCastNonAlloc(low, high, radius, forward, slideAhead,
                                                reach + travel, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        float walkable = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = slideAhead[i];
            if (!SlideObstacle(hit.collider)) continue;
            // 门洞触发器已排除；保留关门时的门板、墙和不可通行的陡坡。
            if (hit.normal.y >= walkable || Vector3.Dot(hit.normal, forward) >= -.08f) continue;
            return true;
        }
        return count >= slideAhead.Length;
    }

    // 保持站姿时的胶囊底面位置，避免变高时把玩家抬起来。
    private void SetSlideHeight(float height)
    {
        if (Mathf.Abs(controller.height - height) < .00001f) return;
        Vector3 center = standCenter + Vector3.up * ((height - standHeight) * .5f);
        if (height > controller.height) controller.center = center;
        controller.height = height;
        controller.center = center;
    }

    // 同时用于普通蹲姿起身。只查胶囊顶部向上增加的体积，忽略自身及触发器。
    private bool SlideHasHeadroom(float height)
    {
        if (height <= controller.height) return true;
        if (!controller.enabled || !gameObject.activeInHierarchy) return false;

        float r = controller.radius;
        Vector3 top = transform.TransformPoint(controller.center + Vector3.up * (controller.height * .5f - r));
        Vector3 end = top + transform.TransformVector(Vector3.up * (height - controller.height));
        Vector3 scale = transform.lossyScale;
        float radius = Mathf.Max(.001f, r * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)) - .002f);
        int count = Physics.OverlapCapsuleNonAlloc(top, end, radius, slideCeiling,
                                                  Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (SlideObstacle(slideCeiling[i])) return false;
        return count < slideCeiling.Length;
    }

    private void CancelSlide()
    {
        if (!IsSliding) return;
        if (slideFoley && SlideElapsed < PlayerSlideTrack.Duration) slideFoley.Stop();
        IsSliding = false;
        SlideElapsed = 0f;
        horizontalVel = Vector3.zero;
        if (controller != null)
        {
            crouching = !SlideHasHeadroom(standHeight);
            float height = crouching ? Mathf.Clamp(crouchHeight, 2f * controller.radius, standHeight) : standHeight;
            if (SlideHasHeadroom(height)) SetSlideHeight(height);
        }
        if (anim != null) anim.SetSliding(false);
    }

    private void OnDisable()
    {
        CancelGesture();
        CancelSlide();
        if (slideFoley) slideFoley.Stop();
    }
}
