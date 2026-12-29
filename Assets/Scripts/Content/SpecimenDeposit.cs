using UnityEngine;

/// <summary>
/// 实验室收容台（Prop_Chest）：**常态开盖**的两段式交互。
///
/// 语义（2026-10-27 定稿，替代早先「先开盖再收容」）：
///   · 常态 = 开盖。玩家带着异常物走过来，箱子已经敞着，不需要先「打开」；
///   · 第一段：按 E → 随身异常物全部**放进箱内**（可见地摆在箱里），此时尚未入账；
///   · 第二段：按 E → 演一遍**合盖 → 开盖**，箱内清空，随即把暂存转成数据值
///     （已收容计数 + 图鉴档案）。
///
/// 为什么要有「放进箱子」这一步而不是直接入账：玩家能看见自己带回的东西躺在箱子里，
/// 合盖那一下是「封存」的动作语义，开盖后箱子空了、数据涨了，反馈才闭环。
/// 暂存期间这批货既不算随身也不算已收容——瘫倒散失碰不到它们（箱子在实验室里）。
///
/// 可动部件从模型子物体按路径认领（Prop_Chest = Chest_Armature/Root/Chest_Bottom/Chest_Top），
/// 优先用模型自带的开合动画片段；找不到就当普通交互物，静默跳过、不报错。
/// 动画进行中忽略交互（busy 防重入）。
/// </summary>
public partial class SpecimenDeposit : MonoBehaviour, IInteractable
{
    [Tooltip("交互范围（米）。收容台是两段式操作（先开盖再收容），要求玩家真的站到箱前；\n调大会在箱子还离得远时就亮提示，反而让人以为站在哪儿都能收容。")]
    [SerializeField] private float interactionRange = 1.6f;

    [Header("骨骼动画（模型自带开合动画时填这里，优先于下面的角度插值）")]
    [Tooltip("开盖动画片段。填了就按片段采样驱动骨骼，忽略 lidOpenAngle。\nProp_Chest 用 FBX 内嵌的 Chest_Armature|Chest_Open。")]
    [SerializeField] private AnimationClip lidOpenClip;
    [Tooltip("合盖动画片段。填了就按片段采样驱动骨骼，忽略 lidOpenAngle。\nProp_Chest 用 FBX 内嵌的 Chest_Armature|Chest_Close。")]
    [SerializeField] private AnimationClip lidCloseClip;

    [Header("开关动画（角度 = 本地欧拉增量；仅在没有动画片段时生效）")]
    [Tooltip("盖子掀开角度（绕本地 X）。负值 = 朝后方掀开；0 = 不做动画")]
    [SerializeField] private float lidOpenAngle = -105f;
    [Tooltip("卡扣解锁外翻角度（绕本地 X，两扣同向）")]
    [SerializeField] private float claspOpenAngle = 60f;
    [SerializeField] private float lidMoveTime = 0.4f;    // 掀开/合上耗时（秒）
    [SerializeField] private float claspMoveTime = 0.18f; // 卡扣解锁/复位耗时（秒）
    [SerializeField] private float openHoldTime = 0.2f;   // 开盖到位后稍停（给反馈留时间）
    [Tooltip("结算演出：合盖「封存」后到再开盖之间的停顿（秒）。留一点时间让玩家意识到东西被封进去了。")]
    [SerializeField] private float settleHoldTime = 0.35f;

    [Header("可动部件（可留空：Awake 按名字认领）")]
    [Tooltip("盖子子物体的路径（相对箱体根，可用 A/B/C 形式跨层级）。\n留空或找不到时退回 caseup* 名字前缀匹配。\n换成 Prop_Chest 这类骨骼箱体时填 Chest_Armature/Root/Chest_Bottom/Chest_Top。")]
    [SerializeField] private string lidChildPath = "caseup_low";
    [Tooltip("卡扣名字前缀（两扣同向）。留空 = 该模型没有卡扣，跳过解锁动作。")]
    [SerializeField] private string claspNamePrefix = "caseop";
    [SerializeField] private Transform lid;
    [SerializeField] private Transform[] clasps;

    [Header("交互锚点（可留空：Awake 在箱体下部自动生成）")]
    [Tooltip("留空则自动生成 interaction_anchor 子物体。锚点要贴近玩家脚底高度，\n否则垂直偏置会吃掉水平触及半径（锚点 1.15 米高时 2.5 米范围只剩 2.26 米）。")]
    [SerializeField] private Transform interactionAnchor;
    [Tooltip("自动锚点相对箱体根的下沉量（本地单位；箱体根缩放约 1.4，故 0.4 ≈ 0.56 米）")]
    [SerializeField] private float anchorDrop = 0.4f;

    public float InteractionRange { get { return interactionRange; } }

    public Transform GetInteractionPoint()
    {
        // InteractionRunner 用「玩家脚底 → 锚点」的直线距离判范围。锚点在箱体顶部时，
        // 1.07 米的垂直偏置会把触及半径压掉约 0.24 米，玩家明明站在箱子前却选不中。
        // 把锚点下沉到箱体下部，垂直偏置降到约 0.5 米，水平触及半径才接近设定值。
        if (interactionAnchor != null) return interactionAnchor;
        return transform;
    }

    private bool busy;              // 动画进行中（防重入 / 防状态错乱）
    private InteractionLabel label; // 交互提示(可运行时改,让两段式有明确文案)
    private Quaternion lidClosedRot, lidOpenRot;
    private Quaternion[] claspClosedRot, claspOpenRot;
    private bool HasLidClip { get { return lidOpenClip != null && lidCloseClip != null; } }

    // 箱内可视化的暂存物（每件异常物一个小方块，摆在箱腔里）
    private readonly System.Collections.Generic.List<GameObject> stagedVisuals = new System.Collections.Generic.List<GameObject>();
    [Tooltip("箱内暂存物的摆放点（本地坐标，相对箱体根）。按顺序取用，不够用时循环复用并略微错位。\ny 要落在箱腔内部（箱口约 0.42，太矮会穿底、太高会浮在箱口上方）。")]
    [SerializeField] private Vector3[] stagedSlots = new Vector3[]
    {
        new Vector3(-0.32f, 0.26f, -0.10f),
        new Vector3(0.00f, 0.26f, -0.10f),
        new Vector3(0.32f, 0.26f, -0.10f),
        new Vector3(-0.16f, 0.26f, 0.14f),
        new Vector3(0.16f, 0.26f, 0.14f),
    };
    [Tooltip("箱内暂存小方块的边长（米）。")]
    [SerializeField] private float stagedItemSize = 0.16f;

    private void Awake()
    {
        lid = null;  // 强制清空,避免旧域/序列化残留干扰认领
        clasps = null;
        label = GetComponent<InteractionLabel>();
        AcquireParts();
        // Player 采样非 Legacy 骨骼片段必须有 Animator。无需控制器，沿用原来的手动采样时序。
        if (HasLidClip && (!lidOpenClip.legacy || !lidCloseClip.legacy) && !GetComponent<Animator>())
            gameObject.AddComponent<Animator>();
        // 常态是「开盖」，所以用开盖片段末帧把姿态校到打开位。
        // 场景里存的 rest 姿态不可信（Prop_Chest 的 rest 恰好是开着的，但换模型就未必）。
        if (HasLidClip && lidOpenClip.length > 0f) lidOpenClip.SampleAnimation(gameObject, lidOpenClip.length);
        EnsureAnchor();
        UpdateLabel();
    }

    private void OnEnable()
    {
        InteractionRegistry.Register(this);
        Inventory.OnSpecimenChanged += OnInventoryChanged;
        Inventory.OnScrapChanged += OnScrapChanged;
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        Inventory.OnSpecimenChanged -= OnInventoryChanged;
        Inventory.OnScrapChanged -= OnScrapChanged;
        // 禁用会掐断协程，busy 会永卡 true——这里自愈，下次 E 还能演
        StopAllCoroutines();
        busy = false;
    }

    /// <summary>随身/箱内件数变了就刷新提示文案（「放入异常物」↔「结算异常物」）。</summary>
    private void OnInventoryChanged(int carrying, int stored) { UpdateLabel(); }

    /// <summary>随身废料数变了也刷新（「回收废料」↔「收容台（空）」）。</summary>
    private void OnScrapChanged(int carried) { UpdateLabel(); }

    /// <summary>
    /// 确保交互锚点存在。锚点做成子物体而不是运行时 Vector3，是为了让
    /// InteractionRunner 的 GetInteractionPoint().position 直接可用，
    /// 且能在 Scene 视图里看到、需要时可手动挪。
    /// </summary>
    private void EnsureAnchor()
    {
        if (interactionAnchor != null) return;
        var found = transform.Find("interaction_anchor");
        if (found != null) { interactionAnchor = found; return; }
        var go = new GameObject("interaction_anchor");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -anchorDrop, 0f);   // 负值 = 往下沉
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        interactionAnchor = go.transform;
    }

    /// <summary>
    /// 按当前状态刷新交互提示。
    /// 箱内空且身上有货 → 「放入异常物」；箱内有货 → 「结算异常物」；
    /// 箱内空且身上也没货 → 「收容台（空）」。
    /// </summary>
    private void UpdateLabel()
    {
        if (label == null) return;
        var inv = Inventory.Instance;
        int staged = inv != null ? inv.StagedTotalCount : 0;
        int carrying = inv != null ? inv.SpecimenCount + inv.ScrapCount + (inv.HasPalmCube ? 1 : 0) : 0;
        if (staged > 0) label.Text = "合盖清点（" + staged + "）";
        else if (carrying > 0) label.Text = "放入回收物（" + carrying + "）";
        else label.Text = "收容台 · 空";
    }

    public void Interact(GameObject player)
    {
        if (busy) { HintToast.Show("收容台正在处理"); return; }   // 动画中:给反馈而非静默忽略

        var inv = Inventory.Instance;
        if (inv == null) return;

        if (inv.StagedTotalCount > 0)
        {
            // 第二段：箱里有货 → 合盖（封存）→ 开盖（揭晓）→ 结算成数据值/点数。
            StartCoroutine(SettleRoutine());
            return;
        }

        // 第一段：箱内空 → 把随身异常物与废料一起放进箱子（此时还不给点数）。
        if (inv.SpecimenCount <= 0 && inv.ScrapCount <= 0 && !inv.HasPalmCube)
        {
            HintToast.Show("箱底空着 · 层域里还有能带走的东西", 2.5f);
            return;
        }
        int nSpec = inv.StageAllSpecimens();
        int nScrap = inv.StageAllScrap();
        bool nPalm = inv.StagePalmCubeForRecycle();
        int total = nSpec + nScrap + (nPalm ? 1 : 0);
        SpawnStagedVisuals(nSpec, nScrap + (nPalm ? 1 : 0));

        // 入箱即给本批票据：几件杂物、几件异常物、封盖后能折多少点，不必等结算才知道。
        int value = inv.StagedScrapValue + inv.StagedPalmCubeValue;
        string receipt = "入箱 " + total + " 件";
        if (nPalm) receipt = "入箱 " + total + " 件 · 含高价异常珍品掌心魔方（+" + inv.StagedPalmCubeValue + " 点）";
        else if (nScrap > 0 && nSpec > 0) receipt = "入箱 " + nScrap + " 件杂物 · " + nSpec + " 件异常物";
        else if (nScrap > 0) receipt = "入箱 " + nScrap + " 件杂物";
        else if (nSpec > 0) receipt = "入箱 " + nSpec + " 件异常物";
        receipt += value > 0 ? " · 待核 +" + value + " 点" : " · 待封存";
        HintToast.Show(receipt, 3f);
    }

    // ─────────────────────────────────────────────────────────────
    // 结算演出：合盖（封存）→ 停顿 → 开盖（揭晓）→ 清空箱内 → 转数据值。
    // 卡扣扣在盖子前沿上,先掀盖会被扯住——开合顺序不能反。
    // ─────────────────────────────────────────────────────────────
    private System.Collections.IEnumerator SettleRoutine()
    {
        busy = true;

        // 合盖（封存）
        yield return CloseLidStep();
        UpdateLabel();

        yield return new WaitForSeconds(settleHoldTime);   // 「封存」停顿

        // 开盖（揭晓）
        yield return OpenLidStep();

        // 合盖期间仍能穿门。已经离开实验室时保留暂存，避免跨世界提交但丢失交付奖励。
        if (WorldPresence.Current != gameObject.scene.name)
        {
            busy = false;
            UpdateLabel();
            yield break;
        }

        // 揭晓：箱内清空 + 结算入账。**点数只在这一步产生**（放进箱子时不给）。
        ClearStagedVisuals();
        var inv = Inventory.Instance;
        int n = inv != null ? inv.CommitStaged() : 0;
        int scrapCount = 0;
        int pts = inv != null ? inv.TakeStagedScrap(out scrapCount) : 0;
        int palmPts = inv != null ? inv.TakeStagedPalmCubeValue() : 0;
        int totalPts = pts + palmPts; int recycledItems = scrapCount + (palmPts > 0 ? 1 : 0);
        if (totalPts > 0) SalvageLedger.AddSalvage(recycledItems, totalPts);
        ContractSystem.NotifySalvageRecycled(recycledItems, totalPts);

        if (palmPts > 0)
        {
            string receipt = "清点回执 // 异常掌心魔方 ×1 → +" + palmPts + " 点（高价珍品）";
            if (scrapCount > 0) receipt += " · 杂物 ×" + scrapCount + " → +" + pts + " 点";
            if (n > 0) receipt += " · 异常物 ×" + n + " 已入档";
            HintToast.Show(receipt + " · 结余 " + SalvageLedger.Points + " 点", 5f);
        }
        else if (n > 0 && pts > 0)
            HintToast.Show("清点回执 // 杂物 ×" + scrapCount + " · 异常物 ×" + n + " → +" + pts
                           + " 点 · 结余 " + SalvageLedger.Points, 4f);
        else if (pts > 0)
            HintToast.Show("清点回执 // 杂物 ×" + scrapCount + " → +" + pts
                           + " 点 · 结余 " + SalvageLedger.Points, 3.5f);
        else if (n > 0)
            HintToast.Show("入档回执 // 异常物 ×" + n + " · 累计 " + Inventory.Instance.StoredSpecimenCount + " 件", 3.5f);

        UpdateLabel();
        busy = false;
    }

    // ── 箱内可视化：每件暂存物摆一个小方块，结算后清掉 ──────────────
    private void SpawnStagedVisuals(int specimens, int scraps)
    {
        ClearStagedVisuals();
        int count = specimens + scraps;
        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "staged_specimen_" + (i + 1);
            // 交互物不该被准心选中，也不该挡玩家
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = SlotOf(i);
            go.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
            go.transform.localScale = Vector3.one * (stagedItemSize / Mathf.Max(0.0001f, transform.lossyScale.x));
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                // 用自发光材质，暗环境里也能看见箱内躺着东西
                var mat = new Material(Shader.Find("Sprites/Default"));
                // 异常物是冷青封签，杂物是钢灰零件——入箱一眼能分出这趟带回了什么。
                mat.color = i < scraps
                    ? new Color(0.68f, 0.74f, 0.78f, 1f)
                    : new Color(0.45f, 1f, 0.78f, 1f);
                mr.material = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            stagedVisuals.Add(go);
        }
    }

    /// <summary>取第 i 件暂存物的箱内摆位；超出槽位数后按行错开，避免完全重叠。</summary>
    private Vector3 SlotOf(int i)
    {
        if (stagedSlots == null || stagedSlots.Length == 0) return new Vector3(0f, 0.5f, 0f);
        int k = i % stagedSlots.Length;
        int row = i / stagedSlots.Length;
        Vector3 p = stagedSlots[k];
        p.y += row * 0.10f;
        return p;
    }

    private void ClearStagedVisuals()
    {
        for (int i = 0; i < stagedVisuals.Count; i++)
            if (stagedVisuals[i] != null) Destroy(stagedVisuals[i]);
        stagedVisuals.Clear();
    }
}
