# AGENTS.md — 《门后领域 / THE BEYOND》项目对接手册

> 面向**接手的开发者与 AI agent**。阅读顺序：本文件 → `GLOSSARY.md`（术语强制）→ `Docs/adr/0001~0005`（设计决策）。
> 文中数值均为**实测 / 代码核对**结论（截至提交 `104f838` + 第六轮素材入库，2026-10-21）。改门 / 传送逻辑前，先读 §4 和 §7。

---

## 0. 项目速览

- **《门后领域 (THE BEYOND)》**：第一人称心理恐怖游戏。玩家从实验室出发，推开一扇门进入异世界（层域），在不限时的层域里回收异常物与废料，自行择机从归途门撤回实验室。
- 当前仓库 = MVP 纵向切片 + Metro / 工厂昼夜双世界玩法闭环：**链式六世界**（实验室 ↔ Metro；实验室 ↔ 工厂昼 ↔ 工厂夜 ↔ 水淹区）、完整门系统（实时取景 + 穿行传送 + 开关同步 + 门名自动配对）、WorldStreamer 世界装卸裁决、玩家基础（电量 / 降级 / 瘫倒 / 起身）、交互与背包、CRT 终端风 HUD、任务提示板（旧系统遗留任务只读清单，不排序、按难度定价、自动核验）/ 收容图鉴 / 值班播报（电费账单已于 2026-12-12 移除）、**存档 / 读档 + 主菜单 + 暂停与设置**（2026-12-12，规则见 §4「存档规则」，切换流程见 §3 末条）、**电子幽灵 AFTERIMAGE-07 观测异常**（2026-12-22，规则见 `design/art/afterimage07-spec.md`）。**2026-12-29 口径修正**：不做委托机制（无签发方 / 接单 / 交差 / 排序）、取消撤离窗口（层域不限时、归途门常开仅按 E 开关；水淹区入口锁死与出口开锁属层域自身流程保留）——见 `production/game-flow.md`。
- 内容方向与扩展规划见 `FYP_Game_Proposal.md`（四支柱：主世界 + 三大世界 + 探索道具 + 异常体道具；单次流程 30~45 分钟）；素材许可规范见 `Docs/ASSET-SOURCING.md`，美术素材盘点（体积 / 引用 / 可回收）见 `Docs/ART-ASSETS.md`。

## 1. 环境与工具链

| 项 | 值 |
|---|---|
| Unity | **2022.3.62f3c1**（Windows；用 Unity Hub 打开仓库根目录） |
| 分支 | `main` |
| 场景（Build Settings 顺序） | `Assets/Scenes/MainMenu.unity`（主菜单，**第 0 项** = 打包后的启动场景）→ `Assets/Scenes/SpecimenLab.unity`（实验室 = 起始世界）→ `Assets/Scenes/Metro.unity` → `Assets/Scenes/Factory.unity`（昼夜在同一场景的两个图层位）→ `Assets/Scenes/Flooded_Grounds.unity`（以上三个 = 异世界）→ `OfficePack.unity` → `Laboratory.unity`。编辑器里从任意场景直接 Play **不经过主菜单**（等于从该场景开局，见 §4「存档规则」）；要看主菜单就打开 `MainMenu.unity` 再 Play |
| 编辑器自动化 | 已装 **MCP for Unity**（包内 `package.json` = v10.3.1-beta.11，本地包 `Packages/com.coplaydev.unity-mcp`，经 `file:` 引用——**勿改回 git URL**，UPM 在本机解析 git 包会报 `not in a git directory`；MCP server 侧 PyPI 包 `mcpforunityserver` = 10.3.0）。**通道是 stdio**（Unity 注册表 `MCPForUnity.UseHttpTransport` 写 0，插件不回连 8080）；桥的实际 TCP 端口由 Unity 动态选择并写入 `%USERPROFILE%\.unity-mcp\unity-mcp-status-<project-hash>.json` 的 `unity_port`（端口冲突时自动回退，**排障必须读取状态文件，不要假定固定端口**），DSH 侧直接跑常驻 uv tool `C:\Users\14763\.local\bin\mcp-for-unity.exe --transport stdio`、工具名 `mcp__unity__*`（**48 个**）；`manage_editor` 的合法 action 只有 telemetry_status/telemetry_ping/play/pause/stop/set_active_tool/add_tag/remove_tag/add_layer/remove_layer/deploy_package/restore_package/undo/redo（**没有 get_state**）。日志 `Library/MCPForUnity/Logs/`；安装与排障见 §6 |

- **AI 上下文策略**：会话上下文窗口已调到 **1M tokens**；用量达到 **42%** 即触发自动压缩（早期消息摘要化）。压缩前把关键约束与未完成事项落到持久文件（本文件 / `HANDOVER*.md`），避免细节丢失。

关键提交（新→旧）：`104f838` 第六轮（sci-fi-train 素材入库 + 收容台 casedeco 根因修复）→ `0c909e0` 新增 HANDOVER.md → `e4e2d03` 第五轮结算反馈层（电费账单/收容图鉴/值班播报）+ 文档补账 → `0f3d68a` 第三/四轮（撤离窗口+手电筒+粉笔箭头+HUD 按世界切换）→ 队友六连（`85a91fb` CRT UI+CC0 素材库 / `345e4ec` 背包交互+收容台两段式 / `e725eae` 图标+验证截图 / `e13c571` autoPair+玩家 prefab 化 / `b3248f1` 起身动画+门配对工具 / `bbd4050` 链式布局落盘）→ `5cf464f` 接单板+电磁风暴/幽灵进站 → `22226b6` Metro 渐熄闭环 → `bca6118` Metro 抬高 +93.9 → `31185c2` 门收尾（判定提前/门同步/出向修正/SelfTest）。（2026-12-29 另有未提交改动：按新口径移除委托机制与撤离窗口。）


## 2. 目录地图

程序集分层见 `Docs/adr/0004`（依赖单向：Core ← Player ← Interaction ← World ← Content）。

```
Assets/Scripts/     按程序集分层
  Core/         PlayerRef PlayerGear WorldPresence ContractSystem EmfStorm
                SalvageLedger CollapsePenalty CrtTheme CrtOverlay FactoryShift NoiseBus
                UiMotion（动效按键/入场进度）UiFx（斜纹/扫光/扫描线/示波/刻度/面板开机）
                CrtChassis（机体装甲板/铆钉/格栅/铭牌/机械卡爪）
                GamePause（暂停闸门）GameSettings（设置落盘）SaveSystem（存档分节登记 + CoreSaveSections）
                Afterimage07State（电子幽灵全局观测态 / 穿门计数 / 用电道具禁用闸门）
  Player/       PlayerMovement BatterySystem Flashlight PlayerAnimatorProxy EmfDetector
                GearComponents（读档后按持有状态补挂道具组件）
  Interaction/  IInteractable InteractionRegistry InteractionRunner（唯一 E 键）
                InteractionLabel HintToast
  World/        AnywhereDoor PortalWindow WorldStreamer(+ .Session 整局切换) WorldLightIsolation LoadDiag
                GameFlow（主菜单 ⇄ 实验室的整场景切换 + 自动存档）
                PauseMenu（Esc / 失焦暂停，自动常驻）MainMenu（挂在主菜单场景）MenuUi（菜单小件 + 设置页）
                Metro 玩法（MetroBlackout/LightGroup/MetroLastTrainRush/MetroLastArrival/Power*/Breaker*）
                工厂玩法（FactoryShiftController/ShiftScheduleBoard/MachinePowerSwitch/ShiftGate/*）
                异常（EmfStorm/GhostArrival/UnreachableLight/ChalkTrail/GhostProduction/PatrolBeam）
                Afterimage07Director（自动常驻 / 出没与溶解）Afterimage07Ghost（R1–R5 观测行为）
                EnemyGhoul（敌人 AI，详见 Docs/ENEMY-AI.md）
  Content/      Inventory(+ .Save 收容图鉴存档) InventorySaveSections InventoryUI OrderBoard Specimen* Archive* ScrapPickup DutyBriefing
Assets/Scenes/        MainMenu.unity（只有一台相机 + 一个 MainMenu 组件）
Assets/Editor/       MetroSceneDev FactorySceneDev DoorLinkAutoRepair DoorPairFixer
                     Afterimage07Importer（GLB → 6 段动画 + Animator + Assets/Prefab/Enemy/AFTERIMAGE07_GHOST.prefab + Resources/Afterimage07Config.asset）
                     ItemIconBaker WorldSlotAudit StaticStateAudit CrtCharsetGenerator LoadHitchProbe ...（2026-12-23 已清理一次性旧工具）
Assets/Prefab/       player.prefab door/ Tables/ ChargeStation/ Enemy/ Build/
Assets/Shaders/      PortalPanelProj.shader
Assets/Art/          第三方素材（Worlds/ Props/ Characters/ Animations/ VFX/）
                     ⚠️ 保持包内结构原样，勿按文件拆散
Assets/Resources/    Sourced/ 为 CC0 素材；内部路径被 Resources.Load 字符串依赖，勿动
Assets/Material/     FYP 自制材质
```

文档：`HANDOVER.md`（交接入门）· `GLOSSARY.md`（术语强制）· `Docs/adr/0001~0005`（设计决策）
`Docs/ENEMY-AI.md`（敌人 AI）· `Docs/ASSET-SOURCING.md`（素材许可）· `Docs/ART-ASSETS.md`（美术清单）
`Docs/CHANGELOG-history.md`（历史演进与逐轮验收证据）

（根目录 `.agents/.claude/.vscode` 等为工具配置，保持现状。）


## 3. 门系统架构（核心）

一句话：**门是实体，传送门是配置**（2026-10-18 起 = 门名约定；2026-12-28 起移除 WorldLink 资产，配对只靠门名推导 + 显式配对）。

- **门拓扑为链式**（2026-10-18 队友重构，替代旧的"实验室中庭一排三扇"）：实验室 ↔ Metro、实验室 ↔ 工厂昼、工厂昼 ↔ 工厂夜、工厂夜 ↔ 水淹区。**命名约定 `anywhere-door-X`（出发侧=主门，无后缀）↔ `anywhere-door-X-A`（目标世界侧=副门）**。现役：实验室 `anywhere-door-Metro` / `anywhere-door-Factory`；Metro `anywhere-door-Metro-A`；Factory `anywhere-door-Factory-A` / `anywhere-door-Flooded-Grounds`；Flooded_Grounds `anywhere-door-Flooded-Grounds-A`。
  - **副门的目标世界推不出来**：`anywhere-door-X-A` 只能推出"X"这个名字，不知道主门摆在哪，默认兜底回实验室（`HomeSceneName`）。所以链式世界的副门（工厂夜 / 水淹区）必须靠**运行时跨场景自愈**（`PortalWindow.OnWorldLoaded`：推导场景里找不到，就在其它已装载世界按门名再找，找到后写进 `runtimePartnerScene`）或一键配对写入显式配对。**"某方向传不过去"先按 F9**：`PortalWindow.DumpAll` 会把每扇门的目标世界 / 配对门 / ready / failed 打进控制台。
- **门配对（`PortalWindow`，2026-12-28 起已无 WorldLink 资产）**：运行时按门名自动推导配对（剥掉 `-A` 后缀匹配），优先级 = 一键配对写入的显式配对（`pairKey/pairPartnerScene/pairPartnerDoor`）＞ 跨场景自愈（`runtimePartnerScene`）＞ 门名推导；`DoorLinkAutoRepair`（Editor）可一键写入显式配对并归一化参数。取景参数（rtHeight/farClip/nearClip/preloadRadius/openingPath/mirrorU）直接序列化在 `PortalWindow` 上。
- **门 `AnywhereDoor`**（挂在门板 `Cube` 上，八扇如上）：`IInteractable`，E 键开关；`SetOpen(open, scheduleAutoClose)` / `SetRespondToKey(bool)`（水淹区入口锁死等门控用，已无撤离锁门）；动画 = 挥法 `spellWindup` → 旋转 `duration`（smoothstep）→ `spellOutro`。
- **实时取景 `PortalWindow`**：把本门 `Cube.001` 的材质槽 `backSlot=0` 换成 `Custom/PortalPanelProj` 投影屏；偏心视锥相机渲染对面世界（渲染时隐藏对面门体全部 Renderer，防递归）；关门时换回原材质/暗板。
- **穿行 `PortalWindow.TryCross()`**（LateUpdate）：
  - 触发：玩家在门平面法线上的带符号距离**跨过提前触发面**即传送；触发面在门根平面往接近侧偏 `crossPlaneLead = 0.25m`（≈面板前 0.2m，修「先穿模再传送」）；
  - 只认**朝门里走**（inward）；`crossPlaneTolerance=1.5` 防远处误触发；`crossCooldown=0.6s` 防双触发；门关着不许穿；
  - 落点 = local 坐标镜像到对门，再沿对门法线放到 **`ExitAdvanceMeters` = `crossPlaneLead` + 2cm（现役 crossPlaneLead=0.40 → 落点 0.42m，下限 0.18）** ——落点必须贴着「门洞取景虚拟相机」的距离（虚拟相机就摆在玩家眼位的镜像点上），否则落地那一帧画面会比门洞里看到的往前窜（0.45m 时代的「过门切一截」就是这么来的）；**但 2cm 余量不能省**——落点正好压在触发面上时，落地后 prevDot 贴着触发面，「跨过触发面」永远不成立，回程门不响应；下限 0.18 避免落进主相机近裁剪面（0.1m）或门板厚度；**朝向与位置成对**（取景与瞬移共用同一映射）；穿行后 `WorldStreamer.NotifyCrossed()` 更新当前世界快照（WorldPresence）。
  - **穿行判定 = 事件 + 状态双保险（2026-12-16）**：事件 = 跨过提前触发面 `crossPlaneLead`（0.4，序列化在门预制件里）或跨过门根平面；状态 = 「门开着 + 人在门洞里 + 在门前触发带内 + 正在往门里走（每帧位移 ≥1.2cm）」。
    只靠事件会出「传送不了」：事件被否（门正关着、人还在门洞侧边）时上升沿已经被吞掉，而门洞投影面板是实体、人最多走到门前约 0.35m 就被挡住，于是再也等不到第二次事件。状态判定每帧都重新成立，不会被吞。穿门被否会打限频日志（`[PortalWindow] 穿门被否`）。
  - 传送后两侧 `ResetCrossBaseline()`（prevDot=0 哨兵），否则对面窗会把玩家立刻弹回来。
- **开关同步 `SyncPairedDoor`**：只在本门状态**变化**时向对门下发 `SetOpen(_, false)`；自动关计时只由被交互门排（防级联）。
- **世界装卸 = `WorldStreamer`（ADR-0005，2026-10-18 落地）**：场景装卸的唯一裁决者，三规则——①玩家进门 `preloadRadius` 装载；②所有关联门远离 2×preloadRadius+2m 卸载；③同时存活上限 `MaxLoadedWorlds=5`（封顶淘汰"需求最弱"）。永不卸载：实验室（homeWorld）、玩家当前世界（穿门登记）、门开着的世界、**常驻名单**。`WorldLightIsolation` 随装载做各世界光照隔离（世界灯只照本世界图层）。
- **链式世界常驻（2026-12-16）**：`ChainWorlds = Metro / Factory / Flooded_Grounds` 在开局第一帧登记进 `ResidentWorlds`（永远预载、永不卸载），`StartupDeployment` 把「预载窗口 ∪ 常驻」一次装完并逐个激活（`RequestActivation` 走 forced 档）——工厂 / 地铁之间的传送因此退化成**纯瞬移**：没有装载、没有激活、没有卸载。代价是开局装载更久、常驻内存更高（由启动页遮住）。
- **穿门不卡顿（2026-12-16）**：① 链式世界开局即常驻并全部激活，穿门时流送器无事可做；② `WorldStreamer.NotifyCrossed` 再开 **0.5s 静默窗**——这段时间 `Tick` 只更新世界账目，不发装载/卸载/激活；③ 预热分两级：建立取景后先从**门洞前方**（raw −`ExitAdvanceMeters`，朝房间内侧）渲染一次 1×1（`RenderDoorwayWarm`，开局部署期间完成），开门动画的 2.6s 里再从**当前穿过去会落的位置**渲染 3 次（`TickExitWarmup`，与 `TryCross` 同一套映射）——第一次穿门时目的地的材质已经编译过；⑤ 贴身段（≤3m）门洞 RT 直接拉满 `maxRtHeight`，最后几步不再有任何 RT 换档重建；④ 穿门后两扇门都 `InvalidatePhoto()`，照片模式不会复用穿门前的旧画面。若仍有卡顿，用 `FYP/诊断/卡顿探针`（`LoadHitchProbe`）录一次，看尖峰归属。
- **世界音频隔离（2026-12-16）**：`WorldAudioGate.Sync(currentWorld)`（由 `WorldStreamer.Tick` 与 `NotifyCrossed` / `HandleCollapseBackHome` 调用）按场景整批静音——只有玩家当前世界与 `DontDestroyOnLoad` 发声，其余场景 `AudioSource.mute = true`（保留播放位置，回去接着响）；**玩家根对象下的音源永远放行**（脚步/电量提示归在初始世界场景，进异世界后不能被连带静音）。
  - 重扫判据是「**已装载场景的句柄签名**」而不是 `sceneCount`：异步装载一开始 `sceneCount` 就 +1，但此时场景 `isLoaded=false` 扫不到音源；等它真正激活 `sceneCount` 不变，旧的「数量没变就不重扫」会让这批音源**永远不被静音**（地铁/水淹区的 `PlayOnAwake` 音景原型就是因此漏声）。现在签名在激活那一刻变化、立即重扫；另有 0.5 秒兜底重扫（覆盖预制件实例里与运行时才生成的音源），并订阅 `sceneLoaded` 在场景刚激活时就地静音。**常驻世界不静音 = 开局就能听见地铁/工厂的声音**，这就是它存在的原因。
- **整场景切换 = `GameFlow` + `WorldStreamer.Session`（2026-12-12）**：读档 / 新游戏 / 返回主菜单都要把所有世界一次换掉，装卸器的逐帧裁决管不了。流程：`GameFlow.StartNewGame / LoadSavedGame / GoToMenu` 排队 → `WorldStreamer.BeginSceneSwitch()`（装卸器不再发起新装载）→ 每帧 `DrainForSceneSwitch()` 直到没有在途操作 → `SceneManager.LoadScene(target, Single)` → `OnSceneLoaded`：`WorldStreamer.ResetSession()` 清账、复位异世界静态状态、回实验室时还原存档 / 清回开局并补跑 `StartupDeployment.Run()`。**为什么必须先排空**：装卸器把邻居世界预载到 0.9 停着（`allowSceneActivation = false`），而 Unity 的场景激活按 op 创建顺序串行放行——有一个停着，后面的整场景替换就永远激活不了。排空调用走装卸器自己的激活路径（把待激活世界记成 `forced`）；6 秒超时则强制放行并告警。实测：世界激活中 / 预载半途两种压力情形下请求切换，0.24 s / 0.35 s 完成；人在异世界里返回主菜单同样即时完成；均无超时。

## 4. 关键数值与不变量（改前必读）

- 门根 `localScale = 0.6048`；`raw = 门局部 z × scale`（米）——raw 为负 = 门前方（玩家侧）。
- **八扇门 = 链式四对**（对象名与坐标以场景为准；2026-12-22 按 `Metro.unity` / `SpecimenLab.unity` 复核了 Metro 一对——门是根级预制件实例，名字在同一段 `propertyPath: m_Name` 的下一行 `value:`，坐标在同一段 `m_LocalPosition.x/y/z`——其余三对只按场景统一了名字）：
  - SpecimenLab：`anywhere-door-Metro` @ (3.78, −1023.98, 5.14)、`anywhere-door-Factory` @ (6.17, −1024, −4.34)（实验室内容根对象 `SpecimenLab` 整体在 y=−1024，门根落地；旧文写的 y≈0 与现值正好差 −1024，是整世界下移前的值）；
  - Metro：`anywhere-door-Metro-A` @ (−46.244, **94.031**, 133.874)，yaw 180（**Metro 世界整体抬高 +93.9**，根对象 `__EA_ART__`/`__EA_SYSTEM__`/`MetroGameplay` 均在 y≈93.9）。⚠️ 旧值 (−47.89, 94.03, 132.69) **不是门**：那是门旁 `MetroGameplay/DoorBeaconLight`（常亮暖黄点光，世界 (−47.9, 97.3, 132.7)）的 x/z，按旧值找门会找到信标灯；
  - Factory：`anywhere-door-Factory-A`（回实验室）、`anywhere-door-Flooded-Grounds`（去水淹区）——坐标未在 2026-12-22 复核，以场景为准；
  - Flooded_Grounds：`anywhere-door-Flooded-Grounds-A` @ (418.70, 2152.85, 440.75)，yaw 180（2026-12-29 从温室挪到西南砖房 `IndBuilding2` 门口；内容整体抬高 y+2134，门口平台 2152.63、门前台阶坡到 2152.4 后接地 2151.63）；同址：锁孔 `Flooded_Keyhole` @ (417.30, 2152.71, 441.00)、瘫倒重生点 `Flooded_RespawnPoint` @ (418.70, 2151.72, 442.70) yaw 180；
  - **门后必须留 ≥4.5m 净空**：取景相机在对门后方 ≈ 玩家到门的距离处，门后贴墙会取景进墙内（门洞一片扁平纯色）。
- 门洞 ≈ 1.225 × 2.106 m；`Cube.001` 两个材质槽：**槽 0 = 门洞内板（投影屏，必须填 0）**；槽 1 = 门框环（填 1 会「门框消失」）。
- `PortalWindow` 取景参数默认值（原 WorldLink 兜底值，现直接序列化在门上）：`mapYaw180` 运行时恒推导为 180°、`mirrorU=0`、`rtHeight=720`、`openingPath=Cube.001/Plane`、`preloadRadius=15`（MaxLoadedWorlds=5 兜住总量）。
- AnywhereDoor 当前实例参数（以提交为准）：

| 参数 | Metro-Lab 门 | Metro 世界门（变体继承） | 三世界六门（portal 预制件） |
|---|---|---|---|
| openAngle | 95 | −180 | 95 |
| duration | 0.8 | 0.8 | 0.8 |
| autoCloseDelay | 10 | 10 | 10 |
| spellWindup / spellOutro | 1.2 / 0.6 | 1.2 / 0.6 | 1.2 / 0.6 |
| startOpen | 0（开局关） | 0 | 0 |

- `autoCloseDelay=10` 的含义：**E 开门后 10 秒自动关**（并同步给对门）。代码 `SetOpen(true, false)` 不排计时——测试时门会一直开着。
- PortalWindow（八实例参数一致）：`backSlot=0`、`crossCooldown=0.6`、`crossPlaneTolerance=1.5`；**`crossPlaneLead=0.4` 序列化在门预制件里**（`Assets/Prefab/door/*.prefab`）——场景没有覆盖值，所以**改 C# 类默认值不会影响现役门**，要调就改预制件；落点 `ExitAdvanceMeters = crossPlaneLead + 0.02` 由它推导；`showDebugOsd` 正式门全为 0（⚠️ 基座 `anywhere-door.prefab` 里为 1，是调试默认——从基座新建门后记得关）。
- `AnywhereDoor.swingAxis`（2026-10-24 新增，枚举 LocalZ/LocalX/LocalY，默认 LocalZ）：门板绕哪条**本地轴**摆。八扇现役门（枢轴在本地 Z）零影响；第三方套件门按「哪条本地轴指向世界上方」实测配置。第三方门挂脚本流程见 §6 末尾。
- **世界槽位规则（2026-10-24 定式，工具 `FYP/世界槽位/` 菜单 = `Assets/Editor/WorldSlotAudit.cs`）**：全部世界常驻同一坐标空间、靠 WorldStreamer 装卸，几何穿插只能靠「各占一片远方坐标」避免——
  - 槽位 = **5000m 网格**，内容包围盒中心对齐槽心（x,z 均为 5000 的倍数）；新世界沿 **−X** 递进（现有：OfficePack=−20000、Shrine=−35000，后续 −30000、−40000…）；
  - 硬约束：任意两世界实体 AABB 净距 **≥2000m**、坐标绝对值 **≤50000**（单精度浮点，越远模型抖动）；
  - 超大世界（如 Shrine 实体盒宽 22km 的远景巨石阵）不强求槽心对齐，满足净距即可；
  - **现状豁免**：Metro↔实验室 81m（垂直分层设计）、Flooded↔Metro 1986m（垂直隔离，差 14m 达标线）、FactoryDay 未对槽（x=−4324 历史位置，净距充足不动）；
  - 新世界入链流程：导入场景 → 菜单 `FYP/世界槽位/审计 + 未入槽世界自动归槽` → 复跑审计全 ✅ → 再接门。
  - ⚠️ 实测坑：整世界平移后**子渲染器的 `Renderer.bounds` 在编辑器进程内保留旧缓存**（跨工具调用仍在），世界坐标审计一律用「网格本地包围盒 × localToWorldMatrix 现算」——工具已内置此法，别再手写 bounds 扫描。
- **物品栏显示规则（2026-12-09 全局约束，2026-12-10 修订）**：`Inventory` 与 `InventoryUI` 均挂在 `Assets/Prefab/player.prefab` 根对象上（2026-12-27 从 `SpecimenLab` 的 `WorldManager` 迁来），`InventoryUI` 运行时自建 `InventoryCanvas`，因此从任意场景直接 Play 都能看到五格。物品栏**永远只有五格**，不额外生成格子。探索道具占固定格位；空着的格子按顺序显示随身物料（废料 / 灭火器 / 异常物，同类合并 ×N），物料多于空位时最后一格显示“+N”。没拾取时五格全空，拾取后才有图标，丢下后图标消失。**新增拾取物的统一入口（2026-12-19 定式，别再手工改 InventoryUI）**：探索道具只在 `Assets/Scripts/Core/PlayerGear.cs` 的 `gearDefs` 目录登记一条 `GearDef { key, icon, displayName }` + 在拾取物里调用对应 `Acquire*`，`InventoryUI` 自动按 `icon` 去 `Assets/Resources/UI/Icons/<icon>.png` 加载并显示，**禁止再往 `InventoryUI.Build.cs` 手写 `slotIcons[...]`**；废料 / 异常物在拾取时传图标键（`AddScrap(icon,...)` / 固定 `floppy`）。图标文件用菜单 `FYP/UI/烘焙道具图标` 或 `ItemIconBaker` 渲染（新增图标记得同步加进 `BakeAll` 与 `InventoryArt.LoadIcon` 可读的目录）。图标缺失时 `InventoryUI` 会报错并用默认图标兜底，但**拾取后看不到图标 / 额外加格仍是缺陷**。
- 回收商店（`Assets/Scripts/World/SalvageShop.cs`）：手电筒 / 扫描器 / 任务面板**只从商店购买**，点数来自废料 → 收容台回收（`SalvageLedger`）；实验室内挂 `InteractionLabel` 的 `shop` 物件是唯一入口。
- **存档规则（2026-12-12 定式）**：
  - 文件：`persistentDataPath/save_1.json … save_3.json`（三个档位，`SaveSystem.SlotCount = 3`；本机 = `%USERPROFILE%\AppData\LocalLow\DefaultCompany\1234\`）。旧的单档 `save.json` 首次访问时自动改名为 `save_1.json`（仅当 `save_1.json` 不存在）。分节登记：`SaveSystem.Register(ISaveSection)`，现有三节——`"core"`（装备持有 `PlayerGear` + 回收点数 `SalvageLedger` + 已结算遗留任务 `ContractSystem`）、`"inventory"`（收容图鉴）、`"player"`（电量）。要存新状态 = 在**它所属的程序集**里写一个分节并在 `SubsystemRegistration` 登记；Core 不反向引用上层状态。设置另存 `settings.json`，与存档互不影响。
  - **档位绑定（`SaveSystem.Slot` / `IsBound`）**：一局只属于一个档位。主菜单 `CONTINUE · SLOT N` 读该档并绑定、`NEW GAME · SLOT N` 清回开局并绑定；编辑器直接从任意场景 Play 是**未绑定**会话（`Slot = 0`），自动存档一律不写盘（曾经把空开局覆盖掉真存档，2026-12-12 实测）。暂停菜单 `SAVE PROGRESS` 走 `GameFlow.SaveNow()`：未绑定时落到档位 1 并从此绑定——手动保存是玩家的明确动作。
  - **只存已落袋的进度 + 实时处境快照**：回收点数、装备持有、收容图鉴、已结算的遗留任务（`ContractSystem` 的 `completedIds`）、电量、以及快照 `world` / `position` / `yaw` / `pitch` / `phase` / `playedSeconds`。**不存**：异世界内部状态（谜题 / 门 / 拾取物 / 张力 / 换班钟）、随身未收容的东西（按规则本来就不保留）。读档后异世界按新的一局重新装载，但人放回保存时所在的世界与落点。
  - 自动存档：游玩期间每 30 秒（`GameFlow.TickAutoSave`）、回到实验室的上升沿、退出游戏时、`MAIN MENU` 离开前；写的都是**本局绑定的那个档位**（未绑定则 `SaveSystem.Write()` 返回 false，不写盘）。暂停菜单 `SAVE PROGRESS` 是手动档。**只有本局起始世界 = SpecimenLab 的会话才自动存**（`GameFlow.CanAutoSave`）——从异世界直接 Play 做测试不会碰正式存档，手动 `SAVE PROGRESS` 仍会写。
  - 整场景替换后必须调 `WorldLightIsolation.ResetSession()`（在 `GameFlow.OnSceneLoaded`）：否则该静态账本（`applied`/`homeBitsApplied`/`worldBits`）沿用上一局，`Sync()` 跳过 `ApplyHome`，新装的实验室灯带着默认 `cullingMask=-1` 照进异世界——实测读档后工厂夜班不再一片黑。
  - 读档 / 新游戏都先**整场景重装实验室**（玩家与 HUD 都住在起始世界，异世界随之卸掉），读档后 `GearComponents.Sync()` 按持有状态补挂道具组件；读档再由 `GameFlow.TickPlacementRestore()`（落位器）按 `SaveSystem.TakePlacement()` 快照把玩家送回保存时的世界与落点（经 `WorldStreamer.BeginRestore` 优先激活目标世界、`PlayerRef.Teleport` + `PlayerMovement.SetLook` 落位、`WorldStreamer.NotifyCrossed` 更新世界快照，`ResetAllCrossBaselines` 清门基准）。目标世界不可用或 20s 超时则退回实验室出生点。开局部署的黑幕会等落位完成才淡入（`GameFlow.RestorePending`）。已知且有意保留：异世界里的免费测试拾取物会随世界重载重新出现。
  - 删档 = 主菜单 `ARCHIVE` 子页里删对应档位（`SaveSystem.Delete(slot)`）；删空后该行副行显示 `SLOT n · EMPTY` 并变回 `NEW GAME`。删档不动 `settings.json`，也不动其他档位。
- **暂停**：`GamePause`（Core 静态闸门）冻结 `Time.timeScale`、`AudioListener.pause`；**凡是直接读 `Input` 的脚本都要在开头 `if (GamePause.Paused) return;`**（只把时间归零挡不住按键）。新增输入点时照抄。指针的放出 / 锁回只由暂停菜单和回收商店管。
- **相机视野（FOV）只有一个写入者**：`GameFlow.Update` **每帧**调 `GameSettings.ApplyFov()` 把设置里的视野写回玩家相机。局部"推镜头"（如 Metro 街机游玩时收窄视野）**不要直接写 `cam.fieldOfView`**（下一帧就被冲回去），改写 `GameSettings.FovScale`（默认 1，`ApplyFov` 会乘进目标值；用完设回 1）。
- **UI 视觉语言（2026-12-19 重画：机体装甲 + 机器视觉）**：屏幕是机器人自己的视觉系统，所以 UI 画成**它身上的零件**——面板 = 装甲板（`CrtChassis.Plate`：炭钢底 + 上下板厚倒角 + 内嵌暗缝 + 机柜网格 `CrtTheme.Scan` + 四角铆钉 + **双线**切角框 `CrtTheme.Frame`），标题带 = 铭牌（`CrtChassis.Nameplate`：冷青竖标 + 散热格栅 + 状态灯），按钮悬停 = 一对机械卡爪夹上来（`CrtChassis.Clamps`），不是"发光"。配色不变：冷白刻印字 `Ink` / **冷青光学色** `Done` / 烧橙 `Warn` / 锈红 `Danger`（**主色禁用暖黄/琥珀**，橙只作警示）。`CrtTheme.Panel` / `LightPanel` 已按此实现，HUD 面板、任务提示板、残档窗、播报、暂停与设置、交互标签全部继承。回收商店是全屏机构报表式列表。
  - **动效基础设施（2026-12-19，用户明确"动效满意"，改 UI 别把动效改没了）**：`Core/UiMotion`（按键指数平滑 `To` / 入场进度 `Progress` / 翻转检测 `SetFlag` / 错峰 `Stagger`，全部 unscaled，暂停时照常播；**键名由调用方拼，同一屏内不重名**）+ `Core/UiFx`（斜纹 `Hazard`、扫光 `Sweep`、扫描线 `ScanLine`、示波线 `Wave`、刻度尺 `Ruler`、点阵环 / 扫描臂、浮尘、面板开机 `PanelBoot` / 遮罩 `Veil`）。已接线：按钮悬停平滑 + 进入瞬间扫光 + 按下回弹；主菜单入场（标题逐字打出、按钮错峰滑入、扫描终端主图开机）；暂停菜单 / 主菜单各模态页换页时的面板开机；滑条显示值平滑。**逐帧变化的透明度一律走 `GUI.color`，不要逐帧改颜色去建 `GUIStyle`**（样式按颜色缓存，会被撑爆）。
  - **主菜单主图 = 手持扫描终端**（`MainMenu.DrawScannerArt`）：装甲外壳 + 上下滚动斜纹带 + 镜筒（点阵环 + 切角镜座 + 扫描臂 + 回波点）+ 示波窗 + 刻度游标 + 传感桅杆 / 两侧关节模块 / 底部线缆。**不画门**（主题是《致命公司》那一路的工业终端，不是"门缝透光"）。
  - **机器人第一视角层**（`Core/RobotVisor`）：上下导轨带端板螺栓 + 对走的扫描游标 + 四角 L 形支架 + 左右关节臂 + 左下机体钢印 `noname // 机体`（玩家 = AI 机器人 noname，FYP-07 编号已弃用，见 `design/narrative/canon.md`）；遥测仍只留右下两行（方位 / 速度）。电量块 = 能源舱（装甲底板 + 铆钉 + 电池图标 + 百分比 + 冲刺/跳跃图标 + 蓄力刻度 + 底部状态线左端压状态色），**不画长条**。
  - **字体分工（2026-12-16 排版重整，防"AI 模板感"）**：BebasNeue `Display` 用于主菜单大标题（86px、字距 0.5）、按钮主标签（21px、字距 1.2）、档位序号、kicker（13px、字距 7——宽字距只允许出现在"极小字号+极短词"）；`Data` = **Courier Prime 打字机衬线**，只用于副行/时间戳/对话框正文/机构代号（英文-only，不再用作按钮主标签）；`Cjk` = 中文正文，**优先系统比例字体**（微软雅黑 → 苹方 → 思源黑 → 黑体），取不到才退回包内 NotoSansMonoCJKsc（等宽中文满屏会发硬，像终端 demo）；`Note` = Caveat 手写体，**一次画面最多一处**，只给"人留下的痕迹"（主菜单左下便签）。
  - **字距规则（2026-12-16 第二轮）**：中文 0.4、英文按钮标签 1.2、副行 0.6、小代号 1.8~2.6；**禁止**再出现"每个字都拉开 2.4+ 的全大写英文"（那是最强的 AI 海报感来源）。分隔一律用 `CrtTheme.Rule`（两端渐隐 1px），不用贯穿整行的实线。
  - **实心感 = 粗体 + 深色投影（2026-12-16）**：标题、按钮主标签、面板标题、交互提示一律 bold（`CrtTheme.Style(..., bold:true)`，动态字体由 Unity 合成粗体），并加一层 1~2px 近黑投影（`CrtTheme.Tracked(..., shadow:true)` 或 `CrtTheme.Label(...)`）。参照《致命公司》：先把字"立"在画面上，再谈排版；细体 + 低对比是"AI 稿"的观感来源。
  - 主菜单档位行左侧带 `01/02/03` 序号（打字机字体、暗色），形成不对称起点；右键档位行 = 删档确认框（`MainMenu` 的 `Confirm.Delete`），ARCHIVE 页也走同一个确认，删除只有这一条路径。**开局部署 / 门阈校准装载页 = 纯视觉遮蔽**（`ThresholdLoadScreen`：整屏压黑；正中 60 段光学环——已完成的段随进度点亮、白色扫描头独立绕圈；环下细进度条；**不显示任何文字 / 世界名 / 百分比**，避免破坏代入感；**开局部署至少显示 4.5 秒**（`StartupDeployment.MinBootSeconds`），世界装得快也让启动动画读得出来）。**开局收尾必须走 `ThresholdLoadScreen.Reveal(秒)`**：黑幕保持不透明，再用 2.2 秒 smoothstep 单调节奏亮到游戏画面（**不做任何亮度抖动/闪烁**——8Hz 上电闪烁实测被玩家读成"画面在闪，像出故障"），`Hide()` 直接撤黑幕会把画面硬切，属缺陷。电量 HUD 见上一条（能源舱 = 装甲底板 + 电池图标 + 百分比 + 机能图标 + 蓄力刻度 + 状态线），**不画长条**。
- **机器人第一视角层 = `Core/RobotVisor`（2026-12-16）**：自动生成、`DefaultExecutionOrder(-100)`（**比所有 HUD 先画**，电量块/准心/提示条/目标框都压在它之上）。只画视窗上下边轨与等分刻度、四角光学角标、开机自检打字机（每次 Play 一次，3 秒淡出）。**遥测只留右下两行**：方位、速度（坐标 / 视场 / 系统标识 / 张力 / 锚定仪表 / 横向扫掠线都已按需求撤掉——重复读数只会糊屏）。版面分区：左上 = 电量块，右上 = 任务提示板 / 值班播报 / 异常物计数。暂停 / 回收商店 / 装载页接管界面时整体收起。交互物由 `InteractionRunner.DrawTarget` 画成**投影到物体身上的目标框**（四角括号 + 中心十字 + 引线 + `[E] 文案` 与距离读数），出画面才退回中下提示条；**框的锚点取交互物及子物体渲染器的包围盒中心**（门的交互锚点在门根/贴地，直接投影会把框画到门槛上），每 0.25s 复算一次以跟上门板开合。准心受机体供电驱动：`Crosshair.SetSignal(0~1)` 只由 `BatterySystem` 每帧写，供电见底时准心变暗并掉帧闪烁。
- **UI 文案与排版规则（2026-12-16 定式，方案 = A 终端档案 Terminal Dossier）**：**主菜单全英文**（含从主菜单进入的设置页：`MenuUi.SettingsPage(panel, false)`）；**游戏内全部中文**——HUD、交互提示、回收商店、任务提示板、值班播报、暂停菜单与暂停里的设置页。字体：正文/标签默认 `CrtTheme.Cjk`（NotoSansMonoCJKsc，中英文都能排）；`pixel:true` = ShareTechMono（只给纯英文小件）；`display:true` = BebasNeue（只给英文标题，**中文会掉字形，禁止**）；`CrtTheme.HasCjk` 按文案内容自动选族（`Panel`/`LightPanel` 标题、`MenuUi` 标签都已这么做）。按钮 = **无边框文字行**（`MenuUi.Button`：常态只有一条随文字收窄的淡分隔细线，悬停铺低透明度柔光 + 线转冰川青 + 文字提亮；点击热区仍是整行；成组按钮先 `MenuUi.FitWidth` 取本组最大宽度再统一传第 5 个参数）；列表项用 `MenuUi.LinkRow`。行高 48 / 行距 18（`MenuUi.RowH/RowGap`），别把按钮贴在一起、也别用方方正正的长条底板。⚠️ ShareTechMono **没有 CJK 与 `→ ✓ ─ 「」《》` 字形**：中文串一律走 Noto（可用全角标点与 `✓ ─ ▓`），纯英文串避开 `→`。

## 5. 验收与自检（动传送相关必做）

### 5.1 `PortalWindow.SelfTest`（数值自检，权威）

```csharp
// execute_code 片段（注意门对象名已是 -A 后缀约定，见 §3）
var win = GameObject.Find("anywhere-door-Metro-A").GetComponentInChildren<PortalWindow>(true);
var m = typeof(PortalWindow).GetMethod("SelfTest");
var args = new object[]{ null };
bool ok = (bool)m.Invoke(win, args);
return ok + " :: " + (string)args[0];
```

合格标准：门洞四角 NDC = ±1.0000；采样轴 |u|=|v|=1.0000（w = 门洞实长 1.225 / 2.106）；镜像判据 dot(U轴, 相机右) = +1.0 → `PASS（偏心视锥正确）`。
注意：玩家站门洞内 / 贴太近时会**假 FAIL**（玩家自身被量进去）；挪开 2m+ 再测。

### 5.2 回归清单（自然管线）

0. 新增世界门最低验收（2026-10-17 定式）：① 实验室窗 `SelfTest` PASS；② 双向穿行落点 = 对门门洞前方 `ExitAdvanceMeters`（现役 0.42m，朝向保持行进方向），且穿门前后画面连续（落点与门洞取景同一个机位）；③ 站世界侧门前 2~4m 反看门洞，应看到实验室内部（门后净空 ≥4.5m，见 §4）。
1. Play → 走近实验室门（进 `preloadRadius`=15）→ 目标世界预载、两窗就绪（WorldStreamer 装载，灯随装载隔离）；
2. E 开门（等动画到位，约 2.6s）→ 走过去：应在**贴到面板前 ~0.2m** 触发（不再穿模）；落点在对面门洞槽内、朝向保持行进方向；
3. 从 Metro 侧走回来：同样通过；
4. 门外折返、绕门框蹭走：不误触发；门关着不能穿；
5. 开 / 关任一门：对面 1~2 帧内同步；
6. 双窗内容：Metro 侧窗内显示 Lab 世界（明亮）；Lab 侧窗内是 Metro 房间（本身是暗场景，偏暗正常）；
7. 控制台无报错（基线：§7 第 5 条——只有 6 条历史 missing-script 警告，无 error）。

## 6. Unity MCP 工作流（agent 专用）

- 通道 **stdio**，DSH 侧跑常驻 `mcp-for-unity.exe --transport stdio`，工具名 `mcp__unity__*`（48 个）。
- `manage_editor` 合法 action 只有 telemetry_status/telemetry_ping/play/pause/stop/
  set_active_tool/add_tag/remove_tag/add_layer/remove_layer/deploy_package/
  restore_package/undo/redo（**没有 get_state**）。
- 日志：`Library/MCPForUnity/Logs/`
- **从零接入 / 重装步骤 → `Docs/MCP-UNITY-SETUP.md`**（一次性，已配置完成）
- 第三方门挂脚本流程见 §7 末条。

## 7. 已踩过的坑与排查

1. **Play 运行时别动 Assets 文件**：在 Play 中增删 Assets 里的文件会触发资产刷新，可能让运行中的材质/窗口状态失效——曾导致 SelfTest 读出 0 向量 + 4 条 `_UDir` 材质报错（重开会话即恢复，非代码缺陷）。清理截图请先停 Play。
2. **编辑模式截图无效**：先确认 `Application.isPlaying` 为 true 再截。
3. **「门自己关了」**：先看 `autoCloseDelay`（E 开门 10 秒后自动关，设计行为）；再确认是否有人按 E（`InteractionRunner` 选最近交互物，门的 InteractionRange = 3m）。
4. **SelfTest 假 FAIL**：玩家站门洞内 / 贴太近（见 §5.1）。
5. **控制台 6 条 missing-script 警告**：历史遗留（第三方资产），与门系统无关；「0 报错」是正常基线。
6. **OSD 调试叠加**（如「PortalWindow SpecimenLab 映射Y180…」）：由 `showDebugOsd` 控制；定稿前两门都设 0。
7. **判活不要用 `as Component == null`**：见 `InteractionRunner.IsAlive` 注释（必须 `ReferenceEquals` 再判 Unity 对象空）。
8. **脚本搬迁必须用 `AssetDatabase.MoveAsset`** 保 .meta GUID，否则场景引用全变 Missing（ADR-0004）。
9. **execute_code 片段写法**：`Vector3` / `float` 字面量带 `f`；失败响应结构 `{success:false,data:{errors:[...]}}`；长脚本先落盘再执行。
10. **Play 失焦冻结 → 穿门「穿不回去」**：`LateUpdate` 里 `cooldown -= Time.deltaTime`，冻结时 dt=0 → 首次穿门写入的 0.6s 冷却永不归零、`TryCross` 不再执行（症状：正向穿行成功、反向不动、prevDot 卡在哨兵 0）。测试法：反射把该窗 `cooldown` 置 0 再驱动 `LateUpdate`；真实游玩时钟正常、无此问题。
11. **新建 .cs 后 refresh 必须 `scope:"all"`**：用 `scope:"scripts"` 时 Unity 不会导入新文件，引用处报 `CS0103: The name 'X' does not exist in the current context`（改已有脚本才用 scripts）。
12. **MCP 实例名会瞬时抖动**：偶发报 `Unity instance 'FYP@<hash>' not found. Available instances: ['Lesson06_Assets@...']`，重试即恢复；`refresh_unity` 每次都会先回一次 `Connection closed before reading expected bytes` 然后 `Refresh recovered after Unity disconnect/retry`，属常态。
13. **误删预制件 → 场景只剩空壳**：删掉 `anywhere-door-Metro Variant.prefab` 后，Metro 场景的门变成 "Missing Prefab" 空壳（kids=1、无 `Cube.001/Plane`）并刷控制台报错；`git checkout` 恢复预制件 + `AssetDatabase.Refresh` 后场景内自动复原（只要场景文件没在缺失期间被保存过）。教训：门实例引用的预制件别直接删，先改场景再删。
14. **MonoBehaviour 的可变静态字段 = 全员共写，不是私有变量**：场景里同类组件常有多个实例（道具 6 个、门 8 扇）。任何实例每帧无条件写静态字段，都会覆盖别人的写入。
    实例：`Crosshair.holdRatio` 是 Core 里的静态桥，`HeldItem.Update()` 里未携带的分支调 `ClearHoldCharge()`——6 个道具里 5 个没拿在手上的每帧都把持有者刚写的蓄力进度清成 -1，表现为「道具能丢、但蓄力白圈永远不出现」。
    **规则**：① 跨层 UI 状态的写入者必须唯一（只在持有者分支写）；② 确实需要多方写时带 owner 归属校验；③ 新增 `private static` 可变字段前先问「这个类在场景里有几个实例」。
    复核工具：菜单 `FYP/静态状态审计`（`Assets/Editor/StaticStateAudit.cs`）列出所有「MonoBehaviour + 可变静态字段」的类。
15. **编辑器里按 Esc 读不到**：指针锁着时按 Esc 是**编辑器自己拦截**的（它解锁指针、甚至让 Game 视图失焦），`Input.GetKeyDown(Escape)` 不一定送得到脚本。暂停菜单因此同时监听「指针锁被拿走」和 `OnApplicationFocus(false)`（`PauseMenu.Update`，带 0.6 s 恢复宽限 + 0.3 s 开启宽限防抖）。打包后的程序里 Esc 正常进脚本。**副作用：窗口失焦也会自动暂停**——用 MCP 自动化 Play 时，驱动任何按 `deltaTime` 走的逻辑之前先确认 `GamePause.Paused == false`。
16. **停在 0.9 的预载 op 会挡住后面所有场景激活**（见 §3 末条）：任何 `LoadScene(..., Single)` 之前必须先 `DrainForSceneSwitch()`；排空只能走 `forced` + 装卸器自己的 `Activate`，**别在外头直接改 `allowSceneActivation`**——那条 op 记录会在 `preloadedOps` 里留到永远，装卸器之后的放行判断都会被它带偏。
17. **用 MCP 测菜单点击**：向 Game 视图发合成鼠标事件可行——`Resources.FindObjectsOfTypeAll<EditorWindow>()` 里取类型名 `UnityEditor.GameView` 的窗口；游戏像素 → 窗口坐标 = 私有属性 `targetInParent`（反射读）的 `position + (x, y)`；`gv.SendEvent(new Event { type = MouseDown, button = 0, mousePosition = … })`。⚠️ **相邻事件要隔开约 20 个编辑器帧**（`EditorApplication.update` 里计数），同一帧或逐帧连发会被编辑器丢弃；`MouseDrag` 同理可发。**键盘事件送不进 `Input`**（Esc 之类只能反射调方法，或由人实测）。日志里"发完立刻读状态"读到的是**上一个事件**的结果。
18. **Unity 在后台时锁指针报 `Failed to confine the cursor - ClipCursor failed: 拒绝访问。`**：引擎自己打的 error，只在编辑器不在前台时出现（MCP 自动化 Play 的常态），前台手动 Play 不会；与脚本无关，`Cursor.lockState` 照样报 Locked。
19. **Console 开了 Collapse**：内容相同的日志被合并成一条——世界第二次预载时 `[WorldStreamer] 开始预载世界 …` 不再显示。别据此断定"没执行"，要看带时间 / 帧号的日志或直接读状态。
20. **场景切换类操作别用 `GameFlow` 之外的写法**：直接 `SceneManager.LoadScene` 会留下上一局的装卸记账、`WorldPresence`、张力等静态状态（主菜单里张力导演会继续跑）。一律走 `GameFlow.StartNewGame / LoadSavedGame / GoToMenu`。
21. **用编辑器脚本 `new Material(Standard)` 创建的材质，`_EMISSION` 关键字会被反复剥掉**（2026-12-20 实测；`metro_materials.json` 管线出的 MC_LampCyan 等不受影响）：① `SetTexture` / `SetColor` 之后存盘会被剥；② 每次脚本重编译 / 重导入，内存里也会丢，之后任何一次 `SaveAssets` 就把剥掉的状态写进文件。Metro 末班头灯「黑方块」的根因就是创建时开了关键字、随后 `SetTexture(_EmissionMap)` 又抹了。对策：编辑器脚本改这类材质时**关键字放最后开**、判断用 `shaderKeywords` 列表（`IsKeywordEnabled` 连全局状态一起算，会误判成"已开"）；使用方加运行时 `EnableKeyword` 兜底（`MetroLastArrival` / `MetroClockAnomaly` / `MetroPoweredReveal` / `PowerCabinet`——**兜底只碰 `MC_` 自制材质**，glTFast 导入的 `MetroWire_*` 等是和归途门共用的共享材质，开了关键字门会自发光）；**提交前重新核对一遍文件**。
22. **改 `Flashlight.cs` 的序列化默认值不会影响实验室里的玩家**：`SpecimenLab.unity` 的 `player` 上有一个**场景级新增**的 Flashlight 组件，序列化着开角 / 强度 / 近身补光的旧值；Metro 场景的玩家没有这个组件、由 `GearComponents.Sync()` 运行时补挂（用类默认值）——两个世界看到的手电会不一样。改默认值后在 SpecimenLab 场景跑菜单 `FYP/Metro/走查修复(2026-12-20)/11 玩家手电参数同步到类默认值`。
23. **`PlayerInputGate` 是一个全局布尔、没有引用计数——谁 `Set(true)` 冻人，谁关闭时就必须还原**（记下 `hadLockBefore`、关的时候 `Set(hadLockBefore)`）。2026-12-20 实测：残档阅读窗 `ArchiveReader` 按 E 关窗的分支只置空了 `entry`，而它每帧都在 `Set(true)`，关窗后没人解开 → 读任何残档后人物都卡死（用户在南端堆梯旁读「配电纸条」时撞上）。新增任何"打开面板 + 锁输入"的界面，关闭分支一律走带还原的方法，别手写 `xxx = null`。


## 8. 当前状态

**待办（按优先级）**

1. 玩家实测主菜单 / 暂停 / 设置 / 存读档（2026-12-12 新，步骤见 HANDOVER §3 第 7 条；重点是编辑器里按 Esc 的手感与失焦自动暂停是否合意），连同 2026-12-16 的 UI 英文化与居中排版一起看：标题 `门后领域 / THE BEYOND`、档位按钮两行居中、商店/任务提示板/暂停面板文案是否仍有漏翻或方框
2. 玩家实测 Metro + 工厂昼夜闭环 + 三世界门动线
3. 工厂时空切换关卡（用户 2026-12-12 提出设计）：设计稿在 `production/levels/factory-time-shift/design-manual-shift.md`（主动换班版；同目录 `layout.md` 是强制换班时代的旧稿）——待评审 §13 的六个拍板项，之后按 §11 三步搭建
4. 水淹区玩法闭环（下一个大项）
5. 收容图鉴扩展：水淹区配 2 件 + 差异化档案
6. 仓库卫生：截图目录跟踪策略（旧工具链与临时文件已于 2026-12-23 清理）

**相关文档**

| 内容 | 位置 |
|---|---|
| 历史演进 / 逐轮验收证据 / 素材清理记录 | `Docs/CHANGELOG-history.md` |
| MCP for Unity 从零接入步骤 | `Docs/MCP-UNITY-SETUP.md` |
| 《原神》式卡通渲染 / VFX 调研（技法拆解，来源待核对） | `Docs/RESEARCH-TOON-VFX-GENSHIN.md` |
| 风格化着色器与 VFX 路线（Built-in 可行性、分档、shader 骨架；**未实施**） | `Docs/TECH-STYLIZED-VFX-ROADMAP.md` |
| Metro v2「轨道规则三段式」设计与验收 / 贪吃蛇街机技术报告 | `production/levels/metro/gameplay-v2.md` · `production/levels/metro/tech-report-snake-arcade.md` |

**提交约束**：`.git/hooks/pre-commit` 的「`.cs` 超 20 KB 拦截」已按用户要求停用（2026-12-13）。
钩子原文保留在 `.git/hooks/pre-commit.disabled`，需要恢复就把文件名改回 `pre-commit`。
原来的意图仍然算**建议**而非硬性限制：单个 `.cs` 别长期长到几十 KB，按职责拆开更好读。
注意 `.git/hooks/` 不纳入版本控制——队友和 CI 本来就没有这条约束。

**编辑器菜单约束**（2026-12-23 用户明令）：不准擅自新增 Unity 顶部菜单 / 工具栏入口或 `CreateAssetMenu` 菜单根；
确实需要新菜单时一律挂在既有的 `FYP/` 下，且**必须先经用户明确同意**再写。禁止用游戏名作菜单根。

写新函数、新规则前，先搜项目里有没有现成的。

## 9. 术语速查（完整见 GLOSSARY.md）

世界=场景；实验室=起始世界；异世界=其余世界；门=可交互实体（门框/门板/门洞）；传送门=门的运行时行为；门配对=按门名约定/显式配对推导的运行时配置；电量=生命值；瘫倒=电量归零后重启；交互物=可按 E 的物体；交互中枢=玩家身上唯一持有 E 键的组件；异常=层域中违反常理的事件；异常物=要回收的目标物。

写代码 / 注释 / 文档必须使用表内术语；用「任意门 / 传送点 / 地图 / 血条」这类外来词会被视为缺陷。
