using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class MetroField
{
    PlayerMovement motor;
    GameObject shield;
    Vector3 drip;
    Material dropsMaterial;
    readonly LineRenderer[] drops = new LineRenderer[12];
    readonly float[] ages = new float[12];
    float wet, lastDrop, span, blackout, nextRing = 32, nextBell, ringing, shieldRipple;
    bool open, spent, predicted;
    int drop;

    void ResetCarry()
    {
        if (motor) motor.ShieldRaised = false;
        if (shield) shield.SetActive(false);
        open = false;
        wet = ringing = blackout = span = 0;
        nextRing = 32;
        foreach (var r in drops) if (r) r.enabled = false;
    }
    static bool CanPay(float units)
    {
        if (BatterySystem.Instance && BatterySystem.Instance.Battery > units &&
            !BatterySystem.IsDimensionalPhaseActive && !Afterimage07State.Draining) return true;
        HintToast.Show("供能受限 · 机体需要保留 " + units + " 以上电量");
        return false;
    }
    public bool Relight()
    {
        if (!Has(Meter) || spent || GamePause.Paused || Busy || !PlayerInputGate.CanAct ||
            WorldPresence.Current != "Metro" || !CanPay(6)) return false;
        if (!MetroPacing.RestoreLocal(15, PlayerRef.Root.position)) {
            HintToast.Show("当前灯组无需供电 · 电表仍可使用"); return false;
        }
        BatterySystem.Instance.Drain(6);
        spent = true;
        Sound(latch);
        HintToast.Show("逆走电表已放电 · 灯组临时复明 15 秒");
        return true;
    }
    public void ToggleShield()
    {
        if (!Inside || !Has(MetroReverse.Rain) || Busy || !PlayerInputGate.CanAct ||
            GamePause.Paused || !PlayerRef.Camera || (station && (station.Transiting || station.Hidden))) return;
        if (!shield) {
            shield = new GameObject("逆雨红伞 · 遮光",typeof(MeshFilter),typeof(MeshRenderer));
            shield.transform.SetParent(PlayerRef.Camera.transform,false);
            shield.GetComponent<MeshFilter>().sharedMesh = canopy;
            var r = shield.GetComponent<MeshRenderer>();
            r.sharedMaterial = metal;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (!motor) motor = PlayerRef.Root.GetComponent<PlayerMovement>();
        SetCanopy(!open);
    }
    internal void LowerCanopy()
    {
        if(open) SetCanopy(false);
    }
    void SetCanopy(bool raised)
    {
        open=raised;
        motor.ShieldRaised = open;
        Sound(latch);
        if (open) {
            wet = 0;
            HintToast.Show("撑伞 · 巡检灯无法锁定，步速降低。脚步仍会暴露位置。", 3);
        } else {
            drip = PlayerRef.Root.position;
            wet = 6;
            lastDrop = 0;
            HintToast.Show("收伞 · 6 秒内会留下水迹", 2);
        }
    }
    void TickCarry()
    {
        blackout = Mathf.Max(0,blackout-Time.deltaTime);
        bool surface = WorldPresence.Current == "Metro";
        bool canUse = !Busy && PlayerInputGate.CanAct && !(station && (station.Transiting || station.Hidden));
        if (open && (!Has(MetroReverse.Rain) || (station && (station.Transiting || station.Hidden)))) {
            open = false;
            if (motor) motor.ShieldRaised = false;
        }
        if (canUse) {
            if (Input.GetKeyDown(KeyCode.V)) ToggleShield();
            if (Input.GetKeyDown(KeyCode.G)) Relight();
        }
        if (shield) {
            span = Mathf.MoveTowards(span,open ? 1 : 0,Time.deltaTime*3.7f);
            if (shield.activeSelf != (span > 0)) shield.SetActive(span > 0);
            if (span>0) {
                float lift = Mathf.SmoothStep(0,1,span);
                // 依据已设置的视角定位伞沿，保持中央视野畅通，不改相机参数。
                float h = Mathf.Tan(PlayerRef.Camera.fieldOfView * Mathf.Deg2Rad * .5f);
                float y = Mathf.Clamp(h * .432f - .307f, -.064f, .21f);
                float x = Mathf.Clamp(h * PlayerRef.Camera.aspect * .183f - .236f,-.14f,.17f);
                shield.transform.localPosition = new Vector3(x+(1-lift)*.54f,y+(lift-1)*.64f+.006f*Mathf.Sin(3*Time.time),0);
                shield.transform.localRotation = Quaternion.Euler(0,0,(lift-1)*63);
            }
        }
        if (wet>0 || drop>0) Water();
        if (station && !surface && station.Released && !station.Collected && station.ripple) {
            shieldRipple = Mathf.Repeat(shieldRipple + Time.deltaTime*.84f,1);
            station.ripple.localPosition = rippleOrigin + Vector3.up * (shieldRipple * .37f);
        }
        if (!surface || !canUse) return;
        if (MetroIncidents.Occupied || MetroWorkshop.IsShielded(Phone)) {
            if (ringing>0) { ringing=0; speaker.Stop(); }
            return;
        }
        if (Has(Phone)) {
            if (ringing > 0) {
                ringing -= Time.deltaTime;
                if (Input.GetKeyDown(KeyCode.T) && CanPay(2)) {
                    BatterySystem.Instance.Drain(2);
                    CarryMonitor.Silenced();
                    speaker.Stop();
                    ringing = 0;
                    HintToast.Show("线路静音 · " + MetroPacing.Forecast, 4);
                } else if (ringing <= 0) {
                    var here = PlayerRef.Root.position;
                    CarryMonitor.MissedCall();
                    NoiseBus.Emit(here, 1);
                    MetroPacing.ReportRing(here);
                    predicted = !predicted;
                    HintToast.Show(predicted ? "空席来电 · " + MetroPacing.Forecast : "听筒那头，也有一串脚步停下了。",4);
                }
            } else if ((nextRing -= Time.deltaTime) <= 0) {
                nextRing = Random.Range(38f,62f);
                ringing = 3.4f;
                Sound(ring,true);
            }
        } else {
            ringing = 0;
            if (hall.telephone.activeInHierarchy && Time.time>nextBell &&
                (hall.telephone.transform.position-PlayerRef.Root.position).sqrMagnitude<36) {
                nextBell = Time.time + 9;
                Sound(ring);
            }
        }
    }
    Vector3 rippleOrigin;
    void Water()
    {
        if (wet > 0) {
            wet -= Time.deltaTime;
            if (Time.time >= lastDrop && Physics.Raycast(PlayerRef.Root.position+Vector3.up*.35f,Vector3.down,
                    out var hit,1.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) {
                drip = hit.point + Vector3.up*.018f;
                int i = drop++ % drops.Length;
                if (!drops[i]) {
                    var line = drops[i] = new GameObject("逆雨 · 水迹").AddComponent<LineRenderer>();
                    line.transform.SetParent(transform,false);
                    line.useWorldSpace = false;
                    line.loop = true;
                    line.positionCount = 17;
                    line.sharedMaterial = InkMaterial();
                    line.startWidth = line.endWidth = .013f;
                    line.shadowCastingMode = ShadowCastingMode.Off;
                    for (int j=0;j<17;j++) {
                        float a = j*2*Mathf.PI/17;
                        line.SetPosition(j,new Vector3(.084f*Mathf.Cos(a),0,.115f*Mathf.Sin(a)));
                    }
                }
                drops[i].transform.position = drip;
                ages[i] = 0;
                drops[i].enabled = true;
                lastDrop = Time.time + .38f;
            }
        }
        for (int i=0;i<drops.Length;i++) {
            var r = drops[i];
            if (!r || !r.enabled) continue;
            ages[i] += Time.deltaTime / 3f;
            r.enabled = ages[i] < 1;
            r.transform.localScale = Vector3.one * (.48f+ages[i]);
            r.startColor = r.endColor = new Color(.49f,.87f,.91f,.58f*(1-ages[i]));
        }
    }
}
