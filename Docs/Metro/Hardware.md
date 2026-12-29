# Metro 道具与检修组件

[本地审片页](../../Screenshots/HardSurface/Review.html) · [返回地铁导航](README.md) · [Unity 运行时特写](../../Screenshots/HardSurface/Metro.mp4) · [XR-17 拆装演示](../../Screenshots/HardSurface/XR17.mp4)

## 场景内的六组装置

| 位置 | 实物结构与动作 | Blender 原件 |
| --- | --- | --- |
| 表世界站钟旁的零点回程票 | 冲孔金属票、触点与滑架。冷青光条沿检票窗往返，票面反光跟随滑架 | [三件异常物](../../BlenderSource/MetroSurface/SurfaceRelics.blend) |
| 调度室电话 | 弧形听筒、螺旋线和倾斜的机械拨盘。拨盘蓄力、回弹、停顿 | [预览](../../Screenshots/HardSurface/SurfaceRelics.png) |
| 泵房电表 | 耐磨提手、表圈、接线柱、逆序刻度与独立指针。指针缓行后快速复位 | [生成脚本](../../BlenderSource/MetroSurface/surface_relics.py) |
| 表世界检修工位 | 光学头、夹爪、探针与履带沿原滑轨接入。四件到位才亮起光圈，拆下后熄暗 | [工位](../../BlenderSource/MetroSurface/ServiceRobotMK2.blend) · [展开](../../Screenshots/HardSurface/Parked.png) · [接合](../../Screenshots/HardSurface/Assembled.png) |
| 失物厅逆雨红伞 | 收束的分片伞面、伞骨、编号扣、悬浮锁环和向上运动的水滴。拾取时一同隐藏 | [红伞和巡检车](../../BlenderSource/MetroReverse/Surveyor17.blend) |
| 里世界巡检车 | 独立光圈和四组轮胎。追逐状态控制镜头亮度与红光，车轮用实际位移驱动。保留原巡检光束、寻路半径和躲藏判定 | [预览](../../Screenshots/HardSurface/ReverseProducts.png) |

[视觉组件](../../Assets/Scripts/Metro/HardwareMotion.cs)读取现有工位及巡检车状态，在 32 米内更新。物件的视觉机构随根物件启停。光效使用一次绘制提交的面片和深度测试，无额外点光源、拾取碰撞体或输入。表面处理使用[仪器着色器](../../Assets/Shaders/MetroInstrument.shader)和现有 Wear 纹理，光斑和水滴用[光学着色器](../../Assets/Shaders/MetroOptics.shader)。22 个实体网格和 6 个光效网格放在 [MetroHardware](../../Assets/Art/Props/MetroHardware)。

## 跨世界备用件 XR-17

[Blender 母版](../../BlenderSource/RepairKit/XR17_Service.blend) · [轴心清单](../../BlenderSource/RepairKit/xr17_parts.json) · [Unity 动画 FBX](../../Assets/Art/Props/FieldRepair/XR17_Service.fbx) · [拆解图](../../Screenshots/HardSurface/XR17_Open.png) · [合拢图](../../Screenshots/HardSurface/XR17_Docked.png)

原 WristService 与场内检修机器人均保留。XR-17 只入库，两个地铁场景均未放置。27 个网格有独立轴心，其中夹爪齿面、行星轮、锁紧螺钉可单独取出。清单用 Blender 坐标与毫米，travel 是相对装配位移。Blender 以每秒 24 帧播放第 1–176 帧，第 88 帧展示拆解。Unity 中原 FBX 自带机械动作，15 种 Standard 材质中有 2 种固定自发光。要使用分组通电，在同一层级的模型上使用独立的 [XR17_Sequence](../../Assets/Art/Props/FieldRepair/XR17_Sequence.anim) 动画。它保留机械动作，通过 10 条材质轨道依次切换暗灯、启动脉冲和常亮。摄影视角仅在 Blender 演示中，未附加修理玩法。

## 重建

正常游玩直接使用已导入的 Unity 资产。重新生成会覆盖同名输出，保留手改内容后再执行。

1. Blender 5.3.1 在项目根目录以独立进程运行 `blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python <脚本>`，依次指定 [异常物](../../BlenderSource/MetroSurface/surface_relics.py)、[工位](../../BlenderSource/MetroSurface/service_mk2.py)、[里世界设备](../../BlenderSource/MetroReverse/surveyor17.py)。铭牌生成使用 Windows 字体，成品文字已转成几何。
2. 如果使用旧工具重建厅、工位或里世界，先完成那些步骤并保存场景。最后仅打开已保存的 Metro，在 Unity 菜单选择 `FYP/地铁/更新异常物与检修设备`。[导入器](../../Assets/Editor/MetroHardwareImporter.cs)读取 Library 下三个 V2 目录并保存两个场景。若只更换硬件可直接执行这一步，无需重新搭建车站。
3. 单独重建腕部时运行 [xr17.py](../../BlenderSource/RepairKit/xr17.py)。Unity 刷新后执行 `FYP/维修组件/XR17 重建材质并验证`。若改了饰面参数，同步 [XR17Materials](../../Assets/Editor/XR17Materials.cs) 中的参数。可另跑 [preview_xr17.py](../../BlenderSource/RepairKit/preview_xr17.py) 输出动画帧到 Library/XRFrames。
4. 可选本机复查使用 [Windows 地铁验收包](Windows.md) 的 `-fypMetroCheck` 参数，附加 `-fypHardware` 在独立存档目录按装置记录 24 fps 特写。[录制器](../../Assets/Scripts/MetroHardwareReel.cs)只供验收使用。它用独立相机取景，玩家正常视角见同目录下的 hardware-*.png、03-robot.png 和 16-inspector.png。

## 验收与兼容

[Windows 独立包测试记录](HardwareCheck.txt)覆盖两张委托、自动组装、拆下再安装光学头、表里四次切换、逆雨红伞唯一性、追逐、躲藏、回收结算、恢复存档及窗口到期。两座车站保存前后的原对象位置、旋转与缩放一致。

合入 Cube 后，地铁回程触发魔方后台预载。为避免回到实验室的玩家被立即移到魔方内部，保留迷宫实体初始化和直接从该场景开局的行为，仅在后台载入时跳过开场传送与提示。FYP_FreeTwistMaze.fbx 开启 Read/Write 供现有脚本读取顶点及生成碰撞网格。验收程序将过门采样点从门前 0.28 米调整为 0.18 米，适应现有场景覆盖值 0.25 米。正式游戏的传送参数未修改。
### 腕部动画采样

在独立预览场景给 XR-17 接入 Unity Animator，通过 AnimationClipPlayable 驱动 XR17_Sequence，采样后关闭预览场景。这里的轴向跨度指零件枢轴沿 X 轴的最大间距，不含几何外沿。

| 帧 | 跨度（米） | 常亮 | 启动 | 暗灯 |
| --- | ---: | ---: | ---: | ---: |
| 1 | 0.628 | 10 | 0 | 0 |
| 88 | 1.418 | 0 | 0 | 10 |
| 156 | 0.657 | 0 | 2 | 8 |
| 160 | 0.633 | 0 | 4 | 6 |
| 164 | 0.628 | 2 | 5 | 3 |
| 168 | 0.628 | 4 | 6 | 0 |
| 176 | 0.628 | 10 | 0 | 0 |
