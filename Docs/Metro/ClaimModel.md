# 00 号失物柜模型

[Blender 源文件](../../BlenderSource/MetroReverse/ClaimCabinet.blend)由[生成脚本](../../BlenderSource/MetroReverse/ClaimCabinet.py)和里站的 [hardparts.py](../../BlenderSource/MetroReverse/hardparts.py)制作。柜体沿用里站搪瓷材质和[标牌图集](../../Assets/Art/Props/MetroReverse/Plates.png)。机体与断手取自 [noname 原模型](../../Assets/Art/Characters/noname/noname_autorig.fbx)，保留原贴图和 UV。

## 重建

从仓库根目录用 PowerShell 运行 Blender 5.3.1。以下命令会覆盖源文件，并将关柜、开柜、修复三张预览写入 `Library/ClaimCabinet/`。

```powershell
& 'E:/STEAM/steamapps/common/Blender/blender.exe' -b --factory-startup --python-exit-code 1 -P BlenderSource/MetroReverse/ClaimCabinet.py -- --preview
```

需要更新 [Unity 的五个网格](../../Assets/Resources/ClaimCabinet/)时，先退出 Play，再去掉末尾的 `-- --preview` 运行。脚本使用 Unity 2022.3 的 [Latch17.asset](../../Assets/Art/Props/MetroReverse/Latch17.asset) 作为网格格式模板。直接在 Blender 中修改的内容请另存，重建以脚本为准。

## 维护

柜底中心为原点，正面朝局部 −Z，柜门绕左铰链向 +Y 旋转 105°。调整铰链、腕口或托架位置时，同步更新 [ClaimCabinet.cs](../../Assets/Scripts/Metro/ClaimCabinet.cs) 的 `Hinge`、`Socket`、`Cradle`。修复时同一只手从托架移回腕口，[机体着色器](../../Assets/Resources/ClaimCabinet/ClaimChassis.shader)控制抬头和面甲发光。
