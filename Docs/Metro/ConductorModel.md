# 03 站台 · 查票员模型

查票员是里站的原创机械异常，站高约 2.3 米。翻页站钟停在 02:17，胸牌随冲孔翻转。模型含 23 个独立轴心网格，共 29,817 个三角面。正常游玩直接加载 [ConductorModelRig.asset](../../Assets/Resources/ConductorModelRig.asset)。

## 重新生成

先退出 Unity Play 模式。用 Blender 5.3.1 在仓库根目录运行以下 PowerShell 命令。脚本使用同目录的 [hardparts.py](../../BlenderSource/MetroReverse/hardparts.py) 和 Windows 字体 `consolab.ttf`。导出会覆盖 [Conductor.blend](../../BlenderSource/MetroReverse/Conductor.blend) 与 Unity 模型资产，手工修改请先另存。

```powershell
& 'E:/STEAM/steamapps/common/Blender/blender.exe' -b --factory-startup --disable-autoexec --python-exit-code 1 -P BlenderSource/MetroReverse/conductor.py -- --export --punch
```

仅预览时删去 `--export`。保留 `--punch` 会渲染第 56 帧到 `Library/Conductor/Punch.png`，删去则渲染站姿到 `Library/Conductor/Conductor.png`。Unity 刷新资产后即可使用。

## 运行时动作

[MetroConductor](../../Assets/Scripts/Metro/MetroConductor.cs) 负责移动、验票和音效。[ConductorModel.Build(anchor)](../../Assets/Scripts/Metro/ConductorModel.cs) 以脚底为原点、局部 +Z 朝前构建模型，不添加碰撞体。每帧调用 `Animate(stride, alert, stamp)`。

| 参数 | 含义 |
| --- | --- |
| `stride` | 累计行走米数。停步时保持不变。每步 0.78 米，与脚步声同步。 |
| `alert` | 值守 0、调查 0.28、索票 0.55、追逐 1。达到 0.5 时伸出左夹臂。 |
| `stamp` | 仅触发帧传 `true`。冲孔用时 0.38 秒，冲头下压 14 毫米。约 0.14～0.22 秒可拍到胸牌 `PUNCH`。追逐也会空击，通行结果以行为脚本为准。 |

## 维护

- [生成脚本](../../BlenderSource/MetroReverse/conductor.py) 用毫米建模，导出时镜像 X 并换算成米。调整部件时保持父级在前、排列与 `ConductorModel.Joint` 一致。改腿长须同步调整步态解算。
- [轴心数据](../../Assets/Scripts/Metro/ConductorModelRig.cs) 复用 [Instrument.mat](../../Assets/Art/Props/MetroHardware/Instrument.mat)。顶点色 Alpha 保存材质编号。导出器读取 [SG-05 指针](../../Assets/Art/Props/MetroHardware/SG05_StabilityNeedle.asset) 的 Unity 2022.3 网格布局，升级引擎时先核对序列化版本与颜色通道。
