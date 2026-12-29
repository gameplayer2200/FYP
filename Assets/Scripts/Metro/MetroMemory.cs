using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 一档一册。表里站共用一张草稿，穿归途门才装订。存的是失物签上的短句和调查标记，
/// 没有库存、拾取物引用、地点坐标、机关状态或可复领的奖励。
/// </summary>
[DisallowMultipleComponent]
public sealed class MetroMemory : MonoBehaviour
{
    [Serializable]
    sealed class Book
    {
        public int returns, outcome, leftOn, takenOn;
        public string left, place, taken;
        public bool stairsA, stairsB, below, lit;
        public List<string> marks = new List<string>();

        public void Add(string key)
        {
            if (!string.IsNullOrWhiteSpace(key) && key.Length <= 48 &&
                marks.Count < 64 && !marks.Contains(key)) marks.Add(key);
        }

        public Book Next()
        {
            // 保留最近一条失物和拾取记录。行为只记刚结束的一趟。
            return new Book {
                returns = returns + 1, outcome = outcome, marks = new List<string>(marks),
                left = left, leftOn = leftOn, place = place, taken = taken, takenOn = takenOn
            };
        }
    }

    static Book saved = new Book();
    static MetroMemory active;
    Book draft;
    static Book Current => active && active.draft != null ? active.draft : saved;
    // 整局替换时 WorldPresence 可能短暂保留旧世界，必须等装卸器确认。
    static bool InStation => WorldStreamer.CurrentWorld == WorldPresence.Current &&
        (WorldPresence.Current == "Metro" || WorldPresence.Current == MetroReverse.World);
    static bool Live => PlayerRef.IsReady && !GameFlow.InMenu && !GameFlow.Switching &&
        (!BatterySystem.Instance || (!BatterySystem.Instance.IsDead && !BatterySystem.Instance.IsRecovering));

    /// <summary>实验室里为下一趟，地铁里为本趟。读档和 00 号门不增加次数。</summary>
    public static int Visit => saved.returns + 1;
    public static bool Recognized => saved.returns > 0;
    public static Transform Trace => active ? active.trace : null;
    public static bool Knows(string key) => Current.marks.Contains(key);

    public static void Remember(string key)
    {
        if (!Live) return;
        if (InStation && active) active.Begin().Add(key);
        else if (WorldPresence.Current == GameFlow.HomeSceneName) Current.Add(key);
    }

    /// <summary>0 未决、1 实验室收容、2 归还、3 修复。一档只落定一次。</summary>
    public static int Outcome
    {
        get => Current.outcome;
        set
        {
            if (!Live || value < 1 || value > 3 || Outcome != 0) return;
            if (InStation && active) active.Begin().outcome = value;
            else if (WorldPresence.Current == GameFlow.HomeSceneName && value == 1) Current.outcome = value;
        }
    }

    sealed class Section : SaveSystem.ISaveSection
    {
        public string Key => "metroMemory";
        public string Capture() => JsonUtility.ToJson(saved);
        public void Reset()
        {
            if (active) active.End();
            saved = new Book();
        }
        public void Restore(string json)
        {
            Reset();
            JsonUtility.FromJsonOverwrite(json, saved);
            saved.returns = Mathf.Clamp(saved.returns, 0, 1000000);
            if (saved.outcome < 0 || saved.outcome > 3) saved.outcome = 0;
            var marks = saved.marks;
            saved.marks = new List<string>();
            if (marks != null) foreach (var key in marks) saved.Add(key);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        saved = new Book();
        active = null;
        SaveSystem.Register(new Section());
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
        // 比 WorldStreamer 首个 Tick 更早订阅。瘫倒通知可能在本帧内同时把世界改回实验室。
        CollapsePenalty.OnCollapseRestart -= Abort;
        CollapsePenalty.OnCollapseRestart += Abort;
    }

    static void Abort(bool returnedHome, Vector3 point)
    {
        if (active) active.End();
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        var bag = Inventory.Instance;
        if (bag && !bag.GetComponent<MetroMemory>()) bag.gameObject.AddComponent<MetroMemory>();
    }

    Inventory inventory;
    MetroIncidents station;
    float lightTime, nextSearch;
    void OnEnable()
    {
        active = this;
        inventory = GetComponent<Inventory>();
        WorldPresence.OnChanged += Travel;
        Inventory.OnScrapChanged += ScrapChanged;
        Inventory.OnSpecimenChanged += SpecimenChanged;
    }

    void OnDisable()
    {
        WorldPresence.OnChanged -= Travel;
        Inventory.OnScrapChanged -= ScrapChanged;
        Inventory.OnSpecimenChanged -= SpecimenChanged;
        End();
        if (active == this) active = null;
    }

    Book Begin()
    {
        if (draft == null)
        {
            draft = saved.Next();
            lightTime = 0;
            Snapshot();
        }
        if (WorldPresence.Current == MetroReverse.World) draft.below = true;
        return draft;
    }

    void Travel()
    {
        if (Live && InStation)
        {
            Begin();
            if (trace && WorldPresence.Current != "Metro") trace.gameObject.SetActive(false);
            return;
        }
        if (draft == null) return;
        if (Live && WorldPresence.Current == GameFlow.HomeSceneName && !GameFlow.RestorePending &&
            (!ExtractionClock.Armed || ExtractionClock.Remaining > 0))
        {
            ConfirmDrop();
            saved = draft; // 同步提交，早于 GameFlow 的回家自动存档。
        }
        End();
    }

    void End()
    {
        draft = null;
        cargo.Clear();
        dropped = null;
        if (trace) { trace.gameObject.SetActive(false); Destroy(trace.gameObject); }
        lines.Clear();
        if (slip) Destroy(slip);
        slip = null;
        trace = null;
        nextLine = 0;
        nextRead = 0;
    }

    // Inventory 的移除通知早于 ReturnToWorld。等源物件实际放回，排除检修耗材和收容台暂存。
    readonly List<(string title, GameObject source, bool scrap)> cargo =
        new List<(string, GameObject, bool)>(5);
    GameObject dropped;
    string droppedTitle, where;

    void Snapshot()
    {
        cargo.Clear();
        if (!inventory) return;
        for (int i = 0; i < inventory.ScrapCount; i++)
        {
            var e = inventory.Scraps[i];
            cargo.Add((e.name, e.source, true));
        }
        for (int i = 0; i < inventory.SpecimenCount; i++)
            if (inventory.TryReadCarried(i, out var entry, out var source))
                cargo.Add((entry.name, source, false));
    }

    void ScrapChanged(int count) => Changed(true);
    void SpecimenChanged(int count, int stored) => Changed(false);
    void Changed(bool scrap)
    {
        if (draft == null || !InStation || !Live || !inventory) return;
        ConfirmDrop();
        int delta = inventory.ScrapCount + inventory.SpecimenCount - cargo.Count;
        if (delta < 0)
        {
            foreach (var e in cargo)
            {
                if (e.scrap != scrap || !e.source || (scrap ? inventory.HasScrapFromSource(e.source)
                    : inventory.HasSpecimenNamed(e.title))) continue;
                dropped = e.source;
                droppedTitle = ShortName(e.title);
                where = Location(PlayerRef.Root.position);
                break;
            }
        }
        Snapshot();
        if (delta > 0)
        {
            int index = (scrap ? inventory.ScrapCount : cargo.Count) - 1;
            if (index >= 0 && index < cargo.Count)
            {
                draft.taken = ShortName(cargo[index].title);
                draft.takenOn = Visit;
            }
        }
    }
    static string ShortName(string title) => string.IsNullOrEmpty(title) ? "无名失物" :
        title.Length <= 12 ? title : title.Substring(0, 11) + "…";
    static string Location(Vector3 p) => WorldPresence.Current == MetroReverse.World ? "03 站台" :
        p.y > 107 ? "二楼" : p.y > 98 ? "换乘厅" : p.z < 105 ? "南端" : p.z > 140 ? "北口" : "站台";
    void ConfirmDrop()
    {
        if (dropped && dropped.activeSelf)
        {
            draft.left = droppedTitle;
            draft.leftOn = Visit;
            draft.place = where;
        }
        dropped = null;
    }

    void LateUpdate()
    {
        if (!InStation || GamePause.Paused || !Live) return;
        if (draft == null) Begin();
        if (dropped) ConfirmDrop();
        if (PlayerGear.FlashlightOn && (lightTime += Time.deltaTime) >= 8) draft.lit = true;
        if (WorldPresence.Current != "Metro") return;
        Vector3 p = PlayerRef.Root.position;
        if (p.y > 108.2f && p.x > -7.55f && p.x < -4.5f && p.z > 133.4f && p.z < 137.56f)
            draft.stairsA = true;
        if (p.y > 107 && p.x > -24.85f && p.x < -11.1f && p.z > 108 && p.z < 119.82f)
            draft.stairsB = true;
        if (!Recognized) return;
        if (!station)
        {
            if (Time.time < nextSearch) return;
            nextSearch = Time.time + 1f;
            station = FindObjectOfType<MetroIncidents>();
            if (!station) return;
        }
        if (!trace) Install();
        bool visible = !MetroIncidents.Occupied;
        if (trace && trace.gameObject.activeSelf != visible) trace.gameObject.SetActive(visible);
    }

    Transform trace;
    Mesh slip;
    AudioSource printer;
    int nextLine;
    float nextRead;
    readonly List<string> lines = new List<string>();

    void Install()
    {
        if (!station.bench || !station.metal) return;
        trace = new GameObject("南行站台 · 失物存根", typeof(MeshFilter), typeof(MeshRenderer)).transform;
        trace.SetParent(station.bench, false);
        trace.localPosition = new Vector3(-.938f, 1.264f, .459f);
        trace.localRotation = Quaternion.Euler(0, 0, -3.2f);
        trace.gameObject.layer = station.bench.gameObject.layer;
        slip = PrintSlip();
        trace.GetComponent<MeshFilter>().sharedMesh = slip;
        var paint = trace.GetComponent<MeshRenderer>();
        paint.sharedMaterial = station.metal;
        paint.shadowCastingMode = ShadowCastingMode.Off;
        trace.gameObject.AddComponent<MetroTraceMarker>().Bind("翻看 noname 的失物存根", Read);
        printer = trace.gameObject.AddComponent<AudioSource>();
        printer.playOnAwake = false;
        printer.spatialBlend = 1;
        printer.volume = .68f;
        lines.Clear();
        if (!string.IsNullOrEmpty(saved.left))
            lines.Add($"存根 {saved.leftOn:00} · noname 在{saved.place}放下「{saved.left}」。签收人也是你。");
        if (!string.IsNullOrEmpty(saved.taken))
            lines.Add($"底片 {saved.takenOn:00} · 你拿起「{saved.taken}」。镜头在你身后。");
        if (lines.Count == 0) lines.Add($"南行存根 {saved.returns:00} · noname 已离站。座位仍有重量。");
        if (saved.stairsA) lines.Add("你从 A 梯上楼。B 梯的录像里，你也在上楼。");
        else if (saved.stairsB) lines.Add("调度室的录像里，你走过了两次。一前一后。");
        if (saved.below) lines.Add("03 站台 · 撤离记录只有一份。候车人数没变。");
        if (saved.lit) lines.Add("镜头记录了你的手电光。第二束光，晚了半秒。");
        if (saved.outcome == 1) lines.Add("机体已经收容。请在归途门清点机体数量。");
        if (saved.outcome == 2) lines.Add("机体已经归还。失主栏又空了。");
        if (saved.outcome == 3) lines.Add("机体已经修复。自检记录里有两次心跳。");
        if (Visit >= 3) lines.Add("广播底稿 · 请 noname 前往失物招领处。不要带上另一位。");
    }

    void Read()
    {
        if (Time.time < nextRead || !Live || !trace || MetroIncidents.Occupied || draft == null) return;
        nextRead = Time.time + 1.2f;
        Remember("station.stub");
        string clipName = nextLine == 0 && Visit >= 3 ? "Duplicate" : "Slip";
        if (station.clips != null)
            foreach (var clip in station.clips)
                if (clip && clip.name == clipName) { printer.PlayOneShot(clip); break; }
        HintToast.Show(lines[nextLine], 5f);
        nextLine = (nextLine + 1) % lines.Count;
        trace.GetComponent<InteractionLabel>().Text = lines.Count > 1 ?
            $"翻看存根 · {nextLine + 1}/{lines.Count}" : "重读失物存根";
    }

    // 乘客挡板上的夹签。沿用检修机的顶点色材质，第四字节是表面工艺号。
    // 存根上的机体照是站务处按编号印出的像素头像，不读取或保存玩家画面。
    static Mesh PrintSlip()
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color32>();
        var faces = new List<int>();
        var ink = new Color32(18, 32, 37, 6);
        var paper = new Color32(202, 215, 200, 6);
        var edge = new Color32(123, 154, 163, 2);
        var alert = new Color32(224, 80, 37, 6);
        var cyan = new Color32(72, 220, 219, 1);
        // 独立薄片从墙面沿 -Z 叠印，单位为毫米。
        void Band(float x, float y, float z, float w, float h, Color32 c)
        {
            int k = vertices.Count;
            vertices.Add(new Vector3(x, y, -z) * .001f);
            vertices.Add(new Vector3(x, y + h, -z) * .001f);
            vertices.Add(new Vector3(x + w, y + h, -z) * .001f);
            vertices.Add(new Vector3(x + w, y, -z) * .001f);
            for (int j = 0; j < 4; j++) colors.Add(c);
            faces.Add(k); faces.Add(k+1); faces.Add(k+2);
            faces.Add(k); faces.Add(k+2); faces.Add(k+3);
        }
        Band(-259,-159,1,522,319,ink);
        Band(-252,-153,3,504,306,edge);
        Band(-245,-147,5,490,294,paper);
        Band(-244,-147,6,23,294,alert);
        for (int j = 0; j < 9; j++) Band(-239,-130+j*31,7,11,11,ink);
        Band(-202,30,6,427,2,ink);
        Band(-202,-76,6,427,4,ink);
        Band(-69,129,8,138,47,ink);
        Band(-60,141,9,120,28,edge);
        Band(-36,148,10,72,8,cyan);
        // 七行点阵，每行五位。左侧印 NONAME，右侧两位为安全离站次数的末两位。
        int[,] glyph = {
            {14,17,19,21,25,17,14},{4,12,4,4,4,4,14},{14,17,1,2,4,8,31},
            {30,1,1,14,1,1,30},{2,6,10,18,31,2,2},{31,16,16,30,1,1,30},
            {14,16,16,30,17,17,14},{31,1,2,4,8,8,8},{14,17,17,14,17,17,14},
            {14,17,17,15,1,1,14},{17,25,21,19,17,17,17},{14,17,17,17,17,17,14},
            {14,17,17,31,17,17,17},{17,27,21,21,17,17,17},{31,16,16,30,16,16,31}
        };
        int[] text = {10,11,10,12,13,14,saved.returns/10%10,saved.returns%10};
        for (int j = 0; j < text.Length; j++)
        for (int row = 0; row < 7; row++)
        for (int col = 0; col < 5; col++)
            if ((glyph[text[j],row] & (16 >> col)) != 0)
                Band(-197+j*49+(j<6?0:27)+8*col,99-8*row,10,7.6f,7.6f,j<6 ? ink : alert);
        Band(-202,-60,8,92,77,ink);
        if (Visit >= 3)
        {
            Band(-183,-46,10,54,48,edge);
            Band(-188,-24,11,64,16,cyan);
            Band(-168,-49,11,24,12,ink);
            if (Visit >= 4) Band(-194,-14,12,79,6,alert);
        }
        else
        {
            Band(-166,-9,10,20,12,paper);
            Band(-181,-46,10,50,35,paper);
            Band(-174,-46,11,5,35,edge);
        }
        for (int j = 0; j < 5; j++)
            Band(-91,7-15*j,8,309-(j*191+saved.returns*17)%129,6,ink);
        for (int j = 0; j < 67; j++)
            Band(-201+5*j,-129,8,1+(j*37+saved.returns)%4,34,ink);
        for (int j = 0; j < 4; j++) Band(157+17*j,-129,8,10,34,j==0 ? alert : ink);
        var mesh = new Mesh { name = "Metro · 失物存根" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
