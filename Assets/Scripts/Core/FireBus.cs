using UnityEngine;

/// <summary>
/// 火场喷雾总线（Core 静态桥，2026-12-16 灭火器）。
///
/// 为什么中转：程序集依赖是单向的（FYP.Content 只引 Core / Interaction，看不到 FYP.World），
/// 灭火器在 Inventory（Content）里喷，火海在 PhaseFanHazard（World）里——和 NoiseBus / EmfStorm /
/// SalvageLedger 一样，走 Core 里的静态桥解耦。PhaseFanHazard 在 OnEnable 订阅、OnDisable 退订。
///
/// 方位约定：from = 眼睛位置，dir = 视线方向；range = 喷雾射程（米）；coneDot = 方向与目标的
/// 夹角余弦下限（越大锥越窄）；amountPerSecond * dt = 这一帧压掉的火势（1 = 满火）。
/// </summary>
public static class FireBus
{
    /// <summary>一段喷雾。返回 true = 喷到了火场（正在压火势）。</summary>
    public delegate bool SprayHandler(Vector3 from, Vector3 dir, float range, float coneDot, float amountPerSecond, float dt);

    /// <summary>谁在烧（PhaseFanHazard）订阅这里；没人订阅就当没喷到。</summary>
    public static event SprayHandler OnSpray;

    /// <summary>广播一段喷雾，由火场裁决命不命中、压不压火势。</summary>
    public static bool Spray(Vector3 from, Vector3 dir, float range, float coneDot, float amountPerSecond, float dt)
    {
        SprayHandler handler = OnSpray;
        if (handler == null) return false;
        return handler(from, dir, range, coneDot, amountPerSecond, dt);
    }
}
