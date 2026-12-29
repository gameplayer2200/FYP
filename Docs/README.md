# 《门后领域》项目导航

先读 [接手手册](../AGENTS.md)、[术语表](../GLOSSARY.md) 和 [五项架构决策](#架构决策)。核对版本时以实际场景、预制件与代码为准。设计稿讲意图，历史测试只说明当时的结果。

| 需要解决的问题 | 从这里开始 |
| --- | --- |
| 接手这次工作，查工具记录的差异 | [Codex、Claude Code、ZCode、WorkBuddy 交接对照](AI-HANDOVER.md) |
| 修改地铁、查站内路线和优化记录 | [Metro 表里双世界](Metro/README.md) · [换乘厅实景与验证](Metro/INTERCHANGE.md) · [前一轮实测](Metro/REVIEW.md) |
| 了解整局流程 | [项目提案](../FYP_Game_Proposal.md) · [交接与上手路径](../HANDOVER.md) · [玩法图](gameplay-map/gameplay-mindmap.html) · [设计调整记录](../production/system-alignment.md) |
| 确认玩家身份、异常规则、委托 | [正典](../design/narrative/canon.md) · [委托实际条件](../Assets/Scripts/Core/ContractSystem.Data.cs) · [机体设计](../design/narrative/noname-model-spec.md) |
| 工厂、水淹区、掌心魔方 | [主动换班设计](../production/levels/factory-time-shift/design-manual-shift.md) · [旧强制换班稿](../production/levels/factory-time-shift/layout.md) · [水淹区实现](../Assets/Scripts/World/FloodedLoop/) · [魔方制作记录](../production/levels/cube/README.md) · [平面相位设计](superpowers/specs/2026-12-28-dimensional-phase-design.md) |
| 角色、模型、声音授权 | [电子幽灵](../design/art/afterimage07-spec.md) · [AI 组件说明](ENEMY-AI.md) · [充电桩](../production/art/charge-station/README.md) · [素材许可](ASSET-SOURCING.md) · [魔方音效](../production/levels/cube/AUDIO-CREDITS.md) · [素材盘点](ART-ASSETS.md) · [三视图](ART-MODELS-THREEVIEW.md) |
| 编辑器、测试和历史依据 | [单世界测试](WORLD-TEST-MODE.md) · [MCP 接入记录](MCP-UNITY-SETUP.md) · [历史改动](CHANGELOG-history.md) |
| 研究中的渲染方向 | [风格化调研](RESEARCH-TOON-VFX-GENSHIN.md) · [技术路线](TECH-STYLIZED-VFX-ROADMAP.md)。当前项目使用 Built-in 管线。 |

## 架构决策

1. [唯一传送门实现](adr/0001-single-portal-implementation.md) 与 [跨世界引用](adr/0002-cross-scene-refs-are-data.md)。使用 PortalWindow、门名约定与 WorldLink。
2. [世界常驻背景](adr/0003-worlds-stay-resident.md) 与 [装卸裁决](adr/0005-world-streamer.md)。由 WorldStreamer 统一调度。正式开局的常驻清单见源码 ChainWorlds。
3. [程序集边界](adr/0004-assembly-layering.md)。Core 提供状态，Interaction 管交互，Player 管玩家，World 与 Content 各自消费底层接口。两者不能互相直接引用。

## 更新方法

- 新结论写入对应主题页，附代码或测试依据。本页只维护导航。工具目录的原始记录留在原位置。
- 设计决定、已经落地的内容与待验证项分开记录。修改序列化数值后同步核实场景覆盖值。
- 表站已审核通过。里站、表里切换与独立腕部模型见 [03 站台](Metro/Reverse.md)。
