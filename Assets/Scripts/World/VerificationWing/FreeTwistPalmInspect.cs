using UnityEngine;

/// <summary>异常掌心魔方：F直接把玩家二维化。持有魔方时第一人称或检视中按F消耗1层活性，自动收起检视，玩家本体进入8秒平面相位；正交视野+HUD倒计时，期间Battery闸门隔离伤害/耗电，更夫无法看见。共3层，不提供电池回充。</summary>
public partial class FreeTwistMazeController
{
    public const float PalmInspectScale = 4.0f;
    public const float PalmInspectDistance = 0.64f;
    public const int PalmPhaseMaxCharges = 3;
    public const float PalmPhaseDuration = 8f;
    private bool inspectingPalm, inspectDragging, ownsPalmInspectCursor, discInteractionRetired;
    private int inspectArmedFrame = -1; private Vector3 inspectLastMouse; private Quaternion palmInspectRotation = Quaternion.identity;
    private Light palmInspectLight;
    private int palmPhaseCharges = PalmPhaseMaxCharges; private float palmPhaseRemaining; private bool palmPhaseActive;
    private Camera phaseSavedCamera; private bool phaseHadOrtho, phaseViewCaptured; private float phaseSavedOrthoSize;
    private static readonly Color InspectWarmLight = new Color(1f, 0.965f, 0.91f);

    public bool IsInspectingPalm { get { return inspectingPalm; } }
    public bool IsPlayerTwoDimensional { get { return palmPhaseActive; } }
    public bool IsPalmPhaseActive { get { return palmPhaseActive; } }
    public float PalmPhaseRemaining { get { return palmPhaseRemaining; } }
    public int PalmPhaseCharges { get { return palmPhaseCharges; } }
    public bool IsDiscInteractionRetired { get { return discInteractionRetired; } }

    private void RetireDiscInteraction()
    {
        if (discInteractionRetired) return; discInteractionRetired = true; InteractionRegistry.Unregister(this);
        var runner = PlayerRef.Root != null ? PlayerRef.Root.GetComponent<InteractionRunner>() : null; if (runner != null) runner.ForgetInteractionTarget(this);
        if (label != null) label.Text = "";
    }

    private void InteractCollapsedPalm()
    {
        if (exiting || collapsing || inspectingPalm || palmPhaseActive) return;
        bool already = false; if (!TryStorePalmCubeItem(out already)) { HintToast.Show("物品栏已满", 2f); return; }
        RetireDiscInteraction(); BeginPalmInspect();

    }

    private void BeginPalmInspect()
    {
        if (inspectingPalm || collapsing || palmPhaseActive || !HasStoredPalmCubeItem()) return;
        inspectingPalm = true; inspectDragging = false; holdingItem = false; inspectArmedFrame = Time.frameCount + 1;
        Transform extRoot = externalCube != null ? externalCube : transform; SetItemVisible(true); extRoot.localScale = Vector3.one * PalmInspectScale;
        Camera cam = PlayerRef.Camera; if (cam != null) palmInspectRotation = cam.transform.rotation * Quaternion.Euler(18f, 31f, -7f);
        EnsurePalmInspectLight(); if (palmInspectLight != null) { palmInspectLight.enabled = true; palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; palmInspectLight.range = 2.4f; }
        if (!ownsPalmInspectCursor) { UiCursorGate.Acquire(); ownsPalmInspectCursor = true; }
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true; AcquireInputLock(); UpdatePalmInspectPose();
    }

    private void TickPalmInspection()
    {
        if (!HasStoredPalmCubeItem()) { if (inspectingPalm) { ForceStopPalmInspect(); ReleaseInputLock(); } else if (palmPhaseActive) EndPalmPhase(null); return; }
        if (!inspectingPalm)
        {
            if (palmPhaseActive) TickPalmPhase();
            if (Input.GetKeyDown(KeyCode.F)) { ActivatePlayerTwoDimensional(); return; }
            if (Input.GetKeyDown(KeyCode.R)) BeginPalmInspect();
            return;
        }
        Camera cam = PlayerRef.Camera; if (cam == null) return;
        if (Time.frameCount >= inspectArmedFrame && Input.GetKeyDown(KeyCode.F)) { ActivatePlayerTwoDimensional(); return; }
        Vector3 mouse = Input.mousePosition; if (Input.GetMouseButtonDown(0)) { inspectDragging = true; inspectLastMouse = mouse; } if (!Input.GetMouseButton(0)) inspectDragging = false;
        if (inspectDragging) { Vector3 delta = mouse - inspectLastMouse; inspectLastMouse = mouse; const float dpp = 0.28f; palmInspectRotation = Quaternion.AngleAxis(-delta.x * dpp, cam.transform.up) * Quaternion.AngleAxis(delta.y * dpp, cam.transform.right) * palmInspectRotation; }
        bool closeKey = Time.frameCount >= inspectArmedFrame && Input.GetKeyDown(KeyCode.E);
        if (closeKey || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) { ClosePalmInspect(); return; }
        UpdatePalmInspectPose();
    }

    private void UpdatePalmInspectPose()
    {
        Camera cam = PlayerRef.Camera; if (cam == null) return; Transform extRoot = externalCube != null ? externalCube : transform;
        extRoot.position = cam.transform.position + cam.transform.forward * PalmInspectDistance; extRoot.rotation = palmInspectRotation; extRoot.localScale = Vector3.one * PalmInspectScale;
        if (palmInspectLight != null) { palmInspectLight.transform.position = extRoot.position - cam.transform.forward * 0.38f + cam.transform.right * 0.22f - cam.transform.up * 0.12f; palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; }
    }
    private void EnsurePalmInspectLight()
    {
        if (palmInspectLight != null) return; var go = new GameObject("CUBE-03_掌心魔方检视补光"); palmInspectLight = go.AddComponent<Light>(); palmInspectLight.type = LightType.Point; palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; palmInspectLight.range = 2.4f; palmInspectLight.shadows = LightShadows.None; palmInspectLight.enabled = false;
    }

    private void ClosePalmInspect()
    {
        if (!inspectingPalm) return; inspectingPalm = false; inspectDragging = false;
        if (ownsPalmInspectCursor) { ownsPalmInspectCursor = false; UiCursorGate.Release(); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        ReleaseInputLock(); HideStoredPalmVisual();
    }

    /// <summary>F功能入口：有活性则消耗1层，让玩家本身二维化8秒；激活中再按F提前解除。无活性仅提示，不启动相位。</summary>
    private void ActivatePlayerTwoDimensional()
    {
        if (palmPhaseActive) { EndPalmPhase(null); return; }
        if (palmPhaseCharges <= 0) { HintToast.Show("活性耗尽", 2f); return; }
        if (inspectingPalm) CloseInspectForPhase(); 
        palmPhaseCharges--; palmPhaseActive = true; palmPhaseRemaining = PalmPhaseDuration; BatterySystem.EnterDimensionalPhase(GetInstanceID()); BeginTwoDimensionalPlayerView();

    }

    private void CloseInspectForPhase()
    {
        inspectingPalm = false; inspectDragging = false;
        if (ownsPalmInspectCursor) { ownsPalmInspectCursor = false; UiCursorGate.Release(); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        ReleaseInputLock(); HideStoredPalmVisual();
    }

    private void BeginTwoDimensionalPlayerView() { DimensionalPlayerDecal.Show(); }
    private void EndTwoDimensionalPlayerView() { DimensionalPlayerDecal.Hide(); }

    private void TickPalmPhase()
    {
        if (!palmPhaseActive || inspectingPalm || GamePause.Paused) return;
        palmPhaseRemaining = Mathf.Max(0f, palmPhaseRemaining - Time.deltaTime);
        if (palmPhaseRemaining <= 0f) EndPalmPhase(null);
    }

    private void EndPalmPhase(string toast)
    {
        if (palmPhaseActive) { BatterySystem.ExitDimensionalPhase(GetInstanceID()); palmPhaseActive = false; }
        palmPhaseRemaining = 0f; EndTwoDimensionalPlayerView(); if (!inspectingPalm) HideStoredPalmVisual(); if (!string.IsNullOrEmpty(toast)) HintToast.Show(toast, 3f);
    }

    private void HideStoredPalmVisual()
    {
        Transform extRoot = externalCube != null ? externalCube : transform; SetItemVisible(false); extRoot.localScale = Vector3.one; extRoot.rotation = homeRotation; extRoot.position = homePosition;
        if (palmInspectLight != null) { palmInspectLight.enabled = false; palmInspectLight.color = InspectWarmLight; palmInspectLight.intensity = 1.15f; }
    }

    private void ForceStopPalmInspect()
    {
        if (palmPhaseActive) { BatterySystem.ExitDimensionalPhase(GetInstanceID()); palmPhaseActive = false; }
        palmPhaseRemaining = 0f; EndTwoDimensionalPlayerView();
        if (!inspectingPalm) return;
        inspectingPalm = false; inspectDragging = false;
        if (ownsPalmInspectCursor) { ownsPalmInspectCursor = false; UiCursorGate.Release(); }
        if (ownsInputLock) { ownsInputLock = false; PlayerInputGate.Set(hadLockBefore); }
        HideStoredPalmVisual();
    }

    private void DrawPlayerTwoDimensionalHud()
    {
        if (!palmPhaseActive || GamePause.Paused) return;
        float w = 292f, h = 42f, x = Screen.width - w - 24f, y = 82f; float k = Mathf.Clamp01(palmPhaseRemaining / PalmPhaseDuration);
        Color prev = GUI.color;
        GUI.color = new Color(0.015f, 0.075f, 0.105f, 0.88f); GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = new Color(0.20f, 0.90f, 0.96f, 0.95f); GUI.DrawTexture(new Rect(x, y, w, 2f), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x, y + h - 2f, w, 2f), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x, y, 2f, h), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x + w - 2f, y, 2f, h), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x + 2f, y + h - 8f, (w - 4f) * k, 4f), Texture2D.whiteTexture);
        GUI.color = new Color(0.86f, 0.98f, 1f, 1f); GUI.Label(new Rect(x + 12f, y + 9f, w - 24f, 26f), "二维化   " + palmPhaseRemaining.ToString("0.0") + "s"); GUI.color = prev;
    }

    private static Component FindInventoryComponent()
    {
        Transform pr = PlayerRef.Root; if (pr == null) pr = GameObject.Find("player")?.transform; if (pr == null) return null; foreach (var m in pr.GetComponents<Component>()) if (m != null && m.GetType().Name == "Inventory") return m; return null;
    }
    private static bool HasStoredPalmCubeItem() { var inv = FindInventoryComponent(); if (inv == null) return false; var p = inv.GetType().GetProperty("HasPalmCube"); return p != null && (bool)p.GetValue(inv, null); }
    private static bool TryStorePalmCubeItem(out bool already)
    {
        already = false; var inv = FindInventoryComponent(); if (inv == null) return false; var t = inv.GetType(); var p = t.GetProperty("HasPalmCube"); already = p != null && (bool)p.GetValue(inv, null); if (already) return true; var add = t.GetMethod("AddPalmCube"); return add != null && (bool)add.Invoke(inv, null);
    }
}
