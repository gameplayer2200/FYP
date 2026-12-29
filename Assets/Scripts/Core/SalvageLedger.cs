using UnityEngine;

/// <summary>
/// 回收点数账本（Core：Content 的回收台写、World 的回收商店读——分层合法，同 WorldPresence 模式）。
///
/// 「只能拿去回收」的杂物（ScrapPickup）拾取后随身携带，带到收容台兑换成点数；
/// 点数不是电量、不是货币实体，只是整局的回收收益累计，实验室的回收商店直接消费它。
/// 瘫倒不清零：回收收益已经记在账上（属于整局累计）。
/// </summary>
public static class SalvageLedger
{
    /// <summary>已累计的回收点数。</summary>
    public static int Points { get; private set; }

    /// <summary>已回收的废料件数（播报/统计用）。</summary>
    public static int Recycled { get; private set; }

    /// <summary>点数变化（新总点数）——HUD 与将来的商店订阅。</summary>
    public static event System.Action<int> OnChanged;

    /// <summary>回收一批废料：件数进统计、点数进账，并广播一次。</summary>
    public static void AddSalvage(int items, int points)
    {
        if (items <= 0 || points <= 0) return;
        Recycled += items;
        Points += points;
        if (OnChanged != null) OnChanged(Points);
    }

    /// <summary>
    /// 遗留任务结算奖励：只增加点数，不计入“回收废料件数”。
    /// 这样合同奖励不会污染回收统计，商店消费仍只看 SalvageLedger.Points。
    /// </summary>
    public static void AwardContractPoints(int points)
    {
        if (points <= 0) return;
        Points += points;
        if (OnChanged != null) OnChanged(Points);
    }

    /// <summary>商店消费：点数够就扣掉并广播，返回是否成功。</summary>
    public static bool TrySpend(int points)
    {
        if (points <= 0) return false;
        if (Points < points) return false;
        Points -= points;
        if (OnChanged != null) OnChanged(Points);
        return true;
    }

    /// <summary>
    /// 直接写入账面（读档 / 新游戏用）。不动事件订阅——<see cref="Reset"/> 会把订阅方一并清掉，
    /// 只能进 Play 时调；读档发生在场景装载之后，那时界面已经订阅好了。
    /// </summary>
    public static void Restore(int points, int recycled)
    {
        Points = Mathf.Max(0, points);
        Recycled = Mathf.Max(0, recycled);
        if (OnChanged != null) OnChanged(Points);
    }

    /// <summary>整局复位（进入 Play / 新一班）。</summary>
    public static void Reset()
    {
        Points = 0;
        Recycled = 0;
        OnChanged = null;
    }

    // 静态字段不随域重载自动清零：每局开始（SubsystemRegistration）复位一次。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot() { Reset(); }
}
