using UnityEngine;

/// <summary>掌心魔方拾取后进入物品栏并注销圆盘交互；检视时居中放大，左键拖动观赏，F开关“异常共鸣”：自行旋转、悬浮搏动、补光紫青交替。</summary>
public partial class FreeTwistMazeController
{
    public const float PalmInspectScale = 4.0f;
    public const float PalmInspectDistance = 0.64f;
    private bool inspectingPalm, inspectDragging, ownsPalmInspectCursor;
    private bool discInteractionRetired;
    private int inspectArmedFrame = -1;
    private Vector3 inspectLastMouse;
    private Quaternion palmInspectRotation = Quaternion.identity;
    private Light palmInspectLight;
    private bool palmAnomalyActive;
    private float palmAnomalyTime;
    public const int PalmResonanceMaxCharges = 3;
    public const float PalmResonanceRecharge = 25f;
    private int palmResonanceCharges = PalmResonanceMaxCharges;
    private float palmResonanceTotalRecharged;
    private static readonly Color InspectWarmLight = new Color(1f, 0.965f, 0.91f);
    private static readonly Color AnomalyViolet = new Color(0.62f, 0.25f, 1f);
    private static readonly Color AnomalyTeal = new Color(0.18f, 0.93f, 0.86f);

    public bool IsInspectingPalm { get { return inspectingPalm; } }
    public bool IsPalmAnomalyActive { get { return palmAnomalyActive; } }
    public float PalmAnomalyElapsed { get { return palmAnomalyTime; } }
    public float PalmAnomalySpinDegrees { get { return palmAnomalyTime * 72f; } }
    public int PalmResonanceCharges { get { return palmResonanceCharges; } }
    public float PalmResonanceTotalRecharged { get { return palmResonanceTotalRecharged; } }
    public bool IsDiscInteractionRetired { get { return discInteractionRetired; } }

    private void RetireDiscInteraction()
    {
        if (discInteractionRetired) return; discInteractionRetired = true;
        InteractionRegistry.Unregister(this);
        var runner = PlayerRef.Root != null ? PlayerRef.Root.GetComponent<InteractionRunner>() : null;
        if (runner != null) runner.ForgetInteractionTarget(this);
        if (label != null) label.Text = "";
    }

    private void InteractCollapsedPalm()
    {
        if (exiting || collapsing || inspectingPalm) return;
        bool already = false;
        if (!TryStorePalmCubeItem(out already)) { HintToast.Show("物品栏已满或不可用 · 空出一格后才能收入掌心魔方", 3f); return; }
        RetireDiscInteraction(); // 收进物品栏的同一刻起：圆盘不再可选中、提示消失、E不再操作圆盘
        BeginPalmInspect();
        HintToast.Show(already ? "重新取出掌心魔方观赏" : "掌心魔方已收入物品栏 · 左键拖动观赏 · F 异常共鸣 · E或右键收起", 4.8f);
    }

    private bool HasStoredPalmCubeItemPublic() { return HasStoredPalmCubeItem(); }

    private void BeginPalmInspect()
    {
        if (inspectingPalm || collapsing || !HasStoredPalmCubeItem()) return;
        inspectingPalm = true; inspectDragging = false; holdingItem = false; inspectArmedFrame = Time.frameCount + 1;
        palmAnomalyActive = false; palmAnomalyTime = 0f;
        Transform extRoot = externalCube != null ? externalCube : transform;
        SetItemVisible(true); extRoot.localScale = Vector3.one * PalmInspectScale;
        Camera cam = PlayerRef.Camera;
        if (cam != null) palmInspectRotation = cam.transform.rotation * Quaternion.Euler(18f, 31f, -7f);
        EnsurePalmInspectLight(); if (palmInspectLight != null) { palmInspectLight.enabled = true; palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; palmInspectLight.range = 2.4f; }
        if (!ownsPalmInspectCursor) { UiCursorGate.Acquire(); ownsPalmInspectCursor = true; }
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        AcquireInputLock();
        UpdatePalmInspectPose();
    }

    private void TogglePalmAnomaly()
    {
        if (!inspectingPalm) return;
        palmAnomalyActive = !palmAnomalyActive; palmAnomalyTime = 0f;
        if (!palmAnomalyActive && palmInspectLight != null) { palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; }
        if (palmAnomalyActive)
        {
            // 异常能力“逆熵回响”：每次主动共鸣消耗一层异常活性，把耗散的电量逆推向机体，最高3次；满电不浪费活性。
            var battery = BatterySystem.Instance;
            if (battery != null && !battery.IsDead && palmResonanceCharges > 0 && battery.Battery < battery.MaxBattery - 0.25f)
            {
                float before = battery.Battery; battery.Recharge(PalmResonanceRecharge); float gained = Mathf.Max(0f, battery.Battery - before);
                if (gained > 0f) { palmResonanceCharges--; palmResonanceTotalRecharged += gained; HintToast.Show("逆熵回响 · 电量 +" + Mathf.CeilToInt(gained) + "% · 剩余 " + palmResonanceCharges + "/" + PalmResonanceMaxCharges + " 层异常活性", 3f); }
            }
            else if (palmResonanceCharges <= 0) HintToast.Show("异常活性已耗尽 · 魔方仍在自转，但无法再回充电量", 2.8f);
            else if (battery != null && battery.Battery >= battery.MaxBattery - 0.25f) HintToast.Show("异常共鸣 · 电量已满，未消耗活性 · 余 " + palmResonanceCharges + "/" + PalmResonanceMaxCharges, 2.4f);
            else HintToast.Show("异常共鸣 · 它在自己转动", 2f);
        }
        else HintToast.Show("异常共鸣已平息", 2f);
    }

    private void TickPalmInspection()
    {
        if (!HasStoredPalmCubeItem())
        {
            if (inspectingPalm) { ForceStopPalmInspect(); ReleaseInputLock(); }
            return;
        }
        if (!inspectingPalm)
        {
            if (Input.GetKeyDown(KeyCode.R)) BeginPalmInspect(); // 拾取后圆盘已注销，只由R重新取出检视
            return;
        }
        Camera cam = PlayerRef.Camera; if (cam == null) return;
        if (Time.frameCount >= inspectArmedFrame && Input.GetKeyDown(KeyCode.F)) TogglePalmAnomaly();
        Vector3 mouse = Input.mousePosition;
        if (Input.GetMouseButtonDown(0)) { inspectDragging = true; inspectLastMouse = mouse; }
        if (!Input.GetMouseButton(0)) inspectDragging = false;
        if (inspectDragging)
        {
            Vector3 delta = mouse - inspectLastMouse; inspectLastMouse = mouse;
            const float degreesPerPixel = 0.28f;
            // 手动拖动更新观察基准；异常共鸣自转叠加在这个基准之上，两者不抢写。
            palmInspectRotation = Quaternion.AngleAxis(-delta.x * degreesPerPixel, cam.transform.up) * Quaternion.AngleAxis(delta.y * degreesPerPixel, cam.transform.right) * palmInspectRotation;
        }
        if (palmAnomalyActive) palmAnomalyTime += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        bool closeKey = Time.frameCount >= inspectArmedFrame && Input.GetKeyDown(KeyCode.E);
        if (closeKey || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) { ClosePalmInspect(); return; }
        UpdatePalmInspectPose();
    }

    private void UpdatePalmInspectPose()
    {
        Camera cam = PlayerRef.Camera; if (cam == null) return;
        Transform extRoot = externalCube != null ? externalCube : transform;
        Vector3 basePos = cam.transform.position + cam.transform.forward * PalmInspectDistance;
        if (palmAnomalyActive)
        {
            float t = palmAnomalyTime;
            // 异常：无任何外力却自行绕视线轴旋转、俯仰摇头并脱离原高度悬浮；同时体积轻微搏动、照明变紫青。
            extRoot.position = basePos + cam.transform.up * (0.022f + 0.028f * Mathf.Sin(t * 3.1f));
            extRoot.rotation = Quaternion.AngleAxis(t * 72f, cam.transform.up) * Quaternion.AngleAxis(Mathf.Sin(t * 1.9f) * 19f, cam.transform.right) * palmInspectRotation;
            extRoot.localScale = Vector3.one * (PalmInspectScale * (1f + 0.045f * Mathf.Sin(t * 4.6f)));
            if (palmInspectLight != null)
            {
                palmInspectLight.transform.position = extRoot.position - cam.transform.forward * 0.38f + cam.transform.right * 0.22f - cam.transform.up * 0.12f;
                palmInspectLight.color = Color.Lerp(AnomalyViolet, AnomalyTeal, 0.5f + 0.5f * Mathf.Sin(t * 2.8f));
                palmInspectLight.intensity = 1.15f + 0.6f * (0.5f + 0.5f * Mathf.Sin(t * 8.3f)); palmInspectLight.range = 2.6f;
            }
        }
        else
        {
            extRoot.position = basePos; extRoot.rotation = palmInspectRotation; extRoot.localScale = Vector3.one * PalmInspectScale;
            if (palmInspectLight != null)
            {
                palmInspectLight.transform.position = extRoot.position - cam.transform.forward * 0.38f + cam.transform.right * 0.22f - cam.transform.up * 0.12f;
                palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; palmInspectLight.range = 2.4f;
            }
        }
    }

    private void EnsurePalmInspectLight()
    {
        if (palmInspectLight != null) return;
        var go = new GameObject("CUBE-03_掌心魔方检视补光");
        palmInspectLight = go.AddComponent<Light>(); palmInspectLight.type = LightType.Point; palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; palmInspectLight.range = 2.4f; palmInspectLight.shadows = LightShadows.None; palmInspectLight.enabled = false;
    }

    private void ClosePalmInspect()
    {
        if (!inspectingPalm) return;
        inspectingPalm = false; inspectDragging = false; palmAnomalyActive = false; palmAnomalyTime = 0f;
        Transform extRoot = externalCube != null ? externalCube : transform;
        SetItemVisible(false); extRoot.localScale = Vector3.one; extRoot.rotation = homeRotation; extRoot.position = homePosition;
        if (palmInspectLight != null) { palmInspectLight.enabled = false; palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; }
        if (ownsPalmInspectCursor) { ownsPalmInspectCursor = false; UiCursorGate.Release(); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        ReleaseInputLock();
        HintToast.Show("掌心魔方已收进物品栏 · 按 R 可再次取出 · 可送收容台高价回收", 3.8f);
    }

    /// <summary>组件禁用/运行时硬停/已出售时只清理预览与输入锁，不再弹提示。</summary>
    private void ForceStopPalmInspect()
    {
        if (!inspectingPalm) return;
        inspectingPalm = false; inspectDragging = false; palmAnomalyActive = false; palmAnomalyTime = 0f;
        if (ownsPalmInspectCursor) { ownsPalmInspectCursor = false; UiCursorGate.Release(); }
        SetItemVisible(false); (externalCube != null ? externalCube : transform).localScale = Vector3.one; if (palmInspectLight != null) { palmInspectLight.enabled = false; palmInspectLight.color = InspectWarmLight; }
    }

    // World 程序集不直接依赖 Content：从玩家身上的 Inventory 组件调用掌心魔方珍品接口。
    private static Component FindInventoryComponent()
    {
        Transform pr = PlayerRef.Root; if (pr == null) pr = GameObject.Find("player")?.transform; if (pr == null) return null;
        foreach (var m in pr.GetComponents<Component>()) if (m != null && m.GetType().Name == "Inventory") return m;
        return null;
    }
    private static bool HasStoredPalmCubeItem()
    {
        var inv = FindInventoryComponent(); if (inv == null) return false;
        var p = inv.GetType().GetProperty("HasPalmCube"); return p != null && (bool)p.GetValue(inv, null);
    }
    private static bool TryStorePalmCubeItem(out bool already)
    {
        already = false; var inv = FindInventoryComponent(); if (inv == null) return false;
        var t = inv.GetType(); var p = t.GetProperty("HasPalmCube"); already = p != null && (bool)p.GetValue(inv, null);
        if (already) return true;
        var add = t.GetMethod("AddPalmCube"); if (add == null) return false;
        return (bool)add.Invoke(inv, null);
    }
}
