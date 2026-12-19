using System;

/// <summary>
/// 水淹区二层排水泵的多步解密进度：保险丝 → 合闸 → 关旁通阀 → 转手轮。
///
/// 设计约束：
/// - 独立静态状态，不碰共用脚本（与 FloodedLoopState 同一思路）；
/// - 每次 Play 会话清零（域重载清静态），<see cref="FloodedLoopState.ResetAll"/> 也会顺带重置；
/// - 只记录「已经做到了哪一步」，具体提示文案留给各个交互组件。
/// </summary>
public static class FloodedPumpState
{
    /// <summary>是否已经拿到保险丝。</summary>
    public static bool HasFuse { get; private set; }

    /// <summary>配电箱是否已安装保险丝并合闸通电。</summary>
    public static bool PowerOn { get; private set; }

    /// <summary>旁通阀是否已关死（管路不再泄压）。</summary>
    public static bool BypassClosed { get; private set; }

    /// <summary>主手轮是否已经转起来（一次性）。</summary>
    public static bool PumpStarted { get; private set; }

    /// <summary>任意进度变化时广播。</summary>
    public static event Action OnChanged;

    /// <summary>主手轮是否可以启动（通电 + 旁通阀已关 + 还没启动过）。</summary>
    public static bool ReadyToStart { get { return PowerOn && BypassClosed && !PumpStarted; } }

    public static void GiveFuse()
    {
        if (HasFuse) return;
        HasFuse = true;
        Raised();
    }

    /// <summary>尝试合闸：需要保险丝。返回是否真的这次通电了。</summary>
    public static bool TryPowerOn()
    {
        if (PowerOn || !HasFuse) return false;
        PowerOn = true;
        Raised();
        return true;
    }

    /// <summary>关旁通阀：返回是否真的这次关上了。</summary>
    public static bool CloseBypass()
    {
        if (BypassClosed) return false;
        BypassClosed = true;
        Raised();
        return true;
    }

    public static void MarkPumpStarted()
    {
        if (PumpStarted) return;
        PumpStarted = true;
        Raised();
    }

    /// <summary>主手轮还差什么（空串 = 可以转了）。</summary>
    public static string MissingForWheel()
    {
        if (!PowerOn) return "手轮空转——排水泵没电，得先把配电箱修好";
        if (!BypassClosed) return "手轮咬不动——管路还在泄压，先关掉旁通阀";
        return string.Empty;
    }

    /// <summary>重开一局 / 回实验室时清空。</summary>
    public static void ResetAll()
    {
        HasFuse = false;
        PowerOn = false;
        BypassClosed = false;
        PumpStarted = false;
        Raised();
    }

    private static void Raised()
    {
        if (OnChanged != null) OnChanged();
    }
}
