# Metro 表站 · 03 站台与尾节车厢

[场景](../../Assets/Scenes/Metro.unity) · [前后对照](../../Screenshots/MetroRetrofit/Review.html) · [无声预览](../../Screenshots/MetroRetrofit/Platform03.mp4) · [测试记录](../../Screenshots/MetroRetrofit/Checks.txt) · [Blender 源文件](../../BlenderSource/MetroSurface/Platform03.blend)

## 从归途门走一圈

出门左侧是车头值班员和值班台。竖架放夜班须知，桌面放值班记录。往南看，行李架上有备份软盘。往北走，复读磁带、充电桩和街机分列两边。要去主配电室，沿安全岛向南看东墙的「03 →」指示柜。遇到开盖检修的线槽，按路栏从黄线内侧绕过，南行靠左，返回靠右。

| 地点 | 去向或用途 | 配色和识别点 |
| --- | --- | --- |
| 入口与值班台 | 留出归途门、站钟和东侧过轨口的视线 | 值班员和尾节列车共用铁红与米灰，青色检修灯、红色信号灯分列钟面两侧 |
| 候车区 | 行李架、充电桩、街机和候车椅靠边，清出直行空间 | 藏蓝行李架、赭黄充电设备、紫红游戏柜 |
| 上层检修厅 | 面具上柜，灭火器挂支架，喇叭归广播台，掉落探头靠监控支架 | 钢蓝检修箱、深橄榄防护器材、消防红 |
| 南端配电室 | 先合上层副闸，回到主柜辨线合闸 | 主柜用旧橄榄漆，接线仍按红、黄、蓝区分 |
| 北端尾节 | 复电开端门，灯管点亮，沿中间走道取行车记录与收音机 | 米灰腰线、铁红车壳、酒红座椅、黑钢转向架 |

北端停放的是可进入的表站尾节。末班进站沿用头灯、风压和站钟演出。里站零点班次、检修机器人 MK2、门配对和存档格式保持原样。

## 设备间与站台接缝

设备间的 17 块散板只保留侧边的 24、28、29 号，其他 14 块连同旧碰撞一起停用。门槛用 `HallServiceSkin` 的钢制压条收边。碎墙 5 号沿 X 和 Z 退开 14 与 21 毫米。黄线、过轨板、车门框及行李架等部位的表面分别在各自 Blender 源脚本里调整。[移动视角与原图](../../Screenshots/MetroSeams/Review.html)可检查从门口和站台看到的效果。

## 主配电室路线

- 旧场景有三块大型坍塌墙挤进南侧路线。其中一块挡住了 z = 64 的箭头，另一块承担两段楼梯之间的落脚面。场景保留原模型实例并停用这些碰撞和渲染，同时清掉两块旧箭头牌及其独立牌柱碰撞。第二块供电指示柜在 z = 109.68 的泵房旁。
- 西侧过轨板南口旁的线槽长 4.87 米。朝主闸走时按箭头从 x = −46.35 通过。复电后，西走道墙边的检修台可以回收绝缘子、阅读末班记录。
- 在 x = −47 处沿四级钢梯上行，走过高度 94.92 米的转折平台，再沿 x = −46.1 的五级钢梯到主柜。中间三段板各有独立的承重碰撞和双侧护栏。主柜平台另有六段与实物等高的 1.04 米护栏碰撞，楼梯入口净宽 0.91 米。旋转碰撞盒必须绕各自中心旋转。东侧承重支脚与轨边隔开 75.5 毫米。
- 北端旧坍塌墙换成检修库卷闸与止冲器。可进入的尾节车厢、登车窄板与安放记录的西走道保持畅通。

## 过轨规则

复电后沿黄线内侧走，横穿走双箭头过轨板。沿板行走、站在板边、停在绝缘垫与车内，都不会触发电击或击退。角色本身的持续耗电仍按原规则结算。

| 站内位置 | 普通复电 | 末班进站 |
| --- | --- | --- |
| 过轨板、门前地垫、登车踏步、车内、配电室检修平台东沿 | 0 | 0 |
| 有效的临时接地范围 | 0 | 0 |
| 保护区以外的裸轨 | 每次扣 8，冷却 2 秒 | 每次扣 12，冷却 3 秒 |

原先末班进站会跳过绝缘判定，一次扣 40 并击退。现在 [MetroTrackHazard](../../Assets/Scripts/World/MetroTrackHazard.cs) 先排除绝缘区和有效接地，再判断末班进站、幽灵进站、报时与常规带电。幽灵进站风压与报时失步仍有各自的教学和惩罚。区域按世界坐标 XZ 计算，脚点边缘容差为 0.12 米。03:15 报时按实际水平速度判别奔跑，阈值为 3.25 米/秒。正常步速 3 米/秒不会触发失步。报时期间奔跑仍扣 12 点，独立于轨排电击。

| 通道 | 中心或覆盖范围 | 接缝 |
| --- | --- | --- |
| 东侧站厅 | x = −42.55，z = 130.60 | 覆盖站厅低轨，两端通向安全岛和检修入口 |
| 西走道南段 | x = −52.55，z = 55.65 | 与线槽、绕行栏及高压警示牌错开 |
| 西走道北段 | x = −52.55，z = 160 | 落点旁为末班残页 |
| 登车 | 窄板 z = 169.60，地垫 z = 166.2 至 169.9 | 踏步、门槛和车内绝缘区重叠 |

三块宽板共用中间的 `CrossingDeck`。六个坡口由 `CrossingSleeves` 按实际轨高生成，并共用网格碰撞。绝缘带与前后钢板按同一条分段坡线相接。双箭头只画在绝缘带上，防滑纹和排水槽留在各自板块内。西侧钢轨高出 98 毫米。安全岛的 `IslandPaving` 提供三段与坡脚齐平的金属收口。站厅和西侧过轨板移位时还要同步更新黄线断口、指路标、坡口、碰撞与绝缘区域。

## 资源维护

1. 已保存的场景直接使用 `Assets/Art/Props/MetroHardware` 的网格、材质和贴图。运行游戏无需 Blender 或中间文件。车头值班员的 25 个零件合成一个刚性蒙皮，复用原骨架、待机与对话。门板、闸柄、站钟、灯头、街机屏和拾取物仍有独立控制节点。
2. 需要重做模型时，在 Blender MCP 中用 `runpy.run_path` 加载 [retrofit.py](../../BlenderSource/MetroSurface/retrofit.py) 并调用其 `build()`。它创建独立场景，按 [placement.json](../../BlenderSource/MetroSurface/placement.json) 摆放实例，生成 `Platform03.blend` 与 `Library/MetroRetrofit` 里的二进制网格和接触阴影图。全量生成会重新写出该源文件，手动雕改应另存。颜色分组见 [platform_paint.py](../../BlenderSource/MetroSurface/platform_paint.py)，着色见 [MetroPlatform.shader](../../Assets/Shaders/MetroPlatform.shader)。
3. 在仓库根目录运行 `python BlenderSource/MetroSurface/verify_crossings.py`，检查六个坡口、轨头净空、箭头高度、三处地面接缝、支脚、车厢地垫与车尾缓冲器。修改轨道或板位时一并维护 [legacy_crossings.py](../../BlenderSource/MetroSurface/legacy_crossings.py)、[legacy_rails.py](../../BlenderSource/MetroSurface/legacy_rails.py)、[legacy_island.py](../../BlenderSource/MetroSurface/legacy_island.py) 与 [ConfigureCrossings](../../Assets/Editor/MetroSceneDev.Stage9.cs)。
4. Unity 编辑模式单独打开已保存的 Metro 场景，通过 Unity MCP 调用 [MetroPlatformHardware.Apply()](../../Assets/Editor/MetroPlatformHardware.cs)。它装配网格和材质、[调整摆放](../../Assets/Editor/MetroPlatformHardware.Map.cs)、写回实例矩阵。检查后保存 Metro。旧的 Stage8、Stage9 全量生成器会重建此前的模型与碰撞，维护当前场景请使用上述装配方法。若刚改过实例位置，再按新矩阵烘焙和装配一次，保证源文件与接触阴影对齐。
5. 复验时直接从 Metro 进入 Play，使用 `SaveSystem.BeginIsolatedEditorTest()` 隔离临时存档。先调用 [MetroSceneDev.PT_PlatformRoute()](../../Assets/Editor/MetroSceneDev.PlatformRouteTests.cs) 检查主配电室往返、旧墙停用与栏杆碰撞，再跑 `PT_ClockRail()` 与 `PT_Hazards()` 分别测试报时和电击，另开一局用 `PT_SolvePuzzle()` 复电后双向步行，分别验证触发末班进站和站在裸轨上的结果。图集打开时显示原黑墙位置，可切换到「过轨与通行」分区查看接缝。视频使用 Play 中的无 HUD 相机与按帧采样的动作。
