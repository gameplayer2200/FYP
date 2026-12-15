# 交接：工厂走廊 —— 风机阻挡改为「炸机燃烧」

> 写给下一个工作区的执行者。**先读这份，不要重新摸索。**
> 工作目录 `C:\Users\xiaoming\Downloads\FYP` · Unity 2022.3.62f3c1 · 分支 `main`
> 本文件的坐标与现状为 2026-12-15 现场核实。

---

## 1. 目标（一句话）

工厂走廊的阻挡从「风机抽风扣电」改为「**配电箱 + 风机炸机燃烧（冒黑烟）**」：
**夜班**时整区起火冒烟、持续扣电、过不去；**白班**时设备完好、风机转动、可通行。
解法是**换班**——切到还没爆炸的白班才能通过。

## 2. 已定决策（已拍板，不要改）

| # | 决策 | 结论 |
|---|---|---|
| 1 | 哪个班次燃烧 | **夜班炸了在燃烧，白班还没炸、可过** |
| 2 | 燃烧对玩家的作用 | **扣电**（复用 `BatterySystem.Drain`，电量=生命值） |
| 3 | 火焰 + 黑烟视觉 | **Unity 内置粒子系统程序化生成**（项目无现成火/烟素材） |
| 4 | 总闸去留 | **删除** `FanValve_Night` + `PhaseFanValve.cs` |
| 5 | 燃烧区视觉 | **整区一团火 + 烟，不区分具体物体** |
| 6 | 文档深度 | 精简指令（本文件） |
| 7 | 白班时配电箱 | **完好、可见、可经过**（还没炸） |
| 8 | 燃烧区范围 | **沿用原风机判定盒** `halfExtents (5.8, 2.5, 1.0)` |
| 9 | 风机处理 | **保留（除路中间那台已拆），转速当爆炸指示**：白班转、夜班停转 + 起火冒烟 |

**机制因果**：白班 → 配电箱完好、风机转动、走廊可过；切到夜班 → 配电箱 + 风机炸机，整区起火冒黑烟、持续扣电，过不去；再切回白班才安全。

## 3. 现状事实（已核实，勿猜）

- `FanHazard` 世界坐标 **`(0, -12102, -5)`**，层 **8**，是 `PhaseFanHazard` 组件挂载处。
- `fans` 数组：**index 1 = `FanHazard_Fan2`**（风机视觉件），index 0 / 2 = null。
- `FanHazard` 子物体：`FanHazard_Fan2` / `FanHazard_Beam` / `FanHazard_PostL` / `FanHazard_PostR`。
- `FanValve_Night` 世界 **`(3.8, -11996.3, -10)`**，层 **9** —— **本次删除**。
- 项目里**没有**现成火焰 / 烟雾 / 燃烧 VFX 素材（`Assets/Art/VFX` 只有 `MatrixScan`），粒子必须**程序化新建**。
- 用户已在编辑器里**拆掉路中间单独那台风机**；场景文件可能尚未保存，动手前**先确认场景当前状态并保存**。
- 昼夜是两层 Y 轴错开（白班层 8、夜班层 9），`FactoryShift.Current` 取当前班次。

## 4. 文件清单

### 要改
| 路径 | 改动 |
|---|---|
| `Assets/Scripts/World/PhaseFanHazard.cs` | 重写为**夜班激活**的燃烧危险区（去掉通电/闸门逻辑） |
| `Assets/Scenes/Factory.unity` | 删 `FanValve_Night`；确认风机结构；加火焰 + 黑烟粒子；保存 |

### 要删
| 路径 | 说明 |
|---|---|
| `Assets/Scripts/World/PhaseFanValve.cs` | 整个文件删除（已确认无其他代码引用） |
| 场景内 `FanValve_Night` | GameObject 删除 |

### 要新建
| 路径 | 内容 |
|---|---|
| 火焰 + 黑烟粒子（程序化） | 挂在 `FanHazard` 下或新建 `Burning` 物体，随班次开关 |

## 5. 施工步骤

> 场景级改动走 **MCP `execute_code`**（工具名会瞬时抖动，失败重试即可，见 AGENTS.md §7.12）。
> 改脚本后用 `refresh_unity scope:"scripts"` 触发编译，再用 `read_console` 查错。

### 步骤 1 · 重写 `PhaseFanHazard.cs`

删除以下内容（通电功能已取消）：
- `gate` 字段、静态 `Powered`、`SetPowered`、`DayActive` 里的 `Powered` 判断

改为**夜班激活**的危险区，核心逻辑：

```csharp
// 关键改动示意（完整实现照此落地）
private bool NightActive
    => FactoryShift.Current == FactoryShift.Phase.Night;

private void Update()
{
    bool night = NightActive;

    // 风机：白班激活（转动），夜班停用（停转/炸毁）
    for (int i = 0; i < fans.Length; i++)
        if (fans[i] != null && fans[i].activeSelf != !night)
            fans[i].SetActive(!night);

    // 火焰 + 黑烟粒子：夜班开、白班关
    if (fireSmoke != null)
        fireSmoke.SetActive(night);

    // 扣电：仅夜班、且在判定盒内
    if (!night) return;
    var player = PlayerRef.Root;
    if (player == null) return;
    Vector3 local = transform.InverseTransformPoint(player.position);
    if (Mathf.Abs(local.x) > halfExtents.x) return;
    if (Mathf.Abs(local.z) > halfExtents.z) return;
    if (local.y < -0.2f || local.y > halfExtents.y) return;
    var battery = BatterySystem.Instance;
    if (battery != null && !battery.IsDead)
        battery.Drain(drainPerSecond * Time.deltaTime);

    // 提示文案改为燃烧主题
    if (Time.time >= nextHint)
    {
        nextHint = Time.time + hintCooldown;
        HintToast.Show("走廊在燃烧——切到白班绕过", 4f);
    }
}
```

保留不变：`halfExtents (5.8, 2.5, 1.0)`、`drainPerSecond = 10f`、`hintCooldown = 7f`、位置判定盒逻辑。
新增：`fireSmoke`（`GameObject`，指向火焰 + 黑烟粒子物体）。

> **风机转速说明**：风机视觉是 `FanBig01Motor01Animated`（带旋转动画的预制件）。**激活即转动、停用即停转**，天然满足「白班转、夜班不转」，无需额外驱动动画。

### 步骤 2 · 删除 `PhaseFanValve.cs`

整个文件删除。已 grep 确认无其他代码引用 `StopAll` / `Stopped` / `PhaseFanValve`，安全。

### 步骤 3 · 场景改动（MCP `execute_code`）

```csharp
// 1) 删除 FanValve_Night
var fv = GameObject.Find("FanValve_Night");
if (fv != null) Object.DestroyImmediate(fv);

// 2) 确认风机结构：保留要转的风机；路中间那台若仍在场景里，按需删除
//    （用户称已在编辑器拆掉，先确认场景实际状态再决定）
var fh = GameObject.Find("FanHazard");
// 记录 fh 子物体，确认哪些留、哪些删

// 3) 在 FanHazard 下新建火焰 + 黑烟粒子（程序化 Particle System）
//    火焰：简单向上飘升的橙色/红色粒子，速度向上、带随机扰动
//    黑烟：灰色粒子，缓慢上升、扩散、渐隐
//    两个粒子系统放在一个新建的 GameObject（如 "Burning"）下，挂到 FanHazard
//    初始 active=false（白班不显示）

// 4) 把粒子物体引用写进 PhaseFanHazard.fireSmoke（序列化字段，或在 Inspector 里拖）

// 5) 保存场景
```

### 步骤 4 · 保存

保存场景（`scene-save`），**不要 commit**。

## 6. 验收标准

| # | 条目 | 判定 |
|---|---|---|
| A1 | 白班：走廊可通行，风机转动，无火无烟，不扣电 | Play 白班，走过走廊不掉电、看到风机在转、无粒子 |
| A2 | 夜班：走廊起火冒黑烟，风机停转，进入盒内持续扣电 | Play 夜班，走廊有火烟、风机停、进区掉电 |
| A3 | 换班往返：白→夜→白，火烟随班次正确开关 | 两次换班，粒子与风机状态随班次正确切换 |
| A4 | 燃烧区范围 = 原判定盒 | 扣电区与原 `halfExtents (5.8, 2.5, 1.0)` 一致 |
| A5 | `FanValve_Night` 与 `PhaseFanValve` 已不存在 | 场景文件与代码 grep 均为 0 |
| A6 | 控制台 0 error | `read_console` types=["error"] 为空 |

## 7. 最短路径（TL;DR）

1. 确认场景当前状态（风机结构、`FanValve_Night` 是否还在），保存；
2. 重写 `PhaseFanHazard.cs`：去通电、改夜班激活、风机随班次开关、加 `fireSmoke`、改提示文案；
3. 删除 `PhaseFanValve.cs`；
4. 场景删 `FanValve_Night`，在 `FanHazard` 下建程序化火焰 + 黑烟粒子，引用进 `fireSmoke`；
5. `refresh_unity scope:"scripts"` 编译，`read_console` 查错；
6. Play 验证 A1–A6；
7. 保存场景，**不提交**。

---

## 8. 施工结果（2026-12-15）

- `PhaseFanHazard.cs` 已按本文件重写：夜班激活、白班可过。
- **火海位置与规模**（用户 2026-12-15 二次/三次意见）：火海铺在去水淹区的传送门 `(−0.14, −12001.94, −16.80)` **之前**，
  中心 = `FanHazard` + `burnZoneLocal (−1, 0, −4.7)` → 世界 `(−1, 夜层地板, −9.7)`；半尺寸 `halfExtents (6.5, 3, 5.5)` →
  **13 × 11 m**（z −4.2…−15.2）。南缘与门留 1.6 m 空隙——火海不完全包围传送门，换回夜班时人落在门前安全区。
- **扣电改成 40/秒**（原 10）：最大速度 4 m/s（`PlayerMovement.runSpeed`）穿 11 m ≈ 2.75 s ≈ 110 电——**满电也过不去**。
  唯一解法是白班走过火场再切回夜班；提示文案 = 「火海硬闯不过去——切到白班走过火场，再切回夜班」。
- 火焰 + 余烬 + 黑烟是**运行时生成**，不落场景：`Awake` 在夜层根 `Night` 下建 `FanHazard_Burning`（FireBody / FlameTongues / Embers / Smoke / Glow_A / Glow_B），
  落点 = 火海中心 XZ + 夜层地板（九点射线取最低命中面；探不到时按 `nightFloorOffset = 100` 兜底）。整体挂 layer 9，随班次开关。
  **为什么不挂在 `FanHazard` 下面**：`FanHazard` 在白班层（layer 8），夜层地板比它高 100 米（实测 -12102 → -12002）；
  挂在白班层，夜班玩家看不见，判定盒也套不到人。
- **贴图改成网上合规素材**（用户「特效不太行」）：Kenney Particle Pack（**CC0**）的 `fire_01` / `fire_02` / `smoke_02`，
  放在 `Assets/Resources/Sourced/VFX/Kenney_ParticlePack/`（含原 `License.txt`），验收记录见 `Docs/ASSET-SOURCING.md` §9。
  火舌剪影包里没有，`MakeFlameTexture()` 运行时程序化生成；贴图缺失时退回程序化软贴图。
- `PhaseFanValve.cs` 与 `.meta` 已删除；场景里 `FanValve_Night` 整棵子树（含 `FanValve_Box` 预制件实例、`FanValve_Indicator` 灯）已移除，
  预制件实例的 `m_AddedGameObjects` 条目同步清掉。
- **现场差异**：`FanHazard` 的 `fans` 数组当前全是 null，场景里已没有风机件（用户拆掉路中间那台后没有别的）——
  「白班风机转动」这条视觉指示当前不存在；`fans` 的开关逻辑仍保留，放回风机即生效。
- `PhaseFanHazard.cs` 单独用 Unity 自带 Roslyn 编译通过（0 error）。Play 实测需在编辑器里重开场景后做（本会话无 MCP 通道）。
