using UnityEngine;

/// <summary>独立可用的异常魔方道具：按E拾取入栏→居中检视→左键拖动→F触发“逆熵回响”（消耗异常活性回充机体电量）→E/右键收起→R再取出→送收容台高价回收。不依赖关卡谜题控制器。</summary>
[DisallowMultipleComponent]
public class AnomalyRubiksCube : MonoBehaviour, IInteractable
{
    [Header("Model and presentation")]
    [SerializeField] private Transform model;
    [SerializeField] private Light resonanceLight;
    [SerializeField] private string itemLabel = "拾取异常掌心魔方";
    [SerializeField] private float interactionRange = 6.5f;
    [SerializeField] private float inspectDistance = 0.64f;
    [SerializeField] private float inspectScale = 4f;
    [Header("Anomaly resonance")]
    [SerializeField] private bool anomalyActive;
    [SerializeField] private float spinDegreesPerSecond = 72f;
    [SerializeField] private float wobbleDegrees = 19f;
    [SerializeField] private float hoverBaseMeters = 0.022f;
    [SerializeField] private float hoverSwingMeters = 0.028f;
    [SerializeField] private float scalePulse = 0.045f;
    [SerializeField] private Color violet = new Color(0.62f, 0.25f, 1f);
    [SerializeField] private Color teal = new Color(0.18f, 0.93f, 0.86f);
    [SerializeField] private Color restingWarm = new Color(1f, 0.965f, 0.91f);
    [SerializeField] private float baseIntensity = 1.15f;
    [Header("Anomalous utility — 逆熵回响")]
    [SerializeField] private int maxResonanceCharges = 3;
    [SerializeField] private float rechargePerResonance = 25f;

    private Renderer[] ownedRenderers;
    private InteractionLabel label;
    private Vector3 homePosition; private Quaternion homeRotation; private Vector3 homeScale;
    private Vector3 baseModelPos; private Quaternion baseModelRot; private Vector3 baseModelScale; private Vector3 baseLightLocal;
    private Vector3 inspectBasePos; private Quaternion inspectRotation = Quaternion.identity; private Vector3 lastMouse;
    private bool cached, inspecting, dragging, collected, ownsCursor, ownsInputLock, hadLockBefore;
    private int armedFrame = -1, resonanceCharges; private float t, totalRecharged;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }
    public bool IsCollected { get { return collected; } }
    public bool IsInspecting { get { return inspecting; } }
    public bool IsAnomalyActive { get { return inspecting && anomalyActive; } }
    public float AnomalyElapsed { get { return t; } }
    public float SpinDegrees { get { return t * spinDegreesPerSecond; } }
    public int ResonanceCharges { get { return resonanceCharges; } }
    public int MaxResonanceCharges { get { return maxResonanceCharges; } }
    public float TotalRecharged { get { return totalRecharged; } }

    private void Cache()
    {
        if (cached) return; cached = true;
        if (model == null) model = transform.Find("Model_26Cubies");
        if (resonanceLight == null) resonanceLight = GetComponentInChildren<Light>(true);
        ownedRenderers = GetComponentsInChildren<Renderer>(true);
        homePosition = transform.position; homeRotation = transform.rotation; homeScale = transform.localScale;
        if (model != null) { baseModelPos = model.localPosition; baseModelRot = model.localRotation; baseModelScale = model.localScale; }
        if (resonanceLight != null) { baseLightLocal = resonanceLight.transform.localPosition; restingWarm = resonanceLight.color; baseIntensity = resonanceLight.intensity; }
        resonanceCharges = Mathf.Max(0, maxResonanceCharges);
    }
    private void Awake()
    {
        Cache(); label = GetComponent<InteractionLabel>(); if (label == null) label = gameObject.AddComponent<InteractionLabel>(); label.Text = itemLabel;
        var runner = PlayerRef.Root != null ? PlayerRef.Root.GetComponent<InteractionRunner>() : null; if (runner != null) runner.RelaxAimForCube(7.5f, 22f);
    }
    private void OnEnable() { if (!collected && Application.isPlaying) InteractionRegistry.Register(this); }
    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        if (inspecting) ForceClose();
    }

    public void Interact(GameObject who)
    {
        if (collected || GamePause.Paused) return;
        bool already = false; if (!TryStoreInInventory(out already)) { HintToast.Show("物品栏已满或不可用 · 空出一格后才能收下异常掌心魔方", 3f); return; }
        collected = true; InteractionRegistry.Unregister(this);
        var runner = PlayerRef.Root != null ? PlayerRef.Root.GetComponent<InteractionRunner>() : null; if (runner != null) runner.ForgetInteractionTarget(this);
        if (label != null) label.Text = "";
        BeginInspect();
        HintToast.Show((already ? "重新取出异常掌心魔方" : "异常掌心魔方已收入物品栏") + " · 左键拖动观赏 · F逆熵回响 · E或右键收起", 4.8f);
    }

    private void BeginInspect()
    {
        if (inspecting || !HasInventoryItem()) return; Cache(); Camera cam = PlayerRef.Camera; if (cam == null) return;
        inspecting = true; dragging = false; anomalyActive = false; t = 0f; armedFrame = Time.frameCount + 1;
        SetVisible(true); transform.localScale = homeScale;
        inspectRotation = cam.transform.rotation * Quaternion.Euler(18f, 31f, -7f);
        if (resonanceLight != null) resonanceLight.enabled = true;
        if (!ownsCursor) { UiCursorGate.Acquire(); ownsCursor = true; }
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        if (!ownsInputLock) { hadLockBefore = PlayerInputGate.Locked; ownsInputLock = true; PlayerInputGate.Set(true); }
        ApplyPose(false);
    }

    private void Update()
    {
        if (GamePause.Paused) return;
        if (!inspecting) { if (collected && HasInventoryItem() && Input.GetKeyDown(KeyCode.R)) BeginInspect(); return; }
        if (!HasInventoryItem()) { ForceClose(); return; }
        Camera cam = PlayerRef.Camera; if (cam == null) return;
        if (Time.frameCount >= armedFrame && Input.GetKeyDown(KeyCode.F)) ToggleAnomaly();
        Vector3 mouse = Input.mousePosition;
        if (Input.GetMouseButtonDown(0)) { dragging = true; lastMouse = mouse; }
        if (!Input.GetMouseButton(0)) dragging = false;
        if (dragging)
        {
            Vector3 delta = mouse - lastMouse; lastMouse = mouse; const float degPerPx = 0.28f;
            inspectRotation = Quaternion.AngleAxis(-delta.x * degPerPx, cam.transform.up) * Quaternion.AngleAxis(delta.y * degPerPx, cam.transform.right) * inspectRotation;
        }
        if (anomalyActive) t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        bool close = Time.frameCount >= armedFrame && Input.GetKeyDown(KeyCode.E);
        if (close || Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) { CloseInspect(); return; }
        ApplyPose(true);
    }

    /// <summary>F键/外部调用：开共鸣时消耗一层活性并真实回充电量；关共鸣不返还已用的活性。</summary>
    public void ToggleAnomaly()
    {
        if (!inspecting) return; anomalyActive = !anomalyActive; t = 0f;
        if (anomalyActive)
        {
            var battery = BatterySystem.Instance;
            if (battery != null && !battery.IsDead && resonanceCharges > 0 && battery.Battery < battery.MaxBattery - 0.25f)
            {
                float before = battery.Battery; battery.Recharge(rechargePerResonance); float gained = Mathf.Max(0f, battery.Battery - before);
                if (gained > 0f) { resonanceCharges--; totalRecharged += gained; HintToast.Show("逆熵回响 · 电量 +" + Mathf.CeilToInt(gained) + "% · 剩余 " + resonanceCharges + "/" + maxResonanceCharges + " 层异常活性", 3f); }
            }
            else if (resonanceCharges <= 0) HintToast.Show("异常活性已耗尽 · 魔方仍在自转，但无法再回充电量", 2.8f);
            else if (battery != null && battery.Battery >= battery.MaxBattery - 0.25f) HintToast.Show("异常共鸣 · 电量已满，未消耗活性 · 余 " + resonanceCharges + "/" + maxResonanceCharges, 2.4f);
            else HintToast.Show("异常共鸣 · 它在自己转动", 2f);
        }
        else HintToast.Show("异常共鸣已平息", 2f);
        ApplyPose(false);
    }
    public void SetAnomalyActive(bool active) { if (anomalyActive != active) ToggleAnomaly(); }

    private void ApplyPose(bool activeAnimated)
    {
        Camera cam = PlayerRef.Camera; if (cam == null || model == null) return;
        inspectBasePos = cam.transform.position + cam.transform.forward * inspectDistance;
        transform.rotation = inspectRotation;
        if (anomalyActive)
        {
            transform.position = inspectBasePos + cam.transform.up * (hoverBaseMeters + hoverSwingMeters * Mathf.Sin(t * 3.1f));
            model.localPosition = baseModelPos;
            model.localRotation = Quaternion.AngleAxis(t * spinDegreesPerSecond, Vector3.up) * Quaternion.AngleAxis(Mathf.Sin(t * 1.9f) * wobbleDegrees, Vector3.right) * baseModelRot;
            model.localScale = baseModelScale * (1f + scalePulse * Mathf.Sin(t * 4.6f));
            if (resonanceLight != null)
            {
                resonanceLight.transform.position = transform.position - cam.transform.forward * 0.38f + cam.transform.right * 0.22f - cam.transform.up * 0.12f;
                resonanceLight.color = Color.Lerp(violet, teal, 0.5f + 0.5f * Mathf.Sin(t * 2.8f)); resonanceLight.intensity = baseIntensity + 0.6f * (0.5f + 0.5f * Mathf.Sin(t * 8.3f)); resonanceLight.range = 2.6f;
            }
        }
        else
        {
            transform.position = inspectBasePos;
            model.localPosition = baseModelPos; model.localRotation = baseModelRot; model.localScale = baseModelScale;
            if (resonanceLight != null)
            {
                resonanceLight.transform.position = transform.position - cam.transform.forward * 0.38f + cam.transform.right * 0.22f - cam.transform.up * 0.12f;
                resonanceLight.color = restingWarm; resonanceLight.intensity = baseIntensity; resonanceLight.range = 2.4f;
            }
        }
    }

    private void CloseInspect()
    {
        if (!inspecting) return; inspecting = false; dragging = false; anomalyActive = false; t = 0f; SetVisible(false);
        transform.position = homePosition; transform.rotation = homeRotation; transform.localScale = homeScale;
        if (model != null) { model.localPosition = baseModelPos; model.localRotation = baseModelRot; model.localScale = baseModelScale; }
        if (resonanceLight != null) { resonanceLight.enabled = false; resonanceLight.transform.localPosition = baseLightLocal; resonanceLight.color = restingWarm; resonanceLight.intensity = baseIntensity; resonanceLight.range = 2.4f; }
        ReleaseInspectionInput(); HintToast.Show("异常掌心魔方已收进物品栏 · 按 R 再次取出 · F可逆熵回响 · 收容台可高价回收", 3.8f);
    }
    private void ForceClose()
    {
        inspecting = false; dragging = false; anomalyActive = false; t = 0f; SetVisible(false);
        transform.position = homePosition; transform.rotation = homeRotation;
        if (model != null) { model.localPosition = baseModelPos; model.localRotation = baseModelRot; model.localScale = baseModelScale; }
        if (resonanceLight != null) { resonanceLight.enabled = false; resonanceLight.transform.localPosition = baseLightLocal; resonanceLight.color = restingWarm; resonanceLight.intensity = baseIntensity; }
        ReleaseInspectionInput();
    }
    private void ReleaseInspectionInput()
    {
        if (ownsCursor) { ownsCursor = false; UiCursorGate.Release(); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (ownsInputLock) { ownsInputLock = false; PlayerInputGate.Set(hadLockBefore); }
    }
    private void SetVisible(bool visible) { if (ownedRenderers == null) return; foreach (var r in ownedRenderers) if (r != null) r.enabled = visible; }

    // World程序集不直接引用Content：经玩家身上的Inventory组件调用珍品接口。
    private static Component FindInventory()
    {
        Transform pr = PlayerRef.Root; if (pr == null) pr = GameObject.Find("player")?.transform; if (pr == null) return null;
        foreach (var m in pr.GetComponents<Component>()) if (m != null && m.GetType().Name == "Inventory") return m;
        return null;
    }
    private static bool HasInventoryItem()
    {
        var inv = FindInventory(); if (inv == null) return false; var p = inv.GetType().GetProperty("HasPalmCube"); return p != null && (bool)p.GetValue(inv, null);
    }
    private static bool TryStoreInInventory(out bool already)
    {
        already = false; var inv = FindInventory(); if (inv == null) return false; var type = inv.GetType(); var p = type.GetProperty("HasPalmCube"); already = p != null && (bool)p.GetValue(inv, null); if (already) return true;
        var add = type.GetMethod("AddPalmCube"); return add != null && (bool)add.Invoke(inv, null);
    }
}
