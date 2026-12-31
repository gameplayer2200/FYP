# Metro 表世界换乘厅

若重建换乘厅或工位，最后请按[硬件重建说明](Hardware.md)恢复新版仪器网格及动效。

[返回站内索引](README.md) · [Unity 场景](../../Assets/Scenes/Metro.unity) · [Blender 工程](../../BlenderSource/MetroSurface/Interchange.blend) · [本轮实机原图](../../Screenshots/MetroInterchange/)

## 推荐走法

[换乘路线图](Routes.svg) · [主菜单、委托与存读档回归](ProgressTests.md)

![表世界换乘路线](Routes.svg)

从归途门附近的过轨板向东，沿旧楼梯第一段进站厅。左手一路上 A 梯，在原检修厅拿万用表、合副闸。沿挑空回廊穿过红灯调度室，从 B 梯回到站务窗口，按原路线下到站台，去南端主配电室测线。西侧泵房可以从南北两个口出入，不用进泵房也能完成原委托。

| 区域 | 新内容和审核建议 | Unity Play 画面 |
| --- | --- | --- |
| 一楼站厅 | 站钟、折角玻璃亭、黄线分流、A 梯和右手卷帘门。留意站钟能否帮助认路。 | [入口](../../Screenshots/MetroInterchange/01-concourse.jpg) · [玩家画面](../../Screenshots/MetroInterchange/01-play.png) |
| 二楼 | 在栏杆边能看见一楼的钟。另一条检修通路穿过柜后，副闸的位置不变。合闸后，B 梯上方的栅门和下方的卷帘一起升起。 | [俯视](../../Screenshots/MetroInterchange/02-overlook.jpg) · [走廊](../../Screenshots/MetroInterchange/02-play.png) · [调度室](../../Screenshots/MetroInterchange/02-dispatch.jpg) |
| 西侧 | 沿西走道在 z=110 和 z=98 处开口，泵房中央的设备将通路分成两条。靠近水泵的一条能拿到异常物。 | [泵房](../../Screenshots/MetroInterchange/03-pump.jpg) |
| D 第一阶段 | 合闸后站钟逆行。回到窗口附近，值班员剪影短暂出现，接近时消失。没有新增强制追逐。 | [值班员，含剧透](../../Screenshots/MetroInterchange/04-shift.png) |

## 三件可选异常物

| 名称 | 位置 | 游戏内画面 |
| --- | --- | --- |
| 零点回程票 | 站务窗口的取票托盘 | [看票面](../../Screenshots/MetroInterchange/ticket.jpg) · [回收提示](../../Screenshots/MetroInterchange/ticket.png) |
| 空席来电 | 红灯调度室靠窗桌面 | [看座机](../../Screenshots/MetroInterchange/phone.jpg) · [回收提示](../../Screenshots/MetroInterchange/phone.png) |
| 逆走电表 | 西侧泵房水阀之间 | [看仪表](../../Screenshots/MetroInterchange/meter.jpg) · [回收提示](../../Screenshots/MetroInterchange/meter.png) |

沿用 `SpecimenPickup`、扫描、随身五格和收容图鉴。每件均有独立名称、模型和记录。拾取会令站钟和局部灯光短暂变化，回程票会让指针额外跳动，拾取座机会让窗口剪影可以再次出现。这三件可选物品都不能代替 TH-002 的复读磁带。后续接入的车票切换见[里站](Reverse.md)。

## 画面和验证范围

- 截图来自 Windows 的 Unity 2022.3.62f3c1，分辨率 1920 × 1080。PNG 为含 HUD 的 Game 画面。JPG 为运行时玩家摄像机定点渲染，部分使用广角以便对照两层空间。没有给截图追加调色。场景保留原有门、站台、车厢和上层副闸，实际层高及其位置优先于概念图。
- 单世界 Play 下以角色控制器每步 0.05 米分段驱动。原入口到分岔 12.55 米，A 梯双向各 18.50 米。副闸未合时两端均阻挡，合闸后从回廊穿过调度室、下 B 梯、穿卷帘可通行。西侧泵房两侧各 12 米可通行，原西走道保留。
- 三件均由玩家交互检测选中，再调用交互，随身计数依次为 1、2、3。两段收容接口返回暂存 3、入档 3。逐组开关灯光，分别验证 LG2 的二楼与南口、LG3 的泵房、LG5 的换乘厅和楼梯。原供电谜题接错线扣 10 点电，接对后主闸复明、车厢门打开、充电桩恢复。
- 多世界测试从 SpecimenLab 直接 Play。脚本将玩家定位到门前并跨过触发面，由 PortalWindow 实际完成双向传送。跨门前后活动玩家和 Inventory 各 1。用正式玩家在三处选中拾取物并合上副闸，携带 3 件由归途门返回。收容台选中后分两次交互，[入箱 3 件](../../Screenshots/MetroInterchange/06-deposit.png)，合盖后随身 0、暂存 0、图鉴新增 3。收容台沿用发光方块表示暂存件。测试全程未绑定正式档位。
- 拍摄和测试使用脚本定位及调用现有交互，不等同于从主菜单连续手动完成整局。主菜单、隔离测试档和前两张委托的结果见[进度回归](ProgressTests.md)。[Windows 独立包验证](Windows.md)已另行完成，未覆盖全部委托或里世界。此处记录的是已通过审核的表世界版本。
- 在站钟正在报时时启动测试可复现 13/14。已修正测试前置条件并增加重复触发检查，正常开局、报时中和上一轮结束后三组实测均为 15/15。早期那次失败未保留子项，无法确认原因相同。该测试使用项目已有的 PT_ClockRail，包含教学、轨排危险区、过轨板、静默补电和重访。
- [旧版上楼入口](../../Screenshots/MetroSurface/stairhall.png) 与 [新版换乘厅](../../Screenshots/MetroInterchange/01-concourse.jpg)、[原上层](../../Screenshots/MetroSurface/upperdeck.png) 与 [新回廊](../../Screenshots/MetroInterchange/02-overlook.jpg) 展示的是沿途空间变化，机位不同。上一轮的同机位对照仍在 [历史审核](Review.html)。

### 运行采样

Unity 编辑器单世界 Play，RTX 4060 Laptop GPU，Ultra，1920 × 1080，游戏帧率上限 −1，垂直同步 1。入口固定视角 (−27.03, 100.80, 129.55)，朝向 106°。跳过最初 10 个采样点，用编辑器更新回调按帧号去重，取 160 个非暂停帧的 unscaledDeltaTime。

| 指标 | 实测 |
| --- | --- |
| 平均采样帧时／折算帧率 | 4.40 ms／约 227 FPS |
| 帧时中位数／第 95 百分位 | 4.38 ms／5.45 ms |
| Unity 分配器已分配内存 | 419.64 MiB |
| 站厅、泵房、隧道开口及工位的 23 份网格 | 合计 40,392 三角面，8.87 MiB |
| 共用的底色、自发光和光照图 | 32.00 MiB |

帧率是编辑器固定视角下的抽样，未覆盖打包版本、全程游玩或全部世界同时运行。内存按 Profiler 的 GetTotalAllocatedMemoryLong 和 GetRuntimeMemorySizeLong 统计，不能等同于整个进程占用或显存。旧版没有同条件帧时记录，无法推算帧率涨幅。另见[四场景同时运行的入口采样](ProgressTests.md#四个场景同时运行)。

## 检修机器人

[待装配](../../Screenshots/MetroInterchange/05-parked.jpg) · [整机](../../Screenshots/MetroInterchange/05-assembled.jpg) · [交互画面](../../Screenshots/MetroInterchange/05-play.png) · [Blender 工程](../../BlenderSource/MetroSurface/ServiceRobot.blend)

在二楼调度室东门外，面对有青色灯条的检修架。对准光学头、夹爪臂、探针臂、履带底盘按 E，可分别装上或拆下。对准胸口按 E 会让机器人依次装好尚未接上的模块。完成后光学头会转向玩家，再操作胸口可以读巡检报告。提示跟随异常物是否仍在场及供电进度改变。模块固定在工位导轨上，不占物品格，不提供重复收益，也不改变玩家机体。重开异世界时复位。

使用正式交互选取器逐件验证。自动装配由 0/4 到 4/4，光学头拆下再单装，另三件拆下后由 1/4 自动复装，各回到对应插槽。工位为可选内容，隔着机架、在一楼或楼梯下无法操作。

## 调度室与站内接缝

[移动视角对照](../../Screenshots/MetroSeams/Review.html) · [复测记录](../../Screenshots/MetroSeams/Checks.txt) · [门口近景](../../Screenshots/MetroSeams/After/Control.png)

二层调度室的墙体碰撞盒只参与物理。瓷砖在金属包边内结束，朝向通道的立面连续。下层卷帘门上方的墙顶收进楼板 8 厘米，原楼板厚度和碰撞范围保留。站务窗、扶手、楼梯和触觉引导带在交接处各自保留一层外表面。

[tunnel_joints.py](../../BlenderSource/MetroSurface/tunnel_joints.py) 生成 7 种收口网格，覆盖原场景的 12 段隧道。泵房开口和原隧道碰撞继续使用原网格。若挪动隧道模块，需要复核相邻端面的实际间距。脚本中的长度对应当前已保存的场景。

重建后运行 `python BlenderSource/MetroSurface/verify_interchange.py`，检查重复三角面、门框、回廊、楼梯平台、站务窗屋面与静态光照坐标。加上 `--full` 可列出包括埋藏面的全部候选。要检查采样位置能看见的重叠面，在项目根目录运行以下命令。

```sh
blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python BlenderSource/MetroSurface/verify_interchange.py -- --visible
```

## 维护与重建

- [场景搭建](../../Assets/Editor/MetroSceneDev.Interchange.cs)和[工位搭建](../../Assets/Editor/MetroSceneDev.ServiceRobot.cs)仅供编辑器。日常运行直接用已入场的网格、材质和场景引用，无需 Blender 或 Library 缓存。
- 运行时由[站厅联动](../../Assets/Scripts/World/MetroConcourse.cs)读取副闸和异常物状态，[工位](../../Assets/Scripts/World/MetroServiceRobot.cs)及[模块](../../Assets/Scripts/World/MetroRobotPart.cs)通过现有 E 键接口交互。新内容挂在 MetroGameplay 下的“换乘厅_表世界”和“检修机器人_自装工位”。旧实例局部停用，未拆散原第三方包。
- 如果要参数化重建，先备份手改过的 .blend、场景和专用资产。脚本会覆盖同名文件。先在已保存的 Metro 编辑场景执行 `MetroSceneDev.ExportHallWalls();`，将泵房两段隧道及标准断面导出到 Library/MetroSurface（wall0.raw、wall1.raw、tunnel.raw）。需要重绘图集时再用带 Pillow 的 Python 运行 [hall_atlas.py](../../BlenderSource/MetroSurface/hall_atlas.py)。
- 在项目根目录依次用 Blender 5.3.1 的 `--background --factory-startup --disable-autoexec --python-exit-code 1 --python` 参数执行 [interchange.py](../../BlenderSource/MetroSurface/interchange.py) 和 [robot.py](../../BlenderSource/MetroSurface/robot.py)。前者调用 [lighting.py](../../BlenderSource/MetroSurface/lighting.py) 计算静态照明。[站厅着色器](../../Assets/Shaders/MetroConcourse.shader)把灯组亮度应用在静态照明上，保留三盏局部实时点灯。
- Unity 刷新后在编辑模式分别执行 `MetroSceneDev.BuildInterchange()` 和 `MetroSceneDev.BuildServiceRobot()`。检查场景后只保存 Metro。若整个重建上一轮的 `SurfaceBuild()`，放在这两步之前执行，避免覆盖楼梯口和灯组调整。

