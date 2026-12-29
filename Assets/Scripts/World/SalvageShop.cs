using UnityEngine;

/// <summary>
/// 回收商店（世界交互物）：把回收废料换来的点数花在随身装备与机体改装上。
///
/// 商品三类：
///   · 随身装备（手电筒 / 扫描器 / 任务提示板）：拿过就进物品栏，可丢下、可被瘫倒掉落；
///   · 机体改装（备用电芯 / 聚光环 / 回波腔）：永久生效、不占物品栏格、瘫倒不丢，随存档保存；
///   · 消耗品（应急电芯）：可反复购买，最多带 3 枚；电量归零时自动顶上，不瘫倒。
///
/// 操作：按 E 打开/关闭；面板打开时点选或按 1–7 申领，Esc 离开；走远自动关闭。
/// 申领结果写在面板底栏（不抢画面中央的 HintToast），新装备会自动落到选中格，拿到就能按 F 试。
/// 用数字键而不是强制鼠标：FPS 里鼠标锁在准心，做纯点击 UI 反而要反复解锁指针。
///
/// 挂在场景现有 prop 上即可（SpecimenLab 的 shop 物件），不新增模型。
/// </summary>
public class SalvageShop : MonoBehaviour, IInteractable
{
    private enum GoodKind { Gear, Upgrade, Consumable }

    private struct Good
    {
        public string name;
        public string desc;
        public string icon;   // 装备：Resources/UI/Icons/&lt;icon&gt;.png；改装：矢量机件 glyph 键
        public int cost;
        public GoodKind kind;
        public int key;
    }

    // 顺序即数字键顺序：前三件是随身装备，后三件是永久改装。
    private static readonly Good[] Goods =
    {
        new Good { name = "手电筒", desc = "随身装备 · 暗处的一点活光", icon = "flashlight", cost = 15,
            kind = GoodKind.Gear, key = PlayerGear.ItemKeyFlashlight },
        new Good { name = "扫描器", desc = "随身装备 · 把异常从暗处唤出", icon = "emf", cost = 25,
            kind = GoodKind.Gear, key = PlayerGear.ItemKeyEmfDetector },
        new Good { name = "任务提示板", desc = "随身装备 · 遗留任务与条件清单", icon = "orderterminal", cost = 20,
            kind = GoodKind.Gear, key = PlayerGear.ItemKeyOrderTerminal },
        new Good { name = "备用电芯", desc = "机体改装 · 电量上限 +25", icon = "battery", cost = 40,
            kind = GoodKind.Upgrade, key = PlayerGear.UpgradeKeyReserveCell },
        new Good { name = "聚光环", desc = "机体改装 · 手电耗电 -40%", icon = "lens", cost = 30,
            kind = GoodKind.Upgrade, key = PlayerGear.UpgradeKeyFocusLens },
        new Good { name = "回波腔", desc = "机体改装 · 扫描耗电 -40%", icon = "echo", cost = 30,
            kind = GoodKind.Upgrade, key = PlayerGear.UpgradeKeyEchoChamber },
        new Good { name = "应急电芯", desc = "耗材 · 电量归零时自动顶上 +45（最多带 3 枚）", icon = "cell", cost = 25,
            kind = GoodKind.Consumable, key = 0 },
    };

    [Tooltip("交互距离（米）")]
    [SerializeField] private float interactionRange = 2.4f;

    private bool open;
    private bool wasLocked;
    private bool wasVisible;
    private GameObject player;

    // 底栏回执：代替会盖住列表的 HintToast，逗留几秒后让回操作提示。
    private string notice = "";
    private bool noticeGood;
    private float noticeUntil;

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
        notice = "";
        noticeUntil = 0f;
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

        int n = Mathf.Min(Goods.Length, 9);
        for (int i = 0; i < n; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))
                || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1 + i)))
            {
                Buy(i);
                return;
            }
        }
    }

    private void Buy(int index)
    {
        if (index < 0 || index >= Goods.Length) return;
        var good = Goods[index];

        if (good.kind == GoodKind.Consumable)
        {
            if (PlayerGear.SpareCells >= PlayerGear.SpareCellMax)
            {
                Say(good.name + " 已带满 " + PlayerGear.SpareCellMax + " 枚", false);
                return;
            }
        }
        else if (Owned(index))
        {
            Say(good.kind == GoodKind.Upgrade ? good.name + " 已经装上了" : good.name + " 已在身上", false);
            return;
        }
        int have = SalvageLedger.Points;
        if (have < good.cost)
        {
            Say("账面还差 " + (good.cost - have) + " 点", false);
            return;
        }
        if (!SalvageLedger.TrySpend(good.cost))
        {
            Say("账面未扣成 · 稍后再试", false);
            return;
        }

        Grant(index);
        if (good.kind == GoodKind.Consumable)
            Say("已补充 " + good.name + " ×1 · 现有 " + PlayerGear.SpareCells + " 枚 · 结余 " + SalvageLedger.Points + " 点", true);
        else
        {
            string done = good.kind == GoodKind.Upgrade ? "已装配 " : "已领取 ";
            Say(done + good.name + " · 结余 " + SalvageLedger.Points + " 点", true);
        }
    }

    private void Say(string text, bool good)
    {
        notice = text;
        noticeGood = good;
        noticeUntil = Time.unscaledTime + 2.8f;
    }

    private static bool Owned(int index)
    {
        var good = Goods[index];
        if (good.kind == GoodKind.Consumable) return false;
        if (good.kind == GoodKind.Upgrade) return PlayerGear.HasUpgrade(good.key);
        switch (good.key)
        {
            case PlayerGear.ItemKeyFlashlight: return PlayerGear.HasFlashlight;
            case PlayerGear.ItemKeyEmfDetector: return PlayerGear.HasEmfDetector;
            case PlayerGear.ItemKeyOrderTerminal: return PlayerGear.HasOrderTerminal;
            default: return true;
        }
    }

    /// <summary>授予商品：随身装备与 HeldItem.PickUp 同一套流程；机体改装只改 Core 状态并让组件刷新。</summary>
    private void Grant(int index)
    {
        var p = player != null ? player : (PlayerRef.Root != null ? PlayerRef.Root.gameObject : null);
        if (p == null) return;
        var good = Goods[index];

        if (good.kind == GoodKind.Consumable)
        {
            PlayerGear.AddSpareCell();
            return;
        }

        if (good.kind == GoodKind.Upgrade)
        {
            PlayerGear.AcquireUpgrade(good.key);
            GearComponents.Sync();   // 让正在工作的手电立刻换到新的耗电倍率
            return;
        }

        switch (good.key)
        {
            case PlayerGear.ItemKeyFlashlight:
                PlayerGear.AcquireFlashlight();
                if (p.GetComponentInChildren<Flashlight>(true) == null) p.AddComponent<Flashlight>();
                break;
            case PlayerGear.ItemKeyEmfDetector:
                PlayerGear.AcquireEmfDetector();
                if (p.GetComponentInChildren<EmfDetector>(true) == null) p.AddComponent<EmfDetector>();
                break;
            case PlayerGear.ItemKeyOrderTerminal:
                PlayerGear.AcquireOrderTerminal();
                if (p.GetComponent<OrderTerminal>() == null) p.AddComponent<OrderTerminal>();
                break;
        }
        PlayerGear.AddHeld(good.key);
        PlayerGear.SelectGear(good.key);   // 刚买的装备直接落到选中格，F 就能用
        GearComponents.Sync();
        GearChest.SyncAll();               // 买到的装备不再躺在道具箱里
    }

    private void OnGUI()
    {
        if (!open) return;

        var ev = Event.current;
        float lineH = Mathf.Max(1f, Mathf.Round(CrtTheme.Scale));

        // 全屏压暗后贴着屏幕排版：机构报表式的左对齐长栏，没有卡片、没有圆角、没有居中底板。
        CrtTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.66f));

        float margin = Mathf.Max(CrtTheme.Px(48f), Mathf.Round(Screen.width * 0.08f));
        float colW = Mathf.Min(CrtTheme.Px(760f), Screen.width - margin * 2f);
        float x = margin;
        float y = Mathf.Max(CrtTheme.Px(64f), Mathf.Round(Screen.height * 0.13f));
        float topY = y;

        // 工业终端：整栏压在炭底 + 机柜网格 + 切角战术框里（框先画，内容压在上面）。
        float areaH = CrtTheme.Px(86f) + CrtTheme.Px(64f) * Goods.Length + CrtTheme.Px(56f);
        var area = new Rect(x - CrtTheme.Px(20f), topY - CrtTheme.Px(12f),
            colW + CrtTheme.Px(40f), areaH);
        CrtTheme.Fill(area, new Color(CrtTheme.PanelBg.r, CrtTheme.PanelBg.g, CrtTheme.PanelBg.b, 0.44f));
        CrtTheme.Scan(area, 0.04f);
        CrtTheme.Frame(area, new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.34f), CrtTheme.Px(12f));
        CrtTheme.Fill(new Rect(area.x, area.y, CrtTheme.Px(56f), Mathf.Max(2f, CrtTheme.Px(2f))), CrtTheme.Done);

        // 顶行：机构代号（左）+ 可用点数（右）
        CrtTheme.Tracked(new Rect(x, y, colW, CrtTheme.Px(14f)), "FYP // 物资与改装",
            CrtTheme.DataStyle(10, CrtTheme.Done, TextAnchor.MiddleLeft), 1.2f, TextAnchor.MiddleLeft);
        GUI.Label(new Rect(x, y, colW, CrtTheme.Px(14f)),
            "回收点数  <color=#" + ColorUtility.ToHtmlStringRGB(CrtTheme.Done) + ">" + SalvageLedger.Points + "</color>",
            CrtTheme.Style(11, CrtTheme.InkDim, false, false, TextAnchor.MiddleRight));

        // 标题
        y += CrtTheme.Px(28f);
        CrtTheme.Tracked(new Rect(x, y, colW, CrtTheme.Px(40f)), "回收商店",
            CrtTheme.Style(28, CrtTheme.Ink, false, false, TextAnchor.MiddleLeft), 0.6f, TextAnchor.MiddleLeft);
        y += CrtTheme.Px(46f);
        CrtTheme.Rule(new Rect(x, y, colW * 0.86f, lineH),
            new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.34f));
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

            // 行与行只靠底部一条细线分隔；悬停时线转冰川青、左侧立一根短竖标、价格提亮。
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

            // 序号：等宽数字，像报表条目。
            GUI.Label(new Rect(row.x + CrtTheme.Px(12f), row.y, CrtTheme.Px(28f), inner),
                (i + 1).ToString("00"),
                CrtTheme.Style(11, hover ? CrtTheme.Done : CrtTheme.InkFaint, false, true, TextAnchor.MiddleLeft));

            // 图标：装备读烘焙贴图；改装画同一终端笔触的机件符号（电池 / 聚光环 / 回波）。
            var iconRect = new Rect(row.x + CrtTheme.Px(46f),
                row.y + (inner - CrtTheme.Px(26f)) * 0.5f, CrtTheme.Px(26f), CrtTheme.Px(26f));
            if (good.kind == GoodKind.Gear)
            {
                var sprite = Resources.Load<Sprite>("UI/Icons/" + good.icon);
                if (sprite != null && sprite.texture != null)
                    GUI.DrawTexture(iconRect, sprite.texture, ScaleMode.ScaleToFit);
            }
            else
            {
                Color gc = owned ? CrtTheme.InkFaint : (hover ? CrtTheme.Done : CrtTheme.InkDim);
                DrawUpgradeGlyph(iconRect, good.icon, gc);
            }

            // 名称 + 一行说明：左对齐起排，不居中。
            float tx = row.x + CrtTheme.Px(86f);
            float priceW = CrtTheme.Px(104f);
            float textW = row.xMax - tx - priceW - CrtTheme.Px(8f);
            CrtTheme.Tracked(new Rect(tx, row.y + CrtTheme.Px(9f), textW, CrtTheme.Px(24f)), good.name,
                CrtTheme.Style(17, owned ? CrtTheme.InkDim : (hover ? Color.white : CrtTheme.Ink),
                    false, false, TextAnchor.MiddleLeft), 0.4f, TextAnchor.MiddleLeft);
            string desc = good.desc;
            if (good.kind == GoodKind.Consumable && PlayerGear.SpareCells > 0)
                desc += " · 现有 " + PlayerGear.SpareCells + " 枚";
            GUI.Label(new Rect(tx, row.y + CrtTheme.Px(35f), textW, CrtTheme.Px(18f)), desc,
                CrtTheme.Style(10, owned ? CrtTheme.InkFaint : CrtTheme.InkDim, false, false, TextAnchor.MiddleLeft));

            // 价格贴右端：数字等宽、单位小字。
            var pr = new Rect(row.xMax - priceW, row.y, priceW - CrtTheme.Px(8f), inner);
            if (owned)
            {
                GUI.Label(pr, good.kind == GoodKind.Upgrade ? "已装配" : "已拥有",
                    CrtTheme.Style(11, CrtTheme.InkFaint, false, false, TextAnchor.MiddleRight));
            }
            else if (good.kind == GoodKind.Consumable && PlayerGear.SpareCells >= PlayerGear.SpareCellMax)
            {
                GUI.Label(pr, "已带满",
                    CrtTheme.Style(11, CrtTheme.InkFaint, false, false, TextAnchor.MiddleRight));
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

        // 底栏：申领回执优先，逗留几秒后回到操作提示。
        y += CrtTheme.Px(14f);
        CrtTheme.Fill(new Rect(x, y, colW, lineH),
            new Color(CrtTheme.InkDim.r, CrtTheme.InkDim.g, CrtTheme.InkDim.b, 0.18f));
        bool showing = !string.IsNullOrEmpty(notice) && Time.unscaledTime < noticeUntil;
        string footer = showing
            ? notice
            : "数字键 1-" + Goods.Length + " / 点击申领 · ESC 离开";
        Color footerColor = showing ? (noticeGood ? CrtTheme.Done : CrtTheme.Warn) : CrtTheme.InkFaint;
        GUI.Label(new Rect(x, y + CrtTheme.Px(10f), colW, CrtTheme.Px(18f)), footer,
            CrtTheme.Style(10, footerColor, false, false, TextAnchor.MiddleLeft));

        // 指针：系统光标在 Open() 里收起了，这里画一个小点代替（深色底 + 亮白圆心）。
        var mp = ev.mousePosition;
        float d = Mathf.Max(4f, Mathf.Round(CrtTheme.Px(5f)));
        int rad = Mathf.RoundToInt(d * 0.5f);
        CrtTheme.RoundFill(new Rect(Mathf.Round(mp.x - d * 0.5f) - 1f, Mathf.Round(mp.y - d * 0.5f) - 1f,
                d + 2f, d + 2f), new Color(0f, 0f, 0f, 0.55f), rad + 1);
        CrtTheme.RoundFill(new Rect(Mathf.Round(mp.x - d * 0.5f), Mathf.Round(mp.y - d * 0.5f), d, d),
            CrtTheme.Ink, rad);
    }

    // ── 机体改装的图标：不新增图片素材，直接用 CRT 绘制辅助画机件符号 ──

    private static void DrawUpgradeGlyph(Rect r, string glyph, Color c)
    {
        float dot = Mathf.Max(1.2f, CrtTheme.Px(1.4f));
        float cx = r.center.x, cy = r.center.y;

        if (glyph == "battery")
        {
            CrtTheme.DrawBatteryIcon(new Rect(r.x + r.width * 0.06f, r.y + r.height * 0.22f,
                r.width * 0.88f, r.height * 0.56f), 0.78f, c, false);
            return;
        }

        if (glyph == "lens")
        {
            // 灯芯：双环 + 中心光点 + 四向短芒。
            UiFx.RingDots(cx, cy, r.width * 0.35f, 18, c, dot);
            UiFx.RingDots(cx, cy, r.width * 0.19f, 12, c, dot);
            float core = Mathf.Max(2f, r.width * 0.12f);
            CrtTheme.RoundFill(new Rect(cx - core * 0.5f, cy - core * 0.5f, core, core), c,
                Mathf.Max(1, Mathf.RoundToInt(core * 0.5f)));
            float t = Mathf.Max(1f, Mathf.Round(CrtTheme.Px(1.5f)));
            float a = r.width * 0.48f, b = r.width * 0.40f;
            CrtTheme.Fill(new Rect(cx - t * 0.5f, cy - a, t, a - b), c);
            CrtTheme.Fill(new Rect(cx - t * 0.5f, cy + b, t, a - b), c);
            CrtTheme.Fill(new Rect(cx - a, cy - t * 0.5f, a - b, t), c);
            CrtTheme.Fill(new Rect(cx + b, cy - t * 0.5f, a - b, t), c);
            return;
        }

        if (glyph == "cell")
        {
            // 应急电芯：一圈圆角边框 + 中心闪电，表示「可反复补充的一次性供电」。
            CrtTheme.RoundBorder(new Rect(r.x + r.width * 0.14f, r.y + r.height * 0.14f,
                    r.width * 0.72f, r.height * 0.72f), c, Mathf.Max(2, Mathf.RoundToInt(r.width * 0.16f)), dot);
            CrtTheme.DrawBoltIcon(new Rect(r.x + r.width * 0.28f, r.y + r.height * 0.24f,
                r.width * 0.44f, r.height * 0.52f), c);
            return;
        }

        // 回波：三圈疏密不同的点阵环，中心一枚回响核。
        UiFx.RingDots(cx, cy, r.width * 0.44f, 26, c, dot);
        UiFx.RingDots(cx, cy, r.width * 0.30f, 18, c, dot);
        UiFx.RingDots(cx, cy, r.width * 0.16f, 10, c, dot);
        float ec = Mathf.Max(2f, r.width * 0.09f);
        CrtTheme.RoundFill(new Rect(cx - ec * 0.5f, cy - ec * 0.5f, ec, ec), c,
            Mathf.Max(1, Mathf.RoundToInt(ec * 0.5f)));
    }
}
