using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 玩家设置（Core 静态）：鼠标灵敏度、主音量、视野、全屏。落盘为 JSON，与进度存档分开。
///
/// 【为什么与进度存档分开】设置是"这台机器上我怎么玩"，换存档、开新局都不该被冲掉；
/// 进度是"这一局玩到哪"，由 <see cref="SaveSystem"/> 管。两者混在一个文件里，删存档会顺手把设置删掉。
///
/// 【为什么全屏用三态】默认 -1 = 不碰：第一次进游戏保持引擎给的窗口状态，
/// 只有点过设置里的开关才落盘并生效——否则一进游戏就被强行切全屏，很突兀。
///
/// 谁来用：PlayerMovement 的视角乘 <see cref="Sensitivity"/>；<see cref="ApplyFov"/> 写玩家相机；
/// 主音量走 <c>AudioListener.volume</c>（全工程没有混音总线，这是唯一的总闸）。
/// </summary>
public static class GameSettings
{
    public const float SensitivityMin = 0.2f;
    public const float SensitivityMax = 3f;
    public const float FovMin = 60f;
    public const float FovMax = 110f;

    [Serializable]
    private class Data
    {
        public float sensitivity = 1f;   // 鼠标灵敏度倍率
        public float volume = 1f;        // 主音量 0~1
        public float fov = 0f;           // 视野（度）；0 = 沿用玩家预制件里的原值
        public int fullscreen = -1;      // -1 未设置 / 0 窗口 / 1 全屏
    }

    private static Data data;

    private static string FilePath
    {
        get { return Path.Combine(SaveSystem.ProfileDirectory, "settings.json"); }
    }

    /// <summary>鼠标灵敏度倍率（1 = 预制件里的原始手感）。</summary>
    public static float Sensitivity
    {
        get { Ensure(); return data.sensitivity; }
        set { Ensure(); data.sensitivity = Mathf.Clamp(value, SensitivityMin, SensitivityMax); }
    }

    /// <summary>主音量 0~1。</summary>
    public static float Volume
    {
        get { Ensure(); return data.volume; }
        set { Ensure(); data.volume = Mathf.Clamp01(value); }
    }

    /// <summary>视野（度）。0 = 沿用玩家预制件里的原值。</summary>
    public static float Fov
    {
        get { Ensure(); return data.fov; }
        set { Ensure(); data.fov = value < FovMin ? 0f : Mathf.Clamp(value, FovMin, FovMax); }
    }

    /// <summary>-1 未设置 / 0 窗口 / 1 全屏。</summary>
    public static int Fullscreen
    {
        get { Ensure(); return data.fullscreen; }
        set { Ensure(); data.fullscreen = value < 0 ? -1 : (value == 0 ? 0 : 1); }
    }

    /// <summary>界面上显示用的视野值：没调过就报玩家相机的原视野（主菜单里没有玩家，报的是预制件原值 60）。</summary>
    public static float EffectiveFov
    {
        get
        {
            if (data.fov > 0f) return data.fov;
            var cam = PlayerRef.Camera;
            if (cam == null) return 60f;
            return cam == fovCam ? fovDefault : cam.fieldOfView;
        }
    }

    /// <summary>
    /// 临时视野倍率（1 = 不干预）。给"推镜头"类的局部演出用——Metro 街机游玩时把视野收窄到屏幕上
    /// （MetroArcadeSnake）。由 <see cref="ApplyFov"/> 每帧乘进目标值：相机视野仍然只有这一个写入者，
    /// 演出方不要直接写 fieldOfView（GameFlow.Update 每帧 ApplyFov 会把它冲回去）。用完必须设回 1。
    /// </summary>
    public static float FovScale
    {
        get { return fovScale; }
        set
        {
            float v = Mathf.Clamp(value, 0.1f, 1f);
            if (Mathf.Approximately(v, fovScale)) return;
            fovScale = v;
            ApplyFov();
        }
    }
    private static float fovScale = 1f;

    private static void Ensure()
    {
        if (data == null) data = new Data();
    }

    /// <summary>把设置写进引擎（音量、全屏、视野）。改动一项后调一次。</summary>
    public static void Apply()
    {
        Ensure();
        AudioListener.volume = data.volume;
        if (data.fullscreen >= 0 && Screen.fullScreen != (data.fullscreen == 1))
            Screen.fullScreen = data.fullscreen == 1;
        ApplyFov();
    }

    private static Camera fovCam;       // 已经接过视野的那台相机（整场景切换之后会换人）
    private static float fovDefault;    // 那台相机在预制件里的原视野

    /// <summary>
    /// 把视野写进玩家相机。玩家引用未就绪（世界装卸的空窗帧）时什么都不做，下一帧再试。
    ///
    /// Fov = 0 表示沿用原值：原值在这台相机第一次被接管时记下，之后"恢复默认"就写回它。
    /// 不记的话，改过视野再恢复默认，相机要等到换场景才变回去。
    /// </summary>
    public static void ApplyFov()
    {
        var cam = PlayerRef.Camera;
        if (cam == null || data == null) return;
        if (cam != fovCam)
        {
            fovCam = cam;
            fovDefault = cam.fieldOfView;
        }
        float target = (data.fov > 0f ? data.fov : fovDefault) * fovScale;
        // Read only the registered player's transient presentation. Arcade zoom,
        // saved settings and the camera's original default keep their own values.
        var root = PlayerRef.Root;
        if (fovScale == 1f && target < FovMax && root && root.TryGetComponent(out IPlayerFovPulse pulse))
            target += Mathf.Clamp(pulse.WidenDegrees, 0f, FovMax - target);
        if (!Mathf.Approximately(cam.fieldOfView, target)) cam.fieldOfView = target;
    }

    /// <summary>落盘。写失败（只读目录、磁盘满）只记一条警告，不影响游玩。</summary>
    public static void Save()
    {
        Ensure();
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Settings] 设置写入失败：" + e.Message);
        }
    }

    private static void Load()
    {
        data = new Data();
        try
        {
            if (File.Exists(FilePath)) JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), data);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Settings] 设置读取失败，改用默认值：" + e.Message);
            data = new Data();
        }
    }

    // 进 Play / 启动玩家程序时先读设置再进场景：主菜单一出现就是对的音量与窗口状态。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot()
    {
        Load();
        Apply();
    }
}

public interface IPlayerFovPulse
{
    float WidenDegrees { get; }
}
