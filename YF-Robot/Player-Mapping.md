# Player 动作与巡检机骨架

[玩家预制体](../Assets/Prefab/player.prefab) 的根 Animator 和旧骨架供地铁倒影使用。玩家外观使用 [YFBody](../Assets/Resources/Player/YFBody.prefab) 的 Generic Animator，机体有 44 根骨骼、每手四指。动作按机器人的臂长、腿长和关节轴重新求姿。六处玩家的连接方式和按键见 [Unity 玩家](Player-Unity.md)。

## 片段来源

[状态对照表](src/motion06/player_clips.json) 记录了原玩家 21 个状态、20 个独立片段的 GUID、时长和循环方式。19 个 UAL1 片段对应 [UAL1_Standard.fbx](../Assets/Art/Animations/UAL/UAL1/Unity/UAL1_Standard.fbx) 中的同名动作，按 30 fps 取样。原控制器的 `Backward` 反放 `Walk`，巡检机另烘焙倒走动作，按正速播放。起身只有 [UAL2_LayToIdle.anim](../Assets/Art/Animations/UAL/Clips/UAL2_LayToIdle.anim)，用其中的身体和四肢曲线定位起身阶段。四指手势和滑铲为新增动作。

## Blender 动作编辑帧

每秒 30 帧，首尾帧都保留。时长按首尾帧之差计算，表中秒数四舍五入到小数点后两位。循环预览时把播放终点提前一帧，避免在接缝处重复播放同一姿势。例如 `Walk` 编辑范围为 1–41，预览一圈用 1–40。倒走已按反向顺序写入 `Backward`，在 Blender 中正常向前播放即可。

| Player 状态 | 编辑帧 | 秒 | 循环 |
|---|---:|---:|:---:|
| `Idle` | 1–76 | 2.50 | 是 |
| `Walk` | 1–41 | 1.33 | 是 |
| `Run` | 1–21 | 0.67 | 是 |
| `Backward` | 1–41 | 1.33 | 是 |
| `CrouchIdle` | 1–89 | 2.93 | 是 |
| `CrouchWalk` | 1–61 | 2.00 | 是 |
| `JumpStart` | 1–41 | 1.33 | 否 |
| `JumpLoop` | 1–76 | 2.50 | 是 |
| `JumpLand` | 1–39 | 1.27 | 否 |
| `Charging` | 1–64 | 2.10 | 是 |
| `TorchIdle` | 1–39 | 1.27 | 是 |
| `PickUp` | 1–26 | 0.83 | 否 |
| `SpellEnter` | 1–17 | 0.53 | 否 |
| `SpellExit` | 1–14 | 0.43 | 否 |
| `Hit` | 1–11 | 0.33 | 否 |
| `Dead` | 1–73 | 2.40 | 否 |
| `Interact` | 1–61 | 2.00 | 否 |
| `SitIdle` | 1–51 | 1.67 | 是 |
| `Dance` | 1–31 | 1.00 | 是 |
| `Roll` | 1–45 | 1.47 | 否 |
| `GetUp` | 1–47 | 1.53 | 否 |

### 另附的完整演示

以下动作不计入上表的 21 个 Player 状态。普通跳和蓄力跳各自包含起跳、腾空和落地。开门演示按门预制体的节奏组合抬手、保持和收势，第 37–61 帧对应门板转动阶段，演示只包含机器人动作。

| 演示 | 编辑帧 | 秒 |
|---|---:|---:|
| 01 以下犯上 · 正面 | 1–101 | 3.33 |
| 02、03 滑铲（带位移、原地各一段） | 1–61 | 2.00 |
| 04 普通跳 | 1–59 | 1.93 |
| 05 蓄力跳 | 1–144 | 4.77 |
| 06 开门 | 1–79 | 2.60 |
| 07 以下犯上 · 第一人称 | 1–101 | 3.33 |

动作 01 和 07 共用同一组四指手型，肩、肘、腕和取景分别调整。07 的模拟眼位在头骨原点前 0.28 米、上 0.16 米，俯角 56.69°，垂直视野 60°。开头和收尾时手臂放在体侧，低头无法看到双手。动作 04、05 是两段独立的完整跳跃演示。上表的 JumpStart、JumpLoop、JumpLand 仍是分段状态。

[滑铲位移表](Slide-Track.csv) 每秒 120 个间隔，共 241 个时间点。沿机器人正前方为 Blender 的 −Y，`forward_m` 是累计前进距离，`step_forward_m` 是本步增量。滑铲第 9 帧后逐渐减速，第 33 帧右脚接地制动，第 48 帧停止前移。以上为 Blender 带位移演示。Unity 使用 03 原地版，播放速度 2.5 倍，实机位移按 [PlayerSlideTrack](../Assets/Scripts/Player/PlayerSlideTrack.cs) 积分。

原地步态的支撑脚检查使用匹配速度。行走、后退、冲刺、蹲行分别为 0.99、−0.99、4.17、0.54 米每秒，正数代表沿机身前方移动。若切换成其他速度，需同步匹配播放速率或重新计算落脚位置。

## 原有控制器的触发路径

| 状态 | 项目中的触发方式 |
|---|---|
| Idle、Walk、Run、Backward、CrouchIdle、CrouchWalk | [PlayerMovement](../Assets/Scripts/Player/PlayerMovement.cs) 上报速度、后退和蹲姿，左 Ctrl 保持下蹲。 |
| JumpStart、JumpLoop、JumpLand | [松开空格起跳](../Assets/Scripts/Player/PlayerMovement.Jump.cs)，普通跳与蓄力跳共用离地、滞空、落地三段。 |
| SpellEnter、SpellExit | [手动开关门](../Assets/Scripts/World/AnywhereDoor.cs) 发出起势和收势信号。控制器从 Idle 或 Walk 进入起势，在起势进度 90% 时自动收势。门自动关闭时不触发动作。 |
| Charging、Hit、Dead、GetUp | [电量系统](../Assets/Scripts/Player/BatterySystem.cs) 驱动充电、受击、瘫倒和重启起身。 |
| Roll | [左 Shift 双击](../Assets/Scripts/Player/PlayerMovement.Roll.cs) 触发前滚翻。 |
| PickUp、Interact、TorchIdle | 控制器有入口。前两者在 [PlayerAnimatorProxy](../Assets/Scripts/Player/PlayerAnimatorProxy.cs) 有方法，未找到项目脚本调用。Torch 未找到写入点。 |
| SitIdle、Dance | 从默认状态未找到可达路径。 |

门预制体的前摇、门板旋转、收势各用 1.2、0.8、0.6 秒。当前控制器的收势转移没有使用 `SpellExit` 触发器。需要持续抬手到门板转完时，应单独处理持姿和收势时机。

## Unity 新增动作

- **F**　空手站稳时播放 07 第一人称版，低头观察手势后返回原俯仰。移动、跳跃或交互时收手。选中可用道具时，按键交给原道具逻辑。
- **W + Shift 后按 C**　疾跑滑铲持续 0.80 秒。角色控制器负责位移、碰撞和净空判定。按住前进可衔接步行或疾跑。
- **镜头**　`YFPlayerBody.head` 指向 `Head`。第一人称相机取头骨位置，加上随机体缩放的向上 0.16 米和向前 0.28 米偏移，再做墙面和胶囊高度检查。
