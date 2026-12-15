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
        new Good { name = "手电筒", desc = "F 开关，黑暗里唯一的照明", icon = "flashlight", cost = 15 },
        new Good { name = "扫描器", desc = "把异常扫显形，耗电", icon = "emf", cost = 25 },
        new Good { name = "任务面板", desc = "查看订单与装备清单", icon = "orderterminal", cost = 20 },
    };

    [Tooltip("交互距离（米）")]
    [SerializeField] private float interactionRange = 2.4f;

    private bool open;
    private bool wasLocked;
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
        UiCursorGate.Acquire();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        HintToast.Show("回收商店——鼠标点击购买（1/2/3 也可），Esc 关闭", 2.5f);
    }

    /// <summary>关闭面板并按原状态还原鼠标锁定。</summary>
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
            HintToast.Show("已经拥有「" + good.name + "」");
            return;
        }
        if (!SalvageLedger.TrySpend(good.cost))
        {
            HintToast.Show("回收点数不足——「" + good.name + "」需要 " + good.cost + " 点（现有 "
                           + SalvageLedger.Points + "）", 3f);
            return;
        }

        Grant(index);
        HintToast.Show("购买「" + good.name + "」——剩余 " + SalvageLedger.Points + " 点", 3f);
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
    }

    private void OnGUI()
    {
        if (!open) return;

        float W = CrtTheme.Px(420f);
        float H = CrtTheme.Px(262f);
        var panel = new Rect((Screen.width - W) * 0.5f, (Screen.height - H) * 0.5f, W, H);
        CrtTheme.Panel(panel, "FYP // 回收商店");

        float x = panel.x + CrtTheme.Px(16f);
        float y = panel.y + CrtTheme.Px(30f);
        float w = panel.width - CrtTheme.Px(32f);

        GUI.Label(new Rect(x, y, w, CrtTheme.Px(20f)),
            "回收点数  " + SalvageLedger.Points, CrtTheme.Style(15, CrtTheme.Done, false, true));
        y += CrtTheme.Px(26f);

        var ev = Event.current;
        bool clickedRow = false;

        for (int i = 0; i < Goods.Length; i++)
        {
            var good = Goods[i];
            bool owned = Owned(i);
            bool afford = SalvageLedger.Points >= good.cost;

            // 整行可点：悬停铺一层淡底，左键直接购买（鼠标已由 Open() 解锁）
            var rowRect = new Rect(x - CrtTheme.Px(8f), y - CrtTheme.Px(9f), w + CrtTheme.Px(16f), CrtTheme.Px(42f));
            if (rowRect.Contains(ev.mousePosition))
            {
                CrtTheme.Fill(rowRect, new Color(CrtTheme.Ink.r, CrtTheme.Ink.g, CrtTheme.Ink.b, 0.10f));
                if (ev.type == EventType.MouseDown && ev.button == 0)
                {
                    ev.Use();
                    clickedRow = true;
                    Buy(i);
                }
            }

            // 图标（Resources/UI/Icons 里已烘焙好的道具图）
            var icon = Resources.Load<Sprite>("UI/Icons/" + good.icon);
            if (icon != null && icon.texture != null)
                GUI.DrawTexture(new Rect(x, y - CrtTheme.Px(2f), CrtTheme.Px(26f), CrtTheme.Px(26f)), icon.texture, ScaleMode.ScaleToFit);

            float tx = x + CrtTheme.Px(34f);
            GUI.Label(new Rect(tx, y, w - CrtTheme.Px(150f), CrtTheme.Px(18f)),
                (i + 1) + ". " + good.name + "　" + good.desc, CrtTheme.Style(13, owned ? CrtTheme.InkDim : CrtTheme.Ink, false));

            string state = owned ? "已拥有" : (afford ? good.cost + " 点" : good.cost + " 点 · 不足");
            var color = owned ? CrtTheme.InkFaint : (afford ? CrtTheme.Done : CrtTheme.Warn);
            GUI.Label(new Rect(panel.xMax - CrtTheme.Px(150f), y, CrtTheme.Px(134f), CrtTheme.Px(18f)),
                state, CrtTheme.Style(13, color, false, false, TextAnchor.MiddleRight));

            y += CrtTheme.Px(46f);
        }

        y = panel.yMax - CrtTheme.Px(24f);
        GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)),
            "> 鼠标点击购买（1/2/3 也可）· Esc 关闭", CrtTheme.Style(12, CrtTheme.InkDim, false));

        // 点面板外任意处 = 关闭
        if (!clickedRow && ev.type == EventType.MouseDown && ev.button == 0 && !panel.Contains(ev.mousePosition))
        {
            ev.Use();
            Close();
        }
    }
}
