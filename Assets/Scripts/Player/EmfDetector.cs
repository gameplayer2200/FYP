using UnityEngine;

/// <summary>
/// 探索道具·扫描器（电磁场探测仪）：符合仪器模样的读数功能，不再扫描显形。
/// 选中它后按 F 开机；开机时读取附近最近异常源（<see cref="ScanTarget"/> 标记）的电磁强度，
/// 屏幕右侧显示四格信号条与档位，离得越近读数越高、蜂鸣越急，并持续小幅耗电。
/// 切走选中格、电量耗尽或电子幽灵吸取期间自动关机。
/// </summary>
[DisallowMultipleComponent]
public class EmfDetector : MonoBehaviour
{
    [SerializeField] private KeyCode toggleKey = KeyCode.F;
    [Tooltip("最远能读到信号的距离（米）")]
    [SerializeField] private float detectRange = 20f;
    [Tooltip("开机时每秒耗电")]
    [SerializeField] private float drainPerSecond = 0.25f;
    [SerializeField] private float beepMinInterval = 0.12f;
    [SerializeField] private float beepMaxInterval = 0.9f;

    private bool powered;
    private int level;
    private float beepTimer;
    private AudioSource beep;
    private AudioClip beepClip;

    public bool Powered { get { return powered; } }
    public int Level { get { return level; } }

    private void Update()
    {
        if (GamePause.Paused) return;
        bool selected = PlayerGear.SelectedGearKey == PlayerGear.ItemKeyEmfDetector &&
                        PlayerGear.IsHeld(PlayerGear.ItemKeyEmfDetector);
        var battery = BatterySystem.Instance;
        if (!selected || Afterimage07State.PowerDisabled || battery == null || battery.IsDead)
        {
            if (powered) SetPower(false);
            level = 0;
            return;
        }
        if (Input.GetKeyDown(toggleKey)) SetPower(!powered);
        if (!powered) { level = 0; return; }
        level = MeasureLevel();
        TickBeep();
    }

    private void SetPower(bool on)
    {
        powered = on;
        beepTimer = 0f;
        if (BatterySystem.Instance != null)
            BatterySystem.Instance.SetScannerDrain(powered ? drainPerSecond : 0f);
    }

    /// <summary>0 = 探测范围内没有信号源；1~4 = 由远及近的四档强度。</summary>
    private int MeasureLevel()
    {
        Vector3 origin = transform.position;
        float best = float.MaxValue;
        var all = ScanTarget.All;
        for (int i = 0; i < all.Count; i++)
        {
            var t = all[i];
            if (t == null || !t.isActiveAndEnabled) continue;
            float d = Vector3.Distance(origin, t.transform.position);
            if (d < best) best = d;
        }
        if (best > detectRange) return 0;
        if (best <= detectRange * 0.125f) return 4;
        if (best <= detectRange * 0.30f) return 3;
        if (best <= detectRange * 0.60f) return 2;
        return 1;
    }

    private void TickBeep()
    {
        if (level <= 0) { beepTimer = 0f; return; }
        beepTimer -= Time.deltaTime;
        if (beepTimer > 0f) return;
        EnsureBeep();
        if (beep != null && beepClip != null)
        {
            beep.pitch = 0.9f + level * 0.12f;
            beep.PlayOneShot(beepClip, 0.22f);
        }
        beepTimer = Mathf.Lerp(beepMaxInterval, beepMinInterval, (level - 1) / 3f);
    }

    private void EnsureBeep()
    {
        if (beep == null)
        {
            beep = gameObject.GetComponent<AudioSource>();
            if (beep == null) beep = gameObject.AddComponent<AudioSource>();
            beep.playOnAwake = false;
            beep.spatialBlend = 0f;
        }
        if (beepClip != null) return;
        const int rate = 22050;
        const float length = 0.07f;
        int samples = Mathf.RoundToInt(rate * length);
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = 1f - i / (float)samples;
            data[i] = Mathf.Sin(2f * Mathf.PI * 880f * t) * env * 0.6f;
        }
        beepClip = AudioClip.Create("EmfBeep", samples, 1, rate, false);
        beepClip.SetData(data, 0);
    }

    private void OnDisable()
    {
        if (powered) SetPower(false);
        level = 0;
    }

    private void OnGUI()
    {
        if (!powered || GamePause.Paused) return;
        float w = CrtTheme.Px(132f), h = CrtTheme.Px(52f);
        var r = new Rect(Screen.width - w - CrtTheme.Px(22f), Screen.height * 0.62f, w, h);
        CrtTheme.Panel(r);
        CrtTheme.Tracked(new Rect(r.x + CrtTheme.Px(10f), r.y + CrtTheme.Px(7f), w - CrtTheme.Px(20f), CrtTheme.Px(14f)),
            "EMF // 电磁读数", CrtTheme.DataStyle(9, CrtTheme.Done, TextAnchor.MiddleLeft), 1.2f, TextAnchor.MiddleLeft);
        Color on = level >= 4 ? CrtTheme.Danger : (level >= 3 ? CrtTheme.Warn : CrtTheme.Done);
        Color off = new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.35f);
        float barW = CrtTheme.Px(18f), barH = CrtTheme.Px(8f), gap = CrtTheme.Px(5f);
        float bx = r.x + CrtTheme.Px(10f), by = r.y + CrtTheme.Px(30f);
        for (int i = 0; i < 4; i++)
            CrtTheme.Fill(new Rect(bx + i * (barW + gap), by, barW, barH), i < level ? on : off);
        GUI.Label(new Rect(r.x + CrtTheme.Px(100f), by - CrtTheme.Px(4f), w - CrtTheme.Px(108f), CrtTheme.Px(16f)),
            level > 0 ? "L" + level : "--",
            CrtTheme.Style(10, level > 0 ? on : CrtTheme.InkDim, false, false, TextAnchor.MiddleRight));
    }
}
