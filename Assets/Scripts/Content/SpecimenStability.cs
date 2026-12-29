using System;

/// <summary>
/// 一件随身异常物本次携带期间的状态。由持有者传入游戏时间与干扰速率。
/// Amount 表示失稳程度，越高越危险。Stage 依次为稳定、波动、失稳、临界。
/// </summary>
public sealed class SpecimenStability
{
    public const float WarningSeconds = 6f;
    const double Critical = .85;
    const double Hysteresis = .04;
    const double Epsilon = 1e-7;

    // 累加使用 double，让长时间小步更新与低帧率下的阈值判定一致。
    double amount, warning, cooldown;
    bool suppressed;

    public float Amount => (float)amount;
    public int Stage { get; private set; }
    public float WarningRemaining => (float)warning;
    public float CooldownRemaining => (float)cooldown;
    public bool Due => Stage == 3 && !suppressed && warning == 0;

    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    // 回落超过迟滞区才降档，防止阈值附近反复响铃。
    bool Reached(int level, double threshold) => Stage >= level
        ? amount > threshold - Hysteresis + Epsilon
        : amount >= threshold - Epsilon;

    void SetAmount(double value)
    {
        amount = Math.Min(1, Math.Max(0, value));
        int prior = Stage;
        Stage = Reached(3, Critical) ? 3 : Reached(2, .60) ? 2 : Reached(1, .30) ? 1 : 0;
        if (suppressed || Stage < 3) warning = 0;
        else if (prior < 3) warning = WarningSeconds;
    }

    /// <summary>瞬时干扰或处理。正增量受上一次有效 Tick 的抑制和冷却约束。</summary>
    public void Add(float delta)
    {
        if (!Finite(delta) || (delta > 0 && (suppressed || cooldown > 0))) return;
        SetAmount(amount + delta);
    }

    /// <summary>dt 为游戏秒数，rate 为每秒增量，可正可负。暂停时不推进状态。</summary>
    public void Tick(float dt, float rate, bool suppressed)
    {
        if (!Finite(dt) || dt <= 0) return;
        if (!Finite(rate)) rate = 0;

        double elapsed = dt;
        if (rate > 0) elapsed = Math.Max(0, elapsed - cooldown);
        cooldown = Math.Max(0, cooldown - dt);
        if (cooldown < Epsilon) cooldown = 0;

        bool wasSuppressed = this.suppressed;
        this.suppressed = suppressed;
        if (suppressed)
        {
            SetAmount(amount - .12 * dt);
            return;
        }

        double before = amount;
        int previous = Stage;
        SetAmount(before + rate * elapsed);
        if (Stage < 3) return;

        if (wasSuppressed) warning = WarningSeconds;
        if (previous < 3 && rate > 0)
        {
            // 按跨过阈值后的实际时间计时。超长帧首次到达临界也要完整预警。
            elapsed = Math.Max(0, elapsed - (Critical - before) / rate);
            if (elapsed >= WarningSeconds) elapsed = 0;
        }
        warning = Math.Max(0, warning - elapsed);
        if (warning < .000001) warning = 0;
    }

    public void Resolve()
    {
        SetAmount(0);
        cooldown = 5;
    }

    /// <summary>等调度器确认强异常已经执行，再回落到波动。重复通知无效。</summary>
    public void Discharge()
    {
        if (!Due) return;
        SetAmount(.40);
        cooldown = 12;
    }
}
