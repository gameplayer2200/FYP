# 巡检机在 Unity 中的接入

[地铁手势](screenshots/unity/Metro-gesture.png) · [地铁滑铲](screenshots/unity/Metro-slide.png) · [正面](screenshots/unity/front.png) · [滑铲侧前方](screenshots/unity/slide.png) · [手部近景](screenshots/unity/gesture-pov.png)

## 操作

| 动作 | 触发与表现 |
|---|---|
| 四指手势 `Gesture` | 站稳、松开移动键、选中空槽，收起装备并放下手持物，按一次 **F**。播放 07 第一人称版，约 3.33 秒。手持可用道具时 F 仍使用原道具。镜头平滑低头，仍可用鼠标调整。移动、跳跃或交互会中断。 |
| 滑铲 `Slide` | 按住 **W + Shift**，向前跑起来后点按 **C**。左右 Shift 均可。滑铲持续 **0.80 秒**，需要能冲刺且前方有空间。碰墙时停止，头顶净空不足时保持低姿。 |

普通跳、蓄力跳共用 `JumpStart → JumpLoop → JumpLand`。手动开关门沿用 `SpellEnter` 和 `SpellExit`。左 Ctrl 蹲伏，双击左 Shift 翻滚。

### 滑铲速度与距离

滑铲最后 0.15 秒会按当前输入衔接下一步。以下为一次完整滑铲的实测距离，负重、障碍和中途改变输入都会影响结果。

| 滑铲结束时的输入 | 衔接动作 | 实测前进距离 |
|---|---|---:|
| 松开移动键 | 停下 | 5.02 米 |
| 保持 W，松开 Shift | 步行 | 5.24 米 |
| 保持 W + Shift | 疾跑 | 5.47 米 |

`YF.yfmotion` 保留 03 原地版的 60 帧时长（30 fps，2 秒）。`YFPlayer.controller` 中的 `Slide` 状态以 2.5 倍速播放，与 `PlayerSlideTrack.Duration` 的 0.80 秒同步。实机按 `PlayerSlideTrack` 的速度曲线推进，由 `CharacterController` 统一处理位移与碰撞。保持 Root Motion 关闭。02 带位移版和 `Slide-Track.csv` 的水平轨迹仅用于 Blender 审查。

起滑时播放原创滑铲音效 `Assets/Resources/Player/Slide.wav`。视野短暂扩大，增幅最多 3.8°，由 `GameSettings.ApplyFov` 限制在设置上限内。

## 六处玩家入口

- `Assets/Scenes/` 下的 `SpecimenLab`、`Factory`、`Flooded_Grounds`、`OfficePack`、`cube` 引用 `Assets/Prefab/player.prefab`。该预制体已嵌套 `Assets/Resources/Player/YFBody.prefab`。
- `Metro.unity` 有独立玩家 `Player(Metro开发)`，直接嵌套同一个 `YFBody`。加载多个世界时只启用先注册的玩家。
- `Assets/Scripts/Player/PlayerMovement.cs` 在 `Awake` 调用 `YFPlayerBody.Install`，优先复用子物体，缺失时从 `Resources/Player/YFBody` 补装。相机跟随显式绑定的 `Head`，机体缩放为 0.89。

## 资源和绑定

资源位于 `Assets/Art/Characters/YF/`，导入器位于 `Assets/Editor/YF/`。保留各文件及对应的 `.meta`。正常导入无需 Blender 或本机 `work/` 目录。

1. `YFMeshImporter` 依赖 `YFDisplay.shader`，从 `YF.yfmesh` 导入 44 根骨骼的绑定数据、机壳和 18 套胸屏表情。一个 `Shell` 蒙皮渲染器共用两槽，槽 0 为 `YFShell.mat` 和 `YFPlayerShell.shader`，槽 1 为 `Face01` 至 `Face18`。胸屏固定在 `chest` 上。
2. `YFMotionImporter` 依赖上述网格资源，从 `YF.yfmotion` 生成 23 个 Generic 动画子资源。每段动作通过 `Shell` 的 `m_Materials.Array.data[1]` 关键帧切换表情。保留该路径和槽序。
3. `YFPlayer.controller` 的 21 个原玩家状态及新增的 `Gesture`、`Slide` 都引用这些子资源。倒走 `Backward` 已单独烘焙，正向播放。不要改接散装 `.anim`、旧 Humanoid Avatar 或原始 FBX。导入片段数量不代表独立按键数量。
4. 可见机体使用 `YFBody` 的子 Animator。`PlayerAnimatorProxy` 同步原有动作，手势和滑铲只发给子 Animator。旧根 Animator 与隐藏的 `noname_body_rig` 仍供地铁倒影使用，保留骨架并关闭旧外观。

## 验收

- 地铁单世界试玩中，空手按 F 进入手势，疾跑按 C 进入滑铲。实测峰速约 12 米/秒，持续疾跑时约 0.80 秒回到 Run，视野从 60° 升到 63.8° 后恢复。未绑定存档。前两张图取自地铁游戏视图，另三张为中性光下的 Unity 姿势检查。
- 在独立场景用项目的角色控制器进行 45 项检查，覆盖 30、60、120 Hz 的三种出口速度、松键及重新按下、墙面、低顶、脚底高度、掉落、击退和控制器停用。平地空载各档里程与积分结果相差不到 1 毫米。
- 23 个状态、36 次切换和动画片段共检查 2,956 个采样，未发现空材质、错误表情或胸屏脱离机壳。测试包含直接播放的 SitIdle 和 Dance。角色映射核对了全部 21 个场景和 893 个预制体。其余场景为静态核对，未逐关试玩。
- [验收数值](Unity-Checks.json) 区分实际输入、单关动作测量、独立碰撞和姿势采样。

## 更新源模型

在 Blender 5.3 中打开 [YF robot.blend](YF%20robot.blend)，通过 Blender MCP 在独立命名空间下运行 [rebuild_source.py](src/unity07/rebuild_source.py) 并调用 `rebuild_source()`。它在 `work/07` 生成并复核两个包。网格拓扑有变化时需先复核脚本中的初始版顶点与面数检查。安装两个包时保留原有 `.meta`，由 Unity MCP 触发导入。需要重建骨架或控制器时调用 `YFPlayerBuilder.Build()`。滑铲音效可用 [make_slide.py](src/unity07/make_slide.py) 离线复现。
