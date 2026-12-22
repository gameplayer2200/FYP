using UnityEngine;

/// <summary>
/// 手电筒（探索道具）：F 开关。灯锥挂在视角相机下自动跟随；
/// 开灯持续耗电（BatterySystem 独立通道），且照明中不吃黑暗区段加成
/// （MetroBlackout 读 PlayerGear.FlashlightOn）。黑暗里它救命也费电。
/// 组件由 FlashlightPickup 在拾取时挂到玩家根上，无需场景预摆。
///
/// F 是全项目统一的"使用道具"键，一次只触发一件：
/// 只有滚轮选中的格里装的是手电筒时 F 才开灯（见 PlayerGear.SelectedGearKey）。
/// 选中别的道具时按 F 是那一件的事，这里完全不响应，否则一次按键会同时开灯又扫描。
/// </summary>
public class Flashlight : MonoBehaviour
{
    [SerializeField] private KeyCode toggleKey = KeyCode.F;
    [Tooltip("开灯时每秒额外耗电")]
    [SerializeField] private float drainPerSecond = 0.5f;
    [SerializeField] private float range = 18f;
    [Tooltip("开角（走查 2026-12-20 第 11 条：36° 时脚下约 2 米是盲区、地上的残档看不见）")]
    [SerializeField] private float spotAngle = 55f;
    [Tooltip("开角变大后中心会变暗，强度同步 3.6 → 4.0 补偿")]
    [SerializeField] private float intensity = 4.0f;
    [Tooltip("近场补偿点光：低多边形暗材质下保证手电'摸黑也有光'的体感（0.7 → 1.5：脚下 1~2 米要看得见）")]
    [SerializeField] private float fillRange = 4.5f;
    [SerializeField] private float fillIntensity = 1.5f;

    [Tooltip("机体改装「聚光环」的手电耗电倍率")]
    [SerializeField] private float focusLensDrainScale = 0.6f;

    private Light spot;
    private Light fill;

    /// <summary>当前实际每秒耗电（聚光环在背后把灯芯压省 40%）。</summary>
    public float EffectiveDrain
    {
        get { return Mathf.Max(0f, drainPerSecond) * (PlayerGear.HasFocusLens ? Mathf.Clamp(focusLensDrainScale, 0f, 1f) : 1f); }
    }

    private void Update()
    {
        if (GamePause.Paused) return;   // 暂停时 F 归暂停菜单，不开关灯
        if (spot == null) TryCreateSpot();
        if (Input.GetKeyDown(toggleKey) && PlayerGear.SelectedGearKey == PlayerGear.ItemKeyFlashlight) Toggle();
    }

    private void TryCreateSpot()
    {
        var cam = PlayerRef.Camera;
        if (cam == null) return; // 玩家引用未就绪，下帧再试
        var go = new GameObject("手电锥");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0.14f, -0.14f, 0.1f); // 右下，像手持
        go.transform.localRotation = Quaternion.identity;               // 沿视线
        spot = go.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.range = range;
        spot.spotAngle = spotAngle;
        spot.intensity = intensity;
        spot.color = new Color(1f, 0.95f, 0.82f);
        // Metro 一类灯多的场景里，普通灯会被排序挤出逐像素名额（只剩顶点光照，
        // 视觉上"手电不亮"）——强制逐像素，手电必须有画面优先级
        spot.renderMode = LightRenderMode.ForcePixel;

        var fillGo = new GameObject("手电近场");
        fillGo.transform.SetParent(cam.transform, false);
        fillGo.transform.localPosition = Vector3.zero;
        fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = fillRange;
        fill.intensity = fillIntensity;
        fill.color = new Color(1f, 0.93f, 0.8f);
        fill.renderMode = LightRenderMode.ForcePixel;

        ApplyVisual();
    }

    private void ApplyVisual()
    {
        bool on = PlayerGear.FlashlightOn;
        if (spot != null) spot.enabled = on;
        if (fill != null) fill.enabled = on;
    }

    /// <summary>开关手电筒（拾取后生效；测试可直接调用）。</summary>
    public void Toggle()
    {
        // 电子幽灵 R3 吸取期间：电量道具无法接通（核心惩罚），开着则强制熄灭
        if (Afterimage07State.PowerDisabled)
        {
            ForceOff();
            HintToast.Show(Afterimage07State.DisabledHint);
            return;
        }

        // 读「此刻在身上」而不是「拿到过」：丢下手电筒后不能还能按 F 开灯
        if (!PlayerGear.IsHeld(PlayerGear.ItemKeyFlashlight))
        {
            HintToast.Show("没有手电筒——实验室出发前记得带上");
            return;
        }
        PlayerGear.SetFlashlight(!PlayerGear.FlashlightOn);
        ApplyState();
    }

    /// <summary>外部强制熄灭（电子幽灵进入吸取半径时调用），不弹「已熄灭」的正常提示。</summary>
    public void ForceOff()
    {
        if (!PlayerGear.FlashlightOn) return;
        PlayerGear.SetFlashlight(false);
        ApplyVisual();
        if (BatterySystem.Instance != null) BatterySystem.Instance.SetFlashlightDrain(0f);
    }

    /// <summary>买到 / 读到聚光环后刷新正在开的耗电通道；未开灯时什么都不做。</summary>
    public void RefreshUpgrade()
    {
        if (PlayerGear.FlashlightOn && BatterySystem.Instance != null)
            BatterySystem.Instance.SetFlashlightDrain(EffectiveDrain);
    }

    private void ApplyState()
    {
        ApplyVisual();
        if (BatterySystem.Instance != null)
            BatterySystem.Instance.SetFlashlightDrain(PlayerGear.FlashlightOn ? EffectiveDrain : 0f);
        HintToast.Show(PlayerGear.FlashlightOn ? "手电 · 已接通" : "手电 · 已熄灭");
    }

    private void OnDisable()
    {
        // 玩家被禁用（双玩家守卫）或组件下线时，停掉耗电通道
        if (BatterySystem.Instance != null && PlayerGear.FlashlightOn)
        {
            BatterySystem.Instance.SetFlashlightDrain(0f);
            PlayerGear.SetFlashlight(false);
        }
    }
}
