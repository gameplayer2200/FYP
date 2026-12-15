using UnityEngine;

/// <summary>
/// 回收商店（世界交互物）：把回收废料换来的点数花在探索道具上。
///
/// 来源设计（2026-12-09 定）：**手电筒 / 扫描器（探测器）/ 任务面板只从商店购买**，
/// 实验室道具箱里不再免费发这三件；点数来自 ScrapPickup → 收容台回收（SalvageLedger）。
///
/// 操作：按 E 打开/关闭；面板打开时按 1/2/3 购买，Esc 关闭；走远自动关闭。
/// 用数字键而不是鼠标点击：FPS 里鼠标锁在准心，做可点击 UI 反而要临时解锁指针。
///
/// 挂在场景现有 prop 上即可（SpecimenLab 的 shop 物件），不新增模型。
/// </summary>
public class SalvageShop : MonoBehaviour, IInteractable
{
    private struct Good
    {
        public string name;
        public string desc;
        public string icon;
        public int cost;
    }

    private static readonly Good[] Goods =
    {
        new Good { name = "手电筒", desc = "F 键开关 · 黑暗中唯一的光", icon = "flashlight", cost = 15 },
        new Good { name = "扫描器", desc = "让异常显形 · 换来的是电量", icon = "emf", cost = 25 },
        new Good { name = "任务面板", desc = "订单与随身装备清单", icon = "orderterminal", cost = 20 },
    };

    [Tooltip("交互距离（米）")]
    [SerializeField] private float interactionRange = 2.4f;

    private bool open;
    private bool wasLocked;
    private bool wasVisible;
    private GameObject player;

    public float InteractionRange { get { return interactionRange; } }

    public Transform GetInteractionPoint() { return transform; }

    public void Interact(GameObject who)
    {
        player = who;
        if (open) Close(); else Open();
    }

    /// <summary>打开面板并把鼠标交给界面（否则 PlayerMovement 会在第一次点击时把指针重锁）。</summary>
    private void Open()
    {
        open = true;
        wasLocked = Cursor.lockState == CursorLockMode.Locked;
        wasVisible = Cursor.visible;
        UiCursorGate.Acquire();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;   // 系统指针收起，面板自己画一个小点当指针（见 OnGUI 末尾）
        HintToast.Show("回收商店 —— 点选或按 1/2/3 申领，ESC 离开", 2.5f);
    }

    /// <summary>关闭面板并按原状态还原鼠标锁定与可见性。</summary>
    private void Close()
    {
        if (!open) return;
        open = false;
        UiCursorGate.Release();
        if (wasLocked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.visible = wasVisible;
        }
    }

    // 交互中枢只遍历登记表选目标：不自登记 = 走到跟前也不出 [E] 提示、按 E 无反应。
    private void OnEnable() { InteractionRegistry.Register(this); }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        Close();
    }

    private void Update()
    {
        // 暂停只归零时间，挡不住按键：读 Input 前必须先过闸门（见 AGENTS.md §4「暂停」）。
        if (!open || GamePause.Paused) return;

        var root = PlayerRef.Root;
        if (root == null || Vector3.Distance(root.position, transform.position) > interactionRange + 2.5f)
        {
            Close();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        if (Input.GetKeyDown(KeyCode.Alpha1)) Buy(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Buy(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Buy(2);
    }

    private void Buy(int index)
    {
        if (index < 0 || index >= Goods.Length) return;
        var good = Goods[index];

        if (Owned(index))
        {
            HintToast.Show("已拥有 —— " + good.name);
            return;
        }
        if (!SalvageLedger.TrySpend(good.cost))
        {
            HintToast.Show("点数不足 —— " + good.name + " 需要 " + good.cost + " 点（现有 "
                           + SalvageLedger.Points + "）", 3f);
            return;
        }

        Grant(index);
        HintToast.Show("已购买 " + good.name + " —— 剩余 " + SalvageLedger.Points + " 点", 3f);
    }

    private static bool Owned(int index)
    {
        switch (index)
        {
            case 0: return PlayerGear.HasFlashlight;
            case 1: return PlayerGear.HasEmfDetector;
            case 2: return PlayerGear.HasOrderTerminal;
            default: return true;
        }
    }

    /// <summary>授予道具：与 HeldItem.PickUp 同一套流程（能力位 + 玩家组件 + 道具栏持有计数）。</summary>
    private void Grant(int index)
    {
        var p = player != null ? player : (PlayerRef.Root != null ? PlayerRef.Root.gameObject : null);
        if (p == null) return;

        switch (index)
        {
            case 0:
                PlayerGear.AcquireFlashlight();
                if (p.GetComponentInChildren<Flashlight>(true) == null) p.AddComponent<Flashlight>();
                PlayerGear.AddHeld(PlayerGear.ItemKeyFlashlight);
                break;
            case 1:
                PlayerGear.AcquireEmfDetector();
                if (p.GetComponentInChildren<EmfDetector>(true) == null) p.AddComponent<EmfDetector>();
                PlayerGear.AddHeld(PlayerGear.ItemKeyEmfDetector);
                break;
            case 2:
                PlayerGear.AcquireOrderTerminal();
                if (p.GetComponent<OrderTerminal>() == null) p.AddComponent<OrderTerminal>();
                PlayerGear.AddHeld(PlayerGear.ItemKeyOrderTerminal);
                break;
        }

        // 买到的装备不再躺在道具箱里（否则开箱能再拿一件）
        GearChest.SyncAll();
    }

    private void OnGUI()
    {
        if (!open) return;

        var ev = Event.current;
        float lineH = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));

        // 全屏压暗后贴着屏幕排版：机构报表式的左对齐长栏，没有卡片、没有圆角、没有居中底板
        CrtTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.66f));

        float margin = Mathf.Max(CrtTheme.Px(48f), Mathf.Round(Screen.width * 0.08f));
        float colW = Mathf.Min(CrtTheme.Px(760f), Screen.width - margin * 2f);
        float x = margin;
        float y = Mathf.Max(CrtTheme.Px(64f), Mathf.Round(Screen.height * 0.13f));
        float topY = y;

        // 工业终端：整栏压在炭底 + 机柜网格 + 切角战术框里（框先画，内容压在上面）
        float areaH = CrtTheme.Px(86f) + CrtTheme.Px(64f) * Goods.Length + CrtTheme.Px(56f);
        var area = new Rect(x - CrtTheme.Px(20f), topY - CrtTheme.Px(12f),
            colW + CrtTheme.Px(40f), areaH);
        CrtTheme.Fill(area, new Color(CrtTheme.PanelBg.r, CrtTheme.PanelBg.g, CrtTheme.PanelBg.b, 0.44f));
        CrtTheme.Scan(area, 0.04f);
        CrtTheme.Frame(area, new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.34f), CrtTheme.Px(12f));
        CrtTheme.Fill(new Rect(area.x, area.y, CrtTheme.Px(56f), Mathf.Max(2f, CrtTheme.Px(2f))), CrtTheme.Done);

        // 顶行：机构代号（左）+ 可用点数（右）
        CrtTheme.Tracked(new Rect(x, y, colW, CrtTheme.Px(14f)), "FYP // 装备申领",
            CrtTheme.Style(10, CrtTheme.Done, false, false, TextAnchor.MiddleLeft), 2.2f, TextAnchor.MiddleLeft);
        GUI.Label(new Rect(x, y, colW, CrtTheme.Px(14f)),
            "回收点数  <color=#" + ColorUtility.ToHtmlStringRGB(CrtTheme.Done) + ">" + SalvageLedger.Points + "</color>",
            CrtTheme.Style(11, CrtTheme.InkDim, false, false, TextAnchor.MiddleRight));

        // 标题
        y += CrtTheme.Px(28f);
        CrtTheme.Tracked(new Rect(x, y, colW, CrtTheme.Px(40f)), "回收商店",
            CrtTheme.Style(30, CrtTheme.Ink, false, false, TextAnchor.MiddleLeft), 2f, TextAnchor.MiddleLeft);
        y += CrtTheme.Px(46f);
        CrtTheme.Fill(new Rect(x, y, colW, lineH),
            new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.32f));
        y += CrtTheme.Px(12f);

        float rowH = CrtTheme.Px(64f);

        for (int i = 0; i < Goods.Length; i++)
        {
            var good = Goods[i];
            bool owned = Owned(i);
            bool afford = SalvageLedger.Points >= good.cost;
            var row = new Rect(x, y, colW, rowH);
            bool hover = row.Contains(ev.mousePosition);
            float inner = row.height - lineH;

            // 行与行只靠底部一条细线分隔；悬停时线转冰川青、左侧立一根短竖标、价格提亮
            CrtTheme.Fill(new Rect(row.x, row.yMax - lineH, row.width, lineH),
                hover ? CrtTheme.Done : new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.10f));
            if (hover)
            {
                CrtTheme.Fill(new Rect(row.x, row.y + CrtTheme.Px(6f), CrtTheme.Px(2f),
                    inner - CrtTheme.Px(12f)), CrtTheme.Done);
                if (ev.type == EventType.MouseDown && ev.button == 0)
                {
                    ev.Use();
                    Buy(i);
                }
            }

            // 序号：等宽数字，像报表条目
            GUI.Label(new Rect(row.x + CrtTheme.Px(12f), row.y, CrtTheme.Px(28f), inner),
                (i + 1).ToString("00"),
                CrtTheme.Style(11, hover ? CrtTheme.Done : CrtTheme.InkFaint, false, true, TextAnchor.MiddleLeft));

            var icon = Resources.Load<Sprite>("UI/Icons/" + good.icon);
            if (icon != null && icon.texture != null)
                GUI.DrawTexture(new Rect(row.x + CrtTheme.Px(46f),
                    row.y + (inner - CrtTheme.Px(26f)) * 0.5f, CrtTheme.Px(26f), CrtTheme.Px(26f)),
                    icon.texture, ScaleMode.ScaleToFit);

            // 名称 + 一行说明：左对齐起排，不居中
            float tx = row.x + CrtTheme.Px(86f);
            float priceW = CrtTheme.Px(104f);
            float textW = row.xMax - tx - priceW - CrtTheme.Px(8f);
            CrtTheme.Tracked(new Rect(tx, row.y + CrtTheme.Px(9f), textW, CrtTheme.Px(24f)), good.name,
                CrtTheme.Style(18, owned ? CrtTheme.InkDim : (hover ? Color.white : CrtTheme.Ink),
                    false, false, TextAnchor.MiddleLeft), 1.4f, TextAnchor.MiddleLeft);
            GUI.Label(new Rect(tx, row.y + CrtTheme.Px(35f), textW, CrtTheme.Px(18f)), good.desc,
                CrtTheme.Style(10, owned ? CrtTheme.InkFaint : CrtTheme.InkDim, false, false, TextAnchor.MiddleLeft));

            // 价格贴右端：数字等宽、单位小字
            var pr = new Rect(row.xMax - priceW, row.y, priceW - CrtTheme.Px(8f), inner);
            if (owned)
            {
                GUI.Label(pr, "已拥有", CrtTheme.Style(11, CrtTheme.InkFaint, false, false, TextAnchor.MiddleRight));
            }
            else
            {
                Color pc = !afford ? CrtTheme.Warn : (hover ? Color.white : CrtTheme.Done);
                GUI.Label(new Rect(pr.x, pr.y, pr.width - CrtTheme.Px(18f), pr.height), good.cost.ToString("00"),
                    CrtTheme.Style(18, pc, false, true, TextAnchor.MiddleRight));
                GUI.Label(new Rect(pr.xMax - CrtTheme.Px(16f), pr.y, CrtTheme.Px(16f), pr.height), "点",
                    CrtTheme.Style(10, CrtTheme.InkFaint, false, false, TextAnchor.MiddleRight));
            }

            y += rowH;
        }

        // 底栏：键位提示
        y += CrtTheme.Px(14f);
        CrtTheme.Fill(new Rect(x, y, colW, lineH),
            new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.18f));
        GUI.Label(new Rect(x, y + CrtTheme.Px(10f), colW, CrtTheme.Px(16f)),
            "1 / 2 / 3 申领 · ESC 离开",
            CrtTheme.Style(10, CrtTheme.InkFaint, false, false, TextAnchor.MiddleLeft));

        // 指针：系统光标在 Open() 里收起了，这里画一个小点代替（深色底 + 亮白圆心）
        var mp = ev.mousePosition;
        float d = Mathf.Max(4f, Mathf.Round(CrtTheme.Px(5f)));
        int rad = Mathf.RoundToInt(d * 0.5f);
        CrtTheme.RoundFill(new Rect(Mathf.Round(mp.x - d * 0.5f) - 1f, Mathf.Round(mp.y - d * 0.5f) - 1f,
                d + 2f, d + 2f), new Color(0f, 0f, 0f, 0.55f), rad + 1);
        CrtTheme.RoundFill(new Rect(Mathf.Round(mp.x - d * 0.5f), Mathf.Round(mp.y - d * 0.5f), d, d),
            CrtTheme.Ink, rad);
    }
}
