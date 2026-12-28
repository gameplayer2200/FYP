# 官方单世界测试模式 · 工具栏「单世界测试」

适用于所有世界场景，不是魔方关卡特例。默认永远按原有正式流程加载；只有主动点击 Unity 主工具栏右侧的 **单世界测试** 按钮，才为本次 Play 授权单世界测试。

## 怎么用

- **单世界测试**：在 Unity 打开要测试的场景，点主工具栏右侧原生按钮 `单世界测试`。按钮会写入一次性测试请求并直接开始 Play。也可用同功能的 `FYP/测试/单世界测试 Play（工具栏同款）`。
- **正常加载**：使用 Unity 普通 Play 按钮，不受测试模式影响；从 `MainMenu` 启动正式游戏也照旧。
- 测试授权只对由该按钮启动的那一次 Play 有效。停止 Play 后请求自动清除；下一次普通 Play 必为正式加载。
- Release 构建不读取编辑器请求，永远正式加载。

## 行为矩阵

| 启动方式 | 身份 | 加载行为 |
|---|---|---|
| 点工具栏 `单世界测试`（或同款 FYP 菜单项） | 单世界测试会话 | 只运行当前世界：不创建 `StartupDeployment`，不显示开局黑幕，不预载/激活/登记其他世界，不等待开机最短时长，约 1 秒直接可操作。 |
| 点 Unity 普通 Play 按钮，即使正在看某个世界场景 | 正式会话 | 完全保留原正式流程：`StartupDeployment`、链式常驻、预载与激活；多世界灯光隔离照常。 |
| 从 `MainMenu` Play | 正式会话 | 原正式主菜单后台预载 → 开始/读档 → 开局部署 → 正式流送。 |

## 实现

1. `Assets/Editor/WorldTestToolbar.cs`：`[InitializeOnLoad]` 在主工具栏 `ToolbarZoneRightAlign` 注入原生 `ToolbarButton`（名字 `FYP.WorldTestButton`，文本 `单世界测试`）。点击回调设置一次性 `requestOnNextPlay=true` 并 `EditorApplication.EnterPlaymode()`。
2. `EditorApplication.playModeStateChanged / ExitingEditMode`：每次开始 Play 都覆盖写入 `SessionState[WorldTestMode.EditorSessionKey] = requestOnNextPlay`，随后清除编辑器静态请求；普通 Play 写 false，所以永远不会误入测试模式。`EnteredEditMode` 再清除标记。
3. `WorldTestMode`：`IsActive` 在运行时只读取该 SessionState 键（非编辑器构建恒为 false）；`IsFormalSession = !IsActive`。用 `SubsystemRegistration` 复位缓存，兼容关闭域重载。
4. `StartupDeployment.Bootstrap`：仅在 `WorldTestMode.IsActive` 时直接调用 `WorldStreamer.InitializeSingleWorldTest()` 并返回；普通与主菜单照常创建部署器。
5. `WorldStreamer`：测试态初始化时 `ResetSession()` 清账，只登记当前场景为 home/current；`Tick()` 只维护当前世界身份，不进入任何装载/激活/卸载；`RequestActivation()` 直接忽略，门脚本也不会把邻世界记进 `forced`。正式会话照常由启动部署器主动泵 Tick，包括没有门的场景。
6. 魔方场景已移除旧的 `SelfContainedLevel` 自动旁路；该类仅保留旧标记兼容，不再是官方测试入口。

## 实机验收（Unity 2022.3.62f3c1）

- 工具栏检查：右侧控件树出现 `ToolbarButton name=FYP.WorldTestButton text=单世界测试 enabled=True`，提示为官方测试键；普通态 `SessionState requestedFlag=False`。
- 普通 Play `cube`：`worldTest=False / formal=True`，`StartupDeployment` 存在（deployers=1）、`gateLocked=True`、`residents=3`、`forced=3`，出现 `[WorldStreamer] 开始预载世界 Metro`；最终 `loadedScenes=[cube,Metro,Factory,Flooded_Grounds]`，部署器 0、gateLocked=False，正常解锁。
- 调用工具栏按钮绑定的同一回调：日志 `[WorldTestMode] 工具栏授权的单世界测试会话：当前世界=cube；只加载当前世界，不预载其他世界。普通 Play 仍为正式加载。`；运行时 `loadedScenes=[cube]`、home/current=cube、pending/preloaded/activating/forced 全 0、residents=0、deployers=0、gateLocked=False、`worldTest=True / formal=False / origin=cube`；`E` 接管 `held=True / gate=True`。
- 停止该局后：`playing=False / requestedFlag=False / savedDirty=False / scene=Assets/Scenes/cube.unity / button=单世界测试 enabled=True`，一次性授权未泄漏到下一次普通 Play。
