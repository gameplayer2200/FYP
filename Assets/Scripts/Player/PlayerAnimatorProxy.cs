using UnityEngine;

/// <summary>
/// 玩家动画唯一入口。原根 Animator 为地铁替身保留，巡检机由 PlayerMovement 显式绑定。
/// 旧事件同步给两套控制器，手势和滑铲只发送给巡检机。
/// </summary>
public class PlayerAnimatorProxy : MonoBehaviour
{
    private Animator animator;
    private Animator visual;
    private bool rootResolved;
    private bool bodyLocked;
    private bool isCharging;
    private int interruptedFrame = -1;

    private static readonly int speed = Animator.StringToHash("Speed");
    private static readonly int backward = Animator.StringToHash("Backward");
    private static readonly int crouch = Animator.StringToHash("Crouch");
    private static readonly int grounded = Animator.StringToHash("Grounded");
    private static readonly int hit = Animator.StringToHash("Hit");
    private static readonly int dead = Animator.StringToHash("Dead");
    private static readonly int charging = Animator.StringToHash("Charging");
    private static readonly int spellEnter = Animator.StringToHash("SpellEnter");
    private static readonly int spellExit = Animator.StringToHash("SpellExit");
    private static readonly int pickUp = Animator.StringToHash("PickUp");
    private static readonly int interact = Animator.StringToHash("Interact");
    private static readonly int roll = Animator.StringToHash("Roll");
    private static readonly int getUp = Animator.StringToHash("GetUp");
    private static readonly int getUpDone = Animator.StringToHash("GetUpDone");
    private static readonly int gesturing = Animator.StringToHash("Gesturing");
    private static readonly int sliding = Animator.StringToHash("Sliding");
    private static readonly int gestureState = Animator.StringToHash("Gesture");
    private static readonly int slideState = Animator.StringToHash("Slide");
    private static readonly int slidePath = Animator.StringToHash("Base Layer.Slide");
    private static readonly int[] groundStates =
    {
        Animator.StringToHash("Idle"), Animator.StringToHash("Walk"),
        Animator.StringToHash("Run"), Animator.StringToHash("Backward"),
        Animator.StringToHash("CrouchIdle"), Animator.StringToHash("CrouchWalk"),
        Animator.StringToHash("JumpLand"), Animator.StringToHash("TorchIdle")
    };

    private static readonly int rollState = Animator.StringToHash("Roll");
    private static readonly int deadState = Animator.StringToHash("Dead");
    private static readonly int getUpState = Animator.StringToHash("GetUp");
    public bool Tumbling
    {
        get
        {
            if (!Ready(visual) || !visual.isInitialized || visual.layerCount == 0) return false;
            int state = visual.GetCurrentAnimatorStateInfo(0).shortNameHash;
            return state == rollState || state == deadState || state == getUpState;
        }
    }

    public bool IsGesturing { get; private set; }
    public bool IsSliding { get; private set; }
    public bool CanGesture => !IsSliding && CanStartAction();

    private static bool Ready(Animator motor) =>
        motor && motor.isActiveAndEnabled && motor.runtimeAnimatorController;

    private void ResolveRoot()
    {
        if (rootResolved) return;
        // 不能用 GetComponentInChildren，它可能取到刚安装的 YF 子物体。
        animator = GetComponent<Animator>();
        rootResolved = true;
    }

    private void Awake() => ResolveRoot();

    public void BindVisual(Animator motor)
    {
        ResolveRoot();
        if (motor && motor == animator)
        {
            Debug.LogError("BindVisual requires the separate YF body Animator.", this);
            return;
        }
        if (visual == motor) return;
        ClearActions();
        visual = motor;
        SyncVisual();
    }

    private void OnEnable() => SyncVisual();
    private void OnDisable() => ClearActions();

    private void SyncVisual()
    {
        if (!Ready(visual)) return;
        if (Ready(animator) && animator.isInitialized)
        {
            visual.SetFloat(speed, animator.GetFloat(speed));
            visual.SetBool(backward, animator.GetBool(backward));
            visual.SetBool(crouch, animator.GetBool(crouch));
            visual.SetBool(grounded, animator.GetBool(grounded));
            visual.SetBool(getUpDone, animator.GetBool(getUpDone));
        }
        visual.SetBool(charging, isCharging);
        visual.SetBool(gesturing, IsGesturing);
        visual.SetBool(sliding, IsSliding);
    }

    private bool CanStartAction(bool forSlide = false)
    {
        if (bodyLocked || isCharging || interruptedFrame == Time.frameCount ||
            !Ready(visual) || !visual.isInitialized || visual.layerCount == 0) return false;
        // 只接受原地面状态或手势中的滑铲，避免把指令积压到起身、落地之后。
        var info = visual.IsInTransition(0) ? visual.GetNextAnimatorStateInfo(0)
                                           : visual.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash == gestureState) return forSlide || IsGesturing;
        foreach (int state in groundStates)
            if (info.shortNameHash == state) return true;
        return false;
    }

    public void SetGesturing(bool on)
    {
        if (on == IsGesturing || (on && !CanGesture)) return;
        IsGesturing = on;
        if (Ready(visual)) visual.SetBool(gesturing, on);
    }

    public void SetSliding(bool on)
    {
        if (on == IsSliding || (on && !CanStartAction(true))) return;
        if (on) SetGesturing(false);
        IsSliding = on;
        if (!Ready(visual)) return;
        visual.SetBool(sliding, on);
        // Start on this frame even when Walk is still blending into Run.
        if (on) visual.CrossFadeInFixedTime(slidePath, PlayerSlideTrack.EnterBlend, 0, 0f);
    }

    // 一次请求只播放一轮。动画已进入退出过渡时也撤销请求，防止又从移动状态重入。
    private void LateUpdate()
    {
        if (!IsGesturing && !IsSliding) return;
        if (!Ready(visual) || !visual.isInitialized || visual.layerCount == 0)
        {
            ClearActions();
            return;
        }
        var current = visual.GetCurrentAnimatorStateInfo(0);
        int target = IsSliding ? slideState : gestureState;
        if (current.shortNameHash != target) return;
        // The movement clock owns the final displacement. Releasing the
        // Animator flag here prevents re-entry without cancelling that step.
        if (IsSliding)
        {
            if (current.normalizedTime >= PlayerSlideTrack.ExitPhase)
                visual.SetBool(sliding, false);
            return;
        }
        if (current.normalizedTime >= .98f ||
            (visual.IsInTransition(0) && visual.GetNextAnimatorStateInfo(0).shortNameHash != target))
            ClearActions();
    }

    private void ClearActions()
    {
        SetGesturing(false);
        SetSliding(false);
    }

    private void Interrupt()
    {
        interruptedFrame = Time.frameCount;
        ClearActions();
    }

    public void SetMove(float speedNorm, bool isBackward, bool isCrouch, bool isGrounded)
    {
        ResolveRoot();
        Move(animator, speedNorm, isBackward, isCrouch, isGrounded);
        Move(visual, speedNorm, isBackward, isCrouch, isGrounded);
    }

    private static void Move(Animator motor, float value, bool back, bool low, bool onGround)
    {
        if (!Ready(motor)) return;
        motor.SetFloat(speed, value, .05f, Time.deltaTime);
        motor.SetBool(backward, back);
        motor.SetBool(crouch, low);
        motor.SetBool(grounded, onGround);
    }

    private void Flag(int id, bool on)
    {
        ResolveRoot();
        if (Ready(animator)) animator.SetBool(id, on);
        if (Ready(visual)) visual.SetBool(id, on);
    }

    private void Trigger(int id)
    {
        ResolveRoot();
        if (Ready(animator)) animator.SetTrigger(id);
        if (Ready(visual)) visual.SetTrigger(id);
    }

    private void ActionTrigger(int id)
    {
        if (bodyLocked) return;
        Interrupt();
        Trigger(id);
    }

    public void PlayHit() => ActionTrigger(hit);
    public void PlaySpellEnter() => ActionTrigger(spellEnter);
    public void PlaySpellExit() => ActionTrigger(spellExit);
    public void PlayPickUp() => ActionTrigger(pickUp);
    public void PlayInteract() => ActionTrigger(interact);
    public void PlayRoll() => ActionTrigger(roll);

    public void SetCharging(bool on)
    {
        isCharging = on && !bodyLocked;
        if (isCharging) Interrupt();
        Flag(charging, isCharging);
    }

    private static void ResetPending(Animator motor)
    {
        if (!Ready(motor)) return;
        motor.ResetTrigger(hit);
        motor.ResetTrigger(pickUp);
        motor.ResetTrigger(interact);
        motor.ResetTrigger(roll);
        motor.ResetTrigger(spellEnter);
        motor.ResetTrigger(spellExit);
        motor.ResetTrigger(getUp);
    }

    public void PlayDead()
    {
        // 致命伤同帧先发 Hit 再发 Dead。原控制器 Any State 先检查 Hit，
        // 必须清掉它；反向调用也由 bodyLocked 拦截。
        bodyLocked = true;
        Interrupt();
        SetCharging(false);
        ResetPending(animator);
        ResetPending(visual);
        Trigger(dead);
    }

    public void PlayGetUp()
    {
        bodyLocked = true;
        Interrupt();
        Flag(getUpDone, false);
        Trigger(getUp);
    }

    // BatterySystem 在起身计时结束时放行 GetUp → Idle。
    public void SetGetUpDone(bool done)
    {
        if (done) bodyLocked = false;
        Flag(getUpDone, done);
    }
}
