# Metro 表世界 Windows 验收

此处保留表世界审核基线。[双世界版本](Reverse.md)已把下述流程扩展到 03 站台。

[表世界索引](README.md) · [编辑器验收](ProgressTests.md) · [本次进程记录](WindowsCheck.txt) · [玩家端检查](../../Assets/Scripts/MetroPlayerCheck.cs) · [构建入口](../../Assets/Editor/MetroPlayerBuild.cs)

## 本轮结果

在 Windows 独立验收包中通过 TH-001 和 TH-002。实测从主菜单进入实验室，四次穿门，收容共四件异常物，点数 120。返回菜单再继续后，万用表、位置、朝向、图鉴及两次结算均符合预期。仪器、三根电线及北口磁带都能选中。站厅 A 梯使用角色控制器逐帧前进，由 y=99.11 上升到 y=108.90。副闸开启后卷帘上升。机器人自动组装完成后成功拆下、复装光学头。两次开箱结算后重复领取都被拒绝。最后一次验收用时 72.87 秒，记录到 0 个运行错误。

| 画面 | Windows 验收包的玩家相机原图 |
| --- | --- |
| 实验室门洞与站内 | [门洞取景](../../Screenshots/MetroWindows/01-portal.png) · [二楼俯瞰](../../Screenshots/MetroWindows/02-gallery.png) · [组装完成的机器人](../../Screenshots/MetroWindows/03-robot.png) |
| 收集与返程 | [复明](../../Screenshots/MetroWindows/04-power.png) · [北口磁带](../../Screenshots/MetroWindows/05-tape.png) · [返回站厅](../../Screenshots/MetroWindows/06-return.png) |
| 保存进度 | [收容箱暂存](../../Screenshots/MetroWindows/07-deposit.png) · [继续游戏后](../../Screenshots/MetroWindows/09-resumed.png) |

## 包体与运行范围

- 自动测试为本机 `Builds/MetroCheck-20261228-175326`，启用独立的存档和设置目录。每次启动分配新目录。本次只测试了同一进程中的场景重装与继续游戏。原有正式档位 1 的文件大小与修改时间未变。
- 可玩版本为本机 `Builds/MetroSurface-20261228-175539/TheBeyond.exe`，构建报告 1,269,184,752 字节，0 个错误，12 个未使用变量或字段警告。使用游戏原有的三个存档位。二进制静态检查确认打包了换乘厅和机器人，排除了验收驱动和测试目录字段。未在用户真实档位上重复通关。这两个构建目录由 Git 忽略。
- 独立验收包测试时，其他预加载场景有箱型碰撞体负缩放和导航网格初始化警告，工厂随后报告已完成运行时烘焙。首轮构建报告还提示第三方资源 DynamicSpawnSettings 缺失脚本。现有站厅验证没有因此中断，未改动第三方包。未验收其他世界的全部碰撞和寻路。

## 首轮发现与修复

首个 Windows 独立进程完成两单并读档，记录到 297 条运行错误，按失败处理。后续两个检查点直接验证画面相关的对象也在工作。

- [站台粉笔箭头](../../Assets/Scripts/World/ChalkTrail.cs) 在独立包里找不到 Unlit/Transparent。两次进入场景时创建材质失败。改用已包含的 Sprites/Default，整条路线共享一份透明材质和纹理，随物体销毁清理。实测六个箭头都绑定同一份有效材质。
- [收容台](../../Assets/Scripts/Content/SpecimenDeposit.cs) 手动采样非 Legacy 骨骼片段时缺少 Animator，触发 295 条错误。仅对需要的片段补上无控制器的 Animator，仍由原协程采样。检查封箱时箱盖的最大相对转角和开盖后的回位误差。
- 第二次运行的流程检查通过。自动装配从 0/4 到 4/4，拆下再装回光学头，三根线按站位均可选中，箱盖两次分别转动 122.8°，回位误差均为 0.0°。两张委托完成后共 120 点。回主菜单继续时保留万用表和四条图鉴，位置误差在输出精度内为零，控制台运行错误 0。

批处理以及隐藏窗口的常规屏幕抓取都只得到黑帧。这两次的窗口帧率、空白图均已从交付数据中排除。后续验收在同一台机器以 D3D11 手动渲染实时玩家相机到 1920 × 1080 缓冲区。保留运行中的场景、机位、光照和后处理，屏幕空间 HUD、主菜单、准心与交互文字不在相机画面里。检查脚本对纯色帧判失败。含 HUD 的截图见[编辑器测试](ProgressTests.md)。

## 性能样本

RTX 4060 Laptop GPU，四场景共存，Ultra，换乘厅复明，机位 (−27.06, 100.82, 129.55)，朝向 106°。预热 40 帧，记录 360 个包含相机离屏绘制的游戏循环。平均 1.693 ms，中位数 1.684 ms，P95 2.135 ms，最长 2.715 ms。Unity 分配器在采样结束时已分配 382.06 MiB、预留 557.71 MiB。该数值不包含显存及整个进程的所有内存。离屏采样没有显示器呈现、完整 HUD、过门和初次部署的成本，无法换算为实际游玩帧率。编辑器固定视角采样另见[进度回归](ProgressTests.md)。

## 如何复测

1. 使用 Unity 2022.3.62f3c1，选择 Windows x86_64，退出 Play 并保存当前场景。执行菜单「FYP → 测试 → 构建 Windows 地铁双世界验收包」。构建前会核对主菜单、实验室、地铁及其他启用场景的文件。
2. 进入新生成的 `Builds/MetroCheck-时间戳`。核对 `scenes.txt` 和 `build.txt`。成功后在该目录运行下列命令。传入 `-fypMetroCheck` 时验收程序才会自动开始，结束后自行退出。
3. 在该目录的 `Checks/本次运行标识` 中查看 `checks.txt`、实机截图和单独的存档。如有异常，查看 `faults.txt` 及玩家日志。每次启动都分配新目录，只在同一进程内检验读档。

```powershell
$log = Join-Path (Get-Location) 'check-player.log'
$player = Start-Process -FilePath '.\MetroCheck.exe' -ArgumentList @(
    '-fypMetroCheck', '-force-d3d11',
    '-screen-fullscreen', '0', '-screen-width', '1920', '-screen-height', '1080',
    '-logFile', ('"' + $log + '"')
) -WindowStyle Hidden -Wait -PassThru
$player.ExitCode
```

验收包一次性传入 `BuildPlayerOptions.extraScriptingDefines` 的 `FYP_METRO_CHECK`，未写入项目的全局脚本宏。常规 Windows 构建使用正常的存档和设置目录，排除验收驱动。验收目录不随 Git 提交。

## 构建修正

- 已删除的旧实验室场景 `Laboratory.unity` 在构建列表末尾保留为停用条目，删除记录见 `4a4ad52`。现有起始世界为 `SpecimenLab`。校正 OfficePack 的 GUID。启用顺序为 MainMenu、SpecimenLab、Metro、Factory、Flooded_Grounds、OfficePack。
- 门洞投影、准心高亮、扫描高亮、扫描矩阵和扫描波使用运行时名称查找。五个着色器加入 [GraphicsSettings](../../ProjectSettings/GraphicsSettings.asset) 的 Always Included Shaders。换乘厅着色器沿用材质引用。
- [万用表选线](../../Assets/Scripts/World/PowerWire.cs)按现有按键逻辑选最近的范围内电线。测试与按 F 共用这段判断。验收先检查三处站位是否都能选到目标线，再依次试接，接错会触发原有电弧与扣电。

## 覆盖与边界

构建保留主菜单为入口。测试驱动调用菜单使用的新游戏和继续函数，跨越真实门的触发面，按交互系统实际选中的目标执行拾取。A 梯用角色控制器分帧移动。远距离移动及站位使用脚本定位，开门用门组件接口，交互、接单和交差调用游戏已有方法。未模拟连续键鼠操作，只覆盖前两张委托。
