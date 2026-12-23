# 实验室营地充电桩 —— 充能终端 CHG-07

> 美术与音频交付物 · 预制作 / 打磨阶段
> 风格锚：**《绝区零》街头复古潮流 × 《终末地》冷峻工业终端**

## 1. 交付清单

| 文件 | 说明 |
|---|---|
| `production/art/charge-station/charge_pillar.blend` | 可编辑源文件（含集合 `ChargePillar_Draft` 与根空物体 `CP_ROOT_LabPillar_DRAFT`） |
| `production/art/charge-station/build_charge_pillar.py` | 一键复现脚本：清场 → 建模 → 材质改名 → 保存 `.blend` → 导出 GLB |
| `production/art/charge-station/charge_pillar_hero.png` | 主视图预览 |
| `production/art/charge-station/charge_pillar_front.png` | 正视图预览 |
| `Assets/Art/Props/LabCustom/charge_pillar.glb` | Unity 可直接导入的成品模型（GLB 2.0，纯色 PBR + 自发光，无贴图、无额外灯） |

## 2. 模型概览

- **形态**：块面化复古工业终端充电桩。米白哑光块体外壳、炭黑分段、酸性黄绿功能色、柠檬绿自发光、热橙跳色。
- **规模**：62 个分件 · **7,215 tris**（已压面，无需再减）。
- **外尺寸**（设计坐标，原点在地面中心）：
  - 宽（含右侧旋钮）**0.560 m**
  - 深（含感应头前伸）**0.678 m**
  - 高 **2.337 m**（含天线；本体顶 2.092 m）
- **朝向约定**：原点在地面中心，正面（屏幕 / 感应臂所在面）为设计 +Z。脚本内按设计坐标建模，最后统一乘 X 轴 90° 旋转换算到 Blender 世界；**导入 Unity 后该面朝 +X**（glTFast 会做 Z-up→Y-up 换算），若场景实例需要对齐既有朝向，按实现线调整 yaw。

## 3. 结构分区（设计坐标 y 为高度）

| 分区 | 高度 | 内容 |
|---|---|---|
| 底座 | 0 ~ 0.237 m | 炭黑块底座、米白顶板、正面黄黑斜向警示条带（`CP_Hazard_BasePlate` / `CP_Hazard_BaseStripes`） |
| 下筒 | 0.235 ~ 0.855 m | 米白块体（`CP_Body_Lower`），正面左下黄黑棋盘格（`CP_Checker_Ink/Acid`） |
| 腰箍 | 0.845 ~ 0.945 m | 炭黑腰箍（`CP_Body_Waist`）+ 酸性黄细条（`CP_Waist_Stripe`） |
| **电量屏** | 0.935 ~ 1.235 m（中心 1.128 m） | CRT 风格：炭黑大圆角边框 `CP_Screen_Bezel`、黑玻璃 `CP_Screen_Glass`、4 格柠檬绿电量条 `CP_Screen_Bar_1..4`、1 格炭黑空槽 `CP_Screen_Bar_Empty`、酸性黄标签 `CP_Screen_Tag` |
| **感应臂** | 1.312 ~ 1.634 m（肩座中心 1.415 m，感应头中心 1.472 m） | 酸性黄肩座框 `CP_Dock_ShoulderFrame` + 炭黑底板 `CP_Dock_ShoulderPlate` + 转轴 `CP_Dock_Hub` / 端盖 `CP_Dock_HubCap_L/R`；炭黑臂段 `CP_Dock_Arm` + 酸性黄背脊 `CP_Dock_ArmStripe`；腕关节 `CP_Dock_Wrist` / `CP_Dock_WristCap_L/R`；上仰 14° 的感应头（炭黑壳体 `CP_Dock_HeadHousing`、酸性黄框 `CP_Dock_HeadFrame`、黑玻璃 `CP_Dock_HeadGlass`、3 条柠檬绿信号条 `CP_Dock_SignalBar_1..3`、热橙状态灯 `CP_Dock_StatusLED`）与 3 道柠檬绿脉冲弧 `CP_Dock_WaveArc_1..3` |
| 能量流 | 1.241 ~ 1.307 m | 炭黑竖槽 `CP_Flow_Channel` + 上宽下窄的柠檬绿短条 `CP_Flow_Dash_1..3`，把「感应头 → 电量屏」的因果关系画在机身上 |
| 侧面硬体 | — | 右侧调频旋钮（`CP_Knob_Body/Cap/Pointer`，钢色盖 + 热橙指针）、左侧酸性黄警示铭牌（`CP_Side_LabelPlate` + 两条炭黑占位字行） |
| 颈箍 | 1.552 ~ 1.648 m | 炭黑颈箍 `CP_Collar_Block` + 环绕柠檬绿发光缝 `CP_Collar_GlowSeam` |
| 机头 | 1.645 ~ 1.945 m | 米白机头 `CP_Head_Block`、正面黄黑警示条（`CP_Head_HazardPlate` / `CP_Head_HazardStripes`）、酸性黄标签 `CP_Head_Tag`、炭黑印刷条 `CP_Head_LabelBar` |
| 顶段 | 1.933 ~ 2.337 m | 炭黑顶板 `CP_Top_Plate`、柠檬绿警示灯芯 `CP_Beacon_Light`、炭黑顶盖 `CP_Beacon_Cap` + 酸性黄细标 `CP_Beacon_Tag`；右侧短天线 `CP_Antenna_Base/Rod` + 热橙顶球 `CP_Antenna_Tip` |

## 4. 材质与参数（GLB 内为同名 PBR 材质）

| 材质名 | 色值 | Roughness | Metallic | 自发光 |
|---|---|---|---|---|
| `CP_Cream` | `#DBD8CA` 米白哑光 | 0.48 | 0.00 | — |
| `CP_Charcoal` | `#0C0E10` 炭黑 | 0.42 | 0.30 | — |
| `CP_Steel` | `#70848C` 冷钢 | 0.28 | 0.88 | — |
| `CP_DarkGlass` | `#020406` 黑玻璃 | 0.14 | 0.20 | — |
| `CP_Acid` | `#CCF233` 酸性黄绿 | 0.42 | 0.05 | — |
| `CP_Hazard` | `#FAA819` 警示黄 | 0.44 | 0.05 | — |
| `CP_Lime` | `#9FE033` 柠檬绿 | 0.30 | 0.00 | `#8EF02E`，强度 **3.2** |
| `CP_Orange` | `#FA5710` 热橙 | 0.40 | 0.05 | — |

- 无贴图、无额外灯；所有发光靠 `CP_Lime` 自发光（屏幕电量条、感应头信号条、脉冲弧、能量流短条、颈箍发光缝、顶段警示灯芯）。
- **待实现状态**：充电/未充电、对掌接取时，建议由实现线驱动 `CP_Lime` 相关件的亮度/脉动；`CP_Dock_StatusLED` 与 `CP_Antenna_Tip` 可作为状态/警示跳色。
- 白色、米白区为文字/编号贴花预留位（当前无贴花），可加 `CHG-07 // FIELD CHARGER` 等字样。

## 5. 与机器人「抬手充电」的联动

- 感应头位于**中心高 1.472 m、前伸至设计 z≈0.45 m**，上仰 14°，正对机器人抬起的掌心；机器人充电动作为抬掌施法（`UAL1_Spell_Simple_Idle_Loop`），掌心与感应头在高度与朝向上可对齐。
- 脉冲弧 `CP_Dock_WaveArc_1..3` 是向掌心方向扩散的能量提示；建议充电时做逐道放大淡出的循环。
- 能量流短条把能量路径画在机身上，便于玩家读出「手掌 → 感应头 → 电量屏」。

## 6. Unity 装配接口

- 导入：`Assets/Art/Props/LabCustom/charge_pillar.glb` 由 glTFast 导入；根节点为 `CP_ROOT_LabPillar_DRAFT`，全部分件挂其下。
- 现有实验室占位 `Assets/Prefab/ChargeStation.prefab`（外星独眼，scale 100，带 `ChargeStation` 与 `CapsuleCollider r=1`）与 `Assets/Scenes/SpecimenLab.unity` 中的实例 @ (0.068, −1022.45, 0.734) **不在本交付范围内**；更换其视觉属实现线。
- 接口注意：
  1. **碰撞体**：原 `CapsuleCollider r=1` 明显大于本模型（0.56 × 0.678 × 2.34 m），接入时应改为贴合包围盒的盒体/胶囊，或按需保留玩法范围。
  2. **枢轴**：原点在地面中心；若旧实例的枢轴约定不同，按实现线偏移或重设。
  3. **朝向**：模型正面朝 +X；与旧实例位置/朝向对齐后即可。
  4. **实验室营地无 `RequiresPower`**（断电红/复明绿只在 Metro）；本模型发光件默认常亮，如需充电状态分档，由实现线驱动自发光。
  5. 不要改动 GLB 内的共享材质；如需状态色，按 `CP_Lime` 等件单独覆盖或做材质实例。

## 7. 复现与版本

- 运行 `python build_charge_pillar.py`（GUI 或无头 Blender）会清场重建、保存 `charge_pillar.blend`、导出 `charge_pillar.glb`。脚本依赖 Blender 4.x 的 `export_scene.gltf` 算子。
- 本版为 v12「充能终端 CHG-07」：中段感应臂上移、电量屏下移（对调完成），粗电缆已按创意总监要求移除，无叶片/无圆环/无方块堆叠。
- 历史迭代（铜线圈、∞ 环塔、青铜工业柱、悬空圆环等）均未保留，最终只交付本版。
