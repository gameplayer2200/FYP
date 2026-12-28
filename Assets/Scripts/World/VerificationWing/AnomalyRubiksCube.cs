using UnityEngine;

/// <summary>独立可用的异常掌心魔方：E拾取入栏、R/拾取自动检视、左键拖动观赏。持有后（检视中或第一人称）按F消耗1层活性，把玩家本体二维化8秒；共3层。正交视野+HUD倒计时，Battery闸门隔离伤害和耗电，发条更夫不可见。可送收容台300点回收。</summary>
[DisallowMultipleComponent]
public class AnomalyRubiksCube : MonoBehaviour, IInteractable
{
    public const int DefaultMaxCharges = 3;
    public const float PhaseDuration = 8f;
    public const float TwoDimOrthoSize = 2.6f;
    [SerializeField] private Transform model;
    [SerializeField] private Light inspectLight;
    [SerializeField] private string itemLabel = "拾取异常掌心魔方";
    [SerializeField] private float interactionRange = 6.5f;
    [SerializeField] private float inspectDistance = 0.64f;
    [SerializeField] private float inspectScale = 4f;
    [SerializeField] private Color restingWarm = new Color(1f, 0.965f, 0.91f);
    [SerializeField] private float baseIntensity = 1.15f;
    private Renderer[] ownedRenderers; private InteractionLabel label;
    private Vector3 homePosition; private Quaternion homeRotation; private Vector3 homeScale; private Vector3 baseModelPos; private Quaternion baseModelRot; private Vector3 baseModelScale; private Vector3 baseLightLocal;
    private Vector3 lastMouse; private Quaternion inspectRotation = Quaternion.identity;
    private bool cached, inspecting, dragging, collected, ownsCursor, ownsInputLock, hadLockBefore;
    private int armedFrame = -1; private int phaseCharges = DefaultMaxCharges; private float phaseRemaining; private bool phaseActive;
    private Camera phaseSavedCamera; private bool phaseHadOrtho, phaseViewCaptured; private float phaseSavedOrthoSize;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }
    public bool IsCollected { get { return collected; } }
    public bool IsInspecting { get { return inspecting; } }
    public bool IsPlayerTwoDimensional { get { return phaseActive; } }
    public bool IsPhaseActive { get { return phaseActive; } }
    public int PhaseCharges { get { return phaseCharges; } }
    public int MaxPhaseCharges { get { return DefaultMaxCharges; } }
    public float PhaseRemaining { get { return phaseRemaining; } }

    private void Cache()
    {
        if (cached) return; cached = true;
        if (model == null) model = transform.Find("Model_26Cubies"); if (inspectLight == null) inspectLight = GetComponentInChildren<Light>(true);
        ownedRenderers = GetComponentsInChildren<Renderer>(true);
        homePosition = transform.position; homeRotation = transform.rotation; homeScale = transform.localScale;
        if (model != null) { baseModelPos = model.localPosition; baseModelRot = model.localRotation; baseModelScale = model.localScale; }
        if (inspectLight != null) { baseLightLocal = inspectLight.transform.localPosition; restingWarm = inspectLight.color; baseIntensity = inspectLight.intensity; }
        phaseCharges = DefaultMaxCharges;
    }
    private void Awake()
    {
        Cache(); label = GetComponent<InteractionLabel>(); if (label == null) label = gameObject.AddComponent<InteractionLabel>(); label.Text = itemLabel;
        var runner = PlayerRef.Root != null ? PlayerRef.Root.GetComponent<InteractionRunner>() : null; if (runner != null) runner.RelaxAimForCube(7.5f, 22f);
    }
    private void OnEnable() { if (!collected && Application.isPlaying) InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); if (inspecting || phaseActive) ForceClose(); }

    public void Interact(GameObject who)
    {
        if (collected || GamePause.Paused) return;
        bool already = false; if (!TryStoreInInventory(out already)) { HintToast.Show("物品栏已满", 2f); return; }
        collected = true; InteractionRegistry.Unregister(this); var runner = PlayerRef.Root != null ? PlayerRef.Root.GetComponent<InteractionRunner>() : null; if (runner != null) runner.ForgetInteractionTarget(this); if (label != null) label.Text = "";
        BeginInspect();
    }

    private void BeginInspect()
    {
        if (inspecting || phaseActive || !HasInventoryItem()) return; Cache(); Camera cam = PlayerRef.Camera; if (cam == null) return;
        inspecting = true; dragging = false; armedFrame = Time.frameCount + 1; SetVisible(true); transform.localScale = homeScale; inspectRotation = cam.transform.rotation * Quaternion.Euler(18f, 31f, -7f);
        if (inspectLight != null) { inspectLight.enabled = true; inspectLight.color = restingWarm; inspectLight.intensity = baseIntensity; inspectLight.range = 2.4f; }
        if (!ownsCursor) { UiCursorGate.Acquire(); ownsCursor = true; } Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        if (!ownsInputLock) { hadLockBefore = PlayerInputGate.Locked; ownsInputLock = true; PlayerInputGate.Set(true); }
        ApplyInspectPose();
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (collected && !HasInventoryItem()) { if (phaseActive) EndPhase(null); else if (inspecting) ForceClose(); return; }
        if (!collected || !HasInventoryItem()) return;
        if (!inspecting)
        {
            if (phaseActive) TickPhase();
            if (Input.GetKeyDown(KeyCode.F)) { TogglePlayerTwoDimensional(); return; }
            if (!phaseActive && Input.GetKeyDown(KeyCode.R)) BeginInspect();
            return;
        }
        Camera cam = PlayerRef.Camera; if (cam == null) return;
        if (Time.frameCount >= armedFrame && Input.GetKeyDown(KeyCode.F)) { ActivatePlayerTwoDimensional(); return; }
        Vector3 mouse = Input.mousePosition; if (Input.GetMouseButtonDown(0)) { dragging = true; lastMouse = mouse; } if (!Input.GetMouseButton(0)) dragging = false;
        if (dragging) { Vector3 delta = mouse - lastMouse; lastMouse = mouse; const float dpp = 0.28f; inspectRotation = Quaternion.AngleAxis(-delta.x * dpp, cam.transform.up) * Quaternion.AngleAxis(delta.y * dpp, cam.transform.right) * inspectRotation; }
        bool close = Time.frameCount >= armedFrame && Input.GetKeyDown(KeyCode.E);
        if (close || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) { CloseInspect(); return; }
        ApplyInspectPose();
    }

    /// <summary>F入口：激活时再按F提前解除；未激活则消耗1层让玩家二维化，耗尽后拒绝。</summary>
    public void TogglePlayerTwoDimensional()
    {
        if (phaseActive) { EndPhase(null); return; }
        ActivatePlayerTwoDimensional();
    }
    private void ActivatePlayerTwoDimensional()
    {
        if (phaseCharges <= 0) { HintToast.Show("活性耗尽", 2f); return; }
        if (inspecting) CloseInspectForPhase();
        phaseCharges--; phaseActive = true; phaseRemaining = PhaseDuration; BatterySystem.EnterDimensionalPhase(GetInstanceID()); BeginTwoDimensionalPlayerView();

    }
    private void CloseInspectForPhase()
    {
        inspecting = false; dragging = false;
        if (ownsCursor) { ownsCursor = false; UiCursorGate.Release(); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (ownsInputLock) { ownsInputLock = false; PlayerInputGate.Set(hadLockBefore); }
        HideStoredVisual();
    }
    private void BeginTwoDimensionalPlayerView() { DimensionalPlayerDecal.Show(); }
    private void EndTwoDimensionalPlayerView() { DimensionalPlayerDecal.Hide(); }

    private void ApplyInspectPose()
    {
        Camera cam = PlayerRef.Camera; if (cam == null || model == null) return; Vector3 basePos = cam.transform.position + cam.transform.forward * inspectDistance;
        transform.position = basePos; transform.rotation = inspectRotation; transform.localScale = homeScale; model.localPosition = baseModelPos; model.localRotation = baseModelRot; model.localScale = baseModelScale;
        if (inspectLight != null) { inspectLight.enabled = true; inspectLight.transform.position = basePos - cam.transform.forward * 0.38f + cam.transform.right * 0.22f - cam.transform.up * 0.12f; inspectLight.color = restingWarm; inspectLight.intensity = baseIntensity; inspectLight.range = 2.4f; }
    }
    private void TickPhase()
    {
        if (!phaseActive || inspecting || GamePause.Paused) return; phaseRemaining = Mathf.Max(0f, phaseRemaining - Time.deltaTime); if (phaseRemaining <= 0f) EndPhase(null);
    }
    private void CloseInspect()
    {
        if (!inspecting) return; inspecting = false; dragging = false;
        if (ownsCursor) { ownsCursor = false; UiCursorGate.Release(); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (ownsInputLock) { ownsInputLock = false; PlayerInputGate.Set(hadLockBefore); }
        HideStoredVisual();
    }
    private void EndPhase(string toast)
    {
        if (phaseActive) { BatterySystem.ExitDimensionalPhase(GetInstanceID()); phaseActive = false; }
        phaseRemaining = 0f; EndTwoDimensionalPlayerView(); if (!inspecting) HideStoredVisual(); if (!string.IsNullOrEmpty(toast)) HintToast.Show(toast, 3f);
    }
    private void HideStoredVisual()
    {
        SetVisible(false); transform.position = homePosition; transform.rotation = homeRotation; transform.localScale = homeScale;
        if (model != null) { model.localPosition = baseModelPos; model.localRotation = baseModelRot; model.localScale = baseModelScale; }
        if (inspectLight != null) { inspectLight.enabled = false; inspectLight.transform.localPosition = baseLightLocal; inspectLight.color = restingWarm; inspectLight.intensity = baseIntensity; inspectLight.range = 2.4f; }
    }
    private void ForceClose()
    {
        if (phaseActive) { BatterySystem.ExitDimensionalPhase(GetInstanceID()); phaseActive = false; } phaseRemaining = 0f; inspecting = false; dragging = false; EndTwoDimensionalPlayerView();
        if (model != null) { model.localPosition = baseModelPos; model.localRotation = baseModelRot; model.localScale = baseModelScale; }
        SetVisible(false); transform.position = homePosition; transform.rotation = homeRotation;
        if (inspectLight != null) { inspectLight.enabled = false; inspectLight.transform.localPosition = baseLightLocal; inspectLight.color = restingWarm; inspectLight.intensity = baseIntensity; inspectLight.range = 2.4f; }
        if (ownsCursor) { ownsCursor = false; UiCursorGate.Release(); } if (ownsInputLock) { ownsInputLock = false; PlayerInputGate.Set(hadLockBefore); }
    }
    private void SetVisible(bool visible) { if (ownedRenderers == null) return; foreach (var r in ownedRenderers) if (r != null) r.enabled = visible; }

    private void OnGUI()
    {
        if (!phaseActive || GamePause.Paused) return; float w = 292f, h = 42f, x = Screen.width - w - 24f, y = 82f; float k = Mathf.Clamp01(phaseRemaining / PhaseDuration); Color prev = GUI.color;
        GUI.color = new Color(0.015f, 0.075f, 0.105f, 0.88f); GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = new Color(0.20f, 0.90f, 0.96f, 0.95f); GUI.DrawTexture(new Rect(x, y, w, 2f), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x, y + h - 2f, w, 2f), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x, y, 2f, h), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x + w - 2f, y, 2f, h), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x + 2f, y + h - 8f, (w - 4f) * k, 4f), Texture2D.whiteTexture);
        GUI.color = new Color(0.86f, 0.98f, 1f, 1f); GUI.Label(new Rect(x + 12f, y + 9f, w - 24f, 26f), "二维化   " + phaseRemaining.ToString("0.0") + "s"); GUI.color = prev;
    }

    private static Component FindInventory()
    {
        Transform pr = PlayerRef.Root; if (pr == null) pr = GameObject.Find("player")?.transform; if (pr == null) return null; foreach (var m in pr.GetComponents<Component>()) if (m != null && m.GetType().Name == "Inventory") return m; return null;
    }
    private static bool HasInventoryItem() { var inv = FindInventory(); if (inv == null) return false; var p = inv.GetType().GetProperty("HasPalmCube"); return p != null && (bool)p.GetValue(inv, null); }
    private static bool TryStoreInInventory(out bool already)
    {
        already = false; var inv = FindInventory(); if (inv == null) return false; var type = inv.GetType(); var p = type.GetProperty("HasPalmCube"); already = p != null && (bool)p.GetValue(inv, null); if (already) return true; var add = type.GetMethod("AddPalmCube"); return add != null && (bool)add.Invoke(inv, null);
    }
}
