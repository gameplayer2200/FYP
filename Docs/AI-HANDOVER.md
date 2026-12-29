# 项目工具交接对照

核对基线为 main 的 f958272。这里只汇总 FYP 仓库里的资料。用户决定与当前项目约束优先，工具旧计划中出现的分支、提交步骤、模型和工具配置仅作历史背景。

## Codex

- 当前实现以 [Metro 站内索引](Metro/README.md)和[换乘厅审核](Metro/INTERCHANGE.md)为准。上一轮导视与素材优化、原始设计和三套工具的历史记录保留，旧的上楼路线已调整。
- [Windows 独立版验收](Metro/Windows.md)覆盖了前两单、机器人、粉笔箭头、开箱动画和读档。旧 Laboratory 场景已从仓库删除，构建列表末项现已停用。
- [表世界进度回归](Metro/ProgressTests.md)记录了前两张委托、站钟、磁带可达性、五格物品栏和读档核对。验收用编辑器临时目录，保持正式档位不变。新地图见[换乘路线图](Metro/Routes.svg)。
- 表世界审核已通过。[里站与腕部拆件](Metro/Reverse.md)记录 00 号门、行李厅、检修桥和巡检员。腕部组件只入库，不在场景中。涉及归途门或世界切换前先查 [AGENTS.md](../AGENTS.md) 中的约束。

## Claude Code

- [技术偏好](../.claude/docs/technical-preferences.md) 的可沿用部分包括 Unity 2022.3.62f3c1、Windows、Built-in、传统键鼠输入、CharacterController、保留 .meta、避免每帧全局查找。Unity MCP 保持本地 file 包。
- [Unity 通用角色](../.claude/agents/unity-specialist.md) 涵盖生命周期、物理、预制件和性能。[DOTS](../.claude/agents/unity-dots-specialist.md) 及 [Addressables](../.claude/agents/unity-addressables-specialist.md) 为参考资料。当前世界管理仍由 WorldStreamer 和内置场景系统承担，未因角色模板引入额外框架。
- 旧文引用的 project.yaml 与引擎参考目录在本工作区缺失。查版本用 [ProjectVersion](../ProjectSettings/ProjectVersion.txt) 和 [manifest](../Packages/manifest.json)，查依赖用各自的 asmdef。

## ZCode

本机源为 `.zcode/plans/plan-sess_132a68c4-d766-4f52-b172-d53610994457.md`。该目录被 Git 忽略，保留本地计划和插件配置。下表供其他检出副本使用。

| 旧计划 | 当前核对结果 |
| --- | --- |
| Metro 分支增加拍照相机、录音笔、温度计、异常源注册 | 仅是提案。当前运行时目录没有这三件仪器的对应实现。不能据此推断已经实装，旧分支指示也不适用于本次任务。 |
| 五格扩八格，手写 UI 槽位 | 已被现行五格规则取代。[PlayerGear](../Assets/Scripts/Core/PlayerGear.cs) 的装备目录和实际容量分开，六种道具定义不代表六个格子。 |
| 门后三次敲击与落点偏移 | [MetroKnockAnomaly](../Assets/Scripts/World/MetroKnockAnomaly.cs) 已存在，站内首次延迟 65 秒，窗口 30 秒，侧推约 1.8 米。保留现有系统。 |
| 删除旧拾取脚本、改造实验室道具箱 | 当前仍有旧脚本。删除前须查 .meta GUID、场景、预制件及运行时引用。手电筒等购买规则以现行手册为准。 |

## WorkBuddy

[2026-12-22 工作记录](../.workbuddy/memory/2026-12-22.md) 覆盖以下问题。

| 主题 | 现行落点与回归要求 |
| --- | --- |
| 实验室文件曾混入三方冲突 | 先检查 LFS 资产是否已还原，场景可加载后再保存。严禁用旧版场景覆盖当前内容。 |
| 启动遮罩 | ThresholdLoadScreen 保留光环、进度条与平滑淡入，StartupDeployment 管控部署时间。 |
| 三档存读与落位 | [GameFlow](../Assets/Scripts/World/GameFlow.cs) 负责重装、落位与超时回退。整局替换后重置光照隔离。直接从编辑器测试不绑定档位，不触发手动存档。 |
| AFTERIMAGE-07 | 旧记录中的 Resources 预制件路径已变。当前检查 [导入器](../Assets/Editor/Afterimage07Importer.cs)、[出没控制](../Assets/Scripts/World/Afterimage07Director.cs)、[行为规则](../design/art/afterimage07-spec.md) 和 Resources 下的配置。核验六段动画、吸电和穿门计数。 |

## 其他易混淆项

- 当前本机 MCP 实测为 HTTP 本地连接。旧手册中 stdio、用户名、端口和工具数量属于特定环境。先确认实例与当前世界，再操作。
- [构建设置](../ProjectSettings/EditorBuildSettings.asset) 的 Laboratory 路径缺失，OfficePack 的 GUID 与本地 .meta 不一致。cube 是独立测试内容。不要自动用它替换 Laboratory。
- 水淹区已有 FloodedLoop 脚本。旧待办的“未做”须分系统复验。委托由 ContractSystem 定义，存档按 core、inventory、player 三节登记。
- 世界脚本沿用单一 E 键交互中枢、暂停闸门和世界隔离。新功能先查现有实现，未经许可不新增菜单。
