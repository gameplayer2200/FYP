#if UNITY_EDITOR || FYP_METRO_CHECK
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Windows-only review driver. Not compiled in regular players. No input injection.</summary>
public sealed partial class MetroPlayerCheck : MonoBehaviour
{
    const string Lab = "SpecimenLab";
    const string Station = "Metro";
    const int Slot = 3;
    string output;
    bool finished;
    int errors;
    float deadline;
    PlayerMovement Motor => PlayerRef.Root.GetComponent<PlayerMovement>();
    IInteractable Target => PlayerRef.Root.GetComponent<InteractionRunner>().Current;
    Inventory Bag => Inventory.Instance;

#if FYP_METRO_CHECK && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        if (!Environment.GetCommandLineArgs().Contains("-fypMetroCheck")) return;
        var host = new GameObject("Metro player checks");
        DontDestroyOnLoad(host);
        host.AddComponent<MetroPlayerCheck>();
    }
#endif

    void Awake()
    {
#if UNITY_EDITOR
        if (!SessionStateActive()) { enabled = false; return; }
        output = Path.GetDirectoryName(SaveSystem.SlotPath(Slot));
        var folder=LastService?"Library/MetroFinal":IsFourth?"Library/MetroPhase4":IsThird?"Library/MetroPhase3":IsSecond?"Library/MetroPhase2":"Library/MetroPhase1";
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder,"GameView.txt"),output);
        deadline = Time.realtimeSinceStartup+(LastService ? 500f : IsThird ? 320f : IsSecond ? 250f : 180f);
        Application.logMessageReceived += OnMessage;
        Note("Editor field preview " + output);
#else
        Application.runInBackground = true;
        output = Path.GetDirectoryName(SaveSystem.SlotPath(Slot));
        var parent = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Checks")) + Path.DirectorySeparatorChar;
        if (!output.StartsWith(parent, StringComparison.OrdinalIgnoreCase) || SaveSystem.HasAnySave)
        {
            Debug.LogError("Refusing to run outside a new check profile.");
            Application.Quit(3);
            enabled = false;
            return;
        }
        deadline = Time.realtimeSinceStartup + 345f;
        Application.logMessageReceived += OnMessage;
        Note("START " + Application.unityVersion + " " + SystemInfo.graphicsDeviceName + " " + output);
#endif
    }

    void OnDestroy() { Application.logMessageReceived -= OnMessage; }

    void OnMessage(string line, string trace, LogType kind)
    {
        if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert)
        {
            errors++;
            File.AppendAllText(Path.Combine(output, "faults.txt"), line + "\n" + trace + "\n");
        }
    }

    void Note(string line)
    {
        string msg = Time.realtimeSinceStartup.ToString("F2") + " " + line;
        File.AppendAllText(Path.Combine(output, "checks.txt"), msg + Environment.NewLine);
        Debug.Log("[MetroCheck] " + msg);
    }

    void Update()
    {
        if (finished) return;
        if (Time.realtimeSinceStartup > deadline) Finish(false, "timeout");
        if (!GameFlow.InMenu && !GameFlow.Switching && GamePause.Paused && !PlayerInputGate.Locked)
            GamePause.Set(false);
    }

    void Finish(bool success, string reason)
    {
        if (finished) return;
        finished = true;
        bool pass = success && errors == 0;
        Note((pass ? "PASS " : "FAIL ") + reason + " errors=" + errors);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit(pass ? 0 : 2);
#endif
    }

    void Require(bool valid, string msg)
    {
        if (!valid) { Finish(false, msg); throw new InvalidOperationException(msg); }
    }

    IEnumerator Until(Func<bool> condition, string label, float timeout = 12f)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!condition())
        {
            Require(Time.realtimeSinceStartup < end, label);
            yield return null;
        }
    }

    // Hidden player windows may never present a swap chain. Render the live player camera
    // into a fixed-size colour buffer instead. IMGUI and the screen-space HUD are excluded.
    const int Width = 1920, Height = 1080;
    static void Draw(Camera camera, RenderTexture target)
    {
        var prior = camera.targetTexture;
        var active = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
        }
        finally
        {
            camera.targetTexture = prior;
            RenderTexture.active = active;
        }
    }

    IEnumerator Shot(string name)
    {
        if (GameFlow.InMenu || !PlayerRef.Camera) yield break;
        yield return null;
        var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        var prior = RenderTexture.active;
        var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        try
        {
            Draw(PlayerRef.Camera, target);
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,Width,Height),0,0);
            pixels.Apply();
            // Avoid reporting a uniformly black or single-colour capture as evidence.
            var raw = pixels.GetRawTextureData<byte>();
            int lo=255, hi=0;
            for (int i=0; i<raw.Length; i+=93)
            {
                int value = raw[i]+raw[i+1]+raw[i+2];
                lo = Mathf.Min(lo, value / 3);
                hi = Mathf.Max(hi, value / 3);
            }
            Note($"Frame {name} range={lo}..{hi}");
            Require(hi-lo > 8, "flat capture " + name);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = prior;
            RenderTexture.ReleaseTemporary(target);
            Destroy(pixels);
        }
        yield return new WaitForSecondsRealtime(.35f);
    }

    void Pose(Vector3 pos, float yaw, float pitch)
    {
        Motor.TeleportTo(pos, Quaternion.Euler(0, yaw, 0));
        Motor.SetLook(yaw, pitch);
    }

    IEnumerator Aim(Transform point, Vector3 from, float raise = 0f)
    {
        Vector3 goal = point.position + Vector3.up * raise;
        var look = Quaternion.LookRotation(goal - (from + Vector3.up * 1.7f));
        Pose(from, look.eulerAngles.y, Mathf.DeltaAngle(0, look.eulerAngles.x));
        yield return new WaitForSecondsRealtime(.32f);
        // Re-aim after gravity settles the controller on the floor.
        var cam = PlayerRef.Camera.transform;
        look = Quaternion.LookRotation(goal - cam.position);
        Motor.SetLook(look.eulerAngles.y, Mathf.DeltaAngle(0, look.eulerAngles.x));
        yield return new WaitForSecondsRealtime(.35f);
    }

    void Use(Component expected)
    {
        Require(PlayerInputGate.CanAct && !GamePause.Paused && expected && Target as Component == expected,
            "target wanted " + expected + " actual " + Target + " at " + PlayerRef.Root.position);
        Note("Interact " + expected.name + " at " + PlayerRef.Root.position);
        Target.Interact(PlayerRef.Root.gameObject);
    }

    IEnumerator Take(GameObject item, Vector3 from, bool picture = false)
    {
        string label = item.name;
        var expected = item.GetComponents<MonoBehaviour>().First(c => c is IInteractable);
        int before = Bag.SlotsUsed;
        var effect = item.GetComponent<HardwareMotion>();
        if (effect && MetroHardwareReel.Enabled)
        {
            Pose(from, Quaternion.LookRotation(item.transform.position - from).eulerAngles.y + 90, 0);
            yield return MetroHardwareReel.Record(effect, output);
        }
        yield return Aim(item.transform, from);
        if (effect) yield return Shot("hardware-" + effect.kind);
        if (picture) yield return Shot("05-tape");
        if (expected is SpecimenPickup taped && Target is MetroDeck d && d.tape == taped) Use(d);
        else Use(expected);
        if (MetroField.Busy) yield return Inspect((SpecimenPickup)expected);
        yield return Until(() => Bag.SlotsUsed == before + 1, "pickup " + label, 2f);
    }

    IEnumerator Cross(bool enter)
    {
        var door = GameObject.Find(enter ? "anywhere-door-Metro" : "anywhere-door-Metro-A");
        var t = door.transform;
        var leaf = door.GetComponentInChildren<AnywhereDoor>();
        string destination = enter ? Station : Lab;
        Pose(t.position - t.forward * 1.2f + Vector3.up * .09f, t.eulerAngles.y, 0f);
        yield return new WaitForSecondsRealtime(.4f);
        if (!leaf.IsOpen) leaf.SetOpen(true, false);
        yield return new WaitForSecondsRealtime(2.85f);
        Require(leaf.IsOpen, "door did not open");
        if (enter && ContractSystem.CompletedCount == 0) yield return Shot("01-portal");
        Pose(t.position - t.forward * .18f + Vector3.up * .09f, t.eulerAngles.y, 0f);
        yield return Until(() => WorldStreamer.CurrentWorld == destination, "cross to " + destination);
        yield return new WaitForSecondsRealtime(.5f);
        Require(FindObjectsOfType<PlayerMovement>().Length == 1 && FindObjectsOfType<Inventory>().Length == 1,
            "multiple active players");
        Note("Arrived " + destination + " pos=" + PlayerRef.Root.position);
    }

    void CheckIcons(int expected)
    {
        var bar = GameObject.Find("InventoryCanvas");
        var icons = bar.GetComponentsInChildren<Image>(true).Where(x => x.name == "Icon").ToArray();
        int shown = icons.Count(x => x.sprite && x.color.a > .5f && x.isActiveAndEnabled);
        Require(icons.Length == 5 && shown == expected && Bag.SlotsUsed == expected, "HUD " + shown + " bag " + Bag.SlotsUsed);
        Note("HUD " + shown + "/5");
    }

    IEnumerator Settle(int count, int points)
    {
        var desk = FindObjectOfType<SpecimenDeposit>();
        var p = desk.GetInteractionPoint();
        yield return Aim(p, new Vector3(p.position.x,-1023.86f,p.position.z + 1.23f), .59f);
        int started = ContractSystem.CompletedCount;
        int pointsBefore = SalvageLedger.Points;
        var next = ContractSystem.Find(started == 0 ? "TH-001" : "TH-002");
        Require(next != null && !ContractSystem.IsCompleted(next) && !ContractSystem.IsReady(next), "eligible before deposit");
        Use(desk);
        yield return new WaitForSecondsRealtime(.6f);
        Require(Bag.StagedTotalCount == count && ContractSystem.CompletedCount == started && !ContractSystem.IsReady(next),
            "staged " + Bag.StagedTotalCount);
        int scrapValue = Bag.StagedScrapValue + Bag.StagedPalmCubeValue;
        if (started == 1) yield return Shot("07-deposit");
        var lid = desk.transform.Find("Chest_Armature/Root/Chest_Bottom/Chest_Top");
        Require(lid, "missing lid bone");
        var open = lid.localRotation;
        float swing = 0;
        Use(desk);
        yield return Until(() => {
            swing = Mathf.Max(swing, Quaternion.Angle(open, lid.localRotation));
            return Bag.StagedTotalCount == 0 && ContractSystem.CompletedCount > started;
        }, "settlement");
        Note($"Lid swing {swing:F1} deg, remaining {Quaternion.Angle(open, lid.localRotation):F1} deg");
        Require(swing > 25f && Quaternion.Angle(open, lid.localRotation) < 3f, "no lid motion");
        int bonus = MetroOrders.Active ? MetroOrders.Active.LastReward + MetroOrders.Active.LastBonus : 0;
        int reward = SalvageLedger.Points - pointsBefore - scrapValue - bonus;
        Require(reward == points, "expected payout " + points + " got " + reward);
        Require(ContractSystem.Evaluate() == 0, "double reward");
        Note("Auto verified " + points + " total=" + SalvageLedger.Points + " stored=" + Bag.StoredSpecimenCount);
    }

    IEnumerator Climb()
    {
        Pose(new Vector3(-23.85f,99.16f,135.51f),90, -22);
        yield return new WaitForSecondsRealtime(.4f);
        var cc = PlayerRef.Root.GetComponent<CharacterController>();
        Vector3 start = cc.transform.position;
        float stopAt = Time.realtimeSinceStartup + 10f;
        while (cc.transform.position.x < -5.6f)
        {
            float step = Mathf.Min(.05f,4f * Time.deltaTime);
            cc.Move(Vector3.right * step);
            Require(Time.realtimeSinceStartup < stopAt, "A stairs blocked at " + cc.transform.position);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(.45f);
        Note("A stairs " + start + " to " + cc.transform.position);
        Require(cc.transform.position.y > 108.7f, "wrong landing");
    }

    IEnumerator Robot()
    {
        var bot = FindObjectOfType<MetroServiceRobot>();
        var stand = bot.transform.position + bot.transform.forward * 2.12f + Vector3.up * .1f;
        Require(bot.modules.Length == 4 && bot.modules.All(m => !m.attached), "robot layout");
        yield return Aim(bot.core.transform, stand);
        Use(bot.core);
        if (MetroHardwareReel.Enabled) yield return MetroHardwareReel.Record(bot.optics.GetComponent<HardwareMotion>(), output);
        yield return Until(() => bot.Ready, "robot automatic assembly");
        yield return Shot("03-robot");
        yield return Aim(bot.optics.transform, stand);
        Use(bot.optics);
        yield return Until(() => !bot.optics.attached && !bot.Ready, "detach optics");
        yield return Aim(bot.optics.transform, stand);
        Use(bot.optics);
        yield return Until(() => bot.Ready, "manual reattach");
        Require(bot.modules.All(m => (m.transform.localPosition - m.socket).sqrMagnitude < .0001f),
            "module socket misalignment");
        Note("Robot 0 -> 4 -> 3 -> 4");
    }

    IEnumerator Power()
    {
        var cabinet = FindObjectOfType<PowerCabinet>();
        var breaker = FindObjectOfType<BreakerSwitch>();
        var wires = FindObjectsOfType<PowerWire>().OrderBy(w => w.transform.position.x).ToArray();
        Require(wires.Length == 3 && cabinet.HasUpstreamPower && !MetroBlackout.PowerRestored, "cabinet wiring");
        Require(PlayerGear.SelectedGearKey == PlayerGear.ItemKeyMultimeter, "meter not selected");
        foreach (var wire in wires)
        {
            yield return Aim(wire.transform, new Vector3(wire.transform.position.x,96.14f,32.13f));
            var nearest = PowerWire.NearestInRange(PlayerRef.Root.position);
            Require(nearest == wire, "out of reach " + wire.name + " nearest " + nearest);
            Note("In range " + wire.name + " at " + PlayerRef.Root.position);
        }
        foreach (var wire in wires)
        {
            yield return Aim(wire.transform, new Vector3(wire.transform.position.x,96.14f,32.13f));
            Require(wire == PowerWire.NearestInRange(PlayerRef.Root.position), "unexpected wire");
            wire.TestAndSelect();
            Require(cabinet.HasSelection, "wire not selected");
            yield return Aim(breaker.GetInteractionPoint(), new Vector3(-46.08f,96.14f,32.13f));
            float battery = BatterySystem.Instance.Battery;
            Use(breaker);
            yield return new WaitForSecondsRealtime(.85f);
            if (MetroBlackout.PowerRestored) break;
            Require(battery - BatterySystem.Instance.Battery >= 9.9f, "wrong connection penalty");
        }
        Require(MetroBlackout.PowerRestored, "no supply");
        Note("Power restored");
        yield return Shot("04-power");
    }

    IEnumerator Bench(bool below=false)
    {
        if(!below) Pose(new Vector3(-27.33f,99.14f,129.64f),106,-10);
        yield return new WaitForSecondsRealtime(1.5f);
        var samples = new float[360];
        var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        try
        {
            for (int i=-40; i<samples.Length; i++)
            {
                Draw(PlayerRef.Camera, target);
                yield return null;
                if (i >= 0) samples[i] = Time.unscaledDeltaTime * 1000f;
            }
        }
        finally { RenderTexture.ReleaseTemporary(target); }
        Array.Sort(samples);
        var camera = PlayerRef.Camera;
        var alloc = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f;
        var res = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong()/1048576f;
        Note($"BENCH offscreen {Width}x{Height} {QualitySettings.names[QualitySettings.GetQualityLevel()]} " +
             $"cam={camera.transform.position:F2} yaw={camera.transform.eulerAngles.y:F1} vSync={QualitySettings.vSyncCount} cap={Application.targetFrameRate} " +
             $"n={samples.Length} avg={samples.Average():F3}ms fps={1000f/samples.Average():F1} median={samples[180]:F3} p95={samples[341]:F3} worst={samples[359]:F3} " +
             $"allocated={alloc:F2}MiB reserved={res:F2}MiB");
        if(!below) yield return Shot("06-return");
    }

    MetroReverse station03;
    Vector3 Here(float x, float z,float y=.1f)=>station03.transform.TransformPoint(new Vector3(x,y,z));
    IEnumerator At(float x,float z,float yaw,float pitch,string shot,float y=.1f)
    {
        Pose(Here(x,z,y),yaw,pitch);
        yield return new WaitForSecondsRealtime(.42f);
        yield return Shot(shot);
    }
    IEnumerator Operate(MetroControl.Kind kind, Vector3 from)
    {
        var key=FindObjectsOfType<MetroControl>().Where(c=>c.action==kind)
            .OrderBy(c=>Vector3.Distance(from,c.transform.position)).First();
        yield return Aim(key.transform,from);
        Use(key);
        yield return new WaitForSecondsRealtime(.16f);
    }
    IEnumerator Walk(float x,float z)
    {
        var cc=PlayerRef.Controller;
        var limit=Time.realtimeSinceStartup+10;
        while(true){
            var delta=Here(x,z)-cc.transform.position;delta.y=0;
            if(delta.magnitude<.07f) break;
            cc.Move(delta.normalized*Mathf.Min(.066f,5.2f*Time.deltaTime));
            Require(Time.realtimeSinceStartup<limit,"walk blocked at "+cc.transform.position.ToString("F3")+" towards "+Here(x,z));
            yield return null;
        }
        yield return new WaitForSecondsRealtime(.18f);
        Note("Walk "+station03.transform.InverseTransformPoint(cc.transform.position).ToString("F2"));
    }

    IEnumerator Dual()
    {
        station03=MetroReverse.Active;
        Require(station03 && !station03.Entered && !station03.pickup.enabled,"resident 03");
        int trips=0;
        Action visited=()=>trips++;
        MetroBlackout.OnVisitBegin+=visited;
        var entry=new Vector3(-20.79f,99.14f,124.2f);
        Pose(new Vector3(-24.78f,99.14f,125.9f),90,-4);
        yield return new WaitForSecondsRealtime(.55f);
        yield return Shot("10-transfer");
        yield return ValidateTicket(true);
        yield return Until(()=>WorldPresence.Current==MetroReverse.World && !station03.Transiting,"story");
        Note("Story "+WorldPresence.Current);
        yield return Shot("11-claims");
        yield return Bench(true);
        yield return Operate(MetroControl.Kind.Receipt,Here(-1.02f,5.02f));
        yield return At(-2.93f,2.94f,20,-5,"12-rain");
        yield return At(1.56f,7.25f,27,4,"13-lockers");
        Require(station03.ReadReceipt, "receipt");
        Note("Claim "+station03.Line+" / "+station03.LockerNumber);
        yield return TryDoor(station03.LockerNumber);
        Require(!station03.Released,"early locker");
        int phantom = station03.LockerNumber==20? 17 : 20;
        yield return TryDoor(phantom);
        Require(station03.Echoing && !station03.Released,"false drawer");
        yield return ScreenShot("field-06-echo");
        yield return Until(()=>!station03.Echoing,"echo closes");
        Pose(Here(3.64f,8.37f),0,0);
        yield return Walk(1.43f,8.23f);
        yield return Walk(1.43f,21.79f);
        yield return At(1.4f,21.88f,-14,-6,"14-platform");
        Pose(Here(-.49f,24.12f),0,-10);
        yield return Walk(-.49f,33.27f);
        Require(PlayerRef.Root.position.y>3.32f,"bridge height");
        yield return Walk(-7.21f,33.27f);
        yield return At(-7.18f,33.23f,81,14,"15a-crossing",3.53f);
        yield return Walk(-7.21f,36.74f);
        yield return Operate(MetroControl.Kind.Record,Here(-7.21f,36.74f,3.53f));
        Require(station03.ReadRecord,"record");
        yield return At(-7.21f,35.36f,-21,-6,"15-bridge",3.53f);
        yield return Walk(-7.22f,47.11f);
        yield return Walk(-7.22f,54f);
        Require(Mathf.Abs(PlayerRef.Root.position.y)<.21f,"lower exit");
        yield return Walk(-7.25f,54.51f);
        yield return Walk(-10.32f,54.51f);
        yield return Walk(-10.32f,44.72f);
        yield return Walk(-7.46f,44.72f);
        yield return Walk(-7.46f,22.44f);
        yield return Operate(MetroControl.Kind.Shortcut,Here(-7.5f,22.44f));
        yield return Until(()=>station03.shutter.localPosition.y>4.4f,"shutter");
        yield return Walk(-7.5f,19.05f);
        yield return Walk(-7.48f,2.05f);
        yield return Walk(.12f,1.61f);
        yield return Operate(MetroControl.Kind.Outbound,Here(0,1.58f));
        yield return Until(()=>WorldPresence.Current==Station && !station03.Transiting,"clock");
        yield return TryLines();
        yield return Operate(MetroControl.Kind.Inbound,entry);
        yield return Until(()=>WorldPresence.Current==MetroReverse.World && !station03.Transiting,"ticket");
        Require(station03.Open && !station03.Released,"cross state");
        yield return TryDoor(station03.LockerNumber);
        Require(station03.Released,"unlock");
        yield return At(2.98f,7.31f,15,4,"13a-open");
        Require(Quaternion.Angle(station03.latch.localRotation,Quaternion.identity)>52,"latch motion");
        yield return Take(station03.umbrella,Here(-2.48f,5.01f));
        yield return Until(()=>station03.trolley.Hunting,"pursuit");
        var prev=station03.trolley.transform.position;
        yield return At(-1.21f,4.52f,91,9,"16-inspector");
        yield return Shield();
        if (MetroHardwareReel.Enabled)
            yield return MetroHardwareReel.Record(station03.trolley.GetComponent<HardwareMotion>(), output);
        else yield return new WaitForSecondsRealtime(.65f);
        Require(Vector3.Distance(prev,station03.trolley.transform.position)>.4f ||
            Vector3.Distance(prev,PlayerRef.Root.position)<2,"trolley stationary");
        yield return Operate(MetroControl.Kind.Shelter,Here(5,1.88f));
        yield return Until(()=>station03.trolley.FoundCover,"shelter");
        Require(station03.Hidden && !station03.trolley.Hunting,"shelter break");
        yield return Operate(MetroControl.Kind.Outbound,Here(0,1.6f));
        yield return Until(()=>WorldPresence.Current==Station && !station03.Transiting,"escape");
        Require(Bag.HasSpecimenNamed(MetroReverse.Rain) && !station03.umbrella.activeSelf,"unique reward");
        Note($"Dual 4 crossings newVisits={trips} duplicate={station03.umbrella.activeSelf}");
        Require(trips==0,"spurious station visit");
        MetroBlackout.OnVisitBegin-=visited;
    }

    IEnumerator ReverseResume()
    {
        // Exercise the same on-disk world snapshot as a menu continuation, without re-running the order.
        yield return Cross(true);
        FindObjectOfType<MetroBlackout>().RestoreAll();
        yield return ValidateTicket(false);
        yield return Until(()=>WorldPresence.Current==MetroReverse.World && !MetroReverse.Active.Transiting,"return on archive ticket");
        station03=MetroReverse.Active;
        Pose(Here(1.24f,12.25f),0,0);
        yield return new WaitForSecondsRealtime(.42f);
        var saved=PlayerRef.Root.position;
        Require(GameFlow.SaveNow() && SaveSystem.GetSummary(Slot).snapshot.world==MetroReverse.World,"save from 03");
        GameFlow.GoToMenu();
        yield return Until(()=>GameFlow.InMenu && !GameFlow.Switching && !GameFlow.MenuBooting,"menu after 03",60);
        yield return new WaitForSecondsRealtime(1);
        Require(GameFlow.LoadSavedGame(Slot),"read from 03");
        yield return Until(()=> !GameFlow.InMenu && !GameFlow.Switching && !GameFlow.RestorePending &&
            PlayerInputGate.CanAct && WorldPresence.Current==MetroReverse.World,"resume 03",55);
        yield return new WaitForSecondsRealtime(1);
        station03=MetroReverse.Active;
        Require(Vector3.Distance(saved,PlayerRef.Root.position)<.11f &&
            !station03.Open && !station03.Linked && !station03.Collected,"restore 03 reset");
        Note("Reverse save restore at "+PlayerRef.Root.position);
        var door=GameObject.Find("anywhere-door-Metro-A").GetComponentInChildren<AnywhereDoor>();
        yield return Operate(MetroControl.Kind.Outbound,Here(0,1.6f));
        yield return Until(()=>WorldPresence.Current==Station && !station03.Transiting,"egress after reset");
        door.Interact(PlayerRef.Root.gameObject);
        yield return Until(()=>door.IsOpen,"return door opens");
        Note("Return door stays available after restore (no extraction window)");
    }

    IEnumerator Start()
    {
#if UNITY_EDITOR
        if (enabled) yield return GameViewReview();
#else
        Require(SceneManager.GetActiveScene().name == "MainMenu" && SceneManager.sceneCountInBuildSettings >= 5,
            "incorrect entry");
        yield return Until(() => GameFlow.InMenu && !GameFlow.Switching && !GameFlow.MenuBooting, "menu", 85f);
        yield return new WaitForSecondsRealtime(1.2f);
        Note("MainMenu " + Screen.width + "x" + Screen.height);
        Require(FindObjectOfType<MainMenu>(), "MainMenu component");
        GameFlow.StartNewGame(Slot);
        yield return Until(() => !GameFlow.InMenu && !GameFlow.Switching && PlayerRef.IsReady &&
            PlayerInputGate.CanAct && WorldStreamer.CurrentWorld == Lab, "start", 55f);
        yield return new WaitForSecondsRealtime(3f);
        var hall = FindObjectOfType<MetroConcourse>();
        Require(hall && hall.ticket && hall.meter && hall.telephone, "Metro props lost");
        var shaders = new [] {"Custom/PortalPanelProj", "FYP/AimHighlight", "FYP/ScanHighlight",
            "FYP/ScanMatrix", "FYP/ScanWaveOverlay", "FYP/Metro/Station tiles",
            "FYP/Metro/Instrument", "FYP/Metro/Optical return"};
        foreach (string id in shaders)
        {
            var shader = Shader.Find(id);
            Require(shader && shader.isSupported, "missing shader " + id);
        }
        var devices = FindObjectsOfType<HardwareMotion>(true);
        Require(devices.Select(d => d.kind).Distinct().Count() == 6 && devices.Length == 6 &&
            devices.All(d => d.glints && d.spindle && d.optics && d.optics.shader.isSupported), "hardware bindings");
        Note("Hardware 6/6, shaders 8/8, loaded " + string.Join(",", Enumerable.Range(0,SceneManager.sceneCount)
            .Select(i => SceneManager.GetSceneAt(i).name)));
        var trail = FindObjectOfType<ChalkTrail>();
        var arrows = trail.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "粉笔箭头").ToArray();
        Require(arrows.Length > 1 && arrows.All(r => r.sharedMaterial && r.sharedMaterial.mainTexture &&
            r.sharedMaterial.shader.isSupported && r.sharedMaterial == arrows[0].sharedMaterial), "trail rendering");
        Note("Chalk arrows " + arrows.Length + " shared material " + arrows[0].sharedMaterial.shader.name);
        Require(ContractSystem.TotalCount == 5 && ContractSystem.CompletedCount == 0 &&
            ContractSystem.Find("TH-001") != null && ContractSystem.Find("TH-005") != null, "legacy tasks");
        yield return Cross(true);
        Require(Field && Field.canopy && Field.recordings.Length==3, "missing field hardware");
        Require(Bag.UploadScanned(new Inventory.SpecimenArch { name=MetroReverse.Ticket }) && !MetroField.TicketArchived,"scan-only passage");
        yield return Take(hall.ticket, new Vector3(-20.52f,99.10f,126.23f));
        yield return Climb();
        yield return Take(GameObject.Find("废料_防毒面具_隧道B"), new Vector3(-16.5f,108.99f,166.8f));
        yield return Take(GameObject.Find("废料_喇叭_上层东"), new Vector3(-5.5f,108.99f,173.88f));
        yield return new WaitForSecondsRealtime(.6f);
        CheckIcons(3);
        yield return Cross(false);
        yield return Settle(3,40);
        int supplements=MetroOrders.Active.LastBonus;
        Require(SalvageLedger.Points == 60 + supplements, "scrap value");
        Require(ContractSystem.IsCompleted(ContractSystem.Find("TH-001")) &&
            !ContractSystem.IsCompleted(ContractSystem.Find("TH-002")), "auto verify 1");
        yield return Cross(true);
        float closed = hall.shutter.position.y;
        yield return Take(GameObject.Find("道具_万用表"), new Vector3(-8.72f,108.94f,160.3f));
        Require(PlayerGear.SelectGear(PlayerGear.ItemKeyMultimeter), "no meter");
        yield return Aim(hall.upstream.transform, new Vector3(-6.45f,108.98f,158.98f), .09f);
        Use(hall.upstream);
        yield return Until(() => hall.upstream.IsClosed && hall.shutter.position.y > closed + 3f, "return route B");
        Pose(new Vector3(-7.2f,108.93f,135.51f),230,25);
        yield return new WaitForSecondsRealtime(.45f);
        yield return Shot("02-gallery");
        yield return Robot();
        yield return Take(hall.telephone, new Vector3(-16.87f,108.91f,117.15f));
        yield return Take(hall.meter, new Vector3(-64.41f,94.12f,104.22f));
        if (!hall.station.IsRestored) {
            Require(MetroPacing.PowerDip(12,PlayerRef.Root.position),"power transient");
            Require(Field.Relight() && !Field.Relight(),"temporary supply once");
            Note("Temporary power isolated, battery "+BatterySystem.Instance.Battery);
        }
        yield return Power();
        yield return Take(GameObject.Find("Specimen_复读磁带"), new Vector3(-45.90f,94.15f,140.42f), true);
        yield return Bench();
        CheckIcons(4);
        yield return Dual();
        CheckIcons(5);
        yield return Cross(false);
        yield return Settle(4,70);
        supplements+=MetroOrders.Active.LastBonus;
        yield return new WaitForSecondsRealtime(.6f);
        CheckIcons(1);
        Require(ContractSystem.CompletedCount == 2 && SalvageLedger.Points == 130 + supplements && Bag.StoredSpecimenCount == 5, "final progress");
        Pose(new Vector3(4.05f,-1023.92f,-4.65f),180,12);
        yield return new WaitForSecondsRealtime(.5f);
        var before = PlayerRef.Root.position;
        Require(GameFlow.SaveNow(), "save");
        GameFlow.GoToMenu();
        yield return Until(() => GameFlow.InMenu && !GameFlow.Switching && !GameFlow.MenuBooting, "return menu", 60f);
        yield return new WaitForSecondsRealtime(1.5f);
        Require(FindObjectOfType<MainMenu>() && SaveSystem.GetSummary(Slot).exists, "continue slot");
        Require(GameFlow.LoadSavedGame(Slot), "continue");
        yield return Until(() => !GameFlow.InMenu && !GameFlow.Switching && PlayerRef.IsReady && !GameFlow.RestorePending &&
            PlayerInputGate.CanAct && WorldStreamer.CurrentWorld == Lab, "resume", 50f);
        yield return new WaitForSecondsRealtime(3f);
        CheckIcons(1);
        float delta = Vector3.Distance(PlayerRef.Root.position, before);
        Require(delta < .06f && Mathf.Abs(Mathf.DeltaAngle(PlayerRef.Root.eulerAngles.y,180)) < .3f &&
            Mathf.Abs(Motor.LookPitch - 12) < .3f, "restore position " + delta);
        Require(Bag.StoredSpecimenCount == 5 && ContractSystem.CompletedCount == 2 &&
            SalvageLedger.Points == 130 + supplements && PlayerGear.HasMultimeter, "resume data");
        Note("Restored " + string.Join("/",Bag.Archive.Select(x=>x.name)) + " position error=" + delta);
        yield return Shot("09-resumed");
        yield return ReverseResume();
        Finish(true, "TH-001 + TH-002 + MetroReverse + resume");
#endif
    }
}
#endif
