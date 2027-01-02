using UnityEngine;

public partial class PlayerMovement
{
    /// <summary>普通跳跃：点按空格起跳，不耗电；水平动量原样保留（奔跑中起跳继续前冲）。</summary>
    private void HandleJump(bool canJumpState, bool jumpAllowed)
    {
        if (!canJumpState || !jumpAllowed) return;
        if (!Input.GetKeyDown(KeyCode.Space)) return;
        verticalVelocity = Mathf.Sqrt(2f * -gravity * jumpHeight);
        animGrounded = false;
    }
}
