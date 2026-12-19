using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// UI 动效基础设施（Core，IMGUI 专用）。
///
/// 为什么需要它：IMGUI 每帧重画，组件本身不保存"上一帧画到哪"，所以任何过渡
/// （悬停渐亮、面板展开、数值滚动）都得有一个按键存放的中间值。这里给三样东西：
///   · <see cref="To"/> —— 按键的指数平滑逼近（悬停、开关、数值滚动）；
///   · <see cref="Mark"/> / <see cref="Since"/> / <see cref="Progress"/> —— 一次性入场进度（面板展开、锁定动画）；
///   · <see cref="SetFlag"/> —— 状态翻转检测（"刚刚变成悬停"才触发一次扫光）。
///
/// 帧安全：OnGUI 一帧里会被调用多次（Layout / Repaint / 输入事件），同一个键一帧内只推进一次，
/// 不会因为多次调用把过渡推快。
/// 时间基准：unscaled —— 暂停（timeScale = 0）时菜单动效照常播放。
///
/// 键名约定：由调用方自己拼（"pause.btn.继续" 之类），同一屏内不重名即可。
/// 静态字典只由 UI 写入，不参与玩法状态（见 AGENTS.md §7 第 14 条：可变静态字段要问清"谁写"）。
/// </summary>
public static class UiMotion
{
    private struct Slot
    {
        public float value;
        public int frame;
    }

    private static readonly Dictionary<string, Slot> values = new Dictionary<string, Slot>();
    private static readonly Dictionary<string, float> marks = new Dictionary<string, float>();
    private static readonly Dictionary<string, bool> flags = new Dictionary<string, bool>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        values.Clear();
        marks.Clear();
        flags.Clear();
    }

    /// <summary>清空全部动效状态（整场景切换 / 域重载时用，避免上一局的过渡残留到新一局）。</summary>
    public static void Clear()
    {
        values.Clear();
        marks.Clear();
        flags.Clear();
    }

    /// <summary>
    /// 按键平滑逼近 <paramref name="target"/>（指数衰减，speed 越大越快）。
    /// 首次出现直接取 target——从 0 弹出来的那一下是"凭空出现"，不是过渡。
    /// </summary>
    public static float To(string key, float target, float speed = 12f)
    {
        Slot s;
        if (!values.TryGetValue(key, out s))
        {
            s.value = target;
            s.frame = Time.frameCount;
            values[key] = s;
            return target;
        }
        if (s.frame == Time.frameCount) return s.value;   // 一帧只推一次

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        s.value += (target - s.value) * (1f - Mathf.Exp(-speed * dt));
        if (Mathf.Abs(target - s.value) < 0.001f) s.value = target;
        s.frame = Time.frameCount;
        values[key] = s;
        return s.value;
    }

    /// <summary>把某个键直接钉到指定值（下次 <see cref="To"/> 从这里起步）。</summary>
    public static void Snap(string key, float value)
    {
        Slot s;
        s.value = value;
        s.frame = Time.frameCount;
        values[key] = s;
    }

    /// <summary>记一次触发时刻。<b>只在状态翻转时调用</b>——每帧调用会把入场动画永远按在第一帧。</summary>
    public static void Mark(string key)
    {
        marks[key] = Time.unscaledTime;
    }

    /// <summary>距上次 <see cref="Mark"/> 过了多少秒；从未标记过返回一个很大的数（= 早就播完了）。</summary>
    public static float Since(string key)
    {
        float t;
        return marks.TryGetValue(key, out t) ? Time.unscaledTime - t : 9999f;
    }

    /// <summary>入场进度 0~1（缓出）。<paramref name="duration"/> 秒播完；从未标记过 = 1（已完成）。</summary>
    public static float Progress(string key, float duration, bool ease = true)
    {
        float k = Mathf.Clamp01(Since(key) / Mathf.Max(0.0001f, duration));
        return ease ? EaseOutCubic(k) : k;
    }

    /// <summary>
    /// 写入一个布尔状态，返回它<b>是否刚刚翻转</b>。
    /// 用途：只在"刚变成悬停"的那一帧触发一次扫光，而不是悬停期间每帧重播。
    /// </summary>
    public static bool SetFlag(string key, bool value)
    {
        bool prev;
        if (flags.TryGetValue(key, out prev) && prev == value) return false;
        flags[key] = value;
        return true;
    }

    // ── 缓动 ──

    public static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float u = 1f - t;
        return 1f - u * u * u;
    }

    public static float EaseInOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
    }

    /// <summary>带一点过冲的缓出：收拢、落位这类"咔哒一下到位"的动作用它。</summary>
    public static float EaseOutBack(float t, float overshoot = 1.70158f)
    {
        t = Mathf.Clamp01(t);
        float u = t - 1f;
        return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
    }

    /// <summary>smoothstep：起落都不生硬。</summary>
    public static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// 错峰入场进度：一组元素里第 <paramref name="index"/> 项比第 0 项晚 <paramref name="step"/> 秒起步。
    /// <paramref name="since"/> 是这一组的起始时刻距今多少秒（自己记，实例字段即可）。
    /// </summary>
    public static float Stagger(float since, int index, float step = 0.06f, float duration = 0.38f)
    {
        float k = Mathf.Clamp01((since - index * step) / Mathf.Max(0.0001f, duration));
        return EaseOutCubic(k);
    }

    /// <summary>0→1→0 的一次性脉冲（按下反馈、闪烁）。t 为进度 0~1。</summary>
    public static float Pulse(float t)
    {
        t = Mathf.Clamp01(t);
        return Mathf.Sin(t * Mathf.PI);
    }
}
