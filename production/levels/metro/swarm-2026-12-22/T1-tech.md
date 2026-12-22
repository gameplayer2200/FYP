# T1 · 技术预算：Metro 世界实测 tris / 灯 / 渲染体余量 + 四类增补手段成本档

> 蜂群 metro-swarm · 技术预算员 T1-tech · 2026-12-21 · 只读调研（未改 Assets/ 与 production/，未进 Play，未保存场景；场景 `isDirty` 全程 false）
> 对象：`Assets/Scenes/Metro.unity`（Unity 2022.3.62f3c1 · Built-in RP · D3D11 · Linear · 质量档 Ultra）· 术语按 `GLOSSARY.md`
> 方法：Unity MCP `execute_code` 只读统计（`sharedMesh.GetIndexCount/3` 计面、`activeInHierarchy && enabled` 计激活）+ `mcpforunity://rendering/stats` + 文档核对（AGENTS.md §3/§4/§7、level-design.md §8-9、gameplay-v2.md §8、scene-change-log、HANDOVER-metro-v3、player-review-2026-12-20）

---

## 0. 结论先行

| # | 结论 | 证据 |
|---|---|---|
| 1 | **激活三角面已从基线 98,900 涨到 137,562（+39%）**，激活渲染体从 197 涨到 **455（+131%）**。增量一半是引导者（178 个蒙皮渲染体 / 18,092 tris），三分之一是两张新残档剪贴板（每张 6,176 tris） | §1 预算现状表 |
| 2 | **逐像素灯槽已顶满，不是「还能加几盏」的问题**：`pixelLightCount = 4`，现役 66 盏激活灯里 42 盏开软阴影，18 盏射程 100 m 的隧道灯让隧道里每个物体同时被十几盏灯覆盖、抢 4 个槽。新加灯 = 挤掉现有灯，不是净增 | §2 硬上限 |
| 3 | **三角面不是瓶颈，draw call / 阴影 / 每帧 CPU 才是**：套件 684 个激活渲染体里 537 个没标静态（只用 5 个材质、下面 0 个脚本），引导者一个 NPC 占 178 个 SkinnedMeshRenderer；全场景无遮挡剔除数据、相机远裁剪 1000 m（雾 170 m 结束）。draw call **编辑模式无法实测**（`UnityStats` 给的是编辑器整帧累计值），已标「未实测」并给出 Play 实测法 | §2 / §9 |
| 4 | **减面能腾 ~60k tris 且不改变观感**：6 件 Poly Haven 废料 72,024 tris（实测）→ 减到 ~8k；3 张剪贴板 18,528 → ~600；引导者 178 → 17 个渲染体（draw call −161）。合计激活面 137.5k → **~60k（−56%）** | §6 |
| 5 | 四类增补成本：**纯逻辑机制 / 复用 GLB 摆位 = 低；新 GLB = 低～中；新实时灯 = 中～高**（成本不在灯本身，在 4 槽竞争与阴影通道） | §4 成本档表 |
| 6 | 运行时开销：街机双游戏**有实测**（整帧 133.6～136.5 FPS、`Snake.Update` 峰值 0.218 ms、GC 尖峰 0）；03:15 报时与信号继电柱**未实测**（只有功能断言），但代码事实显示每帧成本可忽略（无射线 / 无分配 / 仅 MPB 写色；继电柱激活 8 秒期间多 1 盏无阴影 ForcePixel 灯） | §7 |
| 7 | 常驻内存：四世界（实验室 + Metro + 工厂 + 水淹区）资产闭包估算 **≈ 1.28 GB**（贴图 1,154 MB + 网格 92 MB + 音频 37 MB），Metro 自身仅 ~124 MB；水淹区一家 460 MB，是常驻内存的大头，不在 Metro 这边 | §2.4 |

---

## 1. 预算现状表（实测 vs §8 基线）

### 1.1 MetroGameplay 子树（与基线同口径）

| 项 | §8 基线（2026-12-16，文档） | **本次实测（2026-12-21）** | 增量 | 备注 |
|---|---|---|---|---|
| 可见（激活且启用）渲染体 | 197 | **455** | **+258（+131%）** | 口径 = `activeInHierarchy && enabled`；全量（含未激活）521 |
| 可见三角面 | ≈ 98,900 | **137,562** | **+38,662（+39%）** | 全量 175,462 |
| 其中自制模型 | ≈ 16,000 | ≈ 22,900（243 个 glTFast 网格，含未激活） | +6,900 | 过轨板 ×4、警示牌 ×2、站钟 ×2、继电柱 ×2 等为基线后新增 |
| 其中 6 件 Poly Haven 废料 | ≈ 77,000 | **72,024**（9 渲染体） | −4,976 | 文档为估值；实测：面具 18,900 / 喇叭 15,814 / 探头 13,571 / 收音机 10,168 / 灭火器 9,913 / 挂钟 3,658 |
| 实时灯（全场景） | 65 / 66 | **66 / 67** | +1 | 新增 = 引导者提灯 `LanternLight`（Point, I 1.1, r 2.8, 无阴影） |
| Missing Scripts | 0 | **0**（全场景 104 个 MonoBehaviour） | 0 | — |
| 材质数 | 未记 | **85 个独立材质 / 461 槽位**（激活） | — | 全部 `Standard`；`MC_*` 50 / 套件 1 / 其它 34（glTFast、Poly Haven、引导者 `MG_*`）；30 个开着 `_EMISSION`；与归途门共用资产文件 = **0** |
| MonoBehaviour | 未记 | **92（激活 80，36 种）** | — | 见 §1.3 |
| 碰撞体 | 未记 | 95（激活 85）：Box 68 / Capsule 5 / MeshCollider 22（全部非凸、静态）；触发器 0 | — | 全场景 773 |

**增量归因（与基线可逐项对账）**：DefD（激活 − 引导者）= 277 渲染体 / 119,470 tris；再减 2 张新残档剪贴板 12,352 ≈ 107,100 → 与基线差 8k 来自过轨板 2,336 / 相位残迹 2,008 / 继电柱 1,848 / 警示牌 736 / 其它。渲染体：455 − 178（引导者）− 36（继电柱）− 20（过轨板）− 20（警示牌）− 12（相位残迹）≈ 189 ≈ 基线 197。**结论：增量全是真实内容增长，不是口径差异。**

### 1.2 MetroGameplay 分组（激活渲染体 / 激活 tris，按 tris 降序）

| 组 | tris | 渲染体 | 说明 |
|---|---|---|---|
| 废料 | 72,024 | 9 | 6 件 Poly Haven photoscan，导入设置全部 `meshCompression=Off`、Read/Write 关、法线导入、切线 Mikk；**探头是 SkinnedMeshRenderer**（静态道具走蒙皮，无法静态合批） |
| 配电室 | ≈ 6,300（全量 27,706） | 71（含未激活） | `副闸_箱体/power_box_01_box` 19,856 tris 是**未激活**的蒙皮网格（占 2.14 MB） |
| 残档 | 19,194 | 13 | `clipboard.fbx` **每张 6,176 tris**（值班记录 / 配电纸条 / 夜班须知）；末班残页用便签堆 10 渲染体共 ~550 tris 才是正确量级 |
| 引导者 | 18,092 | **178** | 全部 SkinnedMeshRenderer、17 材质、骨骼 ≈ 26 根（178 个网格各绑全套骨骼，`bones` 合计 4,628）；`Animator.cullingMode = AlwaysAnimate`；**`avatar = null`**（Verify14 只验了 controller，没验 avatar） |
| Items | ≈ 8,100（全量 12,144） | 30 | 复读磁带 3,794 + 1,036、充电桩自制模型 2,232；`Alien_Cyclops` 2,084 与旧充电桩 1,976 未激活 |
| 复明显形 | ≈ 1,200（全量 8,398） | 18 | 信号灯核心 1,036 / 末班记录 6,176 复电前失活 |
| 异常 | ≈ 3,600（全量 4,450） | 11 | 对面的灯 1,036；轨道暗影剪影 832+ 未激活 |
| 尾节车厢 | 3,750 | 41 | 自制车厢 GLB 3,618 |
| 过轨板 | 2,336 | 20 | 4 块（含 ×3 缩放的站厅板） |
| 相位残迹 | 2,008 | 12 | 2 处 |
| 信号继电柱 | 1,848 | 36 | **每柱 18 渲染体 / 924 tris**（笼式灯柱 GLB 按材质拆 18 个子网格） |
| 街机 | 1,324 | 17 | 96×64 画布走 MPB |
| 站钟 / 警示牌 / 导视 / Sealing / 黄线 / 台面 | 2,170 | 64 | — |

### 1.3 MetroGameplay 之外的根对象（全场景激活 1,157 渲染体 / 200,656 tris）

| 根对象 | 激活渲染体 | 激活 tris | 独立材质 | 备注 |
|---|---|---|---|---|
| `__EA_ART__ (#75)` 套件 | **684** | 44,554 | **5** | 全是 MeshRenderer；**147 个标了 BatchingStatic / Occluder / Occludee / ContributeGI，537 个没标**；子树内 0 个脚本（运行时没有任何东西会动它们）；687 网格 / 90,732 顶点 / 全 UInt16 索引；**668 个网格 Read/Write 开着** |
| `MetroGameplay` | 455 | 137,562 | 85 | 见 §1.1；其中 23 个 BatchingStatic（Seal_* 封板） |
| `anywhere-door-Metro-A` | 7 | 1,052 | 3 | 归途门 |
| `道具_万用表` | 9 | 3,640 | 3 | 场景根对象 |
| `Player(Metro开发)` | 1 | 13,744 | 2 | 直接 Play 用的占位玩家（`UAL1_Standard/Mannequin` 1.58 MB）；带 2 台相机 + AudioListener |
| `道具_手电筒_Metro` | 1 | 104 | 1 | — |
| `__EA_SYSTEM__` / `Metro_PRO_Information` | 0 | 0 | — | 系统层（灯 / 封板逻辑），无渲染体 |

**MonoBehaviour（MetroGameplay 内 92 个，36 种）**：InteractionLabel ×30、ScrapPickup ×10、ArchivePickup ×6、LightGroup ×5、SpecimenPickup / ScanTarget / PowerWire 各 ×3、MetroStationClock / MetroSignalRelay / MetroHiddenAnomaly 各 ×2、其余 24 种各 ×1（MetroBlackout / MetroLightController / MetroTrackHazard / MetroLastArrival / MetroClockAnomaly / MetroArcadeSnake / MetroGuideController …）。OnGUI 使用者 3 个：`OrderBoard`、`DutyBriefing`、`MetroGuideController`。
**可变静态原始字段（AGENTS §7 #14 口径，MG 内）**：5 处 / 3 个名字 —— `OrderBoard.panelBottom`、`MetroBlackout.PowerRestored`（事件，合理）、`PowerWire.lastUseFrame`（**3 个实例共写**，新脚本别再照抄这种写法）。

---

## 2. 硬上限与余量表

### 2.1 渲染管线硬上限（实测 `QualitySettings` / `PlayerSettings`）

| 项 | 实测值 | 含义 | 余量判断 |
|---|---|---|---|
| 质量档 | **Ultra**（索引 5，6 档） | 编辑器与打包同档 | — |
| **`pixelLightCount`** | **4** | Built-in 前向：每个物体最多 4 盏逐像素灯（`ForcePixel` 优先，`Auto` 按重要性排序），再 4 盏逐顶点，其余走球谐近似 | **0 余量**。66 盏全是 `Auto`，18 盏 `Point Light (9)` 射程 100 m → 隧道内任一物体被十几盏灯同时覆盖、抢 4 槽。走查第 3 条（末班头灯「看不出照亮」）、第 12 条（配电室工作灯照不亮柜子）的嫌疑就在这 |
| 阴影 | `All` / 分辨率 `High` / 距离 **150 m** / 4 级联 / `DistanceShadowmask` | 级联只对已关闭的那盏 Directional 生效；无烘焙数据 → **42 盏阴影灯每帧全部实时渲染阴影图**（点光 6 面 / 盏） | **0 余量**。42 盏里 **4 盏强度 0.01 的立柱废灯也开着软阴影**；6 盏名为「Area Light - start game」实为 Point（I 0.35～1.5，射程 20～136 m）也开软阴影 |
| 烘焙 | `lightingDataAsset = NULL`，lightmap 0 张，Light Probe 0，Reflection Probe 0（全场景） | 所有光照纯实时；环境光 Flat；无探针 → 动态物体只吃环境光；6 盏真·面光（若有）在 Built-in 无烘焙时不生效 | 新增灯不能指望「烘焙掉」；想省阴影只能关 |
| 遮挡剔除 | `umbraDataSize = 0` | 200 m 隧道隔墙看不见的东西照样提交 | **大余量**：套件 147 个物体已标 Occluder/Occludee，烘一次即可 |
| 相机 | FOV 60 / 近 0.3 / **远 1000 m**；雾 Linear 15～170 m | 远裁剪是雾终点的 5.9 倍 | 远裁剪改 250 m 即免费缩小视锥 |
| 抗锯齿 / 色彩 | MSAA 2× / Linear / HDR 开 / `asyncUploadBuffer 16 MB` | — | — |
| 门洞取景 | `PortalWindow` 四道闸：30 m 内 / 门洞在屏内 / 门板未关 / 照片模式（门洞像素高 < `photoPixelHeight` 才降频）；RT 720p，≤3 m 拉到 **1440p** | 开门且门洞在画面里 = **每帧多渲染一整个对面世界**（Metro 门洞里是整片隧道；实验室门洞里反之是 Metro） | 新增 Metro 几何会**同时**抬高实验室侧门洞取景成本；Metro 门洞取景实验室则由实验室决定 |

### 2.2 灯光普查（全场景 67 盏 / 激活 66）

| 归属 | 类型 | 阴影 | 激活数 | 说明 |
|---|---|---|---|---|
| `__EA_ART__` 套件 | Point | Soft | **36** | 16 对隧道灯：`Point Light (9)` I 2.2 / **r 100**，`Point Light (10)` I 1.7 / r 25，z = 30.6～188.7 每 ~10 m 一对；+4 盏立柱灯 **I 0.01** / r 10（废灯） |
| `__EA_SYSTEM__` | Point | Soft | 6 | 「Area Light - start game」×6，实为 Point，I 0.35～1.5，**r 20～136 m**，上层大厅 |
| `__EA_SYSTEM__` | Point | 无 | 7 | 上层 / 楼梯氛围灯 |
| `__EA_SYSTEM__` | Spot | 无 | 10 | 彩色射灯，**r 118.5**，I 3～9（走查第 10 条已降两盏） |
| `MetroGameplay` | Point | 无 | 6 | DoorBeaconLight 1.3/13 · 车厢灯 1.1/6 · 车厢门头灯 0.7/5.5 · 配电室工作灯 2.2/9 · 对面的灯 3.0/14 · 引导者提灯 1.1/2.8 |
| `道具_万用表` | Point | 无 | 1 | 指示灯 |
| `__EA_SYSTEM__` | Directional | Soft | 0（关） | — |

**灯组（`LightGroup` ×5，用序列化数组引用灯、用 MPB 改自发光，不动共享材质）**：LG1_上层远厅 10（8 阴影）· LG2_上层中段 5（1）· LG3_对面隧道 16（16）· LG4_隧道A远段 7（7）· LG5_门区与楼梯 15（10）→ **53 盏受渐渐熄灭控制（42 盏阴影全在组内），13 盏不受控**（10 射灯 + 门区信标 / 工作灯 / 对面的灯 / 提灯 / 万用表 / 车厢灯等）。

**激活灯数随停电进程的变化（实测推算）**：

| 阶段 | 激活灯 | 阴影灯 |
|---|---|---|
| 开局 | 66 | 42 |
| LG1 熄 | 56 | 34 |
| LG2 熄 | 51 | 33 |
| LG3 熄 | 35 | 17 |
| LG4 熄 | 28 | 10 |
| LG5 熄（全黑） | 13 | **0** |
| 复明 | 66 | 42 |

→ 渲染开销峰值在**开局 0:00 与复明后**，全黑时最轻；新加的阴影灯会让峰值更高。

### 2.3 Draw call：未实测 + 结构估算

- **编辑模式无法实测**：用场景自带玩家相机 `Camera.Render()` 到 1280×720 RT 后读 `UnityStats`，四个朝向读数完全相同（batches 19,540 / tris 3,906,664 / shadowCasters 15,918）——那是编辑器整帧（Scene 视图 + 预览）累计值，不是单相机的。`mcpforunity://rendering/stats` 在编辑模式全 0。**必须 Play 模式取**（方法见 §9）。
- **结构估算（按渲染体数，Built-in 无 SRP Batcher）**：套件 684（147 静态 → 合批后 ~5～10；537 非静态 → ≥537）+ MetroGameplay 455（23 静态；178 蒙皮不可合批）+ 门 7 + 万用表 9 + 玩家 1 ≈ **视锥内 600～1,150 个 draw call**，再加 42 盏阴影灯的投影通道（每面按射程内投影体计）。长隧道视角 + 无遮挡剔除 + 远裁剪 1000 m 时接近上限；背对隧道、贴近墙时减半。
- **合理区间（工程口径，PC / Built-in / 60 fps）**：整帧 **≤ 1,000 batches 且 SetPass ≤ 200** 为舒适线；本作有 42 盏阴影灯，建议自设 **≤ 600 batches**（含阴影通道）。现状估算已压线，**新增内容的 draw call 余量在合批前 ≈ +50 个渲染体**；套件标静态 + 引导者合并后 ≈ **+300**。
- **静态合批的注意点**：`LightGroup` 用 `MaterialPropertyBlock` 改 201 个自发光渲染体——带 MPB 的渲染体会从静态批次里单独拆出来，所以那 201 个仍是独立 draw call；其余 ~336 个非自发光套件件 + 147 个封板才是合批收益（684 → ~210）。

### 2.4 常驻内存（链式世界开局即装、永不卸载）

`AssetDatabase.GetDependencies(scene, recursive)` 闭包 + `Profiler.GetRuntimeMemorySizeLong`（Unity 运行时格式，编辑模式估算，**非运行时常驻集实测**）：

| 世界 | 贴图 | 网格 | 音频 | 合计 | 备注 |
|---|---|---|---|---|---|
| 实验室 SpecimenLab | 27 张 / 47.4 MB | 90 / 11.6 MB | 0 | ≈ 59 MB | — |
| **Metro** | 48 张 / **101.7 MB** | 433 / 17.7 MB | 15 / 5.1 MB | **≈ 124 MB** | 四张 2048² 图集（DXT5 10.7 MB ×2、BC7 8 MB ×2）；Poly Haven 废料各 1024² 反照率 + 法线；10 张未压缩小图全是自制 UI/灯箱（≤0.1 MB） |
| 工厂 Factory | 150 张 / **241.7 MB** | 101 / 21.0 MB | ~0 | ≈ 263 MB | 全 DXT；`ShiftWatchman_LowPoly` 31k tris 单网格 2.7 MB |
| 水淹区 Flooded_Grounds | 156 张 / **369.1 MB** | 340 / 53.4 MB | 8 / 37.3 MB | **≈ 460 MB** | 大量 4096² DXT1（10.7 MB/张）；`Assets/Art/Worlds/` 下没有它的目录，资产散在 217 个预制件里 |
| **四世界并集（开局常驻集）** | **350 张 / 1,154.3 MB** | **923 / 92.3 MB** | 37.3 MB | **≈ 1.28 GB** | 不含 RenderTexture（门洞取景 720p/1440p、阴影图集）、场景对象、物理、托管堆 |

机器：NVIDIA RTX 4060 Laptop（`SystemInfo` 在 D3D11 编辑器下误报 7 MB VRAM / 15 MB RAM，不可信；按 8 GB VRAM 档看）· AMD Ryzen 7 7840H 16 线程。编辑模式（只装 Metro）`totalAllocated 400 MB / reserved 1,291 MB`。

**余量判断**：贴图 +500 MB 在 8 GB VRAM / 16 GB RAM 档是安全线；**禁止再入库 4096² 未压缩或 2048² ARGB32 贴图**（`Assets/Art/Props` 已有 3 张 2048² ARGB32，各 22 MB）。Metro 新增一件 GLB（图集瓦片材质）≈ 0 新贴图，内存可忽略。

### 2.5 「还能加多少」量化余量表

| 资源 | 现状（实测） | 软上限（依据） | **余量** | 先腾再加 |
|---|---|---|---|---|
| 逐像素灯槽 / 物体 | 4 / 4（被 r=100 灯占满） | 4（`pixelLightCount`） | **0** | 把 18 盏 `Point Light (9)` 射程 100 → 12～15 m，每物体被覆盖灯数从十几盏降到 2～3 盏，4 槽才真正可用 |
| 阴影灯 | 42 盏（每帧 ~250 个阴影面） | ≤ 8 盏（工程口径） | **0（超 34）** | 关 4 盏 I=0.01 废灯 + 6 盏「Area」的阴影 = −10 盏 / −60 面；套件 16 对隧道灯保 1 对带阴影或全关（像素风暗场景看不出） |
| 激活渲染体（draw call 口径） | 1,157（MetroGameplay 455） | 合批前 +50 / 合批后 +300 | **+50** | 套件 537 标静态（−~470）、引导者按材质合并（−161）、继电柱 18→4（−28） |
| 激活三角面 | 137,562（MetroGameplay） | GPU 侧 ≥ 500k 无压力（RTX 4060） | **+10k 不构成 GPU 瓶颈** | 真正的账在 draw call / 灯 / CPU；减面到 ~60k 后余量 ≈ +100k |
| 材质 | 85（MG）/ 461 槽 | 每个 Standard 材质 1 个变体；+50 无感 | **+50** | 新材质只建 `MC_*`（图集瓦片） |
| 贴图内存 | Metro 102 MB / 常驻集 1.28 GB | +500 MB | **+500 MB** | 新 GLB 用图集 = 0 增量；别加 2048² 以上单图 |
| 网格内存 | Metro 17.7 MB | +50 MB | **+50 MB** | 243 个 glTFast 网格 + 668 个套件网格 Read/Write 开着 → 关掉省 ~5 MB CPU 副本（需改导入器，glTFast 侧看脚本设置） |
| MonoBehaviour | 104（全场景）/ 92（MG） | 每个空 `Update` ≈ 几微秒；+20 无感 | **+20** | 前提：无每帧 `Find` / `new` / 射线；静态字段按 #14 查实例数 |
| 门洞取景 | 开门 + 在屏内时 ×2 世界渲染 | 每帧 1 次额外整世界渲染 | **0**（结构性） | 别在同一视野再加第二扇可见的门；新几何双向计费 |
| 碰撞体 | 773（MG 95，22 个非凸 MeshCollider） | `Physics.RaycastAll` 类走查工具已嫌慢 | +50 | 新件用 Box/Capsule，MeshCollider 只给需要贴合的 |

---

## 3. 坑-对策表（AGENTS.md §7 中直接约束「新增内容方式」的条目 + 本次新发现）

| 坑 | 出处 | 对新增内容的约束 | **新增时怎么做才不踩** |
|---|---|---|---|
| Play 中动 Assets 文件 | §7 #1 | 导 GLB / 刷新 / 改 .meta 会让运行中材质与门洞状态失效 | **先停 Play** 再 `run_headless.py` 导出、`refresh_unity`、跑 Stage；Stage 脚本一律编辑模式跑 |
| 编辑模式截图无效 | §7 #2 | 新内容的走查截图必须是运行时 | 截图前 `Application.isPlaying == true`；编辑模式截图只给摆位看 |
| 控制台基线 0 Error + Collapse 合并 | §7 #5 / #19 | 新机制的日志会被合并，误判「没执行」 | 新日志带 `Time.frameCount` / 位置；验收读状态不读日志条数 |
| 脚本搬迁必须 `MoveAsset` | §7 #8 | 事后搬脚本 = 场景引用全 Missing | 新脚本一开始就放对层：Metro 玩法进 `Assets/Scripts/World/`（World 不引用 Content） |
| 新 .cs 后 `refresh` 必须 `scope:"all"` | §7 #11 | `scope:"scripts"` 不导入新文件 → CS0103 | 新脚本后 `refresh_unity(scope: all)`，`read_console` 0 error 再挂 |
| MCP 实例名抖动 / `refresh` 先断一次 | §7 #12 | 自动化中途报错不等于场景坏了 | 重试即可；预算统计脚本失败重跑 |
| 误删预制件 → 场景只剩空壳 | §7 #13 | 门 / 街机 / 继电柱都是预制件实例 | 新内容用预制件实例；删旧件前先改场景、先删场景引用 |
| **MonoBehaviour 可变静态字段 = 全员共写** | §7 #14 | 同类多实例：InteractionLabel ×30、ScrapPickup ×10、LightGroup ×5、PowerWire ×3 | 新增 `private static` 前查实例数；跨层 UI 状态只许一个写入者；复核 `FYP/静态状态审计`（本次扫出 `PowerWire.lastUseFrame` 3 实例共写） |
| 编辑器 Esc 读不到 / 失焦冻结 / 失焦自动暂停 | §7 #15 | 自动化驱动 `deltaTime` 逻辑会停在暂停 | 新输入点开头 `if (GamePause.Paused) return;`；测试前确认 `GamePause.Paused == false` |
| 停在 0.9 的预载 op 挡住激活 | §7 #16 | 新世界 / 新门别绕过装卸器 | 不在外头改 `allowSceneActivation`；常驻世界已全部激活，穿门不再装载 |
| 场景切换只走 `GameFlow` | §7 #20 | 新机制别 `SceneManager.LoadScene` | 回实验室 / 重开一律走 `GameFlow.*` |
| **Standard 材质 `_EMISSION` 被剥** | §7 #21 | 编辑器脚本 `new Material(Standard)` 后 `SetTexture/SetColor` 存盘会剥关键字；重编译也会丢 | 新材质走 `metro_materials.json` 管线生成 `MC_*`；编辑器脚本**关键字最后开**；判断用 `shaderKeywords` 数组；使用方加运行时 `EnableKeyword` 兜底 |
| **共享材质 `MetroWire_*`** | §7 #21 + 走查 §11.1 | `MetroWire_2` 被归途门与配电室隐藏宿主（`线_红线/黄线/蓝线`，当前 off）共用；兜底开关键字 → 归途门在黑暗里自发光 | 运行时兜底**只碰 `MC_` 前缀**（`MetroPoweredReveal.cs:61` 已收窄）；永不 `EnableKeyword` 任何 `MetroWire_*` / `PAEA01_*` / glTFast 导入材质 |
| 序列化默认值 vs 场景实例 | §7 #22 | 改类默认值不影响已序列化的实例（手电 / 门 `crossPlaneLead`） | 新组件参数写进预制件或 Stage 脚本，别指望类默认值；改默认值后跑同步菜单 |
| **`PlayerInputGate` 是全局布尔、无引用计数** | §7 #23 | 残档阅读窗曾让玩家永久卡死 | 任何「开面板 + 锁输入」的关闭分支走带还原的方法（记 `hadLockBefore`，关时 `Set(hadLockBefore)`），`OnDisable` 兜底；别手写 `xxx = null` |
| FOV 只有一个写入者 | §4 | `GameFlow.Update` 每帧回写 `cam.fieldOfView` | 街机式推镜头改 `GameSettings.FovScale`（用完设回 1）；不直接写相机 |
| 提示条单槽 / UI 只走 `HintToast` 与值班播报 | §4 + 走查 #5 / #14 | 同帧两条提示互相覆盖；EMF 风暴提示盖掉一次性提示 | 新提示错峰（合闸那条已延后 2.6 s）；不加新面板；对话框要避开屏高 0.74 的提示条 |
| 物品栏五格 / 图标登记 | §4 + v3 自审 #4 | `ScrapPickup` 全用 `"scrap"` 撞「同类只能带一件」；手写 `slotIcons` 违规 | 新废料给独立 `iconName`（`token` / `echo_bell` / `phase_core` 先例）并烘 64² 图标；探索道具走 `PlayerGear.gearDefs` |
| 世界音频隔离 | §3 | 只有玩家当前世界与 DDOL 发声；常驻世界不静音 = 开局能听见 | 新音源挂在该世界子树下（Metro 的挂 `MetroGameplay/...`），别挂玩家根 / DDOL |
| 链式世界常驻 | §3 | Metro 开局即装、永不卸载；开销永久计入 | 新内容不做「按需装载」假设；门洞取景会把它整世界再渲染一次 |
| **灯组自发光走 MPB**（新） | 本次审计 `LightGroup.cs:7/35` | 标静态合批时带 MPB 的渲染体会单独成 draw call | 别为了合批把 `LightGroup` 改成 `sharedMaterial`；合批收益按 §2.3 的 ~210 口径算 |
| **42 盏阴影灯 / 4 盏 I=0.01 废灯**（新） | 本次审计 | 每盏点光阴影 = 6 面 / 帧 | 新灯默认 `shadows = None`、射程 ≤ 12 m；先关废灯阴影再谈加灯 |
| **`UnityStats` 编辑模式是整帧累计**（新） | 本次审计 | 用编辑模式数字做预算会得出 19,540 batches 这种假值 | 预算数字只认 Play 模式 `mcpforunity://rendering/stats` 或 `stats_get` |
| **引导者 178 蒙皮网格 / `Animator.avatar = null`**（新） | 本次审计 | 新 NPC 照此导出 = 每个 Blender 物体一个 draw call；avatar 为空时 Animator 不会动 | Blender 侧按材质合并后再导 FBX；Verify 同时断言 `avatar != null` 与首帧骨骼位移 |
| **相机远裁剪 1000 m / 无遮挡剔除**（新） | 本次审计 | 新增远处几何全部被提交 | 改远裁剪 250；套件已标 Occluder，烘一次遮挡剔除 |

---

## 4. 四类增补手段成本档

> 面数 / 渲染体来自本次实测的同类先例；工时按本仓 AI-agent 节奏（`tech-report-snake-arcade.md` §10：建模 0.3 天；`HANDOVER-metro-v3`：双游戏 + 三机制 + 两继电柱 + 两残迹 ≈ 1 天）。人手节奏按 ×2～3 折算。「灯」列只算实时灯，自发光不计。

| 档 | 手段 | tris / 件 | 渲染体 / 件 | 实时灯 | 材质 / 贴图 | 工时 | 先例（实测） | 主要风险 |
|---|---|---|---|---|---|---|---|---|
| **低** | ① 复用现有 GLB 换摆位 | +0.1k～1.4k | +6～18（= 材质数） | 0 | 0 / 0 | **0.1～0.3 天**（Stage 摆位 + PT 断言 + 走查截图） | 过轨板 ~580 / 信号继电柱 924（18 渲染体）/ 笼式灯柱 1,036 / 街机柜 1,324 | 必须走 Stage 脚本而非手摆（`scene-change-log` 规矩）；摆位要复跑 `Verify12` 式托面检查；每件 = 材质数个 draw call，复用 3 件 = +18～54 |
| **低～中** | ② 新 GLB（Blender 无头链 `run_headless.py` → GLB + `metro_materials.json` → `refresh scope:all` → Stage） | 小件 0.2k～0.7k；中件 1.3k～2.7k；大件 ~3.6k | = 材质数 1～6 | 0 | +1～3 个 `MC_*`（图集瓦片，0 新贴图） | 小 0.3 天 / 中 0.3～0.5 天 / 大 0.5～1.0 天 | 软盘 236 · 闸刀 328 / 592 · 配电柜 554 · 街机 1,324 · 灯柱 1,388 · 平台 1,728 · 充电桩 2,710 · 车厢 3,618 | 关键字顺序（#21）；`_EMISSION` 兜底只碰 `MC_`；改尺寸要同步 `MetroSceneDev.Stage8.cs` 踏步常量；别在 Play 中导 |
| **中～高** | ③ 新实时灯 | 0 | 0 | **+1**（点光阴影 = +6 面 / 帧；射灯阴影 = +1 面） | 0 | 摆放 0.1 天 + **调 4 槽竞争与走查 0.3～0.5 天** | 引导者提灯（无阴影 r 2.8，一天内落地）；继电柱 / 头灯运行时灯（无阴影 + ForcePixel） | 灯本身便宜，贵在：① 抢每物体 4 个逐像素槽；② 阴影通道；③ 走查第 3 / 12 条那种「加了看不出」。**默认无阴影、r ≤ 12、氛围灯 ForceVertex；能用 MPB 自发光就不用灯** |
| **低** | ④ 新脚本机制（纯逻辑无几何） | 0 | 0～2（运行时光环 / 光斑面片） | 0 | 0 | **0.3～1.0 天**（含 PT） | 03:15 报时（0 渲染体，光环运行时生成）· 轨排带电判定（XZ 矩形，无触发器）· 相位残迹（MPB 写色） | 成本全在接线：`PlayerInputGate` 还原（#23）、`HintToast` 单槽、静态字段（#14）、`FovScale`（§4）、每帧禁止 `Find` / `new` / 射线 |

**换算**：一个「中件新 GLB + 纯逻辑机制 + 复用 1 件摆位」的完整增补 ≈ **2～5k tris / +10～25 渲染体 / 0 灯 / 0.7～1.5 天**，在 §2.5 余量内（合批前渲染体余量 +50 够 2 个这样的包；第 3 个要先合批）。

---

## 5. 减面：6 件 Poly Haven 废料（实测 72,024 tris）能腾多少、怎么减

| 件 | 实测 tris | 目标 tris | 腾出 | 备注 |
|---|---|---|---|---|
| 防毒面具 `old_gas_mask.fbx` | 18,900 | ~2,000 | ~16,900 | 单材质，离玩家最近 0.5～1 m，保留多一点 |
| 喇叭 `Megaphone_01.fbx` | 15,814 | ~1,500 | ~14,300 | 上层东，通常 2 m 外看 |
| 探头 `security_camera_01.fbx` | 13,571 | ~1,200 | ~12,400 | **同时把 SkinnedMeshRenderer 烘成 MeshFilter+MeshRenderer**（去掉每帧蒙皮，允许静态合批） |
| 收音机 `boombox.fbx` | 10,168 | ~1,200 | ~9,000 | 2 材质 |
| 灭火器 `korean_fire_extinguisher_01.fbx` | 9,913 | ~1,500 | ~8,400 | 3 材质（含预乘透明玻璃） |
| 挂钟 `wall_clock.fbx` | 3,658 | ~800 | ~2,900 | 指针 3 件单独网格（动画需要），只减钟体 3,380 |
| **合计** | **72,024** | **≈ 8,200** | **≈ 63,800（−88%）** | 玩法距离 0.5～3 m + 像素风暗场景，1～2k 面的 photoscan 看不出差别 |

顺手两项（同量级收益）：
- **3 张残档剪贴板** `clipboard.fbx` 各 6,176 → 各 ~200（一张纸 + 一个夹子）：**−17,900 tris**。末班残页用的便签堆（10 渲染体 ~550 tris）就是正确量级。
- **引导者** 178 个蒙皮网格按 17 个材质合并 → 17 个渲染体（**draw call −161**，tris 不变 18,092；再 Decimate 到 ~8k 另省 10k）。Blender 里 Join 保留顶点组与骨骼权重，无视觉风险；同时把 `Animator.cullingMode` 改 `CullUpdateTransforms`，人在隧道另一头时不更新 26 根骨骼。

**怎么减（三条路，按推荐顺序）**：
1. **Blender 无头 Decimate → 走现有 `run_headless.py` 链重导 GLB**（推荐）：导入原 FBX → Decimate（Collapse 比例 0.1～0.2；硬表面先试 Planar 0.3°～0.5°）→ 保留 UV → 导 GLB 到 `Assets/Art/Props/MetroCustom/`，材质沿用各件原 PBR（1024² 反照率 + 法线，各 ~1.4 MB）或换图集瓦片。Unity 侧 `Stage8_Run` 幂等重建。优点：可重复、可回滚、面数可控；半天出全部 6 件。
2. **替换自制低模**（`metro_kit.py` 程序化）：对挂钟 / 灭火器 / 喇叭这种几何简单的最划算（各 300～800 tris，图集材质 0 新贴图）；面具 / 探头细节多，先用 Decimate。
3. **Unity 导入设置**（不减面，但免费）：`ModelImporter.meshCompression` Off → Low/Medium（顶点缓冲 −30%～60%，这 6 件 ~52k 顶点 ≈ 省 1～2 MB）；`importTangents` 保留（这 6 件都有法线图，需要切线）；套件 5 个材质与 `MC_*` 全部**没有法线图** → 套件 668 网格（90,732 顶点）与 glTFast 243 网格（45,377 顶点）的切线可以设 None（−16 B/顶点 ≈ −2.2 MB + 顶点带宽）；668 个套件网格 **Read/Write 关掉**（已导入的 FBX 可直接改）。

减面后 MetroGameplay 激活面：137,562 − 63,800 − 17,900 ≈ **56,000（−59%）**，回到基线以下；套件 44,554 不动（像素风套件本来就省）。

---

## 6. 运行时开销：街机双游戏 / 03:15 报时 / 信号继电柱——实测数据状态

| 机制 | 实测数据 | 数据状态 | 代码事实（每帧成本） |
|---|---|---|---|
| 街机 METRO-OS 双游戏（贪吃蛇 22×12 + 推箱子 5 关，96×64 画布） | `HANDOVER-metro-v3` §1.1：整帧 **133.6～136.5 FPS（avg 7.33～7.48 ms，P95 8.78 / P99 9.79 / max 9.79 ms）**，>33 ms 掉帧 0，GC >1 MB 尖峰 0；`Snake.Update` 峰值 **0.218 ms**（吃食物 0.110～0.141 ms，比重构前 1.696 ms 降 7.8×）；`scene-change-log` 另记 136.5 FPS / Update max 0.322 ms | **有实测**（Play 模式、编辑器、分辨率未记；整帧口径非增量口径） | 画布 `Texture2D(96×64, RGBA32)` = **24 KB**，`SetPixels32 + Apply` 仅在脏标记帧（倒计时 3 次、游玩 ~4.5 Hz 节拍）；走 `MaterialPropertyBlock` 喂 `_MainTex/_EmissionMap`，不动材质资产；音效池预缓存零 GC；柜子 17 渲染体 / 1,324 tris / 0 灯（状态灯是 MPB）。**结论：开销可忽略，不是预算项** |
| 03:15 回声报时 `MetroClockAnomaly` | 只有功能断言（`PT_NewMechanics`：静默补电 / 奔跑惩罚 / 同层落铃 / 离站清理） | **未实测** | 静息 0 渲染体（`MetroGameplay/异常/03:15回声报时` = Transform + 脚本 + AudioSource）；`Update` 读玩家位置做 0.25 s 滑窗测速（纯算术）；光环运行时生成 1 个面片用 MPB 写色（共用 `MC_HeadlightGlow`，已开 `_EMISSION`）；**无实时灯**；`Physics.Raycast` 只在凝结铜铃时打一次；报时期间协程 `PulseClockLightsRoutine` 走 `MetroLightController` 覆写。预期每帧 < 0.05 ms，但**需 Play 实测帧时才能写进预算** |
| 信号继电柱 ×2 `MetroSignalRelay` | 只有功能断言（光色切换 / 接地判定 / 逼退 22 m） | **未实测** | 每柱 18 渲染体 / 924 tris / 0 常驻灯；`Update` 每帧对信标渲染体写一次 MPB 颜色（会让该渲染体独立成 draw call）；激活 8 秒期间**运行时 `AddComponent<Light>`（`shadows = None`、`renderMode = ForcePixel`、I 4.2～7.5 脉动）**——ForcePixel 会优先占每物体 4 个逐像素槽之一，把第 4 盏套件灯挤到逐顶点；接地模式用 `MetroTrackHazard.RegisterGroundZone`（XZ 矩形，无触发器）。预期成本：+1 盏无阴影逐像素灯 × 8 s + 每帧 1 次 MPB；**需 Play 实测** |

---

## 7. 新增内容的 5 条技术红线

1. **不加带阴影的实时灯；新灯无阴影、射程 ≤ 12 m、能自发光就不加灯。** 每物体逐像素槽只有 4 个且已被 66 盏 / 42 盏阴影 / 18 盏 r=100 灯顶满；新灯的代价是挤掉现有灯 + 每帧 6 面阴影图，不是「多一盏」。
2. **新几何 ≤ 3k tris / 件、按材质合并（渲染体数 = 材质数）；禁止再入库 photoscan 全模。** 6 件 72k 面是存量债不是新基准；引导者 178 渲染体 / 继电柱 18 渲染体是反例。合批前 Metro 的 draw call 余量只有 +50 个渲染体。
3. **新机制零每帧分配、零每帧射线、零静态可变字段；接线只走四条正道：`PlayerInputGate` 带 `hadLockBefore` 还原 + `OnDisable` 兜底 / `HintToast` 错峰 / 场景切换只走 `GameFlow` / 推镜头只走 `GameSettings.FovScale`。** 新 `private static` 前先数场景里同类实例数。
4. **一切新增走幂等 Stage 脚本 + PT 断言 + 运行时走查截图；停 Play 再导资产；新 .cs 后 `refresh scope:all`；预算数字只认 Play 模式统计。** 编辑模式 `UnityStats` 是整帧累计值，不能用来做预算。
5. **材质只新建 `MC_*`（走 `metro_materials.json`），运行时关键字兜底只碰 `MC_` 前缀；永不 `EnableKeyword` 共享材质（`MetroWire_*` / `PAEA01_*` / glTFast 导入材质）；灯组自发光继续走 MPB。** 归途门在黑暗里自发光的事故就是从共享材质开关键字来的。

---

## 8. 建议的「先腾再加」顺序（给终审的拍板项）

| 优先 | 动作 | 收益（估算） | 工时 | 风险 |
|---|---|---|---|---|
| P0 | 关 4 盏 I=0.01 立柱废灯 + 6 盏「Area Light - start game」的软阴影 | 阴影灯 42 → 32（−60 阴影面 / 帧） | 0.1 天（Stage 按位置取灯） | 无（强度 0.01 的灯关阴影看不出） |
| P0 | 18 盏 `Point Light (9)` 射程 100 → 12～15 m | 每物体被覆盖灯数 十几 → 2～3；4 槽可用；阴影投影体集缩小 | 0.1 天 + 走查 | 中段稍暗（球谐尾贡献消失），需对比截图 |
| P1 | 套件 537 个非静态渲染体标 `BatchingStatic`（子树 0 脚本，不会动）；相机远裁剪 1000 → 250；烘一次遮挡剔除（147 件已标 Occluder） | draw call −~470；视锥外提交减少 | 0.3 天 | `LightGroup` 的 201 个 MPB 渲染体不合批（预期内）；需 Play 回归 5 组熄灯 |
| P1 | 6 件废料 Decimate + 3 张剪贴板换低模 + 探头去蒙皮 | 激活面 137.5k → ~56k（−59%） | 0.5～1 天（Blender 无头） | 近看细节；保留法线图 |
| P1 | 引导者 178 → 17 渲染体（Blender 按材质 Join）；`Animator.cullingMode = CullUpdateTransforms`；补 `avatar` 断言 | draw call −161 | 0.3 天 | 骨骼权重需验证；`avatar = null` 可能意味着点头动画本就没在播 |
| P2 | 继电柱 / 笼式灯柱按材质合并 18 → 4；668 套件网格关 Read/Write；无 Normal map 的网格关切线 | −28 draw call；−5 MB CPU 副本；−2.2 MB 顶点 | 0.2 天 | 低 |
| — | 之后再加内容：每个「中件 GLB + 纯逻辑机制 + 1 件复用」包 ≈ 2～5k tris / +10～25 渲染体 / 0 灯 | 合批后可加 ≈ 10 个包 | — | — |

---

## 9. 未实测清单与实测方法（下一棒照做即可）

| 未实测项 | 为什么本次没测 | 怎么测 |
|---|---|---|
| **单帧 draw call / SetPass / 三角面（真实视锥）** | 编辑模式 `UnityStats` 为整帧累计值；`rendering/stats` 为 0 | Play（从 SpecimenLab 走门进 Metro，或直接从 Metro Play）→ 站在三个视点：归途门前朝北（站厅 + 街机）、安全岛 z≈100 朝南（长隧道）、上层 L2 → 各读 `mcpforunity://rendering/stats`（batches / setPass / triangles / shadow_casters）；再用 Frame Debugger 数一次阴影通道数 |
| **42 盏阴影灯的实际 GPU/CPU 占用** | 同上 | Play 中临时把 `QualitySettings.shadows = Disable` 对比帧时；或 Frame Debugger 统计 `Shadow.Caster` pass 数 |
| **常驻集真实内存** | 四世界同时常驻只在 Play 开局后成立 | Play 开局部署完成后读 `Profiler.GetTotalAllocatedMemoryLong` / `GetAllocatedMemoryForGraphicsDriver` / `Texture memory`，再穿到工厂 / 水淹区各读一次 |
| **03:15 / 继电柱 / 相位残迹 的每帧帧时** | 不进 Play | `TriggerNow()` 触发前后各录 600 帧 `stopwatch` 包 `Update`（照 `PT_Snake` 的采样法），报 avg / P99 / max / GC |
| **门洞取景在 Metro 侧的实际成本** | 不进 Play | Play 中开归途门、站在门洞前 3 m 内外各读一次 `rendering/stats`（会多一整次实验室世界渲染，RT 720p / 1440p） |
| **18 盏 r=100 灯缩射程后的观感差异** | 只读不改 | 临时在 Play 中改 `range`（不存盘）截图对比 z≈60 / z≈100 / z≈160 三处 |

---

## 附 A · 实测原始数据（只读统计，2026-12-21）

- 场景：`Metro`，`isDirty = false`，rootCount 8，sceneCount 1，编辑器未 Play、空闲。根对象：`__EA_ART__ (#75)` y 93.9 · `__EA_SYSTEM__ (#26)` · `Metro_PRO_Information`（off）· `MetroGameplay` y 93.9 · `Player(Metro开发)` (−46.5, 94.2, 137.0) · `anywhere-door-Metro-A` (−46.24, 94.03, 133.87) · `道具_手电筒_Metro` (−47.4, 94.96, 128.5) · `道具_万用表` (−9.7, 109.34, 160.3)
- 全场景：渲染体 1,224（MeshRenderer 1,041 / SkinnedMeshRenderer 183），激活 1,157；tris 全 238,756 / 激活 200,656
- MetroGameplay：渲染体 521 / 激活 455；tris 全 175,462 / 激活 137,562；蒙皮激活 179（含引导者 178）
- 口径对照：激活 MeshRenderer 276 / 105,899 tris；编辑器 `isVisible` 355 / 117,882；激活去引导者 277 / 119,470
- 灯：全场景 67（Point 56 / Spot 10 / Directional 1），激活 66；阴影灯 42；`MetroGameplay` 内 6 盏 Point 全无阴影；灯组 5 个引用 53 盏；不受控 13 盏
- 质量：Ultra / `pixelLightCount 4` / 阴影 All·High·150 m·4 级联·DistanceShadowmask / MSAA 2 / Linear / vSync 1 / D3D11 / `runInBackground true` / 1920×1080 原生
- 渲染设置：ambient Flat · 雾 Linear 15～170 m · skybox null · 反射探针 0 · 光照探针 0 · lightmap 0 · 遮挡剔除数据 0
- 相机（`Player(Metro开发)/Camera`）：FOV 60 · 近 0.3 · 远 1000 · HDR · MSAA · SolidColor · culling −65；`FPCamera` depth 1 · culling 64（层 6）
- 材质（MG 激活）：85 独立 / 461 槽 / 0 空槽；Standard 100%；`MC_*` 50 / 套件 1 / 其它 34；`_EMISSION` 开 30；与归途门共用文件 0
- 套件：684 激活渲染体 / 44,554 tris / 5 材质（Metro_new 318 · Metro_exodus 244 · Porcelain 74 · Metro_old 40 · Alpha 8）/ 静态 147 / 非静态 537 / 子树脚本 0 / 687 网格 90,732 顶点 Read/Write 开 668
- 贴图（MG 激活主贴图）：24 张 38.0 MB，最大 `PixelArt---EA01-Metro_Diff_clean` 2048² BC7；网格 347 个 10.7 MB
- 常驻集闭包：Metro 48 贴图 101.7 MB + 433 网格 17.7 MB + 15 音频 5.1 MB；Factory 150 / 241.7 MB + 101 / 21.0 MB；Flooded 156 / 369.1 MB + 340 / 53.4 MB + 8 / 37.3 MB；Lab 27 / 47.4 MB + 90 / 11.6 MB；并集 350 / 1,154.3 MB + 923 / 92.3 MB + 37.3 MB
- 碰撞体：MG 95（Box 68 / Capsule 5 / Mesh 22，非凸 22，触发器 0）；全场景 773
- MonoBehaviour：MG 92（激活 80，36 种）；全场景 104；Missing 0；OnGUI 3；可变静态原始字段 5 处 / 3 名
- 贴图格式注意：`Assets/Art/Props` 有 3 张 2048² ARGB32 未压缩（`device_body_BaseColor` 等，各 ~22 MB）；`Assets/Art/Worlds/Factory` 有 3 张 2048² ARGB32（`body_color` 等）
- 文档对照：6 件废料文档 77,000 → 实测 72,024；渲染体 197 → 455；tris 98,900 → 137,562；灯 65/66 → 66/67；Missing 0 → 0
