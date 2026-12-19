using UnityEngine;

/// <summary>
/// 负重与双手状态（Core 静态桥，2026-12-16 第 2 批：废料重量 / 双手件）。
///
/// 谁能写：Inventory（Content）每帧 Report(kg, handsFull)——随身物变化自动反映。
/// 谁读：PlayerMovement（移速按负重打折）、拾取物（双手占着不能捡）。
/// 注意：不再卡切格——否则滚轮切到双手件后会被锁死在那一格（2026-12-19 修复）。
/// </summary>
public static class CarryLoad
{
    /// <summary>超过这个重量（kg）移速掉到最低档。</summary>
    public const float MaxKg = 30f;
    /// <summary>最重时的移速倍率。</summary>
    public const float MinFactor = 0.55f;

    /// <summary>随身负重（kg，只算废料）。</summary>
    public static float Kilograms { get; private set; }

    /// <summary>手里是双手件（致命公司 HANDS FULL）：不能捡东西（切格不受限）。</summary>
    public static bool HandsFull { get; private set; }

    /// <summary>当前移速倍率（1 = 空手；随负重线性降到 MinFactor）。</summary>
    public static float SpeedFactor
    {
        get { return Mathf.Lerp(1f, MinFactor, Mathf.Clamp01(Kilograms / MaxKg)); }
    }

    public static void Report(float kilograms, bool handsFull)
    {
        Kilograms = Mathf.Max(0f, kilograms);
        HandsFull = handsFull;
    }

    public static void Reset()
    {
        Kilograms = 0f;
        HandsFull = false;
    }

    // 静态字段不随域重载自动清零：每局开始（SubsystemRegistration）复位一次。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot() { Reset(); }
}
