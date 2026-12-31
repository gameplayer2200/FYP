# 门后领域 · 门模型审核

在 [Review](Review/) 里查看七张 Blender 实机截图，每组八扇。图中编号从左到右，先上排后下排。编号和排布只存在于分组文件中。

使用 Blender 5.3.1 制作。双击分组文件可旋转视角，按空格预览。单独编辑请打开 [Models](Models/) 中对应的 D 开头文件，贴图已打包。分组文件按相对路径引用同目录中的模型，移动时请保留整个目录。

| 编号 | 视口截图 | 分组文件 |
| --- | --- | --- |
| 01–08 | [实验室、地铁与工厂](Review/Gallery_01.png) | [打开第 1 组](Models/Gallery_01.blend) |
| 09–16 | [机械、钟表与画作](Review/Gallery_02.png) | [打开第 2 组](Models/Gallery_02.blend) |
| 17–24 | [纸雕、庭园与剧场](Review/Gallery_03.png) | [打开第 3 组](Models/Gallery_03.blend) |
| 25–32 | [陶瓷、织物与自然材料](Review/Gallery_04.png) | [打开第 4 组](Models/Gallery_04.blend) |
| 33–40 | [旧物与生活空间](Review/Gallery_05.png) | [打开第 5 组](Models/Gallery_05.blend) |
| 41–48 | [星空、信号与错觉](Review/Gallery_06.png) | [打开第 6 组](Models/Gallery_06.blend) |
| 49–56 | [中世纪与幻想建筑](Review/Gallery_07.png) | [打开第 7 组](Models/Gallery_07.blend) |

## 模型与动画

[49 与 54 双开录屏](Review/DoubleDoors.mp4)　·　[打开双开门 Blender 对比文件](Models/DoubleDoors.blend)　·　[Unity 模型目录](../../Assets/Art/Props/DoorCollection/)

门洞参照宽 1.225 米、高 2.106 米。固定门框为 `Frame`，中心定位点为 `Opening`。其余 54 款为单扇 `Leaf`。黑岩城堡 49 和庭院月泉 54 各有独立的 `LeafL`、`LeafR`，分别绕外侧铰链打开 95°。每扇门上的前拉环在自己的横轴上摆动。门顶与框不随门板旋转。

Blender 中按空格预览。30 fps，第 13–37 帧开门，第 85–109 帧关门。双开款全开时，计入背面五金的直线净宽分别约 0.916 米和 0.911 米。

在 Unity 的 Project 窗口展开对应的 GLB。两款双开门均包含以下片段。

| 片段 | 用途 |
| --- | --- |
| `Preview` | 完整开合，包含两只门环的轻摆 |
| `Open` | 两扇同步反向打开，0.8 秒 |
| `Close` | 两扇同时回到中缝，0.8 秒 |
| `Mechanism` | 单独播放两只门环的动作，2.4 秒 |

动画路径以最外层模型对象为起点。项目的 glTFast 导入器对 Mecanim 片段默认启用循环。接入交互时，单次开关应在末帧保持或切换到对应静止状态。现有单轴交互不会自动驱动两扇门。

第 13–16 号的四幅门板原画由内置 image_gen 工具生成，[原画与提示词](Paintings/prompts.md)已留存。其余用建模与程序化材质制作。

本目录独立于 Unity 的 Assets。没有场景替换、交互脚本或碰撞体。模型、材质与动画已导入 Unity。开合与门洞尺寸已做离线几何检查，玩家视角、触发和穿行留待场景接入时验收。

## 文件索引

### 实验室、地铁与工厂

[01 复苏](Models/D01_Revival.blend)　·　[02 归途站台01](Models/D02_Platform01.blend)　·　[03 最后一分钟](Models/D03_Shift1759.blend)　·　[04 水线以下](Models/D04_Waterline.blend)　·　[05 墙伤](Models/D05_StationScar.blend)　·　[06 风机房](Models/D06_Impeller.blend)　·　[07 溺水温室](Models/D07_Conservatory.blend)　·　[08 观测残影](Models/D08_Afterimage.blend)

### 机械、钟表与画作

[09 错相](Models/D09_PhaseCube.blend)　·　[10 回程00](Models/D10_Transfer00.blend)　·　[11 更夫的背面](Models/D11_Watchmaker.blend)　·　[12 昨天的门](Models/D12_Yesterday.blend)　·　[13 醒莲](Models/D13_Lotus.blend)　·　[14 烧穿午夜](Models/D14_Furnace.blend)　·　[15 远行广告](Models/D15_LastTrain.blend)　·　[16 鲸落水塔](Models/D16_PorcelainWhale.blend)

### 纸雕、庭园与剧场

[17 夜间剪影](Models/D17_CutPaper.blend)　·　[18 折纸候鸟](Models/D18_Origami.blend)　·　[19 月洞](Models/D19_MoonGate.blend)　·　[20 旧剧场](Models/D20_Theatre.blend)　·　[21 玄武岩潮汐](Models/D21_Basalt.blend)　·　[22 无声管风琴](Models/D22_PipeOrgan.blend)　·　[23 行李山](Models/D23_Luggage.blend)　·　[24 不归楼梯](Models/D24_ImpossibleStairs.blend)

### 陶瓷、织物与自然材料

[25 窑裂](Models/D25_Kintsugi.blend)　·　[26 编织的归路](Models/D26_Loom.blend)　·　[27 盐晶花园](Models/D27_Geode.blend)　·　[28 生命年轮](Models/D28_Heartwood.blend)　·　[29 黄昏寄件处](Models/D29_Postbox.blend)　·　[30 相位切片](Models/D30_Lamina.blend)　·　[31 琥珀标本](Models/D31_Amber.blend)　·　[32 沉木船坞](Models/D32_Drydock.blend)

### 旧物与生活空间

[33 雪线](Models/D33_Snowline.blend)　·　[34 黑胶回放](Models/D34_Jukebox.blend)　·　[35 白噪公寓](Models/D35_Static.blend)　·　[36 糖纸像素](Models/D36_PixelTide.blend)　·　[37 海底来信](Models/D37_Coral.blend)　·　[38 无人售卖](Models/D38_Vending.blend)　·　[39 磁带记忆](Models/D39_TapeLoop.blend)　·　[40 最后一架书](Models/D40_BookCase.blend)

### 星空、信号与错觉

[41 夜航星图](Models/D41_Astrolabe.blend)　·　[42 失重登月舱](Models/D42_LunarModule.blend)　·　[43 接线员](Models/D43_Switchboard.blend)　·　[44 街机终盘](Models/D44_Arcade.blend)　·　[45 倒影之城](Models/D45_Reflection.blend)　·　[46 无人诊室](Models/D46_Clinic.blend)　·　[47 皮影灯市](Models/D47_Lanterns.blend)　·　[48 门后还有门](Models/D48_Recursion.blend)

### 中世纪与幻想建筑

[49 黑岩城堡](Models/D49_Keep.blend)　·　[50 修道院药园](Models/D50_Cloister.blend)　·　[51 炉边铁匠铺](Models/D51_Smithy.blend)　·　[52 醉鹿酒馆](Models/D52_Tavern.blend)　·　[53 北岛山堡](Models/D53_MountainHall.blend)　·　[54 庭院月泉](Models/D54_Courtyard.blend)　·　[55 龙眠宝库](Models/D55_DragonVault.blend)　·　[56 星夜抄本](Models/D56_Manuscript.blend)
