using UnityEngine;

/// <summary>检修台仅保留本趟的作业状态。持有、掉落、回收仍走 Inventory。</summary>
[DisallowMultipleComponent, RequireComponent(typeof(MetroServiceRobot))]
public sealed partial class MetroWorkshop : MonoBehaviour
{
    public Transform tray, arm;

    static MetroWorkshop active;
    static bool Inside => WorldPresence.Current == "Metro" || WorldPresence.Current == MetroReverse.World;
    static bool Alive => PlayerRef.IsReady && (!BatterySystem.Instance || !BatterySystem.Instance.IsDead);
    static bool InService => active && Inside && Alive && !GameFlow.Switching;
    public static bool Busy => active && active.page != Page.Off;
    public static bool Shielded => InService && active.shieldUntil > Time.time && Inventory.Instance &&
                                    Inventory.Instance.HasSpecimenNamed(active.protectedName);
    public static bool IsShielded(string item) => Shielded && active.protectedName == item;
    public static bool Assisted => InService && active.assist;
    public static bool TryAssist()
    {
        if (GamePause.Paused || !Assisted) return false;
        active.assist = false;
        return true;
    }

    public bool Travelling => robot && robot.Travelling;
    public string LastReport { get; private set; }
    const float Duration = 90f, ScanSeconds = 1.45f;
    enum Page { Off, Home, Sample, Quote, Patrol }
    Page page;
    MetroServiceRobot robot;
    AudioSource feedback;
    AudioClip latch;
    int action, slot, route;
    Inventory.SpecimenEntry specimen;
    Inventory.ScrapEntry quote;
    GameObject sample;
    bool assist;
    string protectedName, message;
    float shieldUntil, scanStart, messageUntil;
    float Progress => Mathf.Clamp01((Time.time - scanStart) / ScanSeconds);

    void OnEnable()
    {
        active = this;
        robot = GetComponent<MetroServiceRobot>();
        robot.ConsoleRequested += Open;
        robot.ModuleMounted += CheckModule;
        if (arm) resting = arm.localPosition;
    }

    void OnDisable()
    {
        if (robot) {
            robot.ConsoleRequested -= Open;
            robot.ModuleMounted -= CheckModule;
        }
        ResetVisit();
        if (active == this) active = null;
    }

    void ResetVisit()
    {
        Close();
        if (Travelling) ReturnToDock();
        assist = false;
        shieldUntil = 0;
        protectedName = null;
        LastReport = null;
    }

    void Click()
    {
        if (!latch && robot.hall && robot.hall.TryGetComponent(out MetroField field)) latch = field.latch;
        if (!latch) return;
        if (!feedback) {
            feedback = gameObject.AddComponent<AudioSource>();
            feedback.playOnAwake = false;
            feedback.spatialBlend = .65f;
        }
        feedback.PlayOneShot(latch, .32f);
    }

    void Open()
    {
        if (!InService || Busy || Travelling || UiCursorGate.Active || !PlayerInputGate.CanAct ||
            GamePause.Paused || !Inventory.Instance) return;
        PlayerInputGate.Set(true);
        UiCursorGate.Acquire();
        MetroPacing.SetHandling(true);
        page = Page.Home;
        route = action = slot = 0;
        message = null;
        Click();
    }

    void Close()
    {
        if (page == Page.Off) return;
        ClearSample();
        page = Page.Off;
        MetroPacing.SetHandling(false);
        UiCursorGate.Release();
        PlayerInputGate.Set(false);
    }

    void Home(string note = null)
    {
        ClearSample();
        page = Page.Home;
        message = note;
        messageUntil = Time.time + 3;
    }

    void Update()
    {
        if (GamePause.Paused) return;
        if (!InService) {
            if (page != Page.Off || assist || Travelling || protectedName != null || LastReport != null)
                ResetVisit();
            return;
        }
        if (protectedName != null && !Shielded) { protectedName = null; shieldUntil = 0; }
        if (Travelling) { TickPatrol(); return; }
        if (page == Page.Off) return;
        if (!CanOperate()) { Close(); return; }
        if (Input.GetKeyDown(KeyCode.Backspace)) Back();
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) Command(-1);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) Command(1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Command(0);
    }

    bool CanOperate() => InService && robot.Ready && robot.hall.station.PlayerInZone && Inventory.Instance &&
                         (transform.position - PlayerRef.Root.position).sqrMagnitude <= 16f;

    public void Back()
    {
        if (GamePause.Paused || page == Page.Off) return;
        Click();
        if (page == Page.Home) Close();
        else Home();
    }

    public void Command(int direction)
    {
        if (GamePause.Paused || page == Page.Off || !CanOperate()) return;
        Click();
        if (direction != 0) {
            int d = direction < 0 ? -1 : 1;
            if (page == Page.Home) { action = (action+d+4)%4; message = null; }
            else if (page == Page.Patrol) route = 1-route;
            else SelectSample(d);
            return;
        }
        switch (page)
        {
            case Page.Home:
                switch (action) {
                    case 0: page = Page.Sample; SelectSample(0); break;
                    case 1:
                        if (Shielded) { Home("抑制仍在生效，未消耗废料。"); break; }
                        page = Page.Quote;
                        SelectSample(0);
                        break;
                    case 2:
                        Home(assist ? "夹爪已待命，每次仅能携带一次辅助。" : "夹爪已待命，下次解封电表或红伞时自动协助。");
                        assist = true;
                        break;
                    case 3: page = Page.Patrol; break;
                }
                break;
            case Page.Sample:
                if (Progress >= 1) Home();
                break;
            case Page.Quote:
                var inv = Inventory.Instance;
                if (!inv.TryReadCarried(slot, out var current, out var original) ||
                    current.name != specimen.name || original != sample || Shielded ||
                    !inv.SpendWorkshopMaterial(quote)) { Home("材料已变更，重新核对后再开始。"); break; }
                shieldUntil = Time.time + Duration;
                protectedName = current.name;
                CarryMonitor.BeginSuppression(protectedName);
                Home(protectedName + " · 已抑制 90 秒，离站或丢弃即失效。");
                break;
            case Page.Patrol:
                Close();
                Dispatch();
                break;
        }
    }

    void SelectSample(int d)
    {
        var inv = Inventory.Instance;
        int n = inv.SpecimenCount;
        if (n == 0) { Home("未检测到随身异常物，先带一件回来。"); return; }
        slot = (slot+d+n)%n;
        if (!inv.TryReadCarried(slot, out specimen, out sample)) { Home("未检测到样品。"); return; }
        if (page == Page.Quote && !inv.TryGetWorkshopMaterial(out quote)) {
            Home("需要一件普通废料。灭火器不能作耗材。"); return;
        }
        scanStart = Time.time;
        PrepareSample();
    }

    void CheckModule(MetroRobotPart part)
    {
        string status;
        switch (part.name) {
            case "Optics": status = MetroIncidents.ScanReport; break;
            case "Probe":
                status = Inventory.Instance && Inventory.Instance.TryReadCarried(0, out var first, out _)
                    ? first.name + "  /  " + Risk(first.name) : "未检测到随身样品。";
                break;
            case "Clamp": assist = true; status = "下次解封电表或红伞时自动协助一次。"; break;
            default: status = "履带已锁定。整机通电后可派往调度室或回廊。"; break;
        }
        HintToast.Show(part.partName + "已接通 · " + status, 4);
        Click();
    }

    static string Risk(string item)
    {
        switch (item) {
            case "空席来电": return "高风险  /  声源定位";
            case "逆走电表": return "中风险  /  局部电涌";
            case MetroReverse.Ticket: return "中风险  /  门禁回响";
            case MetroReverse.Rain: return "高风险  /  残留水迹";
            case "复读磁带": return "中风险  /  声音复现";
            default: return "风险未知  /  请送回收容台";
        }
    }

    string Behavior()
    {
        switch (specimen.name) {
            case "空席来电": return "断线后仍会响铃，暴露位置。响铃时按 T 可耗电静音。";
            case "逆走电表": return "在熄灯区域按 G，消耗 6 电量。灯组复明 15 秒，仅可放电一次。";
            case MetroReverse.Ticket: return "通电后前往 A 梯旁的 00 号门。先核对票面时间与失主。";
            case MetroReverse.Rain: return "按 V 撑伞遮住巡检光束，脚步仍会暴露位置。收伞后注意水迹。";
            case "复读磁带": return "反复倒带时，录音里的脚步声会越来越近。留意第三轨。";
            default: return string.IsNullOrWhiteSpace(specimen.flavor) ? "未能读取行为记录。" : specimen.flavor;
        }
    }
}
