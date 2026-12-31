# Metro 表里双世界

[调度室与站内接缝对照](../../Screenshots/MetroSeams/Review.html) · [复测记录](../../Screenshots/MetroSeams/Checks.txt) · [换乘厅和隧道重建](INTERCHANGE.md#调度室与站内接缝)

[表站布局、过轨规则与模型维护](PlatformHardware.md) · [80 组前后对照](../../Screenshots/MetroRetrofit/Review.html) · [表站预览](../../Screenshots/MetroRetrofit/Platform03.mp4) · [过轨与交互实测](../../Screenshots/MetroRetrofit/Checks.txt)

[第五至七阶段 · Unity 实机图集](../../Screenshots/MetroFinal/Review.html) · [实机短片](../../Screenshots/MetroFinal/Metro.mp4) · [隔离验证日志](../../Screenshots/MetroFinal/GameView.txt)

| 阶段 | 从哪里开始 | 设计与维护 |
| --- | --- | --- |
| 五 · 失主是你 | 从地铁安全返回实验室，再次进站调查南行座椅，去站务窗外踩两块感应板。里站失物亭左侧可以查阅 0000 号登记。 | [记忆](Memory.md) · [替身与签退](Echo.md) · [00 号柜](Claim.md) · [机体模型](ClaimModel.md) |
| 六 · 站务委托 | 在实验室看向地铁门预览站况，按 F6 选择委托。遇到查票员可出示凭证、绕行或用脚步录音引走。 | [六种站况](Service.md) · [查票员](Conductor.md) · [查票员建模](ConductorModel.md) · [十份委托和补贴](Orders.md) |
| 七 · 零点班次 | 读完里站换线记录，走向东轨读卡器。里站有三节车厢，可从车尾提前下车。表站北端停有独立尾节，末班进站由头灯和声音表现。 | [车内调查](NightTrain.md) · [列车建模](Carriage.md) · [音效制作](Sound.md) |

复验时单独打开已保存的 Metro 场景，运行「FYP / 测试 / 地铁五至七期实机预览」。预览使用 Library/SaveTests 下的独立目录，不读写正式档位。脚本将玩家移到各检查点，使用游戏交互中枢选中的目标，直接配置复电、部分携带物和站况，并用一件测试废料走修复路线。两处车门用角色控制器实际穿过。图集按主题分组，视频为 Game 视图逐段录制的无声片段。收容、归还为另外两种结局，演示未逐一游玩。

[第四阶段转铃、磁带与行李转盘](Relay.md) · [Unity 实机审核](../../Screenshots/MetroPhase4/Review.html)

[第三阶段随身异常物与稳定性](Stability.md) · [Unity 实机审核](../../Screenshots/MetroPhase3/Review.html)

[第二阶段站务异常与检修玩法](Incidents.md) · [Unity 实机审核](../../Screenshots/MetroPhase2/Review.html)

[第一阶段异常物操作与存档规则](Field.md) · [Unity 实机演示](../../Screenshots/MetroPhase1/Review.html)

[硬表面道具、局部特效与 XR-17](Hardware.md) · [Unity 实机近景](../../Screenshots/HardSurface/Metro.mp4)

[03 站台与拆件](Reverse.md) · [双世界实机记录](ReverseCheck.txt)

[Windows 试玩与实机验收](Windows.md) · [本轮换乘厅、异常物与检修机器人](INTERCHANGE.md) · [两层路线图](Routes.svg) · [前两张委托与读档验收](ProgressTests.md) · [总导航](../README.md) · [上一轮前后对照](Review.html) · [实测与审核](REVIEW.md) · [场景文件](../../Assets/Scenes/Metro.unity) · [场景搭建工具](../../Assets/Editor/MetroSceneDev.cs)

## 玩家动线

进站认归途门与黄线 → 东侧过轨板 → 站务窗口左侧 A 梯 → 原检修厅取万用表、合副闸 → 可走红灯调度室后的 B 梯，经卷帘回站厅 → 回站台按 03 标牌南下，靠左绕过线槽，走两段钢梯到主配电室测线、合主闸 → 复明后走过轨板，按目标选择撤离或进尾节车厢。TH-002 要求全站复明、回收复读磁带并安全返回。磁带在北口站钟北侧的矮箱上，站在黄线内从南侧靠近即可。车厢行车记录和复读磁带是两件不同的异常物。

| 现场锚点 | 用途 |
| --- | --- |
| 归途门 (−46.24, 94.03, 133.87) | 面向站台识别归途，保留门前净空、站钟与值班员的视线 |
| 东侧过轨板 z=130.6，楼梯井 | 通往副闸。上层入口已通过站立双向通行测试，封闭的远厅舱口保持原状 |
| 上层副闸 (−6.4, 109.8, 160.2) | 停电前的主要目标。万用表在附近，复验时注意交互距离与提示优先级 |
| 主配电柜 (−46.4, 95.98, 30.7) | 南端测线复明。西走道南板在 z=55.65，北板在 z=160 |
| 北侧车厢过轨口 z≈170 | 尾节拾物、末班撤离。保留紧急回程路线 |

## 当前规则

- [渐熄](../../Assets/Scripts/World/MetroBlackout.cs) 每 90 秒一组，场景基础耗电 0.2，已熄暗区倍率 3.5。手电免去暗区倍率，设备自身仍耗电。旧文的 1.5 倍不代表当前场景。
- 层域不限时。报时别跑，末班进站与报时错开。暗影维持直视静止、强光驱离。复电以后沿黄线内侧行走，横穿走过轨板。末班进站时绝缘区和临时接地仍有效。裸轨每次扣 8，末班进站每次扣 12，见[轨道规则](../../Assets/Scripts/World/MetroTrackHazard.cs)。
- 直接打开 Metro 的开发玩家和实验室玩家不同。单世界测试只验证站内。穿门、委托、存档和跨世界音画须在正式多世界流程单独验收。
- 表世界已审核通过。原换乘厅、二楼回廊与调度室、四模块检修机器人和西侧泵房保留。复电后到站务窗旁的 00 号门，携带零点回程票或持有真实交付记录，按 E 验票进入里站。表里切换共享一次进站，回实验室须先返回表站。

## 22 份原始资料如何使用

- **现状核对** 先读[改动台账](../../production/levels/metro/scene-change-log.md)与[增补提案第 13 节](../../production/levels/metro/augmentation-proposal-2026-12-22.md)。早期诊断中的末班冲刺断链、充电桩与南板位置已有后续修正。
- **路线与体验** [初版布局](../../production/levels/metro/level-design.md)、[轨道三阶段](../../production/levels/metro/gameplay-v2.md)、[玩家走查](../../production/levels/metro/player-review-2026-12-20.md)。坐标、耗电和任务以现行文件为准。
- **街机与异常** [v3 交接](../../production/levels/metro/HANDOVER-metro-v3.md)、[街机技术报告](../../production/levels/metro/tech-report-snake-arcade.md)。
- **设计审查档案** [15 份目录及证据说明](../../production/levels/metro/swarm-2026-12-22/README.md)。L1 组看路线和封板，M1 看机制，N1 看叙事，T1 看预算，R1 为调研，X1、X2 和 XF 系列为评审过程及裁决。
