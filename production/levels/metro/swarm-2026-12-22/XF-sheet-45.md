# XF-sheet-45 · 证据卡：组合 4「门西电站角」/ 组合 5「门阈回拉」

> 蜂群 metro-swarm · T1-tech（技术预算员）· 2026-12-21 · 为终审 t8（X1-redteam 六维重评分）备料 · **只列事实、不评分**
> 只读：未改任何文件、未进 Play、场景未脏。来源：`X2-synergy.md` :93–119（组合 4/5 原文）· `X1-redteam.md` :184–192 / :468（M-N3 否决原文）· 代码 file:line（本次逐行核对）· `Assets/Scripts/*/*.asmdef` · `design/narrative/canon.md` · `design/art/afterimage07-spec.md` · `production/art/afterimage07/` · Unity 单点查询（归途门渲染体 / 街机与充电桩碰撞 / 新位重叠测试）· 术语按 `GLOSSARY.md`

---

## 0. 一页速览（终审先看这张）

| 事实 | 组合 5 门阈回拉 | 组合 4 门西电站角 |
|---|---|---|
| X1「跨 4 程序集」具体指 | **FYP.Player**（`BatterySystem.Die()`）· **FYP.Content**（`Inventory.DropAllOnCollapse`）· **FYP.Interaction**（`HintToast`）· **FYP.Core**（HUD 常驻倒计时）——四个都在 M1 §7.3 :269 的挂接点清单里；其中 Content 与 Core 两项正是 X1 要求删的「保留一半」「HUD 常驻」 | 全在 **FYP.World**（改 `MetroArcadeSnake` / `MetroArcadeStatusLamp` / `MetroGuideController`）+ Editor（`Stage3_Carriage` 坐标 / `Stage8` 碰撞盒）；`BatterySystem.Recharge` 与 `ArchiveLog` 只是 API 调用 |
| 最小集能否压到 1 个程序集 | **能**：新脚本 `MetroThresholdPullback` 放 World（`FYP.World.asmdef:3–7` 已引用 Core / Interaction / Player）；瘫倒入口 = `BatterySystem.Drain(现电量)` :113–119（public，`Die()` :129 是 private 调不到）→ 现有管线全套；0 处改 Core / Player / Interaction / Content | **是**（本来就只改 World + Editor） |
| 线框渲染 | **MPB 自发光贴不到现有门框上**：门框环 = `Cube.001` 槽 1 + 4 个框件，全是共享材质 `MetroWire_2`（无 `_EMISSION` 关键字；关键字是材质级状态、MPB 设不了；给共享材质开关键字 = AGENTS §7 #21 事故）。**「收拢」动画必须新几何**（门框环不能缩放——`Cube.001` 槽 0 就是门洞投影屏，缩它 = 缩门洞取景）。X2「新几何 0」不成立 → 实际 ≈ 4 根自发光条 / ~50–100 tris / 1 个 `MC_` 材质 / **0 灯** | 不涉及 |
| AFTERIMAGE 美术资产 | **引擎里零实现**：`Assets/**/*FTERIMAGE*` 0 文件；`production/art/afterimage07/` 只有幽灵本体 `AFTERIMAGE07_GHOST_v16_anim.glb`（v16）+ 预览帧；spec :145 的「门边场景测试工程 `AFTERIMAGE07_PORTAL_SCENE_v15.blend`」目录里**没有**；门框线框只存在于 spec :51 一行文字 | 不涉及 |
| 正典 | 走现有管线 = 合规（canon:32 掉落全部 + 回实验室重启）；X1 撞的是 M1 :263「保留一半」，组合 5 原文已删 | 不触 |
| 15 s 计时 | 挂 `ExtractionClock.OnLocked`（Core :18）或 `ExtractionTimer.HandleLocked` :99 后加一行；用 `Time.deltaTime`（与 :79 同口径）则随 `GamePause.Set` 的 `timeScale=0` :31 一起冻结 | 不涉及 |
| 新位重叠 | — | 充电桩新位 (−49.2, 94.22, 144.5) yaw 270：`Physics.OverlapBox` 2×2 与 1.85×1.1 两种脚印 **0 命中**；离街机碰撞 3.65 m、离门心 11.0 m；但胶囊半径 1.0 **压过西黄线内沿 0.12 m**（黄线 x −50.23~−50.08），且 yaw 270 面朝轨排 B 侧，要改 yaw 90 |

---

## 卡 A · 组合 4「门西电站角」六维证据

> 组合内容（X2 :93–105）：街机备用电容（`MetroArcadeSnake.Interact` 的 `requirePower` 分支）× 充电桩挪到街机旁让出过轨板东出口（L1 建议新位 (−49.2, 94.22, 144.5)）× 引导者进度门控。

### ① 正典
- 不触四否决项；「拉电容 = 放弃街机奖励」是资源选择，不是瘫倒规则（canon §1 :24–33 无相关条）。
- 电量 = 生命值（canon:32）：+20 电走 `BatterySystem.Recharge(float)` :122–127（一次性、封顶 `maxBattery` 100 :14、`IsDead` 时无效 :124、不播充电桩动画）——与现用的「推箱子全通 +30%」「03:15 静默 +15%」同一条 API（`HANDOVER-metro-v3` §1.2 / §1.3），**不新增充电路径**。
- 充电桩只从商店购买的是手电筒 / 扫描器 / 任务面板（AGENTS §4 回收商店条），充电桩本身不是商店物——挪位不触「只从商店购买」规则。

### ② 技术
- **街机 requirePower 分支**：`MetroArcadeSnake.Interact()` :164–176；分支 `if (requirePower && !MetroBlackout.PowerRestored) { HintToast.Show(idleLabelNoPower, 2.5f); return; }` :168–172（:158 同步标签）。备用电容 = 在 :168 分支前插「未拉过 → 拉电容」子分支；拉过后的常暗 = `MetroArcadeStatusLamp`（订阅 `MetroBlackout.OnPowerRestored` :23，MPB `EmissionColor` :44–46）加一个「已拉」标志；复电后禁玩 = `OpenMenu()` :175 前加同一标志。**3 个脚本都在 `Assets/Scripts/World/`，新脚本 0、新几何 0、新灯 0**（X2 :100 口径与代码一致）。
- **充电桩现状**：`Items/充电桩_Metro` @ (−39.200, 94.220, 131.000) yaw 270（`MetroSceneDev.Stages.cs` `Stage3_Carriage()` :127–131；底座 :132–139；自制模型 `Stage8.cs` :122–145）。碰撞 = **CapsuleCollider 直径 2.0 / 高 2.0**（本次实测，挂在宿主上，没有任何 Stage 改它）——过轨板·站厅 x −45.0~−40.1 / z 130~134（`scene-change-log` :71），胶囊占 x −40.2~−38.2 → **压住板东端 0.1 m + 东出口落点**（B2 成立）。
- **新位 (−49.2, 94.22, 144.5) 实测**：`Physics.OverlapBox`（yaw 270，脚印 2.0×2.0 与 1.85×1.1 两种）**0 命中**；地面 y 94.03（`PAEA01_Arch_Tunel_Roof_Seam_Exodus_01a_PRE (8)`）；到街机碰撞盒（center (−49.380, 94.910, 139.500)，size 0.94×1.76×0.70，`Stage10.cs:170`）z 向净距 **3.65 m**；到币口 (−48.99, 94.33, 139.5) 5.00 m；到站钟_北口 (−46.6, 97.75, 140.2) 5.02 m；到磁带垫箱 (−45.75, 94.33, 141.5) 4.57 m；到引导者 (−48.95, 94.03, 136.25) 8.25 m；到归途门心 (−46.24, 94.03, 133.87) **11.03 m**（X2 :104 写 10 m）。
- **与街机的碰撞冲突**：无。街机屏幕朝 +x 东（币口在柜体东 0.46 m），玩家站位 x ≈ −48.5 / z 139.5；新桩 2×2 脚印 z 143.5~145.5，不进玩家站位，也不挡屏幕视线。
- **两处要改的落位细节**：(a) 西黄线 `黄线_安全岛西_北` x −50.23~−50.08（z 145~191）/ `黄线_站台西缘` 同 x（z 121~145）→ 新位 x −49.2 距黄线内沿 0.88 m，**胶囊半径 1.0 压过线 0.12 m**，视觉 1.85 宽也压 0.045 m；X2 :104「黄线内」只在碰撞盒修成 ≤1.1 m 深时成立。(b) yaw 270 = 正面朝 −x（`L1-coords.md:40`「正面朝西，对着安全岛来向」是旧位的朝向）；新位西侧 0.9 m 就是黄线与轨排 B，**应改 yaw 90 朝东对着安全岛**。
- **碰撞盒修成视觉尺寸**：没有任何 Stage 现成函数改这颗胶囊（`Stage8.cs:217` 的 `cc` 是三色线宿主、不是充电桩）；要么在 `Stage8.cs` §3 充电桩块（:122–145）加「胶囊 → Box 1.85×2.2×1.1」，要么进新 Stage。
- **门控依赖的 API 都在 World 可达范围**：`ArchiveLog` 在 `Assets/Scripts/Core/ArchiveLog.cs`（FYP.Core，World 已引用）；`MetroGuideController` 已在用 `ArchiveLog.MarkRead("metro_b9")` :151；要门控的两页 = 复电页 :238（继电柱）/ :239（街机）与停电页 :249（继电柱），`BuildDialoguePages()` :216。
- 渲染体 / 灯：0 / 0；材质 0；tris 0。

### ③ 困惑
- 街机「暗红 → 冷青」状态灯已落地（`player-review` #19，`MetroArcadeStatusLamp`）；拉过电容后「常暗 + SHIFT END」是第三态，需与「没电」暗红区分（X2 :101 只写了屏幕文案）。
- 充电桩挪到街机旁 5 m 内：L1-layout §5 :327 把「充电桩红→绿」列为可读的竖向交互物；两件「电」的东西成组是组合 4 的意图（X2 :97），但充电桩离开东出口后，**过轨板·站厅东端 (−40.1, z 132) 失去地标**——L1-layout §5 :333 把「关键出口不可读」列为站厅过载真因，东出口让出后需要另一个可读锚（X2 未提）。
- 门控后新手听不到继电柱：X2 :104 自答「柱子本身就立在必经的安全岛上」——事实：柱在 (−45.45, 94.03, 102) / (−45.45, 94.03, 152)，安全岛宽 5.9 m（x −50.5~−44.6），南下必经。
- 不加 UI 面板：备用电容走 `HintToast`（单槽，AGENTS §7 #23 之外的既有问题：走查 #5/#14 撞过）；拉电容后的提示与「轨排带电」延后 2.6 s 的提示（走查 #5 修法）同在复明后出现，**时序上不重叠**（拉电容只在停电期）。

### ④ 节奏（对照 M1 §4 时间轴 :100–118）
- 备用电容落在 **0:00–1:30 的谷 1**（M1 :124「0:00–1:30 零压力…街机『没电』是唯一的钩子」）：把「没电」钩子变成一次性决定，不改灯组 / 敲击 / 幽灵任何触发时刻。
- +20 电的口径依赖走查 #6 baseDrain（1.0 时 M1 :33「100 电撑 67–100 s」）：baseDrain 1 → +20 ≈ 20 s 停电期续航；0.2 → ≈ 100 s。X2 :105 自己写「数值等拍板后再填」。
- 充电桩挪位不改峰 1 / 峰 2：复明后充电桩仍在站厅层（z 144.5，离门 11 m），不进冲刺段动线（冲刺 = 车厢 → 过轨板 N → 安全岛 → 站厅 → 归途门，z 170→134）。
- AFTERIMAGE 次挂点（X2 :103）：阈值 4→3 的拍板未动（spec :57「4 次 已拍板」）。

### ⑤ 范围
- **Stage**：`MetroSceneDev.Stage3_Carriage()`（`Stages.cs:127–131` 坐标 + yaw）+ `Stage8.cs` §3 充电桩块（:122–145，碰撞盒）——或并进一个新 Stage15 幂等重摆；`Verify12` 式托面检查（新位地面 94.03 已实测）。
- **脚本**：改 3 个，全在 `Assets/Scripts/World/`（FYP.World）；新脚本 0。
- 不动 Core / Player / Interaction / Content；不动门与穿门系统。

### ⑥ 挂起
- **baseDrain**（走查 #6 挂起）：决定 +20 的意义与「拉 / 不拉」是否真两难。
- **N1 P0 b8 落地**（metro_b8 现在不可达，N1 §7.1 🔴）：门控条件之一「读过 b8」在 b8 落地前不成立 → 门控只能先用「被暗影掠袭过一次」。
- 配电室工作灯（#12）/ 射灯（#3-射灯）/ 进站引导（#18）/ L1 开洞：**不依赖**。

---

## 卡 B · 组合 5「门阈回拉」六维证据

> 组合内容（X2 :107–119）：锁门后门框青紫线框 15 s 收拢 → 瘫倒（`ExtractionTimer.HandleLocked` 挂新脚本 `MetroThresholdPullback`），线框复用 AFTERIMAGE 门边残影美术；「保留一半」第二阶段本轮不做（X2 :114）。

### ① 正典
- canon §1 :32 [硬]：「电量 = 生命值；归零瘫倒 → 回实验室重启；瘫倒掉落全部随身物（可回头再捡）」。X1 :185 指的「撞硬条」= M1 :263「回拉期间把随身废料塞进门缝可保留一半」——掉落本就可回捡，「保留一半」只能读成带在身上。**组合 5 原文（X2 :114）已把这一条移出本轮**。
- 现有瘫倒管线（全部已落地）：`BatterySystem.Drain(amount)` :113–119 → `Battery ≤ 0` → `Die()` :129–135（`anim.PlayDead()` :132；`Invoke(Restart, restartDelay 3 s)` :134）→ `Restart()` :160–187（倒地点 `collapsePoint` :162 → 传送回实验室锚点 :163–170 → 电量 30 :171 → `CollapsePenalty.Notify(anchor != null, collapsePoint)` :185）→ `CollapsePenalty.OnCollapseRestart` :14–19（先 `ContractSystem.NotifyCollapse()` :18 委托作废）→ 订阅者：`Inventory.DropAllOnCollapse`（Content :91–98，全部随身物散在倒地点）· `PlayerDeathDrop.HandleCollapse`（Player :21–22）· `WorldStreamer.HandleCollapseBackHome`（World :353–360，改当前世界 + 音频隔离）· `GameFlow.HandleCollapseRestart`（World :184–191，**只在没回到实验室时**整场景切回）。
  → **组合 5 若以 `Drain` 收尾，正典 100% 合规**（掉全部 + 回实验室重启）；M1 :269 写的挂点 `BatterySystem.Die()` 本身是 private，正确入口是 `Drain`。
- 「东西掉在门边」（X2 :115）：正常流程（从实验室出发、有锚点）**Metro 不重装**（`WorldStreamer.HandleCollapseBackHome` 只改账目，:353–360；常驻世界不卸）→ 掉落物留在锁死的归途门前，下次进站 `Unlock()` :102–108 后可回捡；直接从 Metro Play 的会话才整场景切回（`GameFlow` :186–190）。`player-review` §9 :247「瘫倒全掉落在 Metro 重载后是否保留：未实测」仍挂。
- 「门边旧残影」的正典语义：canon:103「门边旧残影轮廓是先前穿门留下的证据」；spec :51 同义（纯美术、不计数）。把它当「回拉前兆」= 两个含义共用一个符号（X1 :185）。X2 :118 ③ 自答「前兆不是登场」。
- 四否决项：不触（无实体逼近、无车体、无随机、不挪目标）。「允许规则伤害，不做追击怪」（gameplay-v2 :10–13）：线框是时钟，不是实体。

### ② 技术
**(a) X1「跨 4 程序集」具名清单**（X1 :189 原文 + 本次核对 asmdef）：

| # | 程序集 | X1 指的触点 | 来源行 | 性质 | 组合 5 现稿是否还需要 |
|---|---|---|---|---|---|
| 1 | **FYP.Player**（`Assets/Scripts/Player/`） | `BatterySystem.Die()` | M1 :269 挂点 | 公共代码的瘫倒核心路径（private，:129） | 不需要改：用 public `Drain` :113 调用即可（World → Player 已引用，`FYP.Player.asmdef` 无需动） |
| 2 | **FYP.Content**（`Assets/Scripts/Content/`） | `Inventory.DropAllOnCollapse`（:98）、「保留一半」 | M1 :263 / :269 | World **不引用** Content（`FYP.World.asmdef:3–7` 只有 Core / Interaction / Player；ADR-0004）→ 做就得反向加引用 | **已删**（X2 :114「本轮不做」）→ 不再触 |
| 3 | **FYP.Interaction**（`Assets/Scripts/Interaction/`） | `HintToast` | M1 :269 挂点 | 只是 API 调用（`ExtractionTimer` :99 已在用），不是修改 | 不改：仍用 `HintToast.Show` 一句 |
| 4 | **FYP.Core**（`Assets/Scripts/Core/`） | HUD 常驻 15 s 倒计时（`OrderBoard` / HUD OnGUI） | M1 :263「HUD 常驻」 | 要在 Core 加面板 = v2 :241「不加新面板」+ v2 :247「不改公共代码」双违 | **已删**（X2 :118 ②「门框就是钟，不加面板」）→ 不再触 |

→ 现稿（三条子设定删了两条半）实际只剩 **#1 的 API 调用**；**可压到 1 个程序集**：新脚本 `MetroThresholdPullback.cs` 放 `Assets/Scripts/World/`（FYP.World），0 处修改 Core / Player / Interaction / Content。

**(b) 线框渲染**
- 归途门渲染体（本次实测 `anywhere-door-Metro-A` @ (−46.24, 94.03, 133.87) yaw 180 scale 0.605）：`Cube`（门板；槽 0 `MetroWire_2` / 槽 1 `Material.002` 门 FBX）· `Cube.001`（门框；槽 0 `Material.002` = `PortalWindow.backSlot 0` 的投影屏 :116，槽 1 **`MetroWire_2`** = 门框环）· `Cube.002` / `Cube.003` / `Cylinder` / `Cylinder.003`（四根框件，全 `MetroWire_2`）· `Cube.001/Plane`（失活）。**全部无 `_EMISSION`**；`MetroWire_2.mat` 是与配电室隐藏宿主共用的共享材质（AGENTS §7 #21，走查 §11.1 事故）。
- **MPB 自发光走不通**：Standard 的自发光要材质带 `_EMISSION` 关键字，关键字是材质级状态，`MaterialPropertyBlock` 只能覆盖属性值、开不了关键字；给 `MetroWire_2` 开关键字 = 归途门整扇在黑暗里自发光（已发生过、已回滚）。MPB 能做的只有 `_Color`（受光色）——门区在停电期靠暖黄信标 (−47.9, 97.3, 132.7) 照明、复电后带洋红（走查 §11 :292 遗留观察），**受光色读不出「亮起」**。
- **`PortalWindow` 不用 MPB**（全文 0 处 `SetPropertyBlock`）：投影屏靠换槽 0 材质（:925–927 / :1162），`ApplySampleAxes` 每帧写 `quadMat.SetVector("_UDir")` :1198——与新几何无冲突。
- **可行路线 = 新几何 + 自有 `MC_` 材质**：4 根细条（或 1 个 ~50–100 tris 的 GLB / 4 个 Cube）挂在门根下，材质 `MC_ThresholdFrame`（走 `metro_materials.json` 管线，`_EmissionColor` 青紫、关键字创建时最后开）；动画 = 条向门洞中心缩放 + MPB `_EmissionColor` 递增（自有材质、关键字在 → MPB 生效，`MetroClockAnomaly` :349–350 同法）。**不缩放门框环**（`Cube.001` 槽 0 是投影屏，缩它 = 缩门洞取景）。**0 实时灯**（红线守住）；渲染体 +1~4。
- **AFTERIMAGE 美术资产状态**：`Assets/**/*FTERIMAGE*` 0 文件（引擎零实现，N1 :164 同结论）；`production/art/afterimage07/` = `AFTERIMAGE07_GHOST_v16_anim.glb` + `.mp4` + 232 个预览帧——是**幽灵本体**，不是门框线框；spec :145 的门边测试工程 `AFTERIMAGE07_PORTAL_SCENE_v15.blend` **目录里没有**；spec :51 门框线框只是一句文字描述；spec :89–93 的线框参数（青 +0.070/0.080/0.045、紫 −0.058/0.105/−0.038，加色透明）是**幽灵机体上的残影**，不是门框的。→ **「复用美术」是借零实现**：线框要从头做（但成本 ≈ 0.3 天小件 GLB 或 4 个 Cube + 1 材质，T1-tech §4 低档）。配色可直接取 spec :91（冷青 `#28D2FF` / 紫罗兰 `#B24CFF`）。

**(c) 15 s 计时与挂接点**
- 锁门链：`ExtractionClock.Tick` :29–36（`Remaining ≤ 0` → `OnLocked()` :36）→ `ExtractionTimer.HandleLocked()` :92–100（`locked = true` :96；`SetOpen(false,false,false)` :97；`SetRespondToKey(false)` :98；`HintToast.Show(lockHint)` :99）。X2 :113 的「:92 / :97–98」与代码一致。
- 两种挂法：(i) `MetroThresholdPullback` 直接订阅 `ExtractionClock.OnLocked`（Core :18）——0 行改动，但 `ExtractionClock` 是全局唯一的钟（工厂也武装，`ExtractionTimer` :84–85 注释），**必须复刻 :95 的 `blackout.PlayerInZone` 守卫**；(ii) 在 :99 后加一行触发（World 内 1 行）。
- **GamePause 兼容**：`GamePause.Set` :27–33 把 `Time.timeScale` 置 0 :31；`ExtractionTimer.Update` 用 `Time.deltaTime` :79 → 窗口随暂停冻结。新脚本若同样用 `Time.deltaTime`（或 `WaitForSeconds` / `Invoke`，均走 scaled time）→ 15 s 同步冻结；**若用 `unscaledDeltaTime` 则暂停时照收**（AGENTS §7 #15：失焦自动暂停是常态）。另：`BatterySystem.Die()` 的 `Invoke(nameof(Restart), 3)` :134 走 scaled time → 暂停时瘫倒也冻结，一致。
- 门已锁后的其它门边机制：`MetroKnockAnomaly.Update` :69–95 只要求 `!targetDoor.IsOpen` :84 且玩家在距离窗内 :89 → **锁门后的 15 s 内敲击仍可触发**（它不看 `ExtractionClock`）；`MetroClockAnomaly` 被 `lastArrival.Fired` / `rush.IsRushing` 挡住 :99–100 / :114–115——冲刺路径下末班已 `Fired` → 03:15 光环在回拉期不会出现；**未拾车厢异常物的路径（无冲刺）下光环仍可在同一门边 (−46.60, 94.03, 134.00) 升起**，与线框同点同时。
- 渲染体 / 灯 / 材质：+1~4 / **0** / +1（`MC_`）；tris +50~100；脚本 +1（World）。

### ③ 困惑（对照 L1-layout §5 :317–333）
- 归途门剪影：近（≤40 m）能，远只剩信标暖光（:321）；门区可读性问题是「洋红」——复电后套件粉/紫射灯（如 (−39.7, 106.0, 162.7) E300FF）把门区染成洋红，**待拍板**（走查 §11 :292；挂起项 3-射灯）。青紫线框里的紫（`#B24CFF`）与洋红环境同族；青（`#28D2FF`）与复电后的轨排带电指示灯、03:15 光环（`MetroClockAnomaly` :349 冷青 (0.55,0.88,1)×2.2）同族 → **门区会有三种冷青/紫发光物**，线框要靠「收拢」这个动势区分，不是靠色相。
- 与归途敲击的区分：敲击 = 3D 三连敲（`PlayOneShot` :126）+ 门板 0.14 s 微抖（:129–141，只动门板 `leaf.localRotation`）；线框 = 门框上的持续发光 + 15 s 收拢，不动门板。**通道不同（声音/运动 vs 发光/形变）、宿主不同（门板 vs 门框）**，可区分；但锁门后两者可叠加（上节事实）。
- 与「门自己关了」（AGENTS §7 #3：`autoCloseDelay` 10 s 自动关）的区分：锁门是系统关（:97 `playSpell=false`，无挥手动画）+ `HintToast`「撤离窗口关闭——归途门锁死了」:14 + E 失效 :98；线框是该状态唯一的持续视觉。玩家把线框读成「门坏了 / 门有电」的风险：spec :113 规定「冷青紫 = 异常残像，不应误读为可交互物」——线框若做得像可交互（闪烁节拍像轨排指示灯）就撞这条。
- 不加面板：倒计时只在门框上，`HintToast` 一句（单槽；合闸 / 轨排带电 / 敲击等提示同槽，锁门时点通常无竞争）。

### ④ 节奏（对照 M1 §4 :100–118）
- 落点：M1 :117「✕10:00 锁门(无失败态)；冲刺后改为 ■+150s」→ 组合 5 把 ✕ 变成「✕ + 15 s 瘫倒」。两条路径：(i) 未拾车厢异常物：锁门 10:00，回拉 10:00–10:15；(ii) 冲刺路径：拾物 ≈7:00 → `CompressWindow(150)` → 锁门 ≈9:30，回拉 9:30–9:45。
- 与峰 2 的关系：末班进站 7:45–8:07（:127），锁门在 ≥9:30 → **15 s 不吃峰 2 的冲刺余量**（余量 = 窗口剩 53 s 走 45 m，:127）；它只发生在撤离失败之后。X2 :116「阶段 5 → 6 的边界变成 15 s micro-峰」与时间轴一致。
- 街机陷阱（M1 §6.2 :184「可以一直玩到窗口关闭…走投无路」）：组合 5 给它一个 15 s 的代价边界（G12）；组合 4 的备用电容让「拉过电容的局」不再有人耗在推箱子里——两条组合在这一点上互锁。
- `restartDelay` 3 s :28 + `getUpDuration` 1.5 s :31：回拉 15 s 之后还有 3 s 倒地 + 1.5 s 起身 = 谷 3 前多 ~19.5 s 的不可操作时间；M1 §5 的 8:40–9:30 回室收容段不变。

### ⑤ 范围
- **脚本**：新 `MetroThresholdPullback.cs` → `Assets/Scripts/World/`（FYP.World）；序列化引用：归途门根 / 4 根线框条 / `MetroBlackout` / 秒数 15。可选：`ExtractionTimer.cs` :99 后加 1 行（同程序集）。
- **Stage**：新 `MetroSceneDev.Stage15.cs`（或并入 `Review20261220.cs` 风格的幂等修复脚本）：`EnsureThresholdFrame()` 在 `anywhere-door-Metro-A` 下建 4 根条 + `MC_ThresholdFrame.mat`（`metro_materials.json` 加一条，关键字最后开）；`Verify15`：`Light` 组件数 66/67 不变、条挂在门根、材质 `shaderKeywords` 含 `_EMISSION`。
- **不动**：Core / Player / Interaction / Content；门与穿门系统（`PortalWindow` / `AnywhereDoor` 零改动——只读 `SetRespondToKey` :132 的结果）；`MetroKnockAnomaly`。
- 渲染体 +1~4、tris +50~100、材质 +1、**灯 +0**——在 T1-tech §2.5 余量内（合批前 +50 渲染体）。

### ⑥ 挂起
- **baseDrain**（走查 #6）：弱依赖——复明后耗电停止（`MetroBlackout.RestoreAll`），锁门在 10:00 / 9:30 必然到来；baseDrain 决定的是玩家能否活到复明（X1 :190「1.0 时复明前就瘫倒，回拉少触发」）。
- **射灯（3-射灯）**：门区洋红待拍板 → 影响紫线框在门区的可辨度（见 ③）。轻微。
- **AFTERIMAGE 阈值 4→3 拍板**：只是语义依赖（线框作为「前兆」的对象落在哪扇门），X2 :119「阈值保持 4 本条照做」成立；**无代码依赖**（线框是新几何）。
- 配电室工作灯（#12）/ 进站引导（#18）/ L1 开洞：**不依赖**。

---

## 技术预算员判断（组合 5 能否成立）

- **不能（按 M1 原稿 / X1 否决的那一版）**：「保留一半」要 World 反向引用 Content（`FYP.World.asmdef` 没有这条，ADR-0004 禁止），「HUD 常驻」要在 Core 加面板（v2 :241 / :247 双违），「借 AFTERIMAGE 线框」借的是零实现——三处子设定各自踩线，且都不是「给软锁一个失败态」所必需。
- **压到 1 程序集后能**：新脚本 `MetroThresholdPullback` 放 World，订阅 `ExtractionClock.OnLocked`（复刻 `PlayerInZone` 守卫）或 `HandleLocked` :99 加一行，`Time.deltaTime` 计 15 s，收尾调 public `BatterySystem.Drain(现电量)` :113 走现有瘫倒管线（掉全部 + 回实验室重启 = canon:32 合规）；线框改为 4 根自有 `MC_` 材质的自发光条（**不是 MPB 贴 `MetroWire_2`——关键字开不了；不是缩门框环——槽 0 是投影屏**），0 实时灯、+1~4 渲染体、+50~100 tris。
- **能**（上面那版落地后）：它修的是 M1 G4 / R1 :113 / X1 :524 三份报告同指的软锁，成本档低（纯逻辑 0.3–0.5 天 + 小件几何 0.3 天），不碰门与穿门系统；剩下两个要在终审说清的点——① 「收拢」是新的持续视觉，与 03:15 光环 / 轨排指示灯 / 门区洋红同属冷青紫族，可读性要靠动势不靠色相（③）；② 敲击在锁门后 15 s 内仍可触发，与线框叠加（②c）——都是实拍可验的小问题，不是结构问题。

---

## 附 · file:line 索引

| 文件 | 行 | 内容 |
|---|---|---|
| `Assets/Scripts/World/ExtractionTimer.cs` | :13 windowSeconds 600 · :14 lockHint · :27 订阅 OnLocked · :72–90 Update（:79 `Time.deltaTime`；:81–89 回实验室复位）· :92–100 HandleLocked（:96 / :97 / :98 / :99）· :102–108 Unlock | 锁门链 |
| `Assets/Scripts/Core/ExtractionClock.cs` | :12 Armed · :15 Remaining · :18 `OnLocked` · :21 Arm · :29–36 Tick（:36 触发）· :41–44 Reset | 全局钟 |
| `Assets/Scripts/Core/GamePause.cs` | :21 Paused · :27–33 Set（:31 `timeScale`，:32 `AudioListener.pause`） | 暂停冻结 |
| `Assets/Scripts/Player/BatterySystem.cs` | :10 Instance · :14 maxBattery 100 · :17 hitDrain 20 · :18 restartBattery 30 · :28 restartDelay 3 · :31 getUpDuration 1.5 · :50 IsDead · :99–107 TakeHit · :113–119 **Drain** · :122–127 **Recharge** · :129–135 Die（private）· :160–187 Restart（:162 / :163–170 / :171 / :185） | 瘫倒管线 |
| `Assets/Scripts/Core/CollapsePenalty.cs` | :14 OnCollapseRestart · :16–20 Notify（:18 委托作废） | Core 钩子 |
| `Assets/Scripts/Content/Inventory.cs` | :91–92 订阅 · :98 DropAllOnCollapse | Content 掉落 |
| `Assets/Scripts/Player/PlayerDeathDrop.cs` | :21–22 | Player 掉落 |
| `Assets/Scripts/World/WorldStreamer.cs` | :353–360 HandleCollapseBackHome · :389–390 登记 | 常驻不重装 |
| `Assets/Scripts/World/GameFlow.cs` | :170 / :176 · :184–191 HandleCollapseRestart（:186 仅未归家时） | 兜底切场景 |
| `Assets/Scripts/World/AnywhereDoor.cs` | :19 respondToKey · :31 InteractionRange 3 · :132 SetRespondToKey · :152/:158/:173 SetOpen | 门 |
| `Assets/Scripts/World/PortalWindow.cs` | :116 backSlot 0 · :158 backMr · :790 / :1190–1198 ApplySampleAxes · :925–927 / :1162 换槽材质；全文 0 处 SetPropertyBlock | 门洞取景 |
| `Assets/Scripts/World/MetroKnockAnomaly.cs` | :19 firstDelay 65 · :69–95 Update（:71 暂停早退 · :84 关门才敲 · :89 距离窗 · :91 随机 · :126 音 · :129–141 门板微抖 0.14 s） | 归途敲击 |
| `Assets/Scripts/World/MetroClockAnomaly.cs` | :88–89 / :99–100 / :114–115 互斥门控 · :326 光环位置 · :328 / :330 材质与关键字 · :349–350 MPB 冷青 | 03:15 光环 |
| `Assets/Scripts/World/MetroArcadeSnake.cs` | :158 标签 · :164–176 Interact（:168–172 requirePower 分支；:170 HintToast；:174 PlayerInputGate；:175 OpenMenu） | 组合 4 |
| `Assets/Scripts/World/MetroArcadeStatusLamp.cs` | :23 订阅 OnPowerRestored · :44–46 MPB EmissionColor | 组合 4 |
| `Assets/Scripts/World/MetroGuideController.cs` | :151 MarkRead · :216 BuildDialoguePages · :238 / :239 复电页 · :249 停电页 | 组合 4 门控 |
| `Assets/Scripts/Core/ArchiveLog.cs` | 全文（Core） | 门控 API |
| `Assets/Scripts/World/MetroBlackout.cs` | :15 OnPowerRestored · :18 PowerRestored · :21 PlayerInZone · :47 baseDrain 1 | 守卫 |
| `Assets/Editor/MetroSceneDev.Stages.cs` | :21 Stage3_Carriage · :127–131 充电桩坐标 / yaw · :132–139 底座 | 组合 4 挪位 |
| `Assets/Editor/MetroSceneDev.Stage8.cs` | :122–145 充电桩块 · :217（三色线宿主胶囊，非充电桩） | 碰撞盒 |
| `Assets/Editor/MetroSceneDev.Stage10.cs` | :170 `MC_街机碰撞` Box (0.70, 1.76, 0.94) | 街机碰撞 |
| `*.asmdef` | World → Core/Interaction/Player（:3–7）· Player → Core/Interaction（:3–6）· Interaction → Core（:3–5）· Content → Core/Interaction（:3–6）· Core → 无（:3） | 程序集图 |
| `design/narrative/canon.md` | :5 级别定义 · :32 瘫倒 [硬] · :103 门边旧残影 | 正典 |
| `design/art/afterimage07-spec.md` | :46–49 / :57 阈值 4 · :51 门框线框 = 旧残影 · :89–93 机体残影与配色 · :113 冷青紫 = 异常残像 · :144–145 blend 文件 · :153 命名 | 美术 spec |
| `production/art/afterimage07/` | `AFTERIMAGE07_GHOST_v16_anim.glb` · `.mp4` · `anim_preview/*`（232 文件）；**无** `*_PORTAL_SCENE_*.blend` | 资产现状 |
| `X1-redteam.md` | :13–24 判决规则 · :184–192 M-N3 · :468 收回条件 · :522 依赖链 · :524 同根因 | 红队 |
| `X2-synergy.md` | :93–105 组合 4 · :107–119 组合 5 · :18 P0 分层 · :186 口径依赖 | 组合员 |
| `M1-mechanics.md` | :18 软锁 · :100–118 时间轴 · :127 冲刺余量 · :184 街机陷阱 · :225 G4 · :261–270 N3 | 机制 |
| `L1-layout.md` | :317–333 §5 剪影可读性（:321 归途门 · :327 可交互物 · :333 结论） | 布局 |
| `L1-coords.md` | :39 街机 · :40 充电桩 yaw 270 · :143 03:15 离门心 0.38 m | 坐标 |

**本次 Unity 单点查询原始数据**：归途门渲染体 9 个（`Cube` 槽 0 `MetroWire_2` / 槽 1 `Material.002`；`Cube.001` 槽 0 `Material.002` / 槽 1 `MetroWire_2`；`Cube.002` / `Cube.003` / `Cylinder` / `Cylinder.003` 全 `MetroWire_2`；`Cube.001/Plane` 失活；无一带 `_EMISSION`）· BoxCollider (0.72, 0.60, 0.60) · `PortalWindow backSlot 0 / crossPlaneLead 0.4 / rtHeight 720 / maxRtHeight 1440` · `MetroKnockAnomaly` 挂在独立对象「归途敲击」· 街机 `MC_街机碰撞` center (−49.380, 94.910, 139.500) size (0.94, 1.76, 0.70) · `MetroArcadeSnake requirePower=True` · 充电桩 CapsuleCollider center (−39.200, 94.220, 131.000) size (2.0, 2.0, 2.0)，组件 ChargeStation / RequiresPower / InteractionLabel · 新位 OverlapBox 两种脚印 0 命中 · 地面 94.03 · 黄线 `站台西缘` / `安全岛西_北` x −50.23~−50.08。
