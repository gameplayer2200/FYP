# 技术文档：风格化着色器与 VFX 路线（基于 Built-in 管线，面向《门阈行动》）

> 日期：2026-12-17 · 作者：关卡设计（AI agent）· 状态：**路线已定、尚未实施（总监要求本轮只写文档）**
> 依据：[RESEARCH-TOON-VFX-GENSHIN.md](RESEARCH-TOON-VFX-GENSHIN.md)（调研）+ 对本工程着色器底座的代码核查 + 五角色方案博弈（§4）。
> 术语遵守 `GLOSSARY.md`；分层遵守 `Docs/adr/0004`（着色器属于表现层，不引入新的程序集依赖）。

---

## 0. 结论

**能搞，而且不用换管线。** 《门阈行动》是 Built-in 管线（Unity 2022.3.62f3c1），没有 URP / HDRP，所以没有 Shader Graph、VFX Graph，也没有现成的 Bloom；但《原神》那些技法里真正值得搬的几件——**菲涅尔边缘光、反向外壳描边、溶解、抓屏扭曲、深度反投影、自写全屏后处理**——全部可以在 Built-in 上手写 HLSL 实现，而且**工程里已经有 7 个同一路数、同一条管线的自研 shader**。

推荐路线一句话：**不做卡通渲染，做"机器视窗"这一套——1 个全屏干扰 pass、3 个物件级效果、2 个可选加项。** 估时 A 档 1.5 天、B 档 1 天，全部零新增实时灯。

| 档 | 内容 | 估时 | 状态 |
|---|---|---|---|
| **A（推荐先做）** | A1 视窗干扰全屏 pass · A2 异常物菲涅尔微光 · A3 暗影溶解显隐 · A4 幽灵进站热浪扭曲 | 1.5 天 | 本轮只写文档 |
| **B（可选）** | B1 自发光 Bloom（自写）· B2 轨排火花序列帧粒子 | 1 天 | 等 A 玩过再说 |
| **C（实验，不建议上）** | 站厅灯光 ramp 化、角色描边 | 0.5 天 | 只留实验开关，需美术拍板 |

---

## 1. 我们的底座（代码核查，2026-12-17）

| 项 | 现状 |
|---|---|
| 管线 | **Built-in RP**；`Packages/manifest.json` 无 URP / HDRP / Post Processing Stack；`com.unity.visualeffectgraph` 虽装着但 Built-in 下用不了 |
| 自研 shader（`Assets/Shaders/`） | `FYP/ScanWaveOverlay`（全屏，深度反投影做球面数字波）· `FYP/ShiftSpectre`（全屏，副相机幽灵层加叠 + 红蓝分离）· `FYP/ScanMatrix`（物件材质替换显形，改编自 MatrixVFX，MIT）· `FYP/ScanHighlight`（**反向外壳描边 + 内部辉光**，追加材质槽）· `FYP/AimHighlight`（单 pass 菲涅尔微光）· `Custom/PortalPanelProj`（世界坐标投影取景屏）· MatrixVFX 的 `ScreenSpaceMatrixEffect` + `GenerateWhiteNoise.compute` |
| 全屏效果管线 | 挂在玩家相机上的 `OnRenderImage + Graphics.Blit`（`ScanWaveOverlay`、`ShiftGhostLayer` 两个并存，待机 `enabled=false` 零成本） |
| 深度 / 噪声 | `_CameraDepthTexture` + `LinearEyeDepth` 已在用；512² 动态白噪声由 compute shader 生成（`Resources/Scan/GenerateWhiteNoise`），全屏与物件 shader 共用全局量 |
| 材质 | 场景与自制模型全是 Standard + 像素图集（Point 采样，2048²）；自发光靠 `_EmissionColor` / `_EmissionMap` |
| 预算（上次实测，Metro） | `MetroGameplay` 可见 197 个渲染体 / 约 98,900 tris；实时灯 65/66；目标平台 PC；HUD 是 IMGUI（`CrtTheme`）+ `RobotVisor` 机器视窗层 + `CrtOverlay` 扫描线叠层 |
| 风格 | 像素图集低多边形、冷青 / 烧橙 / 锈红四色、"机器人第一视角"的机器视窗 HUD |

结论：技法栈和管线都在，下面每一项都能挂到现有管线上。

---

## 2. 原神能搬什么、不能搬什么

| 技法 | 在《原神》里 | 对我们的价值 | Built-in 实现 | 结论 |
|---|---|---|---|---|
| 菲涅尔边缘光 | 角色 / 护盾 / 能量体轮廓 | **高**：异常物、暗影在黑暗里的可读性 | `FYP/AimHighlight` 的做法加脉冲 | 搬（A2） |
| 反向外壳描边 | 角色轮廓 | 中：交互物描边已有（`ScanHighlight` + HUD 目标框），不必再做 | 已有 | 不动 |
| 溶解（噪声 cutout + 边缘光） | 出现 / 消失 / 元素附着 | **高**：轨道暗影现在是硬切显隐，溶解才像"从黑里渗出来" | 两 pass（本体 + 边缘发光）或 surface shader 加 `clip` | 搬（A3） |
| 抓屏扭曲 | 热浪、冲击波、空间裂缝 | **高**：幽灵进站 / 末班进站的风压、穿门被否 | `GrabPass` + 噪声偏移，只在演出期挂一块大面片 | 搬（A4） |
| 深度反投影 | 水 / 边缘光 / 泡沫 | 中：已有；可做"轨排带电的深度渐隐" | 已有 | 不动 |
| 全屏后处理（色差 / 撕裂 / Bloom / LUT） | 打击感、自发光外溢 | **高**：机器视窗"受干扰"是最契合题材的一层；Bloom 让 EXIT / 头灯 / 站钟在像素风里外溢 | `OnRenderImage` 自写 | 搬（A1 干扰；B1 Bloom） |
| ramp 光照 | 卡通明暗两三阶 | 低：我们的光来自灯组与 emissive，ramp 化会和像素图集的明暗打架 | surface shader 采样 ramp | 实验（C） |
| 各向异性高光 / MatCap / 脸部 SDF | 二次元角色 | 无：我们没有角色特写 | — | 不搬 |
| 序列帧粒子 / 软粒子 | 火 / 雷 / 尘 | 中：轨排火花、灯光尘埃 | Particle System + Unlit 加法 | 可选（B2） |
| 水体 / 植被 / 天空 | 开放世界 | 无：地下车站 | — | 不搬 |
| 动态光随特效 | 技能照亮环境 | 低：灯预算只剩 1 盏，且已给末班头灯 | — | 不搬 |

---

## 3. 可行性确认（"这个 Unity 能不能搞出来"）

| 问题 | 答案 | 证据 / 注意 |
|---|---|---|
| Built-in 能写自定义光照 / 溶解 / 菲涅尔吗 | 能 | 工程里 `ScanHighlight` 已是两 pass 反向外壳 + 辉光；Surface Shader 与顶点片元 shader 都可用 |
| 能做屏幕扭曲吗 | 能 | `GrabPass` 在 Built-in 前向渲染可用（每个用到它的材质抓一次屏）。只在演出期启用一块面片，代价一次全屏拷贝 |
| 能做全屏后处理吗 | 能 | 已有两个 `OnRenderImage` 组件在跑；Bloom 需自写（无 PPv2），技术上就是亮部提取 + 三级降采样 + 回叠 |
| HDR / Bloom 的前提 | 需要相机开 HDR | 开 HDR 前要确认 `CrtOverlay` / `RobotVisor`（IMGUI）与 `ScanWaveOverlay`（整屏替换）不受影响；这是 B1 的第一个检查项 |
| 多个 `OnRenderImage` 并存 | 能跑，顺序取决于组件顺序 | 工程里已两个并存；新增 A1 / B1 时建议合并成一个 **全屏效果中枢**（§5 A1），避免顺序靠猜 |
| 与传送门取景相机的冲突 | 需要隔离 | 抓屏扭曲和全屏 pass 只能挂主相机；传送门 RT 相机、`ShiftGhostLayer` 的副相机都要排除（按相机标签 / 组件开关） |
| 像素风与高频噪声打架 | 会 | 噪声、色差、撕裂一律**按像素格对齐**（UV 量化到 4~6 px 的格子），保持图集的 Point 采样观感；这正是 ScanWaveOverlay 字符雨的做法 |
| 性能 | 够 | 一层全屏 pass 在 1080p 中端 GPU 约 0.3~0.6 ms；Bloom 三级降采样约 0.5~1 ms；GrabPass 一次约 0.2 ms；全部只在演出窗口内启用，待机零成本 |
| 灯预算 | 不新增 | 全部用自发光 / 加法 / 后处理，不碰 65/66 盏的预算 |

---

## 4. 方案博弈（单会话角色红队）

> 本会话没有可派发独立上下文的子 Agent 工具（没有 shell，Unity / Blender 的 MCP 都断着，共享任务板上也没有其它 agent），沿用前两轮的做法：五个立场互斥的角色在同一上下文里互相攻击，论点必须落到代码或场景事实。

**角色**：A 复用工程师 · B 调性守门人 · C 渲染 / 管线 · D 玩家体验 / 可读性 · E 制作人。

**第一轮主张**
- A：能复用的全复用——AimHighlight 加个脉冲就是边缘光，ScanHighlight 改一改就是溶解描边；别开新管线。
- B：拒绝一切"好看"的二次元做法；只接受能被解释成"机器视窗在受干扰"或"异常在渗出来"的效果；像素格必须对齐。
- C：Built-in 下 GrabPass 能用但别滥用；全屏效果要合并成一个中枢；HDR 是 Bloom 的前提，先验证再承诺。
- D：暗影硬切显隐现在像"贴图突然出现"，最该修；异常物在黑暗里找不到；末班进站的风压看得见才吓人。
- E：本轮只写文档；排期上先 A 后 B，C 永远是实验。

**关键交锋**
1. D 想给站厅灯光做 ramp 化"让明暗更像插画" → B：像素图集的明暗已经画在贴图里，ramp 会把它压成色块；C：Metro 的灯全是实时点光，ramp 只能在 surface 层逐材质改，工作量大且不可逆。三方一致：**降为实验项**。
2. A 提议直接拿 `ScanHighlight` 当暗影描边 → D：那是"醒目"，暗影要的是"渗出来"，描边反而让它显眼；A 让步，暗影走溶解。
3. B 要求干扰 pass 由叙事事件驱动而不是随机 → A：`GlitchDirector` 已经是"高张力时让世界撒谎"的调度器，把它的触发接到视窗 pass 即可；再给暗影掠袭 / 穿门被否 / 幽灵进站三个直接触发点。
4. C 提醒两个 `OnRenderImage` 并存的顺序问题 → 全员同意做一个 **FullscreenFxHub**：一个组件、一个合并 pass（干扰 + Bloom 可选），老的 ScanWaveOverlay / ShiftGhostLayer 保留不动。
5. D 想要"轨排带电时整条轨道发光" → C：轨排是场景包合并网格的一部分，没法单独换材质；用已有的带电指示灯 + 火花粒子（B2）代替。
6. E 把 Bloom 从 A 挪到 B：HDR 的连锁影响没验证前不进主档。

**评分**（题材契合 30 / 可读性 25 / 成本 20 / 风险 15 / 复用 10）

| 方案 | 分 | 去向 |
|---|---|---|
| A1 视窗干扰全屏 pass | 4.6 | A |
| A3 暗影溶解显隐 | 4.5 | A |
| A2 异常物菲涅尔微光 | 4.3 | A |
| A4 幽灵进站热浪扭曲 | 4.2 | A |
| B1 自发光 Bloom | 3.9 | B（先验 HDR） |
| B2 轨排火花粒子 | 3.6 | B |
| C 站厅 ramp 光照 | 2.6 | 实验 |
| 角色描边 / 卡通角色光照 | 1.8 | 否 |

---

## 5. 实施规格（下次开工照着做）

### A1 视窗干扰全屏 pass（`FYP/VisorInterference` + `FullscreenFxHub`）

- **目的**：机器视窗"受干扰"——色差、行撕裂、噪声、暗角脉动，一次把它们画全。
- **触发**（接口 `Hub.Interfere(strength, duration)`）：`GlitchDirector`（高张力）、`MetroShadowStalker` 掠袭、`PortalWindow` 穿门被否、`GhostArrivalEvent` 峰值、`MetroLastArrival` 头灯掠过。
- **管线**：新建 `Core/FullscreenFxHub`（挂主相机，`OnRenderImage`），内部按启用项依次 `Graphics.Blit`；A1 是第一个启用项，B1 Bloom 是第二个。老的两个组件保持原样，等 A/B 验过再决定是否并入。
- **风格约束**：色差偏移 / 撕裂位移 / 噪声格子全部按 `_PixelBlock`（默认 4）量化，`_Time` 驱动的噪声复用 `global_white_noise`。
- **骨架**：

```hlsl
Shader "FYP/VisorInterference" {
    Properties { _MainTex("", 2D) = "" {} _Strength("", Range(0,1)) = 0 _PixelBlock("像素格", Float) = 4
                 _TearY("撕裂行", Float) = 0.5 _TearH("撕裂高度", Float) = 0.06 _Seed("种子", Float) = 0 _Vignette("暗角", Range(0,1)) = 0.35 }
    SubShader { Cull Off ZWrite Off ZTest Always
      Pass {
        CGPROGRAM
        #pragma vertex vert_img           // 使用 UnityCG 的 vert_img
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex; sampler2D global_white_noise;
        float _Strength, _PixelBlock, _TearY, _TearH, _Seed, _Vignette;
        fixed4 frag(v2f_img i) : SV_Target {
          float2 uv = i.uv;
          // 1) 行撕裂：只在一条水平带里横向错位，带的边缘按像素格对齐
          float row = floor(uv.y * _ScreenParams.y / _PixelBlock);
          float band = step(_TearY - _TearH * 0.5, uv.y) * step(uv.y, _TearY + _TearH * 0.5);
          float tear = (tex2D(global_white_noise, float2(row / 256.0, _Seed)).r - 0.5) * 0.08 * band * _Strength;
          uv.x += tear;
          // 2) 色差：按像素格对齐的横向偏移
          float ca = _Strength * 2.0 * _PixelBlock / _ScreenParams.x;
          fixed3 col;
          col.r = tex2D(_MainTex, uv + float2(ca, 0)).r;
          col.g = tex2D(_MainTex, uv).g;
          col.b = tex2D(_MainTex, uv - float2(ca, 0)).b;
          // 3) 噪声：格子化的白噪声，只在撕裂带附近加
          float2 cell = floor(uv * _ScreenParams.xy / _PixelBlock) * _PixelBlock / _ScreenParams.xy;
          float n = tex2D(global_white_noise, cell * 8.0 + _Seed).r;
          col += (n - 0.5) * 0.25 * _Strength * (0.3 + band);
          // 4) 暗角脉动：随时间轻微呼吸，随强度加强
          float2 d = uv - 0.5; float vig = saturate(1.0 - dot(d, d) * (2.2 + _Strength * 2.0 + sin(_Time.y * 9.0) * 0.3 * _Strength) * _Vignette);
          return fixed4(col * vig, 1);
        }
        ENDCG
      } } }
```
- **脚本侧**：`strength` 用包络（起 0.1s 冲到 1、0.6s 衰减），`_Seed` 每次触发取 `Time.time`；`GamePause.Paused` 时 `_Time` 不走，画面自然冻结。
- **验收**：PT 驱动 `Interfere(1, 0.6)`，在 0.1s / 0.3s / 0.9s 截三帧；传送门取景窗内不得出现干扰（取景相机无此组件）；控制台 0 Error。

### A2 异常物菲涅尔微光（`FYP/AnomalyShimmer`）

- **目的**：3 件异常物 + 复明显形补给在黑暗里"有一点不该有的亮"，又不变成路标。
- **做法**：以 `AimHighlight` 为底，加 `sin(_Time.y * 1.3)` 的呼吸（0.35~0.7）与扫描同步的增强（复用 `_Global_Highlight_Value`）；追加到材质槽末尾，不动槽 0；颜色取图集的青 `#39F2C8`，强度 0.35。
- **接线**：`SpecimenPickup` 拾取时移除追加材质；`ScanHighlighter` 扫到时把强度顶到 1。
- **验收**：三件异常物在关灯的站厅里可见但不出跳；拾取后无残留；tris 不变（复用网格）。

### A3 暗影溶解显隐（`FYP/DissolveCutout`）

- **目的**：`MetroShadowStalker.SetVisible` 从硬切改成 0.35s 溶解出现 / 0.5s 溶解消失，边缘一条冷白光带。
- **做法**：给 `MC_Shadow` 材质换成两 pass：Pass 1 本体（`clip(noise - _Cutoff)`），Pass 2 边缘（同 clip，只画 `noise - _Cutoff < _EdgeWidth` 的像素，加法冷白）。噪声用 `global_white_noise`，UV 用世界坐标按 0.35m 一格采样（暗影模型没有合适 UV）。
- **骨架**：

```hlsl
Shader "FYP/DissolveCutout" {
    Properties { _Color("本体", Color) = (0.02,0.03,0.04,1) _EdgeColor("边缘", Color) = (0.81,0.95,1,1)
                 _Cutoff("进度 0=全显 1=全消", Range(0,1)) = 0 _EdgeWidth("边宽", Range(0.01,0.2)) = 0.08 _NoiseScale("噪声格(米)", Float) = 0.35 }
    SubShader { Tags { "RenderType"="Opaque" } Cull Off
      CGINCLUDE
      #include "UnityCG.cginc"
      sampler2D global_white_noise;
      float4 _Color, _EdgeColor; float _Cutoff, _EdgeWidth, _NoiseScale;
      struct v2f { float4 pos:SV_POSITION; float3 wpos:TEXCOORD0; };
      v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
      // 暗影模型没有合适的 UV：用世界坐标在两张噪声上取样，格子里是纯色、格子边缘才变——保持像素感
      float noise(float3 p) {
        float2 q = floor(p.xz / _NoiseScale) / 256.0 + floor(p.y / _NoiseScale) * 0.37;
        return tex2D(global_white_noise, q).r;
      }
      ENDCG
      Pass {            // 本体：噪声小于进度就挖掉
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        fixed4 frag(v2f i) : SV_Target { float n = noise(i.wpos); clip(n - _Cutoff); return _Color; }
        ENDCG
      }
      Pass {            // 边缘发光：只留"刚要被挖掉"的那一圈，加法冷白
        Blend One One ZWrite Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        fixed4 frag(v2f i) : SV_Target {
          float n = noise(i.wpos); clip(n - _Cutoff);
          float e = 1.0 - saturate((n - _Cutoff) / _EdgeWidth);     // 离挖掉越近越亮
          return _EdgeColor * e * 1.6;
        }
        ENDCG
      } } }
```
- **脚本侧**：`SetVisible(true)` → 协程 0.35s 内 `_Cutoff` 1→0（MaterialPropertyBlock，不动共享材质）；`Banish` → 0.5s 0→1 后再 `SetActive(false)`。
- **验收**：PT 里驱动 `SetVisible(true)`，0.15s 截图能看到半溶解体；掠袭后 0.6s 物体必须已失活（不影响冷却逻辑）。

### A4 幽灵进站热浪扭曲（`FYP/HeatDistortion`）

- **目的**：`GhostArrivalEvent` 峰值与 `MetroLastArrival` 头灯掠过时，轨道上方的空气"在抖"。
- **做法**：隧道上方挂一块 6m × 40m 的不可见面片（只在演出窗口 `SetActive(true)`），材质：
```hlsl
GrabPass { "_FYPGrab" }
// 顶点：o.grab = ComputeGrabScreenPos(o.pos); o.grab.xy /= o.grab.w 之前不要除——片元里用 tex2Dproj
// 片元：float2 n = (tex2D(global_white_noise, i.wpos.xz*0.12 + _Time.yy*0.35).rg - 0.5) * _Strength * _Mask;
//       fixed4 c = tex2Dproj(_FYPGrab, i.grab + float4(n * i.grab.w, 0, 0)); return c;
```
  `_Mask` 沿面片边缘到中心渐入渐出；`_Strength` 0.01~0.03；噪声按像素格对齐（`floor(uv*屏幕像素/4)`）。
- **注意**：只挂主相机可见层（`cullingMask` 抄一盏 Metro 灯的遮罩，与末班头灯同一做法），传送门取景相机和 `ShiftGhostLayer` 副相机不渲染该层。
- **验收**：演出窗口内截图能看到扭曲；窗口外面片失活；传送门内画面无扭曲。

### B1 自发光 Bloom（可选）

- **前提检查**：主相机 `allowHDR = true` 后，`CrtOverlay`（IMGUI）、`RobotVisor`（IMGUI）、`ScanWaveOverlay`（整屏替换读回）三者是否正常；若 `ScanWaveOverlay` 的读回格式不兼容 HDR，需要给它加一次降级拷贝。
- **做法**：在 `FullscreenFxHub` 里：亮部提取（阈值 1.0，只抓 HDR > 1 的自发光：EXIT 牌、站钟、头灯、带电指示灯、屏幕）→ 1/2、1/4、1/8 三级降采样盒式模糊 → 逐级回叠 → 以 0.5 强度加回主画面；全部 `RenderTextureFormat.ARGBHalf`，`FilterMode.Bilinear`（Bloom 本来就是柔的，像素格对齐只约束"提取"不约束"外溢"）。
- **预算**：1080p 约 0.5~1 ms；待机不跑（只有画面里存在 > 1 的自发光时才需要，可按 `MetroBlackout.IsRestored` 等状态开关）。

### B2 轨排火花粒子（可选）

- Particle System（最多 60 粒），Unlit 加法小方片（2×2 像素图集里的亮色），从带电指示灯位置随机冒 0.2s 的短火花，配 `rail_zap.wav` 的偶发轻响；末班进站时发射率 ×4。零光照、零灯。

### C 实验：站厅灯光 ramp 化（只留开关，不建议上）

- 做法：一份 `Standard` 的 surface 变体，把 `NdotL*0.5+0.5` 采样 3 阶 ramp（冷青 / 藏青 / 近黑）再乘图集颜色，只换 `MC_BodyPanel` / `MC_DarkPanel` 两个自制材质试验。开之前先问美术；像素图集的明暗是画上去的，ramp 大概率会把它压成色块。

---

## 6. 文件与接口清单（开工时新建 / 修改）

| 文件 | 动作 | 内容 |
|---|---|---|
| `Assets/Shaders/VisorInterference.shader` | 新建 | §5 A1 |
| `Assets/Shaders/DissolveCutout.shader` | 新建 | §5 A3 |
| `Assets/Shaders/HeatDistortion.shader` | 新建 | §5 A4 |
| `Assets/Shaders/AnomalyShimmer.shader` | 新建（或从 AimHighlight 复制改） | §5 A2 |
| `Assets/Shaders/BloomBright.shader` / `BlurBox.shader` | 新建（B1） | 亮部提取 / 降采样模糊 |
| `Assets/Scripts/Core/FullscreenFxHub.cs` | 新建 | 挂主相机的 `OnRenderImage` 中枢：`Interfere()`、`Bloom(bool)`；待机 `enabled=false` |
| `Assets/Scripts/World/MetroShadowStalker.cs` | 改 | `SetVisible` / `Banish` 改为溶解协程；掠袭时 `Hub.Interfere(0.8, 0.5)` |
| `Assets/Scripts/World/GhostArrivalEvent.cs` / `MetroLastArrival.cs` | 改 | 峰值 / 头灯掠过时启用热浪面片与 `Hub.Interfere` |
| `Assets/Scripts/World/GlitchDirector.cs` | 改 | 故障发作时追加一次 `Hub.Interfere` |
| `Assets/Scripts/World/PortalWindow.cs` | 改（一行） | 穿门被否时 `Hub.Interfere(0.6, 0.3)`（只加调用，不碰传送逻辑） |
| `Assets/Scripts/Content/SpecimenPickup.cs` | 改 | 拾取时移除 `AnomalyShimmer` 追加材质 |
| `Assets/Editor/MetroSceneDev.Stage11.cs` | 新建 | 热浪面片、异常物追加材质、PT_Vfx 测试与截图 |

分层：着色器与 Hub 都在 Core / World，不引用 Content；`SpecimenPickup` 的改动只是移除一个追加材质。

---

## 7. 风险与对策

| 风险 | 对策 |
|---|---|
| 多个 `OnRenderImage` 顺序不确定 | 新效果全部走 `FullscreenFxHub` 一个组件；老的两组件先保留，验证后再决定并入 |
| HDR 开启后的连锁反应 | B1 第一步就是验证清单（IMGUI 叠层 / ScanWaveOverlay 读回 / 传送门 RT）；不通过就不开 HDR，Bloom 改成 LDR 阈值 0.85 的"亮部柔光"降级版 |
| 像素风被高频效果破坏 | 所有屏幕级噪声 / 偏移按像素格量化；Bloom 的提取阈值只抓 HDR 自发光，不抓场景亮部 |
| 抓屏扭曲漏进取景相机 / 副相机 | 面片放专用 Layer，只给主相机；世界光影隔离按图层处理，不需要额外灯 |
| 暗影溶解与冷却逻辑冲突 | 溶解只是表现层：`manifest` 状态切换不变，协程结束后才 `SetActive(false)` |
| 性能 | 每项都只在演出窗口启用；`FrameHitchWatchdog` 已有，开工时录一次首帧尖峰（GrabPass 首次拷贝会编译 shader 变体，建议开局预热一次） |
| 与队友正在做的 UI / 水淹区冲突 | 不碰 HUD；所有新 shader 用 `FYP/` 前缀；水淹区自带的水 / 天空 shader 不动 |

---

## 8. 工时（估）

| 步骤 | 内容 | 估时 |
|---|---|---|
| 1 | `FullscreenFxHub` + `VisorInterference`，接 `GlitchDirector` / 暗影掠袭 / 穿门被否，PT + 截图 | 0.5 天 |
| 2 | `DissolveCutout` 接暗影；`AnomalyShimmer` 接异常物 | 0.5 天 |
| 3 | `HeatDistortion` 接幽灵进站 / 末班进站；图层与相机隔离；PT | 0.5 天 |
| 4 | B1 Bloom（含 HDR 验证）；B2 火花粒子 | 1 天 |
| 5 | C 实验（需美术在场） | 0.5 天 |

---

## 9. 下次开工的顺序

1. 读本文件 §5 与 §6，新建 §6 表里的文件；
2. 先做 A1（最小、最独立、最能看出"机器视窗"的方向对不对），给总监看三帧截图；
3. 方向认可后做 A3 → A2 → A4；
4. 再决定 B1 / B2；C 只在美术在场时做。
