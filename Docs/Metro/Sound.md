# 第五至七阶段 · 地铁机关声与广播

[地铁导航](README.md) · [双人签退](Echo.md) · [00 号柜](Claim.md) · [查票员](Conductor.md) · [零点班次](NightTrain.md)

[MetroAfter](../../Assets/Resources/MetroAfter) 收录 11 个单声道 WAV，采样率 22,050 Hz，16 位 PCM。游戏直接读取成品，玩家电脑无需安装中文语音或 Python。

## 声音从哪里来

[after_sfx.py](../../BlenderSource/MetroSurface/after_sfx.py) 用 NumPy 合成七段声音。打孔夹、翻页片和锁舌由金属振动与短促摩擦声组成。双人签退的两次触点声接上倒放的脚步。气动车门有排气、滑轨和止挡，关门时多一道落锁声。行车声把轮对撞击的尾音接回循环起点。

四条普通话台词沿用第二阶段的 Windows 系统语音 **Microsoft Huihui Desktop**。脚本在内存中朗读台词，加入扩音器频响、轻微转速起伏和站内反射。原文在 `announcements()`，未使用外部录音、音乐或麦克风输入。

## 何时播放

下表的资源名省略了 `MetroAfter/` 前缀和 `.wav` 扩展名。只有 `Coast` 循环。

| 资源 | 秒 | 触发方式 |
| --- | ---: | --- |
| Echo | 2.25 | 表站双人签退成功，声音从第一块感应板传来 |
| Cabinet | 1.35 | 里站 00 号失物柜开锁 |
| CabinetVoice | 8.09 | 首次开柜约 1.1 秒后，请失主确认柜内机体 |
| Flip | 0.68 | 查票员翻动显示牌，移动时减弱 |
| Punch | 0.48 | 查票员打孔或发出追逐警示 |
| Request | 4.13 | 进入查票范围后要求出示回程票或失物凭条，重复喊话至少间隔 11 秒 |
| Coast | 12.00 | 登车后行车，驾驶室复核完成约 1.2 秒后停止。已完成时再登车不重播 |
| DoorOpen | 1.70 | 登车、空座检票成功或找到对应行李时开启车门 |
| DoorClose | 1.70 | 从车尾或驾驶室下车时关闭车门 |
| Board | 6.66 | 空座尚未检票时登车，提示检查左侧空座 |
| EndOfLine | 8.05 | 驾驶室复核完成，请司机下车 |

[感应板](../../Assets/Scripts/Metro/MetroEcho.cs)、[柜体](../../Assets/Scripts/Metro/MetroClaim00.Props.cs)和[查票员](../../Assets/Scripts/Metro/MetroConductor.cs)按距离线性衰减。[开柜逻辑](../../Assets/Scripts/Metro/MetroClaim00.cs)在离开里站时取消待播语音。[列车](../../Assets/Scripts/Metro/NightTrain.cs)用两路音源分别播放轮轨声和车内广播、机关声。下车先停两路，再播关门声，提前下车会截断广播。表站末班进站保持原来的无车体演出。

## 重建

退出 Unity Play 后，在仓库根目录用安装了 NumPy 的 Python 3 执行以下命令。完整重建还需要 Windows PowerShell、`System.Speech` 和上述普通话桌面语音。

```powershell
python BlenderSource/MetroSurface/after_sfx.py
```

仅重建七个非语音文件时执行 `python BlenderSource/MetroSurface/after_sfx.py --effects-only`，已有广播保持原样。脚本使用固定随机种子 21707，输出内容变化时才重写 WAV。保留原有 `.meta`，回到 Unity 等待导入。不同系统语音版本的时长可能略有变化。

## 已做的离线检查

已逐一核对 11 个 WAV 与 11 个 `Resources.Load<AudioClip>` 路径。每个 WAV 都有对应的 `AudioImporter` 元数据，11 个 GUID 互不重复，目录 `MetroAfter.meta` 也已生成。源文件合计 2,077,338 字节，最高采样峰值为 −2.4 dBFS。行车循环首尾样本差为满幅的 0.076%，低于片内 95% 分位的相邻样本差 0.772%。

按脚本中的线性音量叠加源文件，以下四组未出现削波。各段从首样本对齐，开柜广播延后 1.1 秒。驾驶室示例取行车声开头 1.2 秒，实际复核时轮轨声可能处于循环中的其他位置。

| 动作 | 离线混音 | 采样峰值 |
| --- | --- | ---: |
| 查票 | Flip × 0.42 + Request × 0.94 | −6.12 dBFS |
| 开柜 | Cabinet × 1.00 + CabinetVoice × 0.90 | −4.33 dBFS |
| 登车 | Coast × 0.23 + DoorOpen × 0.47 + Board × 0.80 | −6.06 dBFS |
| 驾驶室复核 | Coast × 0.23 + EndOfLine × 0.80 | −5.30 dBFS |

上述数值仅覆盖原始 PCM 的指定组合。Unity 导入压缩、空间衰减、环境声和其他并发音源会影响最终听感。实机复验时，在车内停留至少 25 秒听两次循环，检查轮轨声是否盖过台词。再试播报中途下车、开柜后立即离站、暂停与恢复，确认回到表站和实验室后没有残留的里站声音。
