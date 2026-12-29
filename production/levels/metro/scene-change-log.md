# Metro 场景改动台账

> 记录 Metro 世界（`Assets/Scenes/Metro.unity`）每一次布置改动：谁、何时、把什么从哪挪到哪、为什么、由哪个搭建脚本负责。
> **总监口述的布置改动也登记在这里**（来源写「总监口述」），坐标以场景实测为准。
> 坐标为世界坐标（y 已含 +93.9 抬高），旋转为欧拉角 (x,y,z)。「脚本」列 = 负责生成 / 挪位的 `MetroSceneDev` 阶段，改场景请改脚本再重跑，别手摆。
> ⚠️ **口径已过期（2026-12-29）**：台账中「门阈回拉」（`MetroThresholdPullback`）及撤离窗口相关搭建记录属历史变更，相关组件已按新口径从场景与脚本中移除；现行口径见 `production/game-flow.md`。

## 2026-12-22 · 增补提案 P0 波落实（蜂群实现团队 metro-p0-impl，总监批准跳过独立 review 直接提交）

来源：`augmentation-proposal-2026-12-22.md` §2–§5、§10；总监拍板 Q1=A（重访重武装）/ Q3=B（baseDrain 0.2×倍率 3.5）/ Q4=B（轨道车维持否决）/ Q7=A（11:55 有意）/ Q8=A（随机口径）。重跑：`MetroSceneDev.P0Wave.Run()`（幂等）+ `Stage9_P0Wave(skipPlate)`（只挪 5 个值不重建）+ `Stage12_Run`。本波未重跑 `Stage9_Run / Stage10–14`（Stage13 只改测试期望）。

| # | 对象（场景路径） | 原坐标 / 旋转 / 值 | 新坐标 / 旋转 / 值 | 原因 | 脚本 |
|---|---|---|---|---|---|
| 1 | `MetroGameplay/过轨板/过轨板_西走道南段` + pads 判定矩形 | 中心 (−52.55, 94.03, 50.5)；pads z 48.5~52.5 | 中心 z **55.0**；pads z 53~57；新位全宽 z 53.3~56.7 胶囊畅通 | 现位被 `Wall_Exodus_broken_01a_PRE (19)` 压到净空 1.1~1.3 m（CheckCapsule 实测被挡），复电后绝缘子 / 末班记录不可达（P0-3） | Stage9 `Stage9_P0Wave(false)` |
| 2 | `高压警示牌_西走道南段` | (−49.9, 94.03, 53.1) | z **57.6** | 随南板同步 | Stage9 `Stage9_P0Wave` |
| 3 | `站钟_南口` | (−46.6, 97.75, 128.6) | (**−48.9**, 97.75, **129.0**) | 与软盘箱 0.5 m；从南面 z≈100 同时读到两只钟面（P0-2） | Stage9 `PlaceClock` / `Stage9_P0Wave` |
| 4 | `DoorBeaconLight` | 旧值 ≈(−47.89, 97.3, 132.69)（AGENTS 旧门坐标实为此灯） | (**−46.24, 97.9, 134.6**) 门楣前 | 门区读法（P0-2 信标半）；默认创建在 Stage0_Env，Stage9 按名挪位 | Stage9 `Stage9_P0Wave` |
| 5 | `充电桩` | (−39.2, 94.22, 131) yaw 270 | (**−49.2, 94.22, 144.5**) yaw **90**；BoxCollider 0.65×1.70×0.78（视觉尺寸） | 让出过轨板·站厅东出口（视觉盒西缘压坡道 0.14 m），P0-5；OverlapBox 三脚印 0 命中 | P0Wave ① |
| 6 | 4 盏立柱废灯（intensity≈0.01，套件层） | 开阴影 | `shadows = None` | 0.1 天白腾 4 盏阴影灯槽（P0-6，T1:255 口径） | P0Wave ② |
| 7 | 楼梯井空腔临空边护栏（10 柱 + 9 杆） | — | 沿走出测试实测的临空边布置；柱高 1.0，`MC_Hazard` / `MC_Yellow`，带 BoxCollider | 防坠落（P0-7）。**偏离提案 x −8.2**：走出测试证明斜板② 西沿是套件侧墙不是坠落口，真坠落口是楼梯井空腔四周；`P0Wave_WalkOff()` 可复现 | P0Wave ③ |
| 8 | `MC_导视` 楼梯口牌（复用 `metro_sign`） | — | (**−37.5**, 94.03, 129.8)，牌顶 96.55，面朝西 | 关键路径入口地标 + 充电桩挪位后的东出口地标（P0-7） | P0Wave ③ |
| 9 | `MetroGameplay/异常/门阈回拉`（新 GO） | — | 挂 `MetroThresholdPullback`，blackout / beacon 引用显式接线 | 撤离软锁收口（P0-1，Q1=A）：锁门 → 信标锈红 8 s 渐快 + 提示 → `BatterySystem.Drain(当前电量)` → 现有瘫倒管线 | P0Wave ④ |
| 10 | `MetroBlackout` 组件（`MetroGameplay`） | `baseDrain=1`，`darknessMultiplier=1.5` | **baseDrain=0.2**，**darknessMultiplier=3.5** | Q3=B（M1 电量总账：单改 0.2 破坏开灯 / 关灯两难） | P0Wave ⑤ |
| 11 | `MetroGameplay/残档/残档_夜班须知`（b1《值班记录》） | (−44.8, 94.09, 136.5) 骑轨排判定边 | (**−45.8**, 94.09, 136.5)，脚下托面 gap 0.06 | 挪 1 m 到托盘旁箱面（P0-8） | Stage12 表改后重跑 |

验收（t5，经离线 Roslyn 编译 + Unity Play 实测）：编译 0 Error · PT_ClockRail 14/0 · PT_Hazards 7c 南板不扣 · PT_HazardsLate ✓ · PT_NewMechanics 13/0（需在末班演出结束且一次重访边沿后跑；Stage13 3b 按新规则「补电仅 <50%」改期望）· PT_Snake 19/0 · PT_ArcadeDual 9/0 · PT_MetroGuide 9/9 · PT_RushChain 6/0+3/0（宽限 8.00 s）· PT_RushReset 8/0 · PT_VisitReset PASS · PT_ThresholdPullback PASS · Verify8/9/11/12/13/14 全 ✓ · `isDirty=false`。`Packages/packages-lock.json` 的 M 为本波之前既有（Unity 注册表 URL 重写），不属本波。

**待跟进的既有问题（与本波无关、未动）**：① 斜板② 坡顶 z≈134.6 被 `Seal_Floor_Hall` 盖住净空 1.68 m（E-integrate 实测，建议 Play 复核 L2 可达性）；② `PT_HazardsLate` 的 `flashlightComponent=true` 依赖 `GearComponents.Sync()`（Metro 直开玩家无手电组件，建议 PT_Hazards 第 11 步补一行 Sync）；③ `AGENTS.md §4`「Metro↔实验室 81 m」过期（实际 ≈1118 m）；④ `MetroSceneDev.cs:130` 信标默认坐标仍是旧值（Stage9_P0Wave 会挪，不影响本波）。

---

## 2026-12-20 · 玩家视角走查修复（第一、二组）

来源：`player-review-2026-12-20.md` 第一、二组 13 条（总监口头「建议直接做的先做」）+ 第三组已拍板 4 条（8 / 11 / 17 / 20，仍挂起 6 / 12 / 3-射灯 / 18）。重跑：菜单 `FYP/Metro/走查修复(2026-12-20)/全部执行`（`MetroSceneDev.Review20261220.cs`，幂等；生成层面的修正已写回 Stage7 / Stage8 / Stage9 / Stage13 / Models，重跑阶段脚本不会改回去）。

| # | 对象（场景路径） | 原坐标 / 旋转 / 值 | 新坐标 / 旋转 / 值 | 原因 | 脚本 |
|---|---|---|---|---|---|
| 1 | `MetroGameplay/站钟/站钟_南口` | (−46.6, 97.75, 128.6) / (0,180,0) | 同位 / (0,0,0) | 钟盘从「朝来路」改为朝门区，出生点看得到钟盘（走查第 9 条） | Stage9 `PlaceClock` 参数 / `RotateClocksToDoor` |
| 2 | `MetroGameplay/站钟/站钟_北口` | (−46.6, 97.75, 140.2) / (0,0,0) | 同位 / (0,180,0) | 同上 | 同上 |
| 3 | `Spot Light (#17)/Spot Light (9)` @ (−43.4, 106.0, 129.5) | 紫 A000FF / 强度 8 | 冷白 C7D6FF / 强度 1.5 | 门区被照成艳粉（第 10 条） | `TuneDoorSpotLight`（按位置取灯，套件重名） |
| 4 | `Spot Light (#17)/Spot Light (4)` @ (−36.6, 105.8, 129.5) | 紫 A000FF / 强度 8 | 冷白 C7D6FF / 强度 1.5 | 同上——走查文档没标，实机枚举发现它离门更近、才是主凶 | 同上 |
| 5 | `Spot Light (#17)/Spot Light (5)` @ (−23.0, 108.8, 129.4) | 粉红 FF0049 / 强度 7 | 同色 / 强度 2.5 | 同上（射程 119，往门区泼粉） | 同上 |
| 6 | `MC_导视/MC_EXIT牌/…MC_ExitG` 材质 | `MC_ExitG`（图集子区，牌面带朝左箭头） | `MC_ExitPlate` + `metro_exit_plate.png`（119×61，同绿底、EXIT 居中、无箭头） | 牌在归途门正上方，箭头误导（第 16 条） | Stage8 `ApplyExitPlate` |
| 7 | `MetroGameplay/街机/…MC_LampCyan`（面板灯条） | 常亮冷青 | 挂 `MetroArcadeStatusLamp`：停电暗红 (0.45,0.05,0.03) / 复电冷青 | 街机有电 / 没电状态灯（第 19 条）；不加真灯 | Stage13 `EnsureArcadeStatusLamp` |
| 8 | `MetroGameplay/相位残迹/相位残迹_隧道中段/相位微芒`、`…_上层L2/相位微芒` | scale 0.14 | scale 0.20 | 微芒几乎看不见（第 14 条）；HDR 倍率 2.2 在 `MetroHiddenAnomaly.moteBrightness` | Stage13 |
| 9 | `MetroGameplay/复明显形/轨排带电指示` 网格 `metro_rail_live_indicators.asset` | 顶点含世界高度 → 包围盒中心 y 188.3 | 本地坐标 → 世界 y 94.42 | 挂点父链已抬 +93.9，灯落在轨道上方 94 m（第 4 条） | Stage9 `BuildRailIndicatorMesh(Transform)` / `RebakeRailIndicators` |
| 10 | `MC_HeadlightGlow.mat`（末班头灯光斑 + 03:15 回声光环共用） | Opaque、无 `_EMISSION`、贴图 A=255 | Fade（_Mode 2 / 5-10 混合 / 队列 3000）、`_EMISSION`、贴图 A 柔边 | 头灯是黑方块（第 3 条）；根因与运行时兜底见走查文档 §11 | Stage9 `HeadlightGlowMaterial` / `FixHeadlightGlow` |
| 11 | `线_红线 / 线_黄线 / 线_蓝线` 的线缆材质 `MC_CableRed / MC_CableYellow / MC_CableBlue` | 平涂、无自发光 | 加同色自发光 ×0.55，`_EMISSION` 关键字最后开；运行时兜底**只碰 `MC_` 材质** | 三色线在手电下分不出颜色（第 11 条 Metro 半）。review 发现兜底曾沿共享材质 `MetroWire_2` 把归途门也点亮，已回滚三份 `MetroWire_*.mat` 并收窄兜底 | Models `FixWireCableEmission` / `PowerCabinet` / `MetroPoweredReveal` |
| 11 | `SpecimenLab.unity` → `player` 上的 `Flashlight`（场景级新增组件） | 开角 36 / 强度 3.6 / 近身补光 0.7 | 55 / 4.0 / 1.5（= 类默认值） | 改类默认值对场景里已序列化的组件无效（第 11 条） | `FixFlashlightDefaults`（在 SpecimenLab 场景执行） |
| 17 | `MetroBlackout` 组件（`MetroGameplay`） | 复明 = 瞬时 `RestoreAllBase` | `restoreCascadeClip` = `breaker_surge.wav`，间隔 0.35 秒，音量 0.4；级联代码在 `MetroBlackout.RestoreCascadeRoutine` | 复明要有看得见听得着的反馈（第 17 条） | Stage7 / `WireRestoreCascadeClip` |

验收（2026-12-20）：编译 0 Error；Play 抽查第 1/3/4/5/7/10/13/14/15/16/19 条通过（截图在本机 `Temp/MetroReview/`，未入库）；一键菜单六项全部幂等重跑通过。

---

## 2026-12-20 · 非人拟人引导者「03:15 车头值班员」建模导入与站台对话落地

来源：总监 12-20 需求——用 Blender MCP 建一个非人但人形、带 Metro 站怪异感的引导者 NPC（无攻击、仅简单点头对话，不做复杂挥手动作），经预览审查通过后导入 Unity 并落盘到 `Metro.unity`。
重跑脚本：`MetroSceneDev.Stage14_Run()`（幂等，重建材质/状态机/预制件并更新场景实例）；校验：`MetroSceneDev.Verify14()` / `MetroSceneDev.PT_MetroGuide()`。

| # | 对象（场景路径） | 原坐标 / 旋转 | 新坐标 / 旋转 | 原因 | 脚本 |
|---|---|---|---|---|---|
| 1 | `MetroGameplay/引导者/MetroGuide` **(新)** | — | (−48.95, 94.03, 136.25) / (0,126,0) | 站在安全岛西侧黄线内、归途门西北 3.7m / 街机南 3.3m，玩家出归途门即可看见；按 E 触发 CRT 终端对话（仅 `Idle ⇄ Talk` 温和点头动画），随停电/复电/03:15 报时状态动态给站台守则提示并首次收录残档 `metro_b9` | Stage14 |

验收（2026-12-20）：`Verify14` 通过（pos=(−48.95,94.03,136.25) / rot=(0,126,0) / ctrl=True / col=True / lbl=True / anim=MetroGuide / renderers=178 / nullMats=0 / prefab=True / controllerAsset=True）；`PT_MetroGuide` 9/9 全过（含对话锁、翻页、残档 `metro_b9` 收录、关闭解锁），控制台 0 Error、新增代码 0 Warning；实机截图 `PortalDumps/metro_v14_guide_{scene,talk,dialogue_ui}.png` 验证材质线性色值、冷青提灯近光与 5 格物品栏零重叠。

---

## 2026-12-20 · 街机双游戏（贪吃蛇优化 + 终端风推箱子）与 Metro 三项创意新机制

来源：总监 12-20 需求——只开发 Metro、不加复杂地形的前提下新增创意机制；排查街机贪吃蛇是否卡顿并附截图证据；街机新增终端风推箱子游戏。
重跑脚本：`MetroSceneDev.Stage13_Run()`（幂等，含 `Stage11_Run` 文案同步 + 刷新 `METRO-OS` 灯箱）。

| # | 对象（场景路径） | 原坐标 / 旋转 | 新坐标 / 旋转 | 原因 | 脚本 |
|---|---|---|---|---|---|
| 1 | `MC_ArcadeMarquee` 材质 / `MetroArcadeSnake` | 仅单游戏 LINE SNAKE（48×32） | 升级 96×64 终端风「METRO-OS」双游戏选单（LINE SNAKE 零卡顿重构 + BOX SHIFT 5 关推箱子） | 排查贪吃蛇性能并优化至 136.5 FPS / Update max 0.322ms；新增推箱子（撤销/重置/死锁警示/第 3 关吐币/全 5 关补电 +30%） | Stage10 / Stage11 / Stage13 |
| 2 | `MetroGameplay/信号继电柱/信号柱_中段` **(新)** | — | (−45.45, 94.03, 102.00) / (0,−90,0) | 复明前耗 8 电强闪逼退 22m 暗影；复明后耗 8 电临时接地 48m 轨排 15 秒供玩家急穿 | Stage13 |
| 3 | `MetroGameplay/信号继电柱/信号柱_北段` **(新)** | — | (−45.45, 94.03, 152.00) / (0,−90,0) | 同上，布置在站厅与车厢过轨板 N 咽喉段 | Stage13 |
| 4 | `MetroGameplay/异常/03:15回声报时` **(新)** | — | (−46.60, 94.03, 134.00) | 挂载 `MetroClockAnomaly`：听见 03:15 报时须停步静默 3.5s（补电 +15 + 安全岛凝结 20 点「停摆铜铃」），奔跑则惊扰扣电并短黑 | Stage13 |
| 5 | `MetroGameplay/相位残迹/相位残迹_隧道中段` **(新)** | — | (−49.20, 94.07, 76.00) | 探测器扫描 / 信号强闪显形出 25 点「相位干扰核心」并解锁残档 `metro_b7` | Stage13 |
| 6 | `MetroGameplay/相位残迹/相位残迹_上层L2` **(新)** | — | (−21.00, 108.84, 184.00) | 同上，给上层 L2 探索提供探测器扫描回报 | Stage13 |

验收（2026-12-20，含 `shantai-review` 7 项修复复测）：`Verify13` 通过（relays=2 / clockAnomaly=OK / hiddenAnomalies=2 / archivesTotal=8 / 3 枚独立奖励图标 `token`/`echo_bell`/`phase_core` 生成）；`PT_Snake` 20/20、`PT_ArcadeDual` 9/9、新机制全路径（含实帧 4m/s 奔跑惩罚、上层 L2 同层掉落、离站静默清理、继电柱光色切换）全过；控制台 0 Error；连续吃食物+转向复测 133.6 FPS（avg 7.48ms / p99 9.79ms / max 9.79ms / 0 帧 >33ms / Update max 0.218ms）。详细交接见 `production/levels/metro/HANDOVER-metro-v3.md`，截图：`PortalDumps/metro_v13_{arcade_cabinet_fp,arcade_menu,snake_96x64,sokoban_play,sokoban_clear,sokoban_allclear,signal_relay,echo_bell,hidden_phase}.png`。

---

## 2026-12-19 · 总监三问修正（机制前置 / 街机挪位 / 过轨板）

来源：总监 12-19 反馈——地图小、机制来得晚、东西浮在空中；街机找不到；复电后两条轨带电却没有木板走不了。
重跑顺序：`Stage9_Run → Stage10_Run → Stage11_Run → Stage12_Run`（Stage10 会删掉重建「街机」节点，Stage11 必须跟在后面；Stage12 幂等）。

| # | 对象（场景路径） | 原坐标 / 旋转 | 新坐标 / 旋转 | 原因 | 脚本 |
|---|---|---|---|---|---|
| 1 | `MetroGameplay/街机/MC_街机模型` | (0.55, 100.80, 196.00) / (0,270,0) 朝西 | **(−49.45, 94.03, 139.50) / (0,90,0) 朝东** | 原位在 `PAEA01_FPS_Wall_Tunnel_Nexus_01a` 墙件背后的封闭腔体里（x −4~1，z 191~201），而且 L1 整层从 L2 走不到——看不见也走不到。改到归途门西 3.3m、与出生点齐平、安全岛西缘黄线内 20cm，屏幕朝东对着安全岛 | Stage10 |
| 1b | `MetroGameplay/街机/MC_币口` | (0.09, 101.10, 196.00) | (−48.99, 94.33, 139.50) / (0,90,0) | 随柜子：Stage11 按 `TransformPoint(0, 0.30, 0.46)` 自动算 | Stage11 |
| 2 | `MetroGameplay/过轨板/过轨板_站厅` **(新)** | — | 中心 (−42.55, 94.03, 132.00)；包围盒 x −45.01~−40.09 / y 94.01~94.52 / z 130.03~133.97 | 复电后轨排 A 带电，站厅东侧的充电桩 (−39.2,131) / 楼梯口 (−36,128~134) / 复明显形物 (−38.1,128.6)(−38.8,127.6) 全部够不着。同一块 `metro_crossing_plate.glb` x 向 ×3 跨整条轨排；1:00 上楼就先踩一遍 | Stage9 |
| 3 | `MetroGameplay/过轨板/过轨板_西走道南段` **(新)** | — | 中心 (−52.55, 94.03, 50.50)；x −55.01~−50.09 / z 48.53~52.47 | 复电后轨排 B 带电，绝缘子 (−56.3,50) / 残档《末班记录》(−56,50.7) 够不着 | Stage9 |
| 4 | `MetroGameplay/过轨板/过轨板_西走道北段` **(新)** | — | 中心 (−52.55, 94.03, 160.00)；x −55.01~−50.09 / z 158.03~161.97 | 复电后补拿残档《末班残页》(−55,160) | Stage9 |
| 5 | `MetroGameplay/高压警示牌/高压警示牌_站厅过轨口` **(新)** | — | (−45.40, 94.03, 129.30) / (0,180,0) 面朝北 | 板南沿、站在门口就能看见「高压」——给 6:00 的复电埋种子 | Stage9 |
| 6 | `MetroGameplay/高压警示牌/高压警示牌_西走道南段` **(新)** | — | (−49.90, 94.03, 53.10) / (0,180,0) 面朝北 | 南下时看见 | Stage9 |
| 7 | `MetroGameplay/轨道规则` 的 `MetroTrackHazard.pads` | 3 项 | **6 项**：+`过轨板_站厅` x[−45.0,−40.1] z[130,134] · `过轨板_西走道南段` x[−55.0,−50.1] z[48.5,52.5] · `过轨板_西走道北段` x[−55.0,−50.1] z[158,162] | 判定区与板子包围盒一致 | Stage9 |
| 8 | `MetroGameplay/站钟/站钟_南口`、`站钟_北口` 的子节点 `..._MC_SteelMid` 吊杆 | 局部 (0,0,0)，从钟顶往上 3.05m（y 97.95~101.0），钟悬在 3.7m 半空 | 局部旋转 (180,0,0)、缩放 (1,1.15,1) → **落地柱** y 94.01~97.52；新增 `MC_钟柱碰撞` BoxCollider 中心 (−46.6, 95.89, z) 尺寸 (0.14, 3.72, 0.14) | 隧道净高 17m，吊杆够不到顶；和「对面的灯」改立柱式同一个理由，不加新模型 | Stage9 `PlaceClock` |
| 9 | `道具_手电筒_Metro`（场景根对象，不在 Items 下） | (−46.20, 94.85, 130.60)，离地 0.80m 脚下空 | (−47.40, 94.96, 128.50) | 软盘 #1 脚下那只 `Props_Box_T2` 箱顶 (y 94.95)——同一张「值班桌面」 | Stage12 |
| 10 | `道具_万用表`（场景根对象） | (−8.00, 109.55, 160.50)，离地 0.75m | (−9.70, 109.34, 160.30) | `Wall_broken_01c` 碎墙台顶面 109.32；距副闸 (−6.4,160.2) 3.3m 仍能同时看见 | Stage12 |
| 11 | `MetroGameplay/Items/Specimen_复读磁带` | (−44.20, 95.35, 141.50)，悬在西轨正上方 1.3m | (−45.75, 95.65, 141.50) | 站厅东北角，箱子顶，与北口钟柱成组 | Stage12 |
| 11b | `MetroGameplay/道具台面/箱子_复读磁带垫` **(新)** | 复制自 `PAEA01_GroundDecor_Props_Box_T2_01a_PRE (5)`（西走道 z144 那只最小的） | (−45.75, 94.33, 141.50) / (0,15,0)；顶面 95.47，保持源箱子下沉量 | 给磁带垫脚 | Stage12 |
| 12 | `MetroGameplay/残档/残档_夜班须知` | (−47.40, 94.47, 137.60)，下沉 13cm 卡进托盘 | (−47.40, 94.46, 137.60) | 贴门前托盘面 (94.44) | Stage12 |
| 13 | `MetroGameplay/废料/废料_探头_上层L1` → **改名** `废料_探头_上层L2西北` | (−9.00, 100.83, 195.00)，在封死的 L1 死口袋里 | (−21.00, 108.83, 194.00) | L1 整层从 L2 走不到（见下「勘察」），从 v1 起就没人拿到过；挪到 L2 西北角——离楼梯 58m、比面具还深，实测 2m 内无遮挡 | Stage7 表 + Stage12 |
| 14 | `MetroGameplay/废料/废料_挂钟_隧道A` | (−44.00, 94.25, 85.00)，站在轨排 A 上 | (−45.30, 94.06, 85.00) 安全岛 | 复电后不用踩轨就能拿 | Stage7 表 + Stage12 |

验收（2026-12-19）：`Verify9` pads=6 / 过轨板 20 渲染体 2336 tris / 警示牌 20 / 钟柱落地 · `Verify11` 屏幕 / 币口 fwd=(1,0,0) / 代币 / 标签全接线 · `Verify12` 7 件物件脚下 ≤0.45m 都有托面。
Play：`PT_Snake` 19/19（新位置）；`PT_Hazards` 原有全过 + 新增 **7b** 站厅板 / **7c** 西走道南板 / **7d** 西走道北板站上去不扣、**7e** 板外轨排 B −15。
截图：`PortalDumps/done_A~H_*.png`（编辑模式）、`PortalDumps/runtime_door_exit.png`（运行时门口视角）。

---

## 勘察记录（不改场景，备查）

### 2026-12-19 · 三层洪泛填充（0.25m 网格，带高度，踏步 ≤0.3m 可通）

- **L1 整层从 L2 走不到。** L2 地板上的 `PAEA01_Ground_Roof_EntryHath_01a`（x −11.9~−1.9，z 181.4~191.4）在美术上是开着的洞，但 `Sealing/Seal_Floor_Hall`（y 108.5~108.8，x −23~1，z 134~197）把它盖死了；洞下 (−9,183) 是托盘堆 102.6 / 103.0 / 105.0 / 105.4——只能跳不能爬。L1 的两半（西半 x < −14 远厅 / 中间走廊 x −8.5~−5）在 L1 平面上也互不连通。
  → **待拍板**：(a) 本轮放弃 L1，L1 上的东西全挪走（已做：探头）；(b) 下一轮在 `Seal_Floor_Hall` 按舱口范围挖洞 + 把托盘堆重排成 0.3m 一级的回程梯，L1 变成 24×38m 的「藏角落」托盘迷宫。
- 街机原位 (0.55, 100.8, 196) 在 `Tunnel_Nexus` 墙件（x −4.6~−1.5，z 191~201，L1 全高）背后，从 L1 任何可站点向屏幕画线全部撞墙。
- 复电后全站只有 3 块安全区（过轨板 N / 门前地垫 / 平台东沿），站厅与西走道被带电轨排整块切断。
- 浮空实测：站钟 2.6m（吊杆 3m 够不到 17m 顶）、复读磁带 1.3m、手电筒 0.80m、万用表 0.75m；软盘 #1 / 软盘 #2 / 收音机本来就在箱子上。扫出的 118 条「浮空小件」基本是托盘叠放和墙面挂件，合理。

### 方法

- 地面高度图 / 占用图：`Physics.RaycastAll` 从 y=112 向下扫 + `Physics.CheckCapsule` 胸高 (y+0.6~1.75, r 0.18) 清障 + 多层 BFS（相邻格 Δy ≤ 0.3 上 / 0.6 下）。
- 浮空：渲染体包围盒 `min.y` 与正下方最高碰撞面之差。
- 截图：临时相机 `Camera.Render()` 到 RenderTexture → PNG 到 `PortalDumps/`（已 gitignore），不保存场景。


## 2026-12-28 · 表世界换乘与北口磁带站立拾取

- [本轮换乘厅](../../../Docs/Metro/INTERCHANGE.md)使用旧东侧楼梯接入 A 梯、调度室与 B 梯。原检修厅保留，西泵房形成支路。另见[路线图](../../../Docs/Metro/Routes.svg)和[实机验证](../../../Docs/Metro/ProgressTests.md)。
- TH-002 复读磁带原交互点 y=95.6488，玩家站立时脚下 y≈94.11，竖向距离已大于 1.5 米。保持 x=−45.75、z=141.50 和北口站钟不变。垫箱底从 94.33 降至 94.03，等比缩放从 0.647 改为 0.43，磁带交互点降到 94.9565。同步 Stage12_Run 和 Verify12，未修改全局拾取范围。

## 2026-12-28 · 03 站台与异常回程票

表站审核已通过。新增根对象 `回程票_00`，里站以 `MetroReverse_03` 独立常驻。首次剧情进入、票根往返、风机廊桥换线、17 号柜、逆雨红伞、巡检与三处避难柜已接入。四次表里切换计时偏差 0.004 秒，重复进站 0 次，第二轮独立验收运行错误 0。另有 27 件腕部维修拆件只入资源库。详见[里站说明](../../../Docs/Metro/Reverse.md)和[实机画面](../../../Docs/Metro/Review03.html)。
