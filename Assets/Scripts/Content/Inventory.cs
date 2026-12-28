using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局道具栏：管理门把手与异常物的持有数量。挂在常驻场景对象上。
/// 异物档案：拾取物自带档案（名/行为记录），随身携带→收容入账后进入收容数据库（图鉴）。
/// </summary>
public partial class Inventory : MonoBehaviour
{
    /// <summary>一件异常物的收容档案（图鉴条目）。</summary>
    public struct SpecimenArch
    {
        public string name;
        public string flavor;
    }

    /// <summary>
    /// 一件随身废料：图标键 / 显示名 / 兑换点数。
    /// 图标是 Resources/UI/Icons/ 下的文件名（如 "scrap"），物品栏按它加载。
    /// </summary>
    public struct ScrapEntry
    {
        public string icon;
        public string name;
        public int points;
        /// <summary>场景里那件废料物体（拾取时隐藏、丢出时原样放回；可能为空）。</summary>
        public GameObject source;
        /// <summary>灭火器剩余喷雾秒数（其它废料 0）。2026-12-16：灭火器可按住 F 喷雾灭火，喷完变空罐。</summary>
        public float charge;
        /// <summary>重量（kg）：越重移速越慢（2026-12-16 第 2 批，照致命公司废料属性）。</summary>
        public float weight;
        /// <summary>双手件：占 1 格但 HANDS FULL——选中时不能捡东西（切格与丢下正常，2026-12-16 第 2 批）。</summary>
        public bool twoHanded;
    }

    public static Inventory Instance { get; private set; }
    public static event System.Action<int> OnKnobChanged;
    /// <summary>(携带数, 已收容数)。异常物只有送进实验室收容台才从携带转已收容。</summary>
    public static event System.Action<int, int> OnSpecimenChanged;
    /// <summary>收容台入账时广播（本次入账件数）——结算演出等的订阅入口（当前无订阅方）。</summary>
    public static event System.Action<int> OnDeposit;

    [SerializeField] private int knobCapacity = 3;

    public int KnobCount { get; private set; }
    public int KnobCapacity { get { return knobCapacity; } }
    public int SpecimenCount { get; private set; }
    public int StoredSpecimenCount { get; private set; }

    /// <summary>随身废料件数（可回收杂物，无功能）。</summary>
    public int ScrapCount { get { return scrap.Count; } }

    /// <summary>
    /// 物品栏总格数（全域共用 5 格：道具 + 废料 + 异常物，合计 ≤ 本数）。
    /// 数字的唯一来源是 PlayerGear.SlotCount，这里只是转发。
    /// </summary>
    public int SlotCapacity { get { return PlayerGear.SlotCount; } }

    /// <summary>此刻占用的格数（道具占格 + 随身废料 + 随身异常物）。</summary>
    public int SlotsUsed { get { return PlayerGear.HeldGearCount + scrap.Count + pending.Count + (HasPalmCube ? 1 : 0); } }

    /// <summary>五格已满（再捡就超格）。</summary>
    public bool SlotsFull { get { return SlotsUsed >= PlayerGear.SlotCount; } }
    /// <summary>随身废料件数变化——收容台据此刷新提示。</summary>
    public static event System.Action<int> OnScrapChanged;

    // 随身档案队列（与 SpecimenCount 同步；瘫倒散失从队尾丢）
    private readonly List<SpecimenArch> pending = new List<SpecimenArch>();
    // 随身异常物的源物体（与 pending 一一对齐；丢出时把原物体放回世界）
    private readonly List<GameObject> pendingSources = new List<GameObject>();
    // 收容数据库（已入账，图鉴读）
    private readonly List<SpecimenArch> archive = new List<SpecimenArch>();
    // 随身废料：每件记录图标/名字/兑换点数（兑换时求和，物品栏按图标记显示）。瘫倒不散失。
    private readonly List<ScrapEntry> scrap = new List<ScrapEntry>();

    /// <summary>随身废料清单（物品栏绘制图标用）。</summary>
    public IReadOnlyList<ScrapEntry> Scraps { get { return scrap; } }

    /// <summary>收容数据库（已入账档案，图鉴用）。</summary>
    public IReadOnlyList<SpecimenArch> Archive { get { return archive; } }

    private void Awake()
    {
        // 销毁重复的**组件**而不是整个 GameObject——本脚本与 InventoryUI 同挂 player 预制件，
        // 早先写的 Destroy(gameObject) 会连带把玩家和上面的 UI 一起删掉。
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        dropOwnerId = GetInstanceID();
    }

    private void OnEnable() { CollapsePenalty.OnCollapseRestart += DropAllOnCollapse; }
    private void OnDisable() { CollapsePenalty.OnCollapseRestart -= DropAllOnCollapse; }

    /// <summary>
    /// 瘫倒 = 死亡（2026-12-16 第 2 批，照致命公司）：随身废料 + 异常物**全部掉在倒地位置**，
    /// 一件不留随身（可回头再捡）。已收容 / 已入账的不动；没有源物体的（测试加的）直接清掉。
    /// </summary>
    private void DropAllOnCollapse(bool returnedHome, Vector3 dropPoint)
    {
        int dropped = scrap.Count + pending.Count;
        if (dropped <= 0) return;

        for (int i = 0; i < scrap.Count; i++)
        {
            var e = scrap[i];
            ReturnToWorld(e.source, dropPoint + ScatterOffset(i) + Vector3.up * 0.15f,
                Quaternion.identity, ScatterVelocity(i), e.weight);
        }
        scrap.Clear();
        if (OnScrapChanged != null) OnScrapChanged(scrap.Count);

        for (int i = 0; i < pending.Count; i++)
        {
            GameObject src = i < pendingSources.Count ? pendingSources[i] : null;
            ReturnToWorld(src, dropPoint + ScatterOffset(i + 5) + Vector3.up * 0.15f,
                Quaternion.identity, ScatterVelocity(i + 5));
        }
        pending.Clear();
        pendingSources.Clear();
        SpecimenCount = pending.Count;
        NotifySpecimen();

        HintToast.Show("瘫倒——随身 " + dropped + " 件全部掉在了原地", 3.5f);
    }

    private static Vector3 ScatterOffset(int i)
    {
        float a = i * 137.5f * Mathf.Deg2Rad;      // 黄金角，摊成一圈不叠在一起
        float r = 0.45f + 0.2f * (i % 3);
        return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
    }

    private static Vector3 ScatterVelocity(int i)
    {
        float a = i * 1.7f;
        return new Vector3(Mathf.Cos(a) * 1.4f, 0.9f, Mathf.Sin(a) * 1.4f);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool AddKnob()
    {
        if (KnobCount >= knobCapacity) return false;
        KnobCount++;
        if (OnKnobChanged != null) OnKnobChanged(KnobCount);
        return true;
    }

    public bool TryTakeKnob()
    {
        if (KnobCount <= 0) return false;
        KnobCount--;
        if (OnKnobChanged != null) OnKnobChanged(KnobCount);
        return true;
    }

    /// <summary>异常物拾取物调用：随身收容一件异常物（档案可缺省，缺省显示"未登记异常物"）。</summary>
    public bool AddSpecimen(SpecimenArch arch) { return AddSpecimen(arch, null); }

    /// <summary>
    /// 异常物拾取物调用：收一件异常物。一格一件、同名只 1 件（异常物图标都是 floppy，
    /// 按图标会把多种异常物全判成同类——所以判重键用名字）。
    /// source = 场景里那件物体（拾取时隐藏、丢出时放回）。收不下（同名已有 / 五格已满）返回 false。
    /// </summary>
    public bool AddSpecimen(SpecimenArch arch, GameObject source)
    {
        if (HasSpecimenNamed(arch.name)) return false;
        if (SlotsFull) return false;
        SpecimenCount++;
        pending.Add(arch);
        pendingSources.Add(source);
        NotifySpecimen();
        return true;
    }

    /// <summary>随身是否已有同名异常物。</summary>
    public bool HasSpecimenNamed(string specimenName)
    {
        for (int i = 0; i < pending.Count; i++)
            if (pending[i].name == specimenName) return true;
        return false;
    }

    /// <summary>
    /// 这件实体是否已经在身上。判重只认源物件，不按图标或名字整类拦下——
    /// 五格一物一格，同图标的两件不同杂物当然可以各占一格（与《致命公司》废料一致）。
    /// </summary>
    public bool HasScrapFromSource(GameObject source)
    {
        if (source == null) return false;
        for (int i = 0; i < scrap.Count; i++)
            if (ReferenceEquals(scrap[i].source, source)) return true;
        return false;
    }

    /// <summary>
    /// 扫描上传图鉴（2026-12-16 第 2 批）：扫描波扫到的异常物不用等收容台入账，先记进图鉴。
    /// 返回 true = 新上传（图鉴里原来没有同名条目）；同名已存在返回 false。
    /// </summary>
    public bool UploadScanned(SpecimenArch arch)
    {
        if (string.IsNullOrEmpty(arch.name)) return false;
        for (int i = 0; i < archive.Count; i++)
            if (archive[i].name == arch.name) return false;
        archive.Add(new SpecimenArch { name = arch.name, flavor = arch.flavor ?? "" });
        return true;
    }

    /// <summary>废料拾取物调用：随身收一件杂物（无功能），一格一件、同一实体只收一次。</summary>
    public bool AddScrap(string icon, string displayName, int pointValue)
    {
        return AddScrap(icon, displayName, pointValue, null);
    }

    /// <summary>
    /// 废料拾取物调用：随身收一件杂物（无功能），带源物体（丢出时放回世界）。
    /// weight = 重量（kg，移速惩罚用）；twoHanded = 双手件（HANDS FULL）。
    /// 收不下（同类图标已有 / 五格已满）返回 false。
    /// </summary>
    public bool AddScrap(string icon, string displayName, int pointValue, GameObject source,
        float weight = 0f, bool twoHanded = false)
    {
        if (HasScrapFromSource(source)) return false;
        if (SlotsFull) return false;
        string iconKey = string.IsNullOrEmpty(icon) ? "scrap" : icon;
        scrap.Add(new ScrapEntry
        {
            icon = iconKey,
            name = displayName,
            points = Mathf.Max(1, pointValue),
            source = source,
            charge = iconKey == ExtinguisherIcon ? extinguisherSpraySeconds : 0f,
            weight = Mathf.Max(0f, weight),
            twoHanded = twoHanded
        });
        if (OnScrapChanged != null) OnScrapChanged(scrap.Count);
        return true;
    }

    /// <summary>兼容旧调用：不带图标时统一用默认废料图标。</summary>
    public bool AddScrap(int pointValue) { return AddScrap("scrap", "废料", pointValue); }

    // ── 丢出选中格（2026-12-16：拾取物物理化）────────────────────────
    // 与 HeldItem 同一套手感：按住右键，准心画蓄力圈，满 dropHoldTime 把选中格里
    // 那件废料 / 异常物丢回世界。只处理非道具格——道具的丢下仍归 HeldItem.Drop 管。

    [Header("丢出（废料 / 异常物）")]
    [Tooltip("长按右键多久算丢出（秒）。与 HeldItem 的 dropHoldTime 同值")]
    [SerializeField] private float dropHoldTime = 0.55f;
    [Tooltip("丢出后落在身前多远（米）")]
    [SerializeField] private float dropForward = 1.0f;
    [Tooltip("丢出后离地多高（米）")]
    [SerializeField] private float dropUp = 0.6f;
    [Tooltip("丢出时的前抛速度（米/秒）")]
    [SerializeField] private float dropSpeed = 4.5f;

    private float dropHeldSince = -1f;
    private int dropOwnerId;

    private void Update()
    {
        // 双手机制暂缓（2026-12-19 用户要求）：负重照常生效，HandsFull 一律不上报，
        // 桶/气罐等不再卡「不能捡东西」；字段与场景数据保留，恢复时改回 SelectedTwoHanded 即可。
        CarryLoad.Report(CarriedWeight, false);
        UpdateSpray();   // 灭火器喷雾（Inventory.Spray.cs）
        UpdateDrop();    // 长按右键丢出
    }

    /// <summary>随身负重（kg）：只算废料（异常物不计重）。</summary>
    public float CarriedWeight
    {
        get
        {
            float kg = 0f;
            for (int i = 0; i < scrap.Count; i++) kg += scrap[i].weight;
            return kg;
        }
    }

    /// <summary>选中格是不是双手件（HANDS FULL）。</summary>
    public bool SelectedTwoHanded
    {
        get
        {
            int local = PlayerGear.SelectedIndex - PlayerGear.HeldGearCount;
            return local >= 0 && local < scrap.Count && scrap[local].twoHanded;
        }
    }

    private void UpdateDrop()
    {
        // 暂停 / 指针被 UI 占用 / 指针没锁：清掉蓄力（与 HeldItem 同一套规矩）
        if (GamePause.Paused || UiCursorGate.Active || Cursor.lockState != CursorLockMode.Locked)
        {
            dropHeldSince = -1f;
            Crosshair.ClearHoldCharge(dropOwnerId);
            return;
        }

        if (!IsSelectedDroppable())
        {
            dropHeldSince = -1f;
            Crosshair.ClearHoldCharge(dropOwnerId);
            return;
        }

        if (Input.GetMouseButton(1))
        {
            if (dropHeldSince < 0f) dropHeldSince = Time.time;
            if (Time.time - dropHeldSince >= dropHoldTime)
            {
                dropHeldSince = -1f;
                DropSelected();
            }
            else
            {
                Crosshair.SetHoldCharge((Time.time - dropHeldSince) / dropHoldTime, dropOwnerId);
            }
        }
        else
        {
            dropHeldSince = -1f;
            Crosshair.ClearHoldCharge(dropOwnerId);
        }
    }

    /// <summary>选中格里是不是可丢出的东西（废料 / 异常物；道具格不归这里管）。</summary>
    private bool IsSelectedDroppable()
    {
        int local = PlayerGear.SelectedIndex - PlayerGear.HeldGearCount;
        if (local < 0) return false;
        return local < scrap.Count + pending.Count;
    }

    private void DropSelected()
    {
        int local = PlayerGear.SelectedIndex - PlayerGear.HeldGearCount;
        if (local < 0) return;
        DropSlot(local);
    }

    /// <summary>
    /// 把第 local 件「非道具随身物」（0 = 第一件废料，其后是异常物）丢回世界：
    /// 放回身前、恢复刚体与前抛速度，原物体 SetActive(true) 后靠自己的 OnEnable 重新登记交互。
    /// </summary>
    private bool DropSlot(int local)
    {
        var root = PlayerRef.Root;
        if (root == null) return false;

        Vector3 forward = root.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();

        // 从镜头/胸口高度往前丢，而不是从脚底刷出来；重物前抛速度更小、更沉。
        Vector3 pos = root.position + forward * dropForward + Vector3.up * dropUp;
        if (PlayerRef.Camera != null)
        {
            Transform cam = PlayerRef.Camera.transform;
            Vector3 camF = cam.forward;
            camF.y = 0f;
            if (camF.sqrMagnitude < 0.0001f) camF = forward;
            camF.Normalize();
            pos = cam.position + camF * dropForward - Vector3.up * dropUp;
        }
        Quaternion rot = Quaternion.LookRotation(forward, Vector3.up);

        if (local < scrap.Count)
        {
            var e = scrap[local];
            float heavy = Mathf.Clamp01(e.weight / 20f);
            Vector3 vel = forward * Mathf.Lerp(dropSpeed, dropSpeed * 0.6f, heavy)
                + Vector3.up * Mathf.Lerp(0.6f, 0.15f, heavy);
            scrap.RemoveAt(local);
            if (OnScrapChanged != null) OnScrapChanged(scrap.Count);
            ReturnToWorld(e.source, pos, rot, vel, e.weight);
            HintToast.Show("丢下「" + e.name + "」");
            return true;
        }

        local -= scrap.Count;
        if (local < pending.Count)
        {
            var arch = pending[local];
            GameObject src = local < pendingSources.Count ? pendingSources[local] : null;
            Vector3 vel = forward * dropSpeed + Vector3.up * 0.6f;
            pending.RemoveAt(local);
            if (local < pendingSources.Count) pendingSources.RemoveAt(local);
            SpecimenCount = pending.Count;
            NotifySpecimen();
            ReturnToWorld(src, pos, rot, vel);
            HintToast.Show("丢下「" + (string.IsNullOrEmpty(arch.name) ? "异常物" : arch.name) + "」");
            return true;
        }

        return false;
    }

    /// <summary>把物件放回世界（物理可拾，与 HeldItem.Drop 同一套路数）。</summary>
    private static void ReturnToWorld(GameObject go, Vector3 pos, Quaternion rot, Vector3 velocity, float weight = 0f)
    {
        if (go == null) return;
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.SetActive(true);

        if (go.GetComponent<Collider>() == null)
        {
            // 异常物一类没有碰撞体的物件：补一个盒，丢出去才不会穿过地板。
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(0.3f, 0.3f, 0.3f);
        }

        var scrapPickup = go.GetComponent<ScrapPickup>();
        if (scrapPickup != null) scrapPickup.NotifyReturnedToWorld();

        var body = go.GetComponent<Rigidbody>();
        if (body == null) body = go.AddComponent<Rigidbody>();
        float heavy = Mathf.Clamp01(weight / 20f);
        body.isKinematic = false;
        body.mass = Mathf.Max(1f, weight);
        body.drag = 0.05f;
        body.angularDrag = 0.7f;
        body.useGravity = true;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.velocity = velocity;
        body.angularVelocity = Random.insideUnitSphere * (1.4f + heavy * 2.2f);
        body.WakeUp();
    }

    /// <summary>
    /// 收容台第一段：把随身废料全部挪进箱内暂存（尚未换点数）。
    /// 必须等第二段结算才进账——「放进收容台后才有点数」。
    /// </summary>
    public int StageAllScrap()
    {
        if (scrap.Count <= 0) return 0;
        int n = scrap.Count;
        stagedScrap.AddRange(scrap);
        scrap.Clear();
        if (OnScrapChanged != null) OnScrapChanged(0);
        return n;
    }

    /// <summary>收容台第二段：箱内暂存废料换成分数，返回总点数；count 输出件数。</summary>
    public int TakeStagedScrap(out int count)
    {
        count = stagedScrap.Count;
        if (count == 0) return 0;
        int total = 0;
        for (int i = 0; i < stagedScrap.Count; i++) total += stagedScrap[i].points;
        stagedScrap.Clear();
        return total;
    }

    /// <summary>收容台调用：把随身携带的异常物全部转入已收容（带回实验室才算收益）。</summary>
    public int StoreAllSpecimens()
    {
        if (SpecimenCount <= 0) return 0;
        int n = SpecimenCount;
        StoredSpecimenCount += n;
        SpecimenCount = 0;
        for (int i = 0; i < pending.Count; i++)
            ContractSystem.NotifySpecimenDeposited(pending[i].name);
        archive.AddRange(pending);
        pending.Clear();
        pendingSources.Clear();
        NotifySpecimen();
        if (OnDeposit != null) OnDeposit(n);
        return n;
    }

    // ── 收容台两段式暂存（放入箱内 → 结算入账）──────────────────────────
    // 玩家把随身异常物「放进箱子」时，它们既不算随身、也不算已收容——挂在箱内等结算。
    // 这样瘫倒散失碰不到已放进箱子的货（箱子在实验室里，安全），
    // 而图鉴要等第二次按 E 演完开合动画才更新。
    private readonly List<SpecimenArch> staged = new List<SpecimenArch>();
    // 箱内暂存的废料：第一段放进箱子、第二段结算成点数
    private readonly List<ScrapEntry> stagedScrap = new List<ScrapEntry>();

    /// <summary>箱内暂存件数（放入后、结算前）。</summary>
    public int StagedCount { get { return staged.Count; } }

    /// <summary>箱内暂存的废料件数。</summary>
    public int StagedScrapCount { get { return stagedScrap.Count; } }

    /// <summary>箱内暂存总数（异常物 + 废料），提示文案用。</summary>
    public int StagedTotalCount { get { return staged.Count + stagedScrap.Count + (StagedPalmCube ? 1 : 0); } }

    /// <summary>箱内暂存的异常物件数。</summary>
    public int StagedSpecimenCount { get { return staged.Count; } }

    /// <summary>箱内暂存废料的票面总值（封盖结算前给玩家一个可预期的数）。</summary>
    public int StagedScrapValue
    {
        get
        {
            int total = 0;
            for (int i = 0; i < stagedScrap.Count; i++) total += stagedScrap[i].points;
            return total;
        }
    }

    /// <summary>随身废料此刻的账面总值（未入箱、未结算）。</summary>
    public int CarriedScrapValue
    {
        get
        {
            int total = 0;
            for (int i = 0; i < scrap.Count; i++) total += scrap[i].points;
            return total;
        }
    }

    /// <summary>箱内暂存档案（结算前的展示用）。</summary>
    public IReadOnlyList<SpecimenArch> Staged { get { return staged; } }

    /// <summary>收容台第一段：随身异常物全部挪进箱内暂存（尚未入账）。返回件数。</summary>
    public int StageAllSpecimens()
    {
        if (SpecimenCount <= 0) return 0;
        int n = SpecimenCount;
        staged.AddRange(pending);
        pending.Clear();
        pendingSources.Clear();
        SpecimenCount = 0;
        NotifySpecimen();
        return n;
    }

    /// <summary>收容台第二段：箱内暂存转入已收容（真正结算）。返回件数。</summary>
    public int CommitStaged()
    {
        if (staged.Count <= 0) return 0;
        int n = staged.Count;
        StoredSpecimenCount += n;
        for (int i = 0; i < staged.Count; i++)
            ContractSystem.NotifySpecimenDeposited(staged[i].name);
        archive.AddRange(staged);
        staged.Clear();
        NotifySpecimen();
        if (OnDeposit != null) OnDeposit(n);
        return n;
    }

    private void NotifySpecimen()
    {
        if (OnSpecimenChanged != null) OnSpecimenChanged(SpecimenCount, StoredSpecimenCount);
    }
}
