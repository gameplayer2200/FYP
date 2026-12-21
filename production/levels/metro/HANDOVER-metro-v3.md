# Metro 站 v3 交接文档：街机终端双游戏（贪吃蛇优化 + 推箱子）与三项创意新机制

> **日期**：2026-12-20  
> **分支**：`feat/metro-arcade-sokoban`（切自 `main@eddbd09`）  
> **改动范围**：仅限 Metro 世界（`Assets/Scenes/Metro.unity` 及 Metro 专属脚本/搭建工具；公共层仅在 `BatterySystem.cs` 补充 5 行 `Recharge(float)`）  
> **术语与分层**：严格遵守 `GLOSSARY.md` 与 ADR-0004（`Core ← Player ← Interaction ← World ← Content`，`World` 不引用 `Content`）

---

## 1. 本次完成了什么

### 1.1 街机《轨道贪吃蛇》卡顿实测与零卡顿重构

在 Unity Play 模式下对原 `MetroArcadeSnake` 做了实机帧时采样，并完成重构与复测：

| 对比项 | 优化前基线（48×32） | 优化后（96×64 终端重构） |
|---|---|---|
| 平均帧率 / 帧时 | 158.8 FPS（6.30ms） | **133.6~136.5 FPS（7.33~7.48ms）** |
| P95 / P99 / Max | 7.46 / 9.01 / 12.80ms | **8.78 / 9.79 / 9.79ms**（连续 3 次吃食物 + 转向 + 闪烁复测） |
| >33ms 掉帧 / Watchdog | 0 / 无 | **0 / 无**（GC >1MB 尖峰 = **0**） |
| `Snake.Update` 峰值 | 1.696ms（吃食物 0.314ms） | **0.218ms**（吃食物 0.110~0.141ms，下降 7.8×） |

**具体优化措施**：
- **按需脏标记重绘**：倒计时从每帧重传贴图（3 秒 ~370 次）降为仅在数字 `3→2→1` 切换时重绘（3 次）；游玩食物闪烁从 `frameCount % 12` 改为固定 `0.22s` 节拍触发重绘。
- **预缓存 8-bit 方波音效池（`MetroArcadeSfxCache`）**：消除每次吃食物 / 转向 / 过关重复 `AudioClip.Create` + `new float[]` 的主线程波形合成与 GC 分配。
- **同帧多键独立入队**：四方向键独立检查写入 2 格转向缓冲，快速拐弯（如 `W+A` 同帧）不再被 `else if` 吞键；新增 `R` 键快速重开。
- **防误锁与抗反光**：开局部署等其他 `PlayerInputGate.Locked` 期间不强行接管；将 `MC_ArcadeScreen.mat` 的 `_Glossiness / _GlossyReflections / _SpecularHighlights` 归零，并在 `MetroArcadeCanvas.ApplyTo` 将 `_Color` 压低至 `0.05`，彻底消除车站对面粉红广告灯把屏幕照泛白的问题。

---

### 1.2 街机终端风双游戏：METRO-OS 选单 +《轨箱调度 / BOX SHIFT》（推箱子）

街机画布升级至 **96×64 Point 采样 CRT 终端像素网格**（`MetroArcadeCanvas.cs`），顶部灯箱同步更新为 `METRO-OS`：

- **入口与键位**：
  - 复电后按 `E` 进入 `METRO-OS // ROM MENU`（`W/S` 或 `↑/↓` 切换，`1`/`2` 直选，`Space`/`Enter` 启动，`Tab`/`M` 游戏中切回选单，`E` 退出并解锁移动）。
- **游戏 1：`1. LINE SNAKE`（轨道贪吃蛇）**：
  - 22×12 棋盘、80 分吐「游戏代币」（15 点，每次进站 1 枚）、120 分破「夜班」纪录抽屏。
- **游戏 2：`2. BOX SHIFT`（轨箱调度 · 终端风推箱子）**：
  - **5 关均经 BFS 求解器验证 100% 可解**（步数 15~23 渐进：`DEPOT 01` → `TRACK 02` → `SIGNAL 03` → `SHUNT 04` → `LAST 0315`）。
  - 操作：`WASD`/方向键移动与推箱（按住连发）、`Z`/`Backspace` 无限步撤销、`R` 重置当前关；推入非目标死角自动红橙闪烁 `! STUCK`。
  - 奖励：过第 3 关吐「游戏代币」（与贪吃蛇共享每次进站 1 枚）；全 5 关通关额外触发 **应急电容补电 +30%** 并在终端显示夜班留言 `03:15 - DO NOT WAIT`；通关页支持 `Space`/`R` 重玩并正确累计 5 关总步数 `TOTAL STP`。

---

### 1.3 Metro 三项创意新机制（不增加地图复杂度）

均沿现有安全岛、隧道与上层 L2 布置，不建新房间、不堵主动线：

| 机制 | 脚本 | 场景落位 | 核心玩法与规则 |
|---|---|---|---|
| **① 信号频闪 & 轨排接地继电柱**（×2） | `MetroSignalRelay.cs` + `MetroShadowStalker.RepelByRelay` + `MetroTrackHazard.RegisterGroundZone` | 安全岛中段 `(-45.45, 94.03, 102.0)`、北段 `(-45.45, 94.03, 152.0)` | 耗 8 电（电量 ≥15% 可拍），冷却 40s。**复明前**：8 秒冷青频闪，瞬间逼退 22m 内暗影（并共振显形隐匿残迹）；**复明后**：48m 内轨排临时接地短路 15 秒，可直接横穿轨排抄近路（末班进站期间仍无效） |
| **② 03:15 异常报时与静默凝视规则** | `MetroClockAnomaly.cs` + `MetroStationClock.BeginReverseSpin` | `MetroGameplay/异常/03:15回声报时`（联动两座站钟） | 进站后定期响起 03:15 钟声、站钟倒转并升起光环——**反直觉规则：听见报时别跑**。黄线内停步静默满 3.5s：补电 +15% 并在同层安全地面凝结 20 点「03:15 停摆铜铃」（每局最多 2 枚）；若惊慌奔跑（0.75s 宽限后 0.25s 滑窗均速 >2.6m/s 或冲刺）：失步惩罚 -12 电 + 周围骤黑 3.2s。自动避开末班进站/冲刺，离站静默清理 |
| **③ 相位隐匿异常残迹**（×2） | `MetroHiddenAnomaly.cs`（订阅 `ScanPulse.OnPulse`） | 隧道中段 `(-49.20, 94.07, 76.0)`、上层 L2 `(-21.00, 108.84, 184.0)` | 给探索道具「探测器」提供 Metro 专属寻宝点：平时仅见青光微芒不可拾取；探测器按 `F` 扫描（或附近信号柱强闪）即显形 25 点「相位干扰核心」并解锁残档 `metro_b7` |
| **④ 独立奖励图标 + 引导残档**（×2） | `MetroSceneDev.Stage13.cs` + `MetroArchiveTable.cs` | `Assets/Resources/UI/Icons/{token,echo_bell,phase_core}.png` | 3 件新增奖励废料均配独立 64×64 像素图标，避开 `ScrapPickup` 对普通 `"scrap"` 废料的「同类只能带一件」拦截；新增残档 `metro_b7`《03:15 调度室备忘》与 `metro_b8`《信号继电柱操作手册》（图鉴残档总数 8 篇） |

---

## 2. 文件清单

### 新增文件
- `Assets/Scripts/World/MetroArcadeCanvas.cs` — 96×64 终端风 CRT 画布、3×5 字体、双线边框、扫描线与预缓存 8-bit 音效池
- `Assets/Scripts/World/MetroArcadeSokoban.cs` — 终端风推箱子逻辑与渲染（5 关 + 撤销 + 死角提示 + 跨关总步数）
- `Assets/Scripts/World/MetroSignalRelay.cs` — 信号频闪 / 轨排接地双模式继电柱
- `Assets/Scripts/World/MetroClockAnomaly.cs` — 03:15 异常报时与静默凝视规则
- `Assets/Scripts/World/MetroHiddenAnomaly.cs` — 相位隐匿异常残迹（扫描 / 强闪显形）
- `Assets/Scripts/World/MetroGuideController.cs` — Metro 非人拟人引导者「03:15 车头值班员」（非战斗对话、状态感知播报、极简 `Idle ⇄ Talk` 点头动画）
- `Assets/Editor/MetroSceneDev.Stage13.cs`、`Stage14.cs` — 阶段 13（街机与新机制）与阶段 14（引导者 FBX 导入、21 套线性 PBR 材质、`MetroGuide.controller`、预制件与 `Metro.unity` 落盘、`Verify14`/`PT_MetroGuide`）
- `Assets/Art/Characters/MetroGuide/`（`metro_guide.fbx`、`MetroGuide.controller`、`Textures/MG_*.png`）、`Assets/Material/MetroGuide/`、`Assets/Prefab/Metro/MetroGuide.prefab`、`production/art/metro-guide/`（Blender 源工程 `metro_guide.blend` 与生成脚本）
- `Assets/Prefab/Metro/EchoBell.prefab` — 「03:15 停摆铜铃」废料预制件（20 点，`iconName = "echo_bell"`）
- `Assets/Resources/UI/Icons/token.png`、`echo_bell.png`、`phase_core.png`（及 `.meta`）
- `production/levels/metro/HANDOVER-metro-v3.md`（本文档）

### 修改文件
- `Assets/Scripts/Player/BatterySystem.cs` — 新增 `Recharge(float amount)` 一次性补电接口
- `Assets/Scripts/World/MetroArcadeSnake.cs` — 升级为 METRO-OS 双游戏宿主、脏标记按需重绘、零 GC 音效缓存、四向独立输入
- `Assets/Scripts/World/MetroTrackHazard.cs` — 新增临时接地保护区 `RegisterGroundZone` / `IsGroundedAt`（带 `PlayerInZone` 隔离与 `OnDisable` 清空）
- `Assets/Scripts/World/MetroShadowStalker.cs` — 新增 `RepelByRelay(origin, radius)` 供继电柱强闪逼退暗影
- `Assets/Scripts/World/MetroStationClock.cs` — 新增 `BeginReverseSpin(seconds)` 与 `StopHands()`
- `Assets/Scripts/World/MetroArchiveTable.cs` — 登记 `metro_b7`、`metro_b8`、`metro_b9`（引导者观察残档）
- `Assets/Material/MetroCustom/MC_ArcadeScreen.mat`、`MC_ArcadeMarquee.mat`、`Assets/Art/Props/MetroCustom/metro_arcade_marquee.png` — 屏幕抗反光 + `METRO-OS` 新灯箱
- `Assets/Prefab/Metro/GameToken.prefab` — `iconName` 改为 `"token"`
- `Assets/Editor/MetroSceneDev.Stage10.cs`、`Stage11.cs` — 同步新灯箱文案、终端提示文案与 `PT_Snake` 选单流程
- `Assets/Scenes/Metro.unity` — Stage13 落盘场景（Git LFS）
- `production/levels/metro/scene-change-log.md` — 补充 2026-12-20 改动台账

---

## 3. 自审修复记录（`shantai-review`）

本轮代码自审共检出 7 项问题，已全部修复并补充自动化断言复测：
1. `MetroClockAnomaly` 报时中途离站或进入末班进站时未清理激活态与站钟 → 已补 `Update` 优先静默清理 + `MetroStationClock.StopHands()`。
2. `MetroClockAnomaly` 首帧瞬时测速易误罚 & 上层 L2 完成报时把铜铃丢回 55m 外一层 → 已改 0.75s 反应宽限 + 0.25s 滑窗测速 + 按高度同层落点（实测 L2 落点 `(-16.00, 108.89, 169.40)`）。
3. `MetroTrackHazard.TickGroundZones()` 在 `PlayerInZone` 检查前运行导致回实验室弹提示 → 已移到校验后并补 `OnDisable` 清理。
4. 新增废料全用 `"scrap"` 撞上「同类废料只能带一件」→ 已生成 `token` / `echo_bell` / `phase_core` 三枚独立像素图标并写回预制件。
5. 推箱子全通画面按 `Space` 无效且 `TOTAL STP` 只显示第 5 关步数 → 已补 `Space/Enter` 重玩与跨关 `totalSteps`。
6. 推箱子第 5 关通关音效同帧叠加两遍 → 已合并为单次 `ClearChimeRoutine()`。
7. 信号继电柱 `strobeLight` 首次创建后不随模式变色变距 → 已改为每次激活同步颜色与射程。

---

## 4. 如何重跑、验收与实测

### 编辑器重跑（幂等）
在 Unity 打开 `Assets/Scenes/Metro.unity`，通过菜单或 MCP `execute_code` 执行：
```csharp
MetroSceneDev.Stage13_Run();   // 刷新灯箱、3 枚图标、预制件、2 座信号柱、报时异常、2 处相位残迹并保存场景
MetroSceneDev.Verify13();      // 只读校验接线与残档总数（期望 relays=2 / clockAnomaly=OK / hiddenAnomalies=2 / archivesTotal=8）
```

### Play 模式自动化验收（均实测全过，控制台 0 Error）
- `MetroSceneDev.PT_Snake()` — **20/20**（断电门控、选单冻结、贪吃蛇转向/吃食物/80 分吐币/防重开/离屏自动退出）
- `MetroSceneDev.PT_ArcadeDual()` — **9/9**（选单、推箱子 LV1 推箱与撤销、LV3 过关吐币、LV5 即时补电 +30%、总步数累计、`token` 独立图标）
- 新机制验收（见 `PT_NewMechanics` 与扩展实帧测试）— 信号柱双模式与动态灯色距切换、接地保护区内外判定、03:15 实帧 4m/s 奔跑惩罚（100→88）、一层与 L2 静默平息同层凝结 `echo_bell`、离站静默清理、相位残迹 `phase_core` 扫描显形与 `metro_b7` 解锁。

### 玩家手测推荐动线（直接打开 `Metro.unity` 点 Play）
1. **开局 0:00**：出门左转看西侧安全岛街机（新 `METRO-OS` 灯箱，停电按 E 提示没电）。
2. **停电期**：沿安全岛南下到 `z=102` 拍中段**信号继电柱**（耗 8 电冷青强闪，逼退 22m 暗影）；感受 **03:15 报时**（停步静默 3.5s 拿铜铃+补电，试一次按 Shift 跑触发失步惩罚）；拿探测器扫 `z=76` 处青光微芒显形**相位干扰核心**。
3. **复明后**：拍安全岛中段或北段**信号继电柱**（耗 8 电临时接地 15 秒，直接横穿带电轨排抄近路）；回门口按 `E` 启动街机 **METRO-OS**，分别试玩 `1. LINE SNAKE`（流畅无卡顿）与 `2. BOX SHIFT`（5 关推箱子 + 撤销/重置/死角警示）。

---

## 5. 后续待拍板事项（给接手队友）

1. **分支合并**：本次改动已推送至 `feat/metro-arcade-sokoban`，待玩家实测满意后合入 `main`。
2. **参数手感调优**：信号继电柱冷却（40s）/ 耗电（8）、03:15 报时触发间隔（140~210s）与静默时长（3.5s）均暴露在 Inspector，可根据实测节奏微调。
3. **历史遗留未动项**：上层 L1 舱口封死问题（见 `scene-change-log.md` 勘察记录）本轮按需求未动地图结构，后续决定开洞还是正式弃用 L1。
