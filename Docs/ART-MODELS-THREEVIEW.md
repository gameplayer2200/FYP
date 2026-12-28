# 《门阈行动》自制模型三视图与美术设计逻辑整理

> 用途：毕业设计 / 项目报告素材索引与设计论证。
> 口径：仅收录本项目**自制 / 生成后二次加工**的模型（AI 底模清理、Tripo 图生 3D、Blender 程序化建模）；第三方素材库见 [`ART-ASSETS.md`](ART-ASSETS.md)。
> 路径均相对仓库根目录；「三视图」栏区分**严格三视图（正/侧/背或正/左/右）**与**多视角 / 单视角预览**。

---

## 1. 总览：一句话设计逻辑

**「人类已经不存在了，只有一台叫 noname 的 AI 机器人和一套仍在按旧规章运转的自动化系统」**（[`canon.md`](../design/narrative/canon.md) §0）。美术因此走两条互相咬合的线：

1. **实验室 = 全新、干净、可读的工业终端**：冷青光学色、炭钢装甲、米白/霜白、黄黑警示条、CRT 读数；角色与设施都「出厂状态」，无锈无废土，靠块面折角与细线分色建立辨识度。
2. **层域 = 旧系统遗留的异常**：用**冷暖语义**区分功能——暖橙 / 警示黄只给危险与状态灯；冷青 / 电蓝 / 紫罗兰留给异常残像与光学反馈；异常体不靠血肉恐怖，而靠「规则可读的异化形态」（缺臂、线框残影、钟头、车头）。

**生成工作流**：概念三视图 / 参考图 → AI 底模或 Tripo 图生 3D → Blender 脚本化清理、补建关节与材质重绘 → GLB/FBX 导出 → Unity 预制件 + 碰撞/交互/动画接入 → 多视角截图复核。每一步都有可追溯的脚本与视图证据。

### 1.1 模型与视图索引

| 模型 | 严格三视图 / 多视角预览 | 源文件与生成脚本 | 成品与落地 | 状态 |
|---|---|---|---|---|
| **立式休眠舱 HibernationPod** | [正](<../production/art/hibernation-pod/preview/closed_front.png>) · [左](<../production/art/hibernation-pod/preview/closed_left.png>) · [右](<../production/art/hibernation-pod/preview/closed_right.png>) · [等轴](<../production/art/hibernation-pod/preview/closed_iso.png>) · [开舱正](<../production/art/hibernation-pod/preview/open_front.png>) · [开舱等轴](<../production/art/hibernation-pod/preview/open_iso.png>)；Unity 六向核查见 `Screenshots/hibernation_pod_*_check.png`、`pod_chk_*` | [`BlenderSource/HibernationPod.blend`](<../BlenderSource/HibernationPod.blend>) · [`build_hibernation_pod.py`](<../production/art/hibernation-pod/build_hibernation_pod.py>) · `HibernationPodImporter.cs` · `HibernationPodWalkInSetup.cs` | `Assets/Art/Props/LabCustom/hibernation_pod.glb` · `Assets/Prefab/HibernationPod.prefab` · `SpecimenLab` 出生 / 瘫倒重启锚点 | 已接入，可走入、可开合 |
| **noname 机体（玩家）** | [概念三视图 v20 正/侧/背](<../Docs/noname_concept_v20_turnaround.png>) · [生成模型正/侧/背/斜](<../production/art/noname/tripo_preview_front.png>) `tripo_preview_{back,side,hero}.png` · `tripo_dir_{px,nx,py,ny}.png` · Unity [正](<../Screenshots/player_after_front.png>)/[背](<../Screenshots/player_after_back.png>)/[等轴](<../Screenshots/player_after_iso.png>) | [`noname-model-spec.md`](<../design/narrative/noname-model-spec.md>) · `production/art/noname/repaint_noname_*.py` · `blender_export_autorig_fbx.py` | `Assets/Art/Characters/noname/noname_autorig.fbx`（67 骨 / 11613 顶点，Humanoid 自动 Avatar） | 已接入（存在软正典妥协，见 §2.2） |
| **充能终端 CHG-07** | [正视图](<../production/art/charge-station/charge_pillar_front.png>) · [主视图](<../production/art/charge-station/charge_pillar_hero.png>) | [`charge_pillar.blend`](<../production/art/charge-station/charge_pillar.blend>) · [`build_charge_pillar.py`](<../production/art/charge-station/build_charge_pillar.py>) · [`README.md`](<../production/art/charge-station/README.md>) | `Assets/Art/Props/LabCustom/charge_pillar.glb` · `Assets/Prefab/ChargeStation_Pillar.prefab` | 已接入（`SpecimenLab` 根级 `ChargeStation`） |
| **电子幽灵 AFTERIMAGE-07** | [暗场正](<../production/art/afterimage07/v15_dark_front.png>) · [近景](<../production/art/afterimage07/v15_dark_close.png>) · [主视觉](<../production/art/afterimage07/v15_dark_hero.png>) · 门侧 [侧](<../production/art/afterimage07/v15_portal_side.png>)/[广角](<../production/art/afterimage07/v15_portal_wide.png>) · [动画接触表](<../production/art/afterimage07/anim_preview/contact_sheet.png>) | [`afterimage07-spec.md`](<../design/art/afterimage07-spec.md>) · `production/art/afterimage07/build_*.py` · `animate_afterimage07_ghost.py` | `AFTERIMAGE07_GHOST_v16_anim.glb` · `Assets/Prefab/Enemy/AFTERIMAGE07_GHOST.prefab` | 已接入（R1–R5 观测规则） |
| **发条更夫「倒班钟」** | [低模预览](<../production/art/shift-watchman/ShiftWatchman_LowPoly_preview.png>) | [`ShiftWatchman_LowPoly.blend`](<../production/art/shift-watchman/ShiftWatchman_LowPoly.blend>) · `build_shift_watchman.py` · `build_shift_watchman_rig.py` | 工厂·夜班 `ShiftWatchmanEnemy.prefab`（基于 `EnemyGhoul`） | 已接入 |
| **验证翼：自由扭转迷宫 / 斜方体** | [等轴](<../design/art/concept/verification_wing/preview_free_twist.png>) · [组合](<../design/art/concept/verification_wing/preview_free_twist_combo.png>) · [道具](<../design/art/concept/verification_wing/preview_item.png>) · [标准立方](<../design/art/concept/verification_wing/preview_standard_cube.png>) | `BlenderSource/FYP_VerificationWing.blend`、`FYP_FreeTwistMaze.blend`、`FYP_TwistMaze.blend`、`FYP_ObliqueCube_Item.blend` · `design/art/concept/verification_wing/build_*.py` | `Assets/Scenes/VerificationWing.unity` · `Assets/Scripts/World/VerificationWing/*` | 已接入独立验证场景 |

---

## 2. 逐模型设计逻辑

### 2.1 立式休眠舱 HibernationPod —— 「AI 的出生与重启容器」

**叙事定位**：玩家每次开局与瘫倒都从这个舱启动；它把「电量归零 → 强制休眠 → 重启」从纯 UI 变成可看见的物理容器。舱盖 E 键开合，重启时自动复位闭合，与开局一致。

**造型与材质（来自 AI 底模的二次工程化）**：
- 底模取自 `AI实验室营地3D.glb`，保留圆柱形工业舱体、穹顶、法兰底座、侧面黄色斜纹警示贴花、橙色状态灯与冷青磨砂玻璃窗；整体为做旧灰钢，与「出厂全新」的 noname 形成新旧对照。
- 贴图管线：从 GLB 二进制块直接抽 BaseColor / Normal / MetallicSmoothness；有损 JPEG 法线转无损 PNG（去除高光蚊噪），金属度贴图做盒模糊与区间重映射（消除 AI 生成的油污斑块）。
- **安全清理算法**：只按「全顶点落在删除区内」删外部杂物（前方控制板、地面线缆、顶部连线），绝不删跨越舱壳的面；随后对切割边界做小环封口（≤40 边），保证舱壳数学上零破洞；再通过连通域过滤清掉断线碎块，保护左右两侧贴花与装甲细节带。
- 缩放到真实高度 2.30m；用顶点组保护的 Decimate：外侧可见蒙皮/贴花权重 0.12（受保护），舱内与不可见底面权重 1.0（优先塌缩）。
- **自建弧形舱盖**：圆角矩形 + 8 点倒角截面纯四边面带，45° 机加工倒角；玻璃窗封闭弧片、橡胶密封圈、右侧锁扣、上方铭牌、底部踢板、左侧 3 节铰链筒；铰链空物体 `Pod_Canopy_Hinge` 的轴心放在左侧铰链线上，绕本地 Y 轴开合 `openAngle=105°`。

**三视图与诊断证据**：`production/art/hibernation-pod/preview/` 下闭舱正/左/右/等轴 + 开舱正/等轴构成 Blender 侧三视图；`band_*`、`ec_col_*`、`crop_*` 是贴花/法线/缺口定位图；`Screenshots/` 中 `hibernation_pod_*_check.png`、`pod_chk_*`、`pod_diag_*`、`pod_gap_*`、`pod_fix*` 记录了从「gap 缺口/左侧蓝光裂缝」到最终封口的迭代。

**Unity 可玩化改造**（`HibernationPodWalkInSetup.cs`）：删掉封死门洞的 CapsuleCollider → `Pod_Body`/`Pod_Canopy` 改用非凸 MeshCollider；加带软阴影的舱内冷青点光（关闭阴影会让光穿透外壳，外壁出现蓝色「裂缝」）；交互点移到门洞中心 `(0, 0.95, 0.40)`；去掉坡道，把舱体下沉嵌入圆台使门槛与舱内地面跨在圆台面 ±7cm 内；最后一次实测把舱体抬高 0.18m 消除地板穿透导致的浮空，胶囊扫掠全程畅通。

### 2.2 noname 机体 —— 「雪线行者」与实现妥协

**叙事定位**：唯一幸存的 AI 机器人，旧系统仍按人类规章称它「值班员」——**新机体、旧称呼**；第一人称屏幕即它的机器视觉。

**设计逻辑（v8.5 软正典，[`noname-model-spec.md`](<../design/narrative/noname-model-spec.md>)）**：
- 关键词：**全新、干净、温和、灵巧、硬表面折面**，无肩甲、无天线、无背包、无肩带、无尾巴、无任何外挂装备；胸口空白无屏无文字。
- **三大识别特征**：① 左右对称「雪线」分色——深青灰 `#2E3D42` 42% / 霜白 `#D5DAD9` 26%（只落朝上表面）/ 灰青 `#5E7378` 16% / 石墨 `#1C2326` 10% / 暗铜细线 `#B36B3C` 3% / 明亮冷青 `#7FE7F2` 2% / 曜黑 1%；② 两侧护胫开窗露压缩弹簧 + 高踝 + 三圆头软垫前趾 + 后趾制动（仿岩羊/鸵鸟趾行，只借结构不借爪）；③ 干净肩线 + 切角方头盔 + 内凹单枚大圆冷青主镜头 + 侧向小扫描镜头（不并排双眼）。
- **仿生映射**：腿=岩羊/鸵鸟，分色=山体雪线，手=人类攀岩者（五指 + 防滑垫），腰=猫科多轴脊柱，头=潜望镜/猫头鹰。
- **迭代证据**：v1–v8.4 多轮作废（行走的门阈 / 岩羊行者 / U 形圆筒头 / 肩甲 / 斜向橙色分色 / 弹簧足），v8.5 定型；[`Docs/noname_concept_v20_turnaround.png`](<../Docs/noname_concept_v20_turnaround.png>) 是权威正/侧/背三视图，并有专门的「三视图提示词」保证单镜头、无肩甲、对称雪线不跑偏。
- **实现落地与妥协**：2026-12-21 起玩家改用 Tripo 生成的绑定模型（`tripo_source/noname_tripo_rigged.glb`），经 `blender_export_autorig_fbx.py` 导出 `noname_autorig.fbx`（67 骨 / 11613 顶点），Unity 自动 Humanoid Avatar + 既有 UAL1/UAL2 动画；贴图经 `repaint_noname_v2.py` 等脚本按雪线配色重绘（多版预览见 `production/art/noname/Noname_BaseColor_*_preview.jpg`）。**当前模型为双眼 + 白/深灰，与「单主镜头 + 深青灰/霜白」软正典有出入，属已登记的当前实现妥协**（[`canon.md`](<../design/narrative/canon.md>) §1.1）。

### 2.3 充能终端 CHG-07 —— 「抬手充电的因果可读性」

**风格锚**：《绝区零》街头复古潮流 × 《终末地》冷峻工业终端（[`charge-station/README.md`](<../production/art/charge-station/README.md>)）。62 分件 / 7,215 tris，0.560 × 0.678 × 2.337m，纯色 PBR + 自发光、无贴图无额外灯。

**设计逻辑**：米白哑光 `#DBD8CA` + 炭黑 `#0C0E10` + 酸性黄绿 `#CCF233` + 柠檬绿发光 `#9FE033`（强度 3.2）+ 热橙 `#FA5710` 跳色；黄黑警示条与棋盘格提供街头复古感。按高度分 9 个功能带（底座 → 下筒 → 腰箍 → 4 格电量屏 → 感应臂 → 能量流 → 侧旋钮/铭牌 → 颈箍 → 机头/顶灯/天线）。

**与玩法的结构对应**（报告很适合举这个例子）：感应头中心高 1.472m、前伸 z≈0.45m、上仰 14°，正对机器人抬掌施法动作 `UAL1_Spell_Simple_Idle_Loop`；3 道脉冲弧 + 能量流短条把「手掌 → 感应头 → 电量屏」的因果路径直接画在机身上，不需要文字教学。迭代中按创意总监要求把电量屏下移、感应臂上移，移除粗电缆、叶片与圆环堆叠，只留 v12 交付版。

### 2.4 电子幽灵 AFTERIMAGE-07 —— 「观测即威胁」

**叙事定位**：旧值班机（FYP07）反复穿门后留在门边的电子残像；无碰撞、无实体、始终悬浮。规则核心是「相互观测 / 移开视线就瞬移到背后 / 电量道具失效 / 穿门或读档才摆脱」（[`afterimage07-spec.md`](<../design/art/afterimage07-spec.md>) R1–R5）。

**视觉逻辑**：低饱和灰蓝残机 + 胸腹纯黑视界球（无高光反射）+ 左前臂/左小腿「数据擦除」只剩裸芯 + 右肩右臂完全消失，由三股青白/电蓝/紫罗兰编织流光牵住悬空右前臂；不规则撕裂吸积盘（冰白→电青→靛紫）；青/紫双套线框残影（固定偏移）、92 枚故障像素与 29 条扫描条。配色严格**冷青 `#28D2FF` / 电蓝 `#1678FF` / 紫罗兰 `#B24CFF` / 冰白 `#E0FBFF`，禁用暖橙**——项目里暖橙专属于危险 UI，冷暖对比让玩家不会把它误读成可交互物。状态可视化与规则一一对应（被观测→残影错位 + 一瘸一拐悬浮拖步；瞬移→像素炸灭；吸取→HUD 拉丝 + 道具图标置灰；摆脱→自下而上溶解）。

### 2.5 其它自制模型

- **发条更夫「倒班钟」**（`production/art/shift-watchman/`）：工厂夜班的类怪物异常，挂钟头、齿轮锅炉胸腔、背后巨大上弦钥匙、钟针手臂、提灯爪、钟摆与细长机械腿；黄铜/铸铁/象牙表盘/琥珀灯，造型直接把「背后按 E 拧发条定身」「提灯可拾取」两条玩法写进外形。
- **验证翼 / 自由扭转迷宫 / 斜方体**（`design/art/concept/verification_wing/`）：蓝/红/灰三色立方块与可扭转层，用于空间推理关卡的视觉原型；等轴与组合预览展示扭转前后的结构关系。

---

## 3. 报告可直接引用的五条设计原则

1. **叙事先于造型**：每个模型都对应一条设定或机制——休眠舱对应「瘫倒→重启」，充电桩对应「电量=生命值」，电子幽灵对应「观测」，发条更夫对应「拧发条」，让美术成为玩法的说明层。
2. **功能可读性优先于装饰**：充电桩用能量流短条与脉冲弧画出充能路径；noname 用单枚大圆镜头与对称雪线建立「温和、非威胁」的第一印象；休眠舱用磨砂青玻璃与橙色状态灯提示「可进入、通着电」。
3. **统一的色彩语义**：冷青 = 机体光学 / 交互反馈 / 异常残像；酸性黄绿 = 充能与终端功能；暖橙与黄黑斜纹 = 警示与危险；异常体的冷青紫与警示暖橙互斥，避免误读。
4. **从概念到可玩的闭环证据**：三视图 / 多视图 → 生成或建模脚本 → 贴图与拓扑修复 → Unity 碰撞、光照、交互、动画接入 → 六向截图与胶囊扫掠复核，每个模型都有可展示的过程图与最终图。
5. **受控的迭代与留档**：noname v1–v8.5 方向变更表、休眠舱缺口/蓝光裂缝诊断序列、充电桩 v12 取舍记录，均保留旧版与脚本，体现「以可玩性与一致性裁决美术」的流程。

## 4. 引用时需注明的口径

- `noname-model-spec.md` v8.5 与 `canon.md` §1.1 中「单主镜头 + 深青灰/霜白」为**软正典**；当前游戏内玩家模型为 Tripo 生成版（双眼 + 白/深灰），报告中应表述为「现行实现妥协」，不要写成已完全统一。
- 第三方素材（世界包、CC0 道具、UAL 动画等）与许可核验另见 [`ART-ASSETS.md`](ART-ASSETS.md)、[`ASSET-SOURCING.md`](ASSET-SOURCING.md)。
- 本文只覆盖自制/生成模型的三视图与设计逻辑；界面视觉语言（机体装甲 CRT HUD）见 [`AGENTS.md`](<../AGENTS.md>) §4。
