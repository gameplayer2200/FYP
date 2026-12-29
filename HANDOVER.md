# 《门阈行动》交接文档

> ⚠️ 叙事与设定口径以 `design/narrative/canon.md` 为准；本文件部分状态条目落后于最新提交（已按实况补正类怪物异常、瘫倒惩罚、水淹区与商店等口径，其余以代码为准）。
> 最后更新：2026-12-29 · 按新口径落地「遗留任务（非委托）+ 层域不限时」：移除委托接单/交差链与撤离窗口，任务提示板只读、难度定价、自动核验（未提交）。
> 上一版：2026-12-12 · 存档 / 读档 + 主菜单 + 暂停与设置 · 电费账单移除；更早对应提交 `104f838` + 第六轮（工厂昼夜玩法闭环 / 收容台根因修复 / 素材入库）
> 配套阅读：**AGENTS.md**（对接手册，操作细节最全）→ **GLOSSARY.md**（术语强制）→ **Docs/adr/0001~0005**（设计决策）→ `FYP_Game_Proposal.md`（内容提案）→ `Docs/ASSET-SOURCING.md`（素材许可）

---

## 1. 项目是什么

**《门阈行动 (Operation: Threshold)》**——第一人称心理恐怖游戏（Unity 2022.3.62f3c1，Built-in 管线，旧版 Input）。

核心循环：**实验室整备（看遗留任务）→ 推门进入层域（异世界）→ 在规则压迫下回收异常物与废料 → 不限时、自行择机从归途门撤回 → 收容入账（条件满足自动核验遗留任务）→ 休整再出发**。

- 电量 = 生命值（无血条）；黑暗/技能/受创都在耗电，瘫倒会掉落全部随身物（已入账 / 已收容与机体改装不动，可回头再捡）。
- 每个层域一条独特规则构成压迫、一个场景谜题作为解法、通关后规则反转为增益。
- 无武器、无正面对抗——恐怖感来自规则、异常与氛围。层域中存在**类怪物的异常**（登记名目持续增补：工厂·夜班发条更夫「倒班钟」、Metro 暗影存在、电子幽灵 · AFTERIMAGE-07 等），它们遵循可识别的规则、可被反制或利用（详见 `design/narrative/canon.md` §2.1）。

## 2. 当前完成度

| 系统 | 状态 | 说明 |
|---|---|---|
| 门/传送门（实时取景+穿行+同步） | ✅ 完整 | 8 扇门 4 对，链式拓扑，门名自动配对（WorldLink 资产已于 2026-12-28 移除） |
| 世界装卸 WorldStreamer | ✅ 完整 | 三规则 + 永不卸载护栏，上限 5 世界（ADR-0005） |
| 电量系统（双通道耗电/降级链/瘫倒起身） | ✅ 完整 | 分类记账已随电费账单一并移除（2026-12-12） |
| 交互与背包 | ✅ 完整 | 唯一 E 键中枢；底部道具栏 + 图标；两段式收容台（认领部件已改精确取名，见 §8.9） |
| **Metro 渐熄闭环** | ✅ 完整 | 渐熄/黑暗加倍/配电室谜题/复明级联/车厢奖励 |
| Metro 异常 ×4 | ✅ 完整 | 电磁风暴 / 幽灵进站 / 对面的灯 / 粉笔箭头 |
| 瘫倒惩罚 | ✅ 完整 | 掉落全部随身物、可回头再捡；已入账点数 / 图鉴 / 机体改装 / 遗留任务进度不动；旧撤离窗口于 2026-12-29 移除（层域不限时） |
| 遗留任务（原委托） | ✅ 完整（2026-12-29，待实测） | 任务提示板只读 5 条、不排序、无接单 / 交差；条件满足自动核验，回实验室按难度定价入账（40 / 70 / 110 / 150，合计 440）；`Tab` 展开详情；终局总账文案同步 |
| 探索道具 | ✅ 部分 | 手电筒、万用表、扫描器（EMF）已做；照相机未做 |
| 结算反馈层 | ✅ 完整 | 收容图鉴 / 值班播报（CRT 终端风）；电费账单已移除（2026-12-12，纯演出、无玩法依赖） |
| **存档 / 读档** | ✅ 完整（2026-12-12，待玩家实测） | 只存已落袋进度（点数 / 装备 / 图鉴）；回实验室与退出时自动存；读档 = 整场景重装实验室（规则见 AGENTS §4「存档规则」） |
| **主菜单 / 暂停 / 设置** | ✅ 完整（2026-12-12，待玩家实测） | `MainMenu` 场景（Build Settings 第 0 项）；Esc 或失焦暂停；灵敏度 / 主音量 / 视野 / 全屏即改即存 |
<<<<<<< HEAD
| **工厂昼夜玩法** | ✅ 完整（2026-10-22，待玩家实测） | 值班/沉睡轮换 + 排班表谜题 + 锁定奖励 + 深区泵房 + 异常 ×2（原撤离窗口已于 2026-12-29 移除） |
| **水淹区玩法** | ✅ 完整（待实测） | 进门锁死 + 水位上涨 / 浸水漏电 + 排水泵四步（保险丝→合闸→旁通阀→手轮）+ 保险箱（工具+燃料）取钥匙开门 + 瘫倒水边重生；**2026-12-27 补内容**：异常物 ×2（合影 / 橡皮鸭）、废料 ×6、残档 ×2（flood_b1 / flood_b2，`FloodedArchiveTable`）、环境异常「漏电水域」（`FloodedLiveWire`，合闸后排水前一层水里带电 ~9 点/秒）；水下体验（后处理 / 低通 / 反向水面 / 浮漂物 / 水灯光） |
| 类怪物异常 / 回收商店 | ✅ 已落地（电子幽灵：美术原型已定，待实现） | 发条更夫「倒班钟」（工厂·夜班）、暗影存在（Metro）、**电子幽灵 · AFTERIMAGE-07**（关键词：观测；美术资产 `production/art/afterimage07/`，规格 `design/art/afterimage07-spec.md`）；回收商店六项（见 `production/system-alignment.md` §5） |
||||||| 20b8b2b
| **工厂昼夜玩法** | ✅ 完整（2026-10-22，待玩家实测） | 值班/沉睡轮换 + 排班表谜题 + 锁定奖励 + 深区泵房 + 异常 ×2 + 撤离窗口 |
| **水淹区玩法** | ✅ 完整（待实测） | 进门锁死 + 水位上涨 / 浸水漏电 + 排水泵四步（保险丝→合闸→旁通阀→手轮）+ 保险箱（工具+燃料）取钥匙开门 + 瘫倒水边重生；**2026-12-27 补内容**：异常物 ×2（合影 / 橡皮鸭）、废料 ×6、残档 ×2（flood_b1 / flood_b2，`FloodedArchiveTable`）、环境异常「漏电水域」（`FloodedLiveWire`，合闸后排水前一层水里带电 ~9 点/秒）；水下体验（后处理 / 低通 / 反向水面 / 浮漂物 / 水灯光） |
| 类怪物异常 / 回收商店 | ✅ 已落地（电子幽灵：美术原型已定，待实现） | 发条更夫「倒班钟」（工厂·夜班）、暗影存在（Metro）、**电子幽灵 · AFTERIMAGE-07**（关键词：观测；美术资产 `production/art/afterimage07/`，规格 `design/art/afterimage07-spec.md`）；回收商店六项（见 `production/system-alignment.md` §5） |
=======
| **工厂昼夜玩法** | ✅ 完整（2026-10-22，待玩家实测） | 值班/沉睡轮换 + 排班表谜题 + 锁定奖励 + 深区泵房 + 异常 ×2 + 撤离窗口 |
| **水淹区玩法** | ✅ 完整（待实测） | 进门锁死 + 水位上涨 / 浸水漏电 + 排水泵四步（保险丝→合闸→旁通阀→手轮）+ 保险箱（工具+燃料）取钥匙开门 + 瘫倒水边重生；**2026-12-27 补内容**：异常物 ×2（合影 / 橡皮鸭）、废料 ×6、残档 ×2（flood_b1 / flood_b2，`FloodedArchiveTable`）、环境异常「漏电水域」（`FloodedLiveWire`，合闸后排水前一层水里带电 ~9 点/秒）；水下体验（后处理 / 低通 / 反向水面 / 浮漂物 / 水灯光）；**2026-12-29 增补**：出口传送门挪到西南砖房（`IndBuilding2`）门口、重生点改到门边；场景门全部可按 E 开关（`FloodedDoor`，87 处）；水淹区投放 `GhoulEnemy` ×3（看见即追、丢视野 1 秒回巡逻） |
| 类怪物异常 / 回收商店 | ✅ 已落地（电子幽灵：美术原型已定，待实现） | 发条更夫「倒班钟」（工厂·夜班）、暗影存在（Metro）、**电子幽灵 · AFTERIMAGE-07**（关键词：观测；美术资产 `production/art/afterimage07/`，规格 `design/art/afterimage07-spec.md`）；回收商店七项（六件装备 + 应急电芯 ×3，见 `production/system-alignment.md` §5）；主线交差后 `EndingSequence` 结算面板 |
>>>>>>> 9fbff6343d06c87ec32ae43c3fe5b3be47eb4d9c
| 配额递进 / 笔记叙事 | ❌ 未做 | 提案有完整设计（不再作为设定依据） |

**第六轮（工厂昼夜，2026-10-22，提交 `786b773`）已完成明细**：值班/沉睡轮换（排班钟 240s/班，歇班世界死寂）· 排班表谜题（昼 2 风机 + 夜 1 送料机按序启动，错序复位）· 锁定与 60s 改锁奖励 · 深区泵房（工业门 + 程序化围护，昼/夜镜像）· 夜班异常 ×2（自开的生产线 / 巡检灯束，锁夜平息）· 撤离窗口（600s，锁实验室归途门）· 异常物 ×3（没交出去的交接条 / 烧焦的工牌 / 停在 17:59 的考勤卡）与订单目标 5 · HUD 排班行与工厂播报文案 · `FactorySceneDev` 全套工具与 PT 自动化验收（全过，0 报错）。机制细节与数值见 AGENTS.md §8 第六轮条目。⚠️ 其中「撤离窗口（600s）」已于 2026-12-29 按新口径移除。

**明确未做（接手从这里挑）**：① 玩家实测工厂闭环（体感/惊吓度/引导是否够）；①′ 玩家实测主菜单 / 暂停 / 存读档（编辑器里按 Esc 的手感、失焦自动暂停是否合意）；② 探索道具照相机；③ ~~水淹区异常物 ×2 与图鉴扩展~~（2026-12-27 已补 2 件 + 图鉴可收）；④ 配额递进 / 笔记叙事（更远）；⑤ 仓库卫生（node_modules/截图策略）。另：工厂音效全部为程序合成占位，配了 fal key 后可换正式素材。

## 3. 十分钟跑通

1. Unity Hub 打开仓库根目录（Unity **2022.3.62f3c1**）。
2. 打开 `Assets/Scenes/MainMenu.unity`（主菜单，Build Settings 第 0 项）再 Play = 完整流程；直接打开 `SpecimenLab.unity` Play = 跳过主菜单从实验室开局（日常调试用这条）。
3. 主要键位：**WASD** 移动 / **Shift** 冲刺（双击翻滚）/ **Ctrl** 蹲 / **Space** 跳（含蓄力超级跳）/ 鼠标视角 / **E** 交互（唯一交互键）/ **F** 手电筒 / **Tab** 任务提示板详情（只读遗留任务）/ **Q** 工厂怀表切换昼夜 / **G** 调试受创（上线前移除）/ **Esc** 暂停（继续 / 保存进度 / 读取存档 / 设置 / 返回主菜单）。
4. 推荐验证动线：实验室拿门边手电筒 → Tab 看任务提示板（5 条遗留任务只读清单，不排序）→ 推开 Metro 门进站（左上值班播报、右上任务清单，无撤离倒计时）→ 90 秒一段熄灯体验压迫 → 死端配电室测线合闸复明 → 车厢拿第二块软盘 → 站厅捡"复读磁带" → 回收容台两段式入账（条件满足自动核验并 +点数）→ Tab 看收容图鉴。
5. 工厂动线（2026-10-22 新）：实验室另一扇门进工厂·昼（值班播报+任务提示板排班行）→ 北墙读排班表 → 主厅按序启动 2 台风机（歇班会被拒）→ annex 尽头穿门进工厂·夜（深区门开、异常显形、不掉电）→ 深区泵房启动送料机 → 回排班表锁定昼夜（60s 可改锁）→ 拾交接条 / 工牌 / 考勤卡回收容入账。
6. 开发捷径：**Metro 场景内常驻 `Player(Metro开发)`**、**FactoryDay 内常驻 `Player(工厂开发)`**，直接从对应场景 Play 也能玩（双玩家守卫保证只有一个活；⚠️ 从异世界直接 Play 时 WorldPresence.Home 未初始化属测试伪象，验证真实动线请从 SpecimenLab 起）。从异世界直接 Play 的会话**不会自动写正式存档**（只有从实验室起局的会话才自动存）。
7. 存档与菜单动线（2026-12-12 新，验收用；**主菜单英文、游戏内中文**，2026-12-16 定）：打开 `MainMenu.unity` → Play → `NEW GAME`（首次无存档直接开局；有存档会先出 `START NEW GAME` 确认框）→ 等加载屏（开局部署，中文）→ 按 Esc → 暂停菜单（继续 / 保存进度 / 读取存档 / 设置 / 返回主菜单）→ 设置（鼠标灵敏度 / 主音量 / 视野 / 全屏 / 恢复默认 / 返回）→ 返回 → 继续 → 回到游戏且鼠标重新锁住 → Esc → 保存进度 → 底部出现「档位 n · 上次保存 …」→ 返回主菜单 → 确认（读取 / 返回主菜单 / 取消）→ 主菜单 `CONTINUE` 副行显示档位与存档时间 → `CONTINUE` → 回到实验室、点数与装备与保存时一致 → Esc → 读取存档 → 选档 → 读取 → 回到实验室。三档存档在 `%USERPROFILE%\AppData\LocalLow\DefaultCompany\1234\save_1.json … save_3.json`，删档走主菜单 `ARCHIVE` 子页。
   - 编辑器注意：指针锁着时按 Esc 是编辑器自己拦截的（它解锁指针），暂停菜单靠「指针锁被拿走」识别，所以第一次按 Esc 会弹出暂停而不是别的；切到别的窗口再切回来也会自动暂停，点「继续」即可。

## 4. 世界与门拓扑（链式）

```
SpecimenLab(实验室) ↔ Metro(站)
SpecimenLab(实验室) ↔ FactoryDay(工厂·昼) ↔ FactoryNight(工厂·夜) ↔ Flooded_Grounds(水淹区)
```

- 命名约定：**`anywhere-door-X-A` ↔ `anywhere-door-X`**（`-A` 在来路侧）；`PortalWindow` 运行时按门名 + 显式配对（`DoorLinkAutoRepair` 写入）配对；取景参数直接序列化在门上（WorldLink 资产已删除）。
- 世界坐标彼此拉开：Metro 抬高 y+93.9；工厂昼 x≈−4324、工厂夜 x≈+10473；水淹区 y+2134（地面≈2147.8）。
- 门参数、坐标、不变量见 AGENTS.md §4（改门前必读）。

## 5. 玩法系统速查（职责 / 代码 / 关键点）

| 系统 | 核心代码（Assets/Scripts/） | 关键点 |
|---|---|---|
| 门/传送门 | World/AnywhereDoor · PortalWindow | 取景+穿行+开关同步；`SelfTest` 数值自检（AGENTS §5.1）；门关=不可穿 |
| 世界装卸 | World/WorldStreamer · WorldLightIsolation | 装卸唯一裁决者；永不卸：实验室/当前世界/门开着的世界 |
| 世界快照 | Core/WorldPresence | Home/Current/InHome——HUD 按世界切换形态的数据源 |
| 电量 | Player/BatterySystem | 环境通道 + 手电通道叠加；≤50 锁冲刺 ≤25 锁跳；0=瘫倒→起身→实验室重启 |
| 交互 | Interaction/* | 交互物实现 IInteractable 自注册；InteractionLabel 自定义 [E] 文案；HintToast 全玩法反馈出口 |
| 背包/异常物 | Content/Inventory · SpecimenPickup · SpecimenDeposit | 拾取带档案（name/flavor）→ 随身 → 两段式收容入账 → 图鉴；瘫倒掉落全部随身物（含档案，可回头再捡） |
| Metro 渐熄 | World/MetroBlackout · LightGroup · PowerCabinet 等 | 5 灯组每 90s 熄一组；黑暗区段 ×1.5（手电照明时免）；谜题=万用表测线合闸；复明广播 OnPowerRestored 级联（车厢/充电桩/车厢灯） |
| 工厂昼夜 | Core/FactoryShift · World/FactoryShiftController · ShiftScheduleBoard · MachinePowerSwitch · ShiftGate · ShiftClock · GhostProduction · PatrolBeam | 排班钟每 240s 换班，歇班世界死寂（机器停摆/门锁）；按排班表顺序启动 3 台机器（昼 2 夜 1，必然跨昼夜）→ 锁定想要的昼夜（60s 可改锁）；夜班不掉电；锁夜=异常平息；怀表 Q 可主动切换昼夜 |
| 遗留任务 | Core/ContractSystem(+Data/Save) · Content/OrderBoard · World/EndingSequence | 5 条静态目录不排序、按难度定档（40/70/110/150）；条件满足自动核验，回实验室入账；提示板只读，`Tab` 详情；旧档 `completedCount` 兼容迁移为 `completedIds` |
| Metro 末班 | World/MetroLastTrainRush · MetroLastArrival | 末班冲刺=拾车厢异常物触发过载追闪（不锁门）；末班进站=站内复明停留 `arrivalDelaySeconds` 后触发（拾物 8s 宽限）；层域不限时 |
| Metro 异常 | World/EmfStormAnomaly · GhostArrivalEvent · UnreachableLightAnomaly · ChalkTrail | 风暴=灯乱闪+HUD 乱码（Core/EmfStorm.Scramble）；幽灵进站=有征兆无列车；对面的灯=近灭远亮；粉笔箭头=顺行指路/逆行惊吓 |
| 探索道具 | Player/Flashlight · World/FlashlightPickup · MultimeterPickup | F 开关；开灯 +0.5 电/s 但免黑暗加倍；灯锥 ForcePixel（灯多场景必须） |
| HUD | Core/CrtTheme · CrtOverlay；Content/OrderBoard · DutyBriefing | CRT 磷光绿终端风；任务提示板（只读遗留任务清单 + 收容档案区）+ 值班播报；播报进层域触发 |
| 玩家 | Prefab/player.prefab · PlayerMovement | 双玩家守卫（Awake 先到先得）；起身动画；蓄力跳 |
| 存档 | Core/SaveSystem · CoreSaveSections；Content/Inventory.Save · InventorySaveSections；Player/GearComponents | 分节登记；只存已落袋进度；读档后补挂道具组件 |
| 游戏流程 | World/GameFlow · World/WorldStreamer.Session | 主菜单 ⇄ 实验室的整场景切换；切换前先把装卸器的在途操作排空；回实验室 / 退出自动存档 |
| 暂停 | Core/GamePause · World/PauseMenu | 时间归零 + 静音 + 各输入点早退；Esc / 指针锁丢失 / 失焦触发 |
| 设置 | Core/GameSettings · World/MenuUi | `settings.json`；灵敏度乘进视角、音量走 `AudioListener.volume`、视野写玩家相机 |
| 主菜单 | Assets/Scenes/MainMenu.unity · World/MainMenu | 新游戏 / 继续 / 设置 / 退出；Build Settings 第 0 项 |

## 6. 代码分层（ADR-0004，单向依赖）

```
FYP.Core（零依赖：注册表/静态桥/UI主题）
  ↑            ↑            ↑
FYP.Player   FYP.Interaction   FYP.Content（→Core+Interaction）
  ↑            ↑
  └── FYP.World（→Core+Interaction+Player）
FYP.Editor → 全部
```

- 跨层通信走 **Core 静态桥**（PlayerGear / WorldPresence / ContractSystem / EmfStorm / SalvageLedger / CollapsePenalty / GamePause / GameSettings / SaveSystem）。
- 新脚本放对目录；搬迁用 `AssetDatabase.MoveAsset` 保 GUID。
- UI 一律 `CrtTheme`（等宽字/磷光绿/打字机），别自造风格。

## 7. 开发工具与自动化

- **Unity MCP**（编辑器自动化，**stdio 通道**）：本地包 `Packages/com.coplaydev.unity-mcp`（`file:` 引用，**勿改回 git URL**）。Unity 侧 stdio 桥通过 `%USERPROFILE%\.unity-mcp\unity-mcp-status-<project-hash>.json` 发布实际端口 `unity_port`（端口冲突会自动回退，**禁止把端口写死**），DSH 侧常驻 server `C:\Users\14763\.local\bin\mcp-for-unity.exe --transport stdio`，agent 直接用 `mcp__unity__*` 工具（48 个）。⚠️ **8080 的 HTTP 直连已废弃**（`MCPForUnity.UseHttpTransport` 写 0，插件不回连）；`snippets/mcp.py` 那套 JSON-RPC 调用器只在切回 HTTP 时才有意义。完整安装/排障见 **AGENTS.md §6.0**。
- **测试驱动模式**：编辑器失焦 Play 不推进——计时类逻辑用 `snippets/` 反射驱动片段；确定性断言**直接调静态方法**（如 `GamePause.Set(true)` / `ContractSystem.Evaluate()`），别指望手调 N 帧 Update 凑时间（Update 里 `Time.deltaTime` 是真实帧长，帧数与秒数不可换算）。
- **分阶段搭建**：`Assets/Editor/MetroSceneDev.cs` 与 `Assets/Editor/FactorySceneDev.cs`（勘察 Report/Shot + Stage 幂等搭建 + FixPass 视觉修正 + PT_* Play 测试）——新世界照这个模式写。
- **贴墙物件定位铁律**：目测坐标必埋墙（工厂北墙内面实测 z=36.0、annex 南墙内面 z=−83.4，均与直觉差 0.5m+）——一律 `Physics.Raycast` 探到真实墙面再悬挑 0.1~0.3m。
- **门配对工具**：`DoorLinkAutoRepair`（一键配对并配齐）/ `DoorPairFixer`（只读量开门方向）。
- **素材规范**：新增外部素材先查 `Docs/ASSET-SOURCING.md`（CC0 白名单；BBC/freepbr/Zapsplat 排除）。CC0 素材在 `Assets/Resources/Sourced/`。
- **音效**：`generate_audio` 需在 Unity 的 MCP Asset Generation 页配 fal key；无 key 时用程序合成回退（`MetroSceneDev.Stage4_MakeSfx` / `FactorySceneDev.Stage0_Sfx`，WriteWav 手写 RIFF）。

## 8. 已知问题与坑（必读）

1. **Play 中别动 Assets 文件**（含 manage_camera 截图落盘）——会触发导入/域重载，静态全灭、投影材质失效（重开会话即恢复）。截图先停 Play。
2. **编辑器失焦 Play 不推进**（runInBackground 也一样）——计时/协程测试用反射手动驱动 Update/LateUpdate。
3. 域重载后静态注册表清空（PlayerRef/BatterySystem.Instance/Inventory.Instance）——跑 `snippets/repair_singletons.cs`；组件缓存初始化放 OnEnable（勿放 Awake）。
4. SelfTest 玩家站门洞内会假 FAIL（挪开 2m+）；Metro 侧窗镜像判据 dot=−1 属已知表现（自检不补偿 mapYaw180，以实验室窗为准）。
5. 控制台基线 = 6 条历史 missing-script 警告（第三方资产）；「0 报错」指除此之外无错误。
6. **场景清理别按"子树含目标脚本删根"**——Flooded 环境容器 "scene" 曾被整树误删（已从 git 恢复）；只删脚本宿主本体。
7. **从异世界直接 Play = WorldPresence.Home 未初始化**（InHome 恒真 → 播报不触发、任务提示板显示实验室形态）——**验证真实动线必须从 SpecimenLab 起 Play**；`Player(Metro开发)` / `Player(工厂开发)` 只用于局部调试。
8. **层域不限时（2026-12-29 起）**：旧 `ExtractionClock` / `ExtractionTimer` / `FactoryExtractionTimer` / `MetroThresholdPullback` 及 Metro / 工厂场景的倒计时组件已删除；归途门不再定时锁死（关着时按 E 开门）。水淹区自身入口锁死 / 出口开锁流程保留。写新层域不要重新引入倒计时或任务排序。
9. **跨场景引用不可序列化（ADR-0002）**：工厂昼夜控制器需要引用另一个场景（夜侧）的组件——解法是运行时按类型查找（每帧重试直到就绪，自愈域重载与加载次序）。新组件要跨场景拿引用一律照此，别走 [SerializeField]。
10. **夜侧（暗场景）离屏渲染远暗于实机**：异常物/关键道具必须局部补光（ForcePixel）+ 自发光（Metro 软盘、工厂交接本同款先例）；编辑模式截图评审偏暗时先加临时灯再下结论。
11. **父级非均匀缩放的子物体**：局部 position/scale 都会被父级缩放（工厂控制箱按钮曾因此缩到 3cm 并埋进箱体）——要么按比例补偿局部值，要么给子件独立父级。
12. **工厂 4 个 `FanBig01Motor01Animated` 的自动播放已被 Stage1 停掉**（playAutomatically=false）——「歇班=死寂」依赖它；若重建/重置工厂场景，重跑 `FactorySceneDev.Stage1_Core` 会自动再停。
13. **遗留任务目录唯一来源 = `ContractSystem.Data.cs` 静态目录（5 条）**；`OrderBoard.targetCount` 已降为隐藏兼容字段、不再驱动显示。改任务目标 / 难度档 / 奖励只改静态目录；`Inventory.specimenCapacity=5` 仍是收容图鉴容量。
14. **MCP `execute_code` 传输层对 `\n` 二次反转义**（"Newline in constant"）——字符串拼接用 `"; "` 等代替换行；长代码先落盘 `snippets/` 再执行。
15. **Git Bash 的 /tmp 与 Windows python 路径不互通**——JSON 参数用单引号内联传给 `snippets/mcp.py`，或把参数文件放进工程目录。
16. 仓库卫生欠账：`Docs/tools/node_modules`（418 文件已入库）、截图目录跟踪策略待定（当前惯例：验证截图分批入库作证据）。
17. **收容台认领部件别用 `GetComponentsInChildren` 的遍历顺序**：装饰件 `casedeco_low` 可能排在盖子 `caseup_low` 之前，旧判据 `name.StartsWith("caseup")` 会认领到装饰件 → 盖子看着不动、玩家以为「按 E 没反应」。现改为 `transform.Find("caseup_low")` 精确取 + 兜底排除含 `deco` 的名字，`Awake` 先把缓存置 null 防旧域残留。同类「按名字认领子物体」的逻辑都该用 `Find` 而不是遍历。
18. **素材合规**：✅ 2026-10-23 已处置——`sci-fi-train/`（Sketchfab Free Standard 禁止裸文件再分发）与 `MatrixVFX-master/` 的 non-commercial 网格全部移出 `Assets/`（备份在仓库外 `..\FYP-asset-backup\`），本工程只保留 MatrixVFX 的 **MIT** 屏幕空间特效（现 `Assets/Art/VFX/MatrixScan/`）。新增素材前先查 `Docs/ASSET-SOURCING.md`。
19. **美术素材已统一到 `Assets/Art/`**（2026-10-23，移动走 `AssetDatabase.MoveAsset`，GUID 不变）：`Worlds/`（世界包，原 `Material_Scence/`）、`Props/`（道具，原 `items/`）、`Characters/`、`Animations/UAL/`、`VFX/MatrixScan/`。**保持第三方包内部结构原样、不要按文件拆散**；`Assets/Resources/` 内部路径被 `Resources.Load`（字体 / UI 图标 / `Scan/`）字符串依赖，**一律不要动**。新素材规范、体积与引用台账见 `Docs/ART-ASSETS.md`。
20. **编辑器里按 Esc 读不到键**（2026-12-12）：指针锁着时 Esc 被编辑器拦截去解锁指针，暂停菜单改靠「指针锁丢失 / 窗口失焦」识别；代价是切走再切回会自动暂停。用 MCP 自动化 Play 前先确认 `GamePause.Paused == false`（详见 AGENTS §7 第 15 条）。
21. **整场景切换前必须排空装卸器**（2026-12-12）：预载到 0.9 停着的世界会挡住后面所有场景激活。读档 / 返回主菜单一律走 `GameFlow`，别手写 `SceneManager.LoadScene`（详见 AGENTS §3 末条、§7 第 16 / 20 条）。
22. **新增输入点要认暂停**：开头加 `if (GamePause.Paused) return;`——只把时间归零挡不住按键（详见 AGENTS §4「暂停」）。

## 9. 待办路线图（按优先级）

1. **玩家实测** 主菜单 / 暂停 / 设置 / 存读档（2026-12-12 新）+ Metro + 工厂昼夜闭环 + 三世界动线 + 结算反馈层观感。
1′. **工厂时空切换关卡**（用户 2026-12-12 提出）：设计稿已出——`production/levels/factory-time-shift/design-manual-shift.md`（现状诊断 + 节拍表 + 三步因果链 + 实施清单），待评审拍板后搭建。
2. **水淹区玩法闭环**（下一个大项）：积水短路易（耗电 ×2 + 抖屏）、扳手关 3 个排水阀、水位下降露下层区 + 防水涂层；场景自带水/雾/混响/8 个环境音效。
3. 图鉴扩展：Metro 3 + 工厂 3 已就位，水淹区再配 2 件 + 差异化档案（素材建议见 ASSET-SOURCING 的「背影 CRT」「多一人的合影」等）。
4. 更远：探索道具补全（照相机/EMF）、配额递进/结算升级、笔记叙事、提案其余异常池。

> 工厂昼夜玩法已落地（2026-10-22，值班/沉睡模型——设计细节与踩坑见 AGENTS.md §8 第六轮条目）。

## 10. 文档地图

| 文档 | 内容 |
|---|---|
| `AGENTS.md` | 对接手册（最全）：环境/目录/门系统/数值/验收/工具链/踩坑/状态 |
| `GLOSSARY.md` | 术语表——写代码/注释/文档必须遵守 |
| `Docs/adr/0001~0005` | 决策记录：门实现收敛 / 跨场景引用 / 世界常驻 / 程序集分层 / WorldStreamer |
| `FYP_Game_Proposal.md` | 开题提案（历史稿·非正典；调查员 / 配额 / 怪物三段式 / 8 番门均未落地，不作设定依据） |
| `Docs/tools/generate_proposal*.js` | 内容提案生成脚本（已于 2026-12-23 随旧工具链清理；备份见 `..\FYP_cleanup_backup_20261223.zip`） |
| `Docs/ASSET-SOURCING.md` | 素材许可审计（CC0 白名单/黑名单） |
| `.workbuddy-ai/memory/*.md` | 队友工作日志（比 AGENTS 更细的过程记录） |
| 本文档 | 交接总览 |
