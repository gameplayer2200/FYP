# Metro 表世界早期导视与性能优化记录

本页保留换乘厅改造前的截图和实测数据。换乘厅改造见[换乘厅审核](INTERCHANGE.md)，现行表站路线与模型见[03 站台与尾节车厢](PlatformHardware.md)。

> **03 主配电室路线已更新。** 南行途中，原来遮住箭头和钢梯的三处碎墙已撤下。隔轨看东墙的「03」供电柜指示，沿安全岛继续往南。遇到开盖检修线槽时南行靠左、北返靠右，上四级钢梯后沿带护栏的转折平台走到五级钢梯。下方旧图中的碎石堆和旧版通行距离仅供对照。详见[现行路线 §3](../../production/levels/metro/gameplay-v2.md)。

[打开可拖动的同机位对照](Review.html) · [全部原图](../../Screenshots/MetroSurface/) · [站内路线](README.md) · [项目文档](../README.md)

基线为 main 的 `f958272`。原场景文件 [Metro.unity](../../Assets/Scenes/Metro.unity) 和归途门位置沿用，未新建里世界。Unity 2022.3.62f3c1，Windows，单世界测试 Play。

## 改造前的三个机位

| 地点 | 实机图 | 审核重点 |
| --- | --- | --- |
| 01 归途站台 | [返回站台](../../Screenshots/MetroSurface/return.png) · [南行](../../Screenshots/MetroSurface/south.png) | 原有黄线与青色光雾保留。百叶顶棚把近端入口和远段导视隔开。检查从远处是否能认出回程方向。 |
| 02 上层检修 | [入口](../../Screenshots/MetroSurface/stairhall.png) · [上层](../../Screenshots/MetroSurface/upperdeck.png) · [检修电柜](../../Screenshots/MetroSurface/review_fuses.jpg) | 旧左箭头实例保留但停用。沿楼梯踏灯上楼，经过电柜后可见原有副闸。新电柜是布景，不承担交互。 |
| 03 主配电室 | [碎墙绕行](../../Screenshots/MetroSurface/review_bypass.jpg) · [三线与主闸](../../Screenshots/MetroSurface/review_breaker.jpg) | 进站向南靠左绕，北返靠右绕。下两排碎墙退到机柜后方，原有钢梯与接线位置保留。 |

PNG 为 1920 × 1080 的 Unity Game 视图，含 HUD。JPG 为 Play 模式下以玩家摄像机定点渲染的画面，不含 HUD。使用脚本定位玩家或摄像机，未对截图调色。对照保留两轮采集各自的光照时刻和原图分辨率。单世界模式不加载实验室，归途门远景不能代表正式穿门取景。

## 旧版站内实测

场景写入后重新打开。测试使用现有玩家的 CharacterController，按每步 0.05 米驱动并施加向下位移。每条从指定起点独立开始。交互测试在目标附近定位玩家，读取 InteractionRunner.Current 并调用对应交互，测线由脚本调用 PowerWire.TestAndSelect。

| 检查 | 观测 |
| --- | --- |
| 上楼阻挡 | 原 Seal_Floor_Hall 横穿楼梯，x 为 −5.65 和 −6.65、z 从 131.45 向北的两次测试均在 2.91 米受阻。只给 z=134 到 138 的楼梯范围让位，两翼补齐。复测两条各 9.00 米，下楼反向 9.00 米。远厅舱口保持原状。 |
| 入口与上层 | 入口向东 8 米，两段上坡测试分别 12 和 14 米。二楼从 z=141 向北 17 米抵达副闸前。 |
| 安全岛与绕行 | 近端顶棚下通行 19 米。远端附近有原有碎石，沿正中行走会侧滑。保留阻挡，按引导从 x=−46.35、z=56 到 41 测得双向各 15.00 米。南侧主闸从堆梯上行 3 米，横移后北梯上行约 5.15 米到平台，反向同样通行。 |
| 上下游电力 | 选中二楼碎墙台的道具_万用表并拾取，持有为真，选中的道具键为 4。选中并合上副闸，主闸旁三线均在检测范围。选择带电线，选中主闸并合上，PowerRestored 为真。当前万用表用 HeldItem，格位由 PlayerGear 按随身道具排列。 |
| 配电回归 | 另跑 [PT_SolvePuzzle](../../Assets/Editor/MetroSceneDev.Tests.cs)，脚本直接发放万用表。错线电量 91.3 → 81.3，未复明。正确线路复明，车厢门及充电桩恢复。 |
| 灯光 | 逐组断电、恢复。10 个新 Renderer 分属 LG2 两处、LG4 四处、LG5 四处。材质属性块发光红通道 0.87 → 0 → 0.87。3 盏新增无阴影补光随 LG5 切换。 |
| 其他 | [PT_ClockRail](../../Assets/Editor/MetroSceneDev.P0Tests.cs) 14 通过、0 失败。引导者对话锁定、翻页、收录 metro_b9、关闭解锁均通过。最后一轮 Unity 控制台未读到错误，已退出 Play。 |

本次未做整局人工键鼠通关、目标机帧率基准、打包、多世界往返与正式档位存读测试。没有改变门链、存档、物品栏或跨世界逻辑。旧构建列表问题见[交接对照](../AI-HANDOVER.md)。

## 旧版性能口径

- 8 个场景实例共用 6 种远景网格，仅替换这 8 个 MeshRenderer 的绘制层级。近景合计 76,703 个三角面，全部切到远景时合计 8,177，约减少 89%。细节阈值为屏幕相对高度 0.19，碰撞、拾取逻辑和钟针不动。
- 原引导者骨架继续驱动动画。按材质合并后启用的蒙皮渲染器从 178 个变为 17 个，原渲染器在场景实例内停用。对照 14,500 个变形后顶点，编辑模式与播放模式最大世界位置误差均低于 0.00005 米。保留原骨架与网格会占内存。
- 轨道两排 32 盏点光中保留 19 盏实时阴影，路口优先。西、东范围分别为 36、22 米。静态合批仅用于环境网格，跳过动画、刚体和已有 LODGroup。实际绘制开销随机位和画质而变，上述数字不能换算成帧率提升。

## 旧版文件与重建

- [Blender 可编辑工程](../../BlenderSource/MetroSurface/MetroSurface.blend) 内含 9 种构件和打包贴图。场景中 10 个实例共用一套导视材质。Unity 直接引用[网格与材质](../../Assets/Art/Props/MetroSurface/)，普通打开和运行无需 Blender、Python 或中间文件。
- [导出与网格读写](../../Assets/Editor/MetroSceneDev.SurfaceMeshes.cs) 和[场景搭建](../../Assets/Editor/MetroSceneDev.Surface.cs) 均为编辑器工具，没有增加菜单。场景内新增内容集中在 `MetroGameplay/表世界_站务导视`，其余为楼板、南墙、静态合批、灯组、拾取物 LOD 与引导者实例调整。
- 重建前另存手工修改的 Blender 文件。[station.py](../../BlenderSource/MetroSurface/station.py) 从参数重新生成并覆盖同名 .blend，不读取手工修改。由项目根目录运行，`Library/MetroSurface` 仅用作中间缓存。

1. 编辑模式打开已保存的 Metro。通过 Unity MCP 执行 `return MetroSceneDev.SurfaceExport();`。导出六种原网格数据。
2. 如需重画贴图，使用装好 Pillow 的 Python 运行 `python BlenderSource/MetroSurface/atlas.py`，用到 Windows 微软雅黑粗体与 Arial Bold。来源见 [atlas.py](../../BlenderSource/MetroSurface/atlas.py)。
3. 使用 Blender 5.3.1 执行 `blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python BlenderSource/MetroSurface/station.py`。检查构件和六种远景网格均输出成功。
4. Unity 刷新完成后，编辑模式在 Metro 内执行 `return MetroSceneDev.SurfaceBuild();`。工具写入专用资产，场景保留待保存状态。核对灯组、楼梯、网格及门区净空后只保存 Metro，再做单世界实测。
