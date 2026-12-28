using UnityEngine;

/// <summary>
/// 瘫倒重启的 Core 层解耦钩子：BatterySystem（Player 程序集）在把玩家送回 restartAnchor 时广播锚点，
/// 场景侧的接收者（如休眠舱门 HibernationPodDoor，Interaction 程序集）据此把状态复位到"刚启动"的样子（舱盖闭合）。
/// Player 程序集不能反向依赖 Interaction，故经 Core 中转。
/// </summary>
public static class RestartHooks
{
    /// <summary>瘫倒重启传送完成时触发；参数 = 本次使用的重启锚点（可能为 null）。</summary>
    public static event System.Action<Transform> OnRestartTeleport;

    public static void NotifyTeleport(Transform anchor)
    {
        if (OnRestartTeleport != null) OnRestartTeleport(anchor);
    }
}
