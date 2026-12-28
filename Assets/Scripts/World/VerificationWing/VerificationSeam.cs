using UnityEngine;

/// <summary>
/// 折叠缝：编号 04 廊道西端与 01 廊道东端在物理上并不相连，
/// 跨过这条接缝时静默把玩家送回 01，朝向保持不变——于是"往前走"永远走不到尽头。
///
/// 用距离判定而不是 Trigger：白盒全是静态 BoxCollider，
/// 项目里 InteractionRunner 的注释已记录密集几何下物理查询会被静态碰撞体挤爆。
/// </summary>
public class VerificationSeam : MonoBehaviour
{
    [Header("落点（世界坐标）与朝向（度）")]
    public Vector3 teleportTarget = new Vector3(-3.8f, 0f, 0f);
    public float teleportYaw = -90f; // 保持向西，玩家察觉不到转向

    [Header("触发带半尺寸")]
    public Vector3 halfExtents = new Vector3(0.55f, 1.6f, 1.15f);
    public float cooldown = 1.4f;

    private float nextAllowed;

    private void Update()
    {
        if (Time.time < nextAllowed || !PlayerRef.IsReady) return;
        if (VerificationRuleReader.IsOpen || GamePause.Paused) return;
        // 折叠缝只在全暗期、影墙消失后才存在
        var dir = VerificationMazeDirector.Instance;
        if (dir != null && dir.GlobalLit) return;

        Vector3 d = PlayerRef.Root.position - transform.position;
        if (Mathf.Abs(d.x) > halfExtents.x || Mathf.Abs(d.y) > halfExtents.y || Mathf.Abs(d.z) > halfExtents.z)
            return;

        PlayerRef.Teleport(teleportTarget, Quaternion.Euler(0f, teleportYaw, 0f));
        nextAllowed = Time.time + cooldown;
        CameraShake.Impulse(0.014f, 0.18f, 14f);
        HintToast.Show("编号 04 → 01 · 复核循环 +1", 2.6f);

        if (dir != null)
        {
            dir.OnLoopCompleted();
            dir.ForceLightOn();
        }
    }
}
