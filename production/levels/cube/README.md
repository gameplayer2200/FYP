# CUBE-03 · 斜转核验魔方（独立关卡）

> **最新修订（缩小观看尺寸 + 圆点平滑回退 + 真实连续环滑）**
> - 巨魔方 `RootScale=3.0`、`RootElevation=7.820`，外包围约44.94m；独立圆盘 `ConsoleScale=2.1`、物理半径1.974m、盘顶y=3.819；二者中心同为 `(0,7.820,0)`。透明舱半宽3.6m、高3.8m，6块带碰撞透明板；玩家 `(0,3.693,2.85)`，grounded=True。
> - 主相机始终第一人称；接入只绑定 `PlayerRef.Camera` 做盘面射线，不写位置/朝向。
> - 拖拽时整条环12枚实体圆片绕真实圆心连续刚性滑动。复测20°：12/12实际移动；旧尺寸每枚移动0.344m；缩后0.2778m。松手按30°槽位：未满一个槽位进入0.32s SmoothStep回退，从松手实际角度出发；采样0.2778→0.2302→0.1335→0.000000m，twistCount不变。完整转过槽位才轮换环上颜色并更新状态。
> - 错误的标准层联动已停用；圆盘滑动目前是独立的环序同色轮换，不代表真实巨魔方几何联动已正确。


> **最新修订（放大巨魔方 + 居中圆盘 + 透明活动舱）**
> - `CubeLevelBuilder.RootScale=3.6`，`RootElevation=9.384`。实机 CubeShell 外包围 `(53.928 m)^3`、中心 `(0,9.384,0)` = 根位置；原始2.6时代为38.948m、中心6.777。
> - 圆盘是独立预制件实例，保持 `ConsoleScale=2.6`：位置 `(0,9.384,0)` 与巨魔方真实几何中心重合，盘面半径2.444m、顶面 y=4.430、底 y=4.274；不再随巨魔方一起放大。
> - 新增 `CUBE-03_透明活动舱`：`Assets/Material/LabCustom/WorldCubeGlass.mat`（Standard Fade，淡青 RGBA .46/.86/1/.10）。六块带 BoxCollider 的透明板：底板 y=4.194（盘底下方8cm）、顶盖 y=8.824、四壁中心距4.4m、高4.6m、厚0.06m。实机 panels=6、colliders=6。
> - 玩家落点 `(0,4.274,3.45)`，`CharacterController.isGrounded=True`；舱内可放门/站立/活动的底板净半径约4.4m，站在盘前留有约1m环向活动余量。接入相机 `(0,7.605,3.175)` 位于透明舱内，45°看盘并透过板壁看放大巨魔方。
> - 证据图 `Screenshots/cube_enlarged_glass.png`。构建器随场景重建生成透明材质与六板，不依赖运行时临时对象。


> **最新修订（2026-12-27 · 倾斜观察视角与真实环线对位）**
>
> - 相机不再垂直俯视：接入后固定为玩家侧前上方 **45°** 倾斜取景，实测位置 `(0,4.998,3.175)`、前向 `(0,-0.707,-0.707)`，拉远到能完整看到圆盘与周围巨魔方内壁；退出仍恢复原第一人称。
> - 圆片落位修正为实体圆盘实例真实缩放 `2.6` 与 FBX 的 X 镜像方向：`worldX = 盘心X − NodeX×2.6`、`worldZ = 盘心Z + NodeY×2.6`。此前误用盘半径 `2.444` 且 X 未镜像，所以虽然自测为0，实际没有压在环线上。
> - 独立量测：直接对照 `Console_ConcentricRings` 网格的 2880 个世界坐标顶点，54 枚圆片到最近实体环线网格顶点的距离 mean=`0.01469 m`、max=`0.02483 m`、超过 `0.025 m` 的数量=`0`；该距离包含线半宽与顶点离散间距。截图见 `Screenshots/cube_tilted_play.png`。
> - 鼠标拖拽改为倾斜透视下的真实盘面求交：相机射线先与圆盘平面相交，在盘面平面内选择经过环、投回理想圆周、按最近节点吸附，再把预览投回画面；不再把倾斜椭圆当正圆。
> - **真实转层已接通（2026-12-27 最终修订）**：不再交换两枚圆点颜色。拖住任一圆环上的色点沿环超过约8°，松手触发对应真实轴/层的 `Twist(90°)`。圆族0/1/2分别对应 `RubiksCubeState` 的 X/Y/Z 轴，半径档对应层 −1/0/+1；54枚贴纸位置与54交点为唯一映射，且每环在这9个真实转层下闭合。实机注入一次环0拖动：`twistCount=1`，对应层 `Cube_100/101/102/110/112/120/121/122` 共8个可动小方块局部旋转均为90°，`nodeVsStateMismatch=0`，`state.IsSolved=False`。整层转层动画及后续内墙/掌心同步沿原 `Twist` 协程。接入首帧增加武装延迟，避免 E 在同一帧被退出分支反关。证据图 `Screenshots/cube_ring_twist_real.png`。


> **最新修订（接入俯视 + 圆盘独立预制件，覆盖下方记录）**
>
> - **圆盘独立**：`Assets/Prefab/CubeConsole.prefab` 为独立预制件资产；场景根对象 `CUBE-03_中心圆盘` 是它的实例，`parent=ROOT`、世界坐标 `(0,6.777,0)`、盘顶 `y=1.823`。巨魔方场景实例下已无 `CenterConsole`；`FreeTwistMazeController.consoleRoot` 是场景显式引用。构建器 `CubeLevelBuilder.BuildAndSave()` 负责复制拆出、保存预制件并实例化，不修改源 FBX。
> - **接入切俯视**：按 E 接入后 `AcquireDragCursor → BeginOverheadView`；实测 `PlayerMovement.enabled=True` 时相机仍被 `LateUpdate` 稳定在 `(0,6.480,0)`、`forward=(0,-1,0)`、`FOV=60`，完整俯视圆盘。鼠标接管（`UiCursorGate=True / Cursor=None`）。退出或失去接入恢复第一人称本地姿态；实测恢复位置 `(-0.009,3.536,3.738)`、朝向 `(0,-0.547,-0.837)`，下一帧仍稳定。
> - **俯视直接鼠标玩**：拖拽直接命中俯视画面中的实体彩色圆片，不再依赖右上 HUD。鼠标决定角度并自动投影回所选经过环，偏离时仍贴圆周；松手吸附该环最近交点并换色。任务终端仍是可选镜像，只在任务提示板开机时显示。
> - **实体圆片归位**：运行时 `LayoutNetTilesOnIntersections` 把54枚实体圆片搬到对应严格交点；实测归一化偏差 mean=`0.000000`、max=`0.000000`、超过0.002的数量=`0`。
> - **当前证据图**：`Screenshots/cube_overhead_play.png`（真实接入态正上方游玩画面，未开任务板故无终端 HUD，只有居中圆盘与规则色点）。旧的第一人称拖拽、未对齐圆片与旧HUD截图已删除。

> **前一轮实机记录（历史，以下规则中 HUD/奖励仍有效，视角以本修订为准）**
>
> - **直接操纵玩法**：停用键盘选轴/扭层。HUD 展开图使用由三圆心×三半径解析出的严格 **54 个交点**；按住色点拖动时自动投影到经过该点的两条圆环之一，松手吸附该环最近交点并交换颜色。6 次环内交换打乱；六面各自九格同色仍由 `RubiksCubeState.IsSolved` 判定。
> - **任务终端可见性**：右上谜题终端只在 `PlayerGear.OrderTerminalOn == true` 时绘制，且从现有任务板下方开始排版；没开任务提示板就不出现任何谜题终端 HUD。进入操作模式提示条说明鼠标拖拽。
> - **实体圆盘归位**：`Console.localPosition=(0,0,0)`，运行时 `CenterConsole` 世界坐标 `(0,6.777,0)` 与巨魔方中心重合；圆盘顶面 `y=1.823`。玩家脚底由隐形承载面抬到 `y=1.823`（`grounded=True`），不再为了迁就相机移动中心台。
> - **掌心魔方奖励**：打乱阶段 0 个可见渲染器，不在台边出现。六面还原后由 `RaisePalmCube` 用约 3.2 秒从圆盘中心下方缓慢升起：实测 `(0,1.826,0) → (0,1.910,0) → (0,2.073,0)`，始终 `x=z=0`，结束后在盘心上方悬停。按 E 拾起后跟随掌心约 `0.75 m`，再按 E 放回 `(0,2.073,0)`，可重复拾取。未显式接归途门时不锁定、不自动结算，`IsLevelComplete=False`。
> - **证据图**：`Screenshots/cube_drag_hud.png`（任务板关闭，无终端 HUD，只见居中实体盘）、`cube_taskboard_on.png`（开启后拖拽终端）、`cube_reward_rising.png`（升起实况）、`cube_palm_held.png`（拾起跟随掌心，无强制完成遮罩）。此前键盘转层/坍缩结算版截图已删除。
> - **新代码**：`FreeTwistNodePuzzle.cs`（54节点/拖拽吸附/换色）、`FreeTwistReward.cs`（升起/奖励）、`FreeTwistMazeHud.cs`（仅任务板开机时显示）。

场景：`Assets/Scenes/cube.unity`。直接打开并 Play 即可，不经过主菜单，也不修改 Build Settings。

## 流程

1. 玩家站在巨魔方内腔底面 `InnerTile_Bottom_01` 上，面向中心台与二维圆盘。
2. 圆盘上的 54 个色点、六面内墙、玩家脚踩的层、台面上的掌心小魔方共用同一份三阶状态。
3. 对准掌心魔方按 `E` 接入展开盘；操作期间移动被锁定，视角仍可观察。
4. 还原六面（每面九格同色）→ 巨魔方坍缩为约 6 cm 掌心道具 → 对准台面按 `E` 拾起即完成核验结算。

传送门不包含在场景中，之后由关卡作者自行摆放；当前通关不依赖门。`FreeTwistMazeController.exitPortal` 为可选扩展点，留空即拾起结算。

## 操作

- `E`：对准掌心魔方接入 / 退出展开盘。
- `1 / 2 / 3`：选择旋转轴（横：上下层 / 竖：左右层 / 纵：前后层）。
- `A / D`：循环切换当前轴的三层，HUD 显示当前轴与层号。
- `空格`：所选层正向拧 90°；按住 `左 Shift + 空格` 反向拧 90°。
- 初始打乱 6 步，相邻两步不会落在同一层互相抵消；每次开局由毫秒种子生成。

## 场景构建

`CubeLevelBuilder.BuildAndSave()`（`Assets/Editor/CubeLevelBuilder.cs`）是确定性构建入口，不注册菜单。

- 巨魔方根 `scale=2.6`、`rotation=(-90,0,0)`、`position.y=6.777`，使真实内腔底砖上表面落在世界 `y≈0`。
- 场景实例 `CenterConsole.localPosition.z` **绝对写入 `−0.394`**，运行时圆盘台面 `y=0.799 m`；不要用 `+=`（会被 FBX 嵌套实例偏移抵消并把台面抬到 2.44 m）。不改 FBX 源资产。
- 圆盘排线：`Console_ConcentricRings` 与 HUD 纹理同为 Y 向上坐标，三个圆心 `(-0.2337,-0.1349) / (-0.0003,0.2707) / (0.2348,-0.1360)`、三档半径 `0.3809 / 0.4901 / 0.5993`，共 9 个交联圆。HUD 曾误把圆心预翻成屏幕 Y 向下导致整组上下颠倒，已修正为与 Blender/FBX 同向。
- 移除场景实例内嵌的旧 `Portal_Frame` 与 `Door_Return_Glow`，场景不含任何传送门对象。
- 普通 Play 恢复正式加载；只有点击主工具栏右侧官方「单世界测试」按钮（`Assets/Editor/WorldTestToolbar.cs`）时，本次 Play 才只加载当前世界并跳过开局部署。按钮通过一次性 SessionState 请求通知 `WorldTestMode`，停止 Play 即清除；`SelfContainedLevel` 旧旁路已从本场景移除。用法、边界与验收见 `Docs/WORLD-TEST-MODE.md`。

## 任务终端 HUD（`FreeTwistMazeHud.cs`）

- 遵循 `Assets/Scripts/Content/OrderBoard.cs` 的任务板语言：右上角 `CrtTheme.Panel` 装甲终端、标题 `任务终端 CUBE`、`W=440 / padX=12 / header=30 / footer=24`、14/13/12/11 号 `CrtTheme.Style` 字体层级、`>` 下一步、底部 `[E]` 提示 + `CrtTheme.Cursor`、细分隔线和展开详情。
- 状态：盘面操作（目标进度、步数、当前轴/层与键位详情、二维展开图附件）；坍缩待拾取（产物回收）；拾起后（核验完成 PASS）。全部共用同一任务板面板，无自绘大卡片、无全屏大标题弹窗。
- 展开图是终端内附件，无独立卡片；54 点取自参考态帧，颜色随 `RubiksCubeState` 实时刷新。旧 `DrawCompletion` 全屏遮罩已移除。

## 验收记录（Unity 2022.3.62f3c1，真实 Play）

- 开场：4 个根对象，传送门相关对象 0；玩家 `(0,0,4.03)` 接地，`exitPortal=null`；六步打乱后 `IsSolved=False`、已齐面 `0/6`。
- 拧动：默认横轴第 1/3 层（底砖所在层）正向 90°，玩家随地板 `(0,0,4.03)→(-4.03,0,0)`、朝向 90°、`grounded=True`、速度 0；台面圆盘逐格核对 `netMismatch=0`，内墙换色 `innerMismatch=0`。
- 坍缩：六面归一时 `collapsed=True`，巨魔方缩到 `0.0015` 且全部渲染器关闭，玩家仍接地、速度 0，HUD 仅提示拾起。
- 结算：拾起后 `holding=True`、`complete=True`，掌心魔方位于相机前约 0.75 m，结算面板显示“核验完成 / 核验结果 PASS”。
- 台高复验（修复后脚本重载）：运行时 `CenterConsole.localPosition=(0,-0.394)`，`Console_DiscPlate.bounds y=0.643..0.799`，掌心道具 `y=0.810`，相机 `y=1.714` 俯视可见完整台面，玩家 `grounded=True`。
- 任务终端复验：接管时显示“任务终端 CUBE / 下一步 将六面各自拧成九格同色 / 当前 横（上下层）· 第 1 / 3 层”；拧动一步后 `twistCount=1`、`netMismatch=0`；坍缩后切换“产物回收 / E 拾起掌心魔方”；拾起后 `complete=True`、`dist=0.754 m`，面板显示“核验完成 / PASS”。
- 实机截图：`Screenshots/cube_final_start.png`（开场实体圆盘）、`cube_hud_taskboard.png`（任务终端 HUD）、`cube_hud_taskboard_twist.png`（拧一步后）、`cube_collapsed.png`（坍缩待拾取）、`cube_complete.png`（完成态）。
