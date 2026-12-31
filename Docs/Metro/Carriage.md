# 零点班次的车体与车内陈设

[实机画面](../../Screenshots/MetroFinal/Review.html) · [登车路线和解谜](NightTrain.md) · [03 站台](Reverse.md) · [第二阶段乘客与长椅](Incidents.md)

读过换线记录后，玩家在里站东轨能看见一列停靠的车。隔着有逆雨的侧窗，能看到车内座位和乘客。驾驶室正前方留着一盏红灯，玩家靠近驾驶台或向两边移动时，挡风玻璃里的隧道纵深会跟随视角变化。表站末班进站仍然只闻其声。

## 车厢与机关

以车尾为原点，地板为 `y=0`，沿 `+Z` 走向驾驶室。下表都是列车本地坐标，单位为米。

| 区间 | 玩家看到的布置 | 修改时需要留出的位置 |
| --- | --- | --- |
| 01 座席，z=0 至 12 | 青白顶灯、三角吊环、搪瓷站牌和四组编号长椅。左侧乘客压低帽檐，右侧乘客中有一位可以换座 | 车尾 z=0 的中间面板放下车钮。左排检票夹在 x=−1.02，z=3.10、4.40、8.25。右排 z=3.75 的座位留给换座乘客 |
| 02 失物，z=12 至 24 | 暖色货架灯照亮朝过道的箱号。右侧货架拉上交叉绑带，左侧腰高一层留给三只可开的失物箱 | 左排中层台面高 0.72，失物箱中心在 x=−1.22，z=15、18、21。上方留空供行车记录弹出 |
| 03 驾驶室，z=24 至 36 | 蓝紫色顶灯、铆接机柜、指针表和沿顶管线通向驾驶台。两侧提示灯围住中央复核键 | 台面高 0.98。x 在 −0.85 到 0.85 之间、z=35.0 至 35.5 的台面上方留给复核键、时刻显示和司机栏 |

列车根节点在里站本地 `(6.66, 0, 22.5)`，缩放 `(0.85, 1, 0.97)`。导入或调试时应通过 `NightTrain.Active.Cars.TransformPoint` 换算世界坐标。东轨的挡车板在里站 z=22 和 58，东柱内侧在 x=8.157。按当前外轮廓，整车覆盖里站 x≈5.170 至 8.145、z≈22.370 至 57.554。横向再放大前要核对东柱净空。

两道门洞在本地 z=12、24，开口宽 1.50、高 2.35。横向缩放后的净宽为 1.275。两侧门板完全打开后，内缘离中心线约 0.679 米，门框内缘约 0.638 米。整车共用一个连续的地板碰撞体。站台原有轨旁护栏仍在，玩家通过读卡器登车。

## 模型和材质来源

- [车体和网格生成](../../Assets/Scripts/Metro/NightTrainArt.cs)在里站装载时执行一次。车厢由运行时代码建模，使用[外壳和门框](../../Assets/Scripts/Metro/NightTrainArt.Shell.cs)及[车内陈设](../../Assets/Scripts/Metro/NightTrainArt.Interior.cs)。[可动门板与机关](../../Assets/Scripts/Metro/NightTrain.Fixtures.cs)由玩法单独持有。调整一处时需按上表核对另一处。
- 四组座椅、四个乘客和独立头部复用 [Phase2.blend](../../BlenderSource/MetroSurface/Phase2.blend) 的 `PassengerBench`、`Passenger`、`PassengerHead` 网格和 [器械着色器](../../Assets/Shaders/MetroInstrument.shader)。长椅按 0.65 米座距缩放，第二排覆盖为 05 至 08 号。只取表站已装载的网格和材质，不复制表站椅下凭条或交互物。若里站先加载，车体会等表站装载后补齐乘客和长椅。检查时应从实验室进入双站。
- `Passengers/Sleeper` 用作换座轴心，座位由 `NightTrain` 控制。终点广播后统一隐藏 `Passengers`，保留座椅。新一局重建。手工修改乘客层级时要同步核对[列车逻辑](../../Assets/Scripts/Metro/NightTrain.cs)。
- [车厢着色器](../../Assets/Resources/VFX/NightTrainArt.shader)使用项目的 Built-in 渲染管线，借用里站 [搪瓷牌图集](../../Assets/Art/Props/MetroReverse/Plates.png) 和 [磨损纹理](../../Assets/Art/Props/MetroReverse/Wear.png)。颜色的 alpha 字节编码表面工艺。0 为车漆，1 为光源，2 为金属，3 为橡胶，4 为地板，5 为侧窗，6 为前窗，10 以上为图集编号加 10。
- 顶灯照度、金属反光和地板反射按车厢本地位置计算。侧窗为透明表面，前窗单独计算带视差的隧道，无额外相机、轨道、实时灯或阴影。站台在世界 x≈−25000，顶点先减去相机位置再处理细小结构，降低细线抖动。手电照明沿用里站的 `_R03Lamp`。
- 车身和玻璃按车厢分批。每批上传后释放网格的 CPU 副本，随里站销毁运行时网格和两份材质。原乘客网格、站台纹理和原材质保持共享。

## 重导入后的排查与素材溯源

车壳、挂环、行李、机柜和驾驶台由本项目脚本生成。建车时不读取第三方列车包、外部模型或在线贴图。表站与里站都已在构建列表中启用。以下引用已按两个世界的序列化数据、材质与对应 `.meta` 核对。七张列车实机图中未见材质丢失、白牌或整排空椅，尚未在独立发行包中复验。

| 现象 | 优先核对 |
| --- | --- |
| 有检票夹，长椅或乘客缺失 | 确认表站已装载。[MetroIncidents](../../Assets/Scripts/Metro/MetroIncidents.cs) 的 `bench` 指向带 `MeshFilter` 的长椅，`passenger`、`head` 是独立网格，`neck` 是头部轴心。三份网格位于 [MetroHardware](../../Assets/Art/Props/MetroHardware)，文件名均以 `Incident_Passenger` 开头。它们由 [phase2.py](../../BlenderSource/MetroSurface/phase2.py) 生成，再由 [MetroIncidentsImporter](../../Assets/Editor/MetroIncidentsImporter.cs) 接回表站。仅打开里站不会自带这批网格 |
| 乘客、门板或按键失去颜色 | 表站的 `MetroIncidents.metal` 和里站的 `MetroReverse.trolley` 所在对象的渲染器共用 [Instrument.mat](../../Assets/Art/Props/MetroHardware/Instrument.mat)。重建里站后按[硬表面道具说明](Hardware.md)恢复巡检车材质。改顶点色时保留 alpha 字节 |
| 牌子发白或车漆缺少磨损 | `MetroReverse.latch` 可能指向 09、17、20 号柜中任一扇。09 和 20 由 [MetroLockerDoors](../../Assets/Scripts/Metro/MetroLockerDoors.cs) 从 17 号柜复制。确认三者共用 [NightShift.mat](../../Assets/Art/Props/MetroReverse/NightShift.mat)，其 `_MainTex` 和 `_Wear` 分别指向 `Plates.png` 和 `Wear.png`。两图由 [plates.py](../../BlenderSource/MetroReverse/plates.py) 绘制。搪瓷牌按 8 × 8 排列，磨损图使用线性采样 |
| 整车着色异常 | `Resources.Load<Shader>("VFX/NightTrainArt")` 依赖车厢着色器的资源路径。保留 `Assets/Resources/VFX/NightTrainArt.shader` 及其元数据。车身和车窗各使用一份运行时材质，透明混合只用于侧窗 |

**字样与广播。** 旧版搪瓷牌生成脚本在 Windows 上使用 `msyhbd.ttc`、`arialbd.ttf` 和 `consolab.ttf` 绘制完整牌面。长椅号码和乘客徽号使用 `consolab.ttf`，在 Blender 导出时已并入模型三角面。新驾驶台和检票夹使用[自绘段码和点阵](../../Assets/Scripts/Metro/NightTrain.Hardware.cs)。上述三份系统字体文件均未随列车加入工程。微软对游戏中的完整文字图形和字体文件再分发分别说明，未专门说明本项目的三维刻字。详见[微软 Windows 字体使用说明](https://learn.microsoft.com/en-us/typography/fonts/font-faq)。

车内换座与误操作复用[项目合成的敲击声](../../Assets/Editor/MetroSceneDev.Stage7.cs)。[MetroField](../../Assets/Scripts/Metro/MetroField.cs) 在运行时把表站的 `knock` 传给里站的 `lockerKnock`。车门声、行车声与两条广播的生成过程见[声音说明](Sound.md)。广播使用 Microsoft Huihui Desktop。当前核对能追溯生成脚本，未在工程内找到该音色合成录音的商业发行授权凭据。

## 几何复核

在 Unity 运行时统计车身、内饰和玻璃。六个生成网格均未检出退化三角面。

| 车厢 | 顶点 | 三角面 |
| --- | ---: | ---: |
| 01 座席 | 36,112 | 17,176 |
| 02 失物 | 29,096 | 14,196 |
| 03 驾驶室 | 33,944 | 15,676 |
| 合计 | 99,152 | 47,048 |

车体另有 29 个盒形碰撞体。所有乘客和长椅都可见时，复用模型再绘制 97,816 个三角面。门板、机关、提示和站台本身另计。

早期遮挡检查从本地 y=1.40、1.55、1.75、1.85 四个视点高度，沿过道中心看向三个检票夹、三只失物箱和三个复核键。36 条视线均未被车身网格拦截。检查未计入乘客和机关模型自身，也没有模拟连续移动。

本轮检查覆盖关门、半开和全开三种状态。离线选取 1,101 个视点，核对车内装饰、门框、窗下裙边、台面、表盘和邻近站台的可见重面。另用 735 个视点复查乘客铜扣、帽章和座椅。复查时未检出间距不超过 1.05 毫米的可见异色面冲突。

[Unity 实跑录像](../../Screenshots/MetroReversePass/Walkthrough.mp4) 从约第 41 秒开始第二段。角色从 00 号门走到站台，登车进入 01 座席，穿过 02 失物，最终在 03 驾驶室读到复核结果。录像由编辑器脚本驱动玩家移动和机关，交互距离及遮挡需结合[检查记录](../../Screenshots/MetroReversePass/Checks.md)判断。
