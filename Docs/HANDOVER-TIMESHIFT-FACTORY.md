# 交接：工厂时空切换关卡 —— 吊车区封路施工

> 写给下一个会话的 agent（或接手的人）。**先读这份，不要重新摸索。**
> 上一轮的失败记录在 `Docs/HANDOVER-FACTORY-BLOCKER.md`，保留作史料；本文件是**施工图**，冲突时以本文件为准（本文件的数值是 2026-11-22 现场复核过的）。
> 工作目录 `C:\Users\xiaoming\Downloads\FYP` · 分支 `main` · Unity 2022.3.62f3c1

---

## 1. 任务与验收

### 1.1 一句话

工厂吊车区（`Crane01_2` 一带）在**白班**被一整面塌下来的混凝土碎石堵死，玩家必须**切到夜班**才能通过。

### 1.2 用户原话（按时间顺序，不要曲解）

1. `我希望Crane01_2附近的路被挡住`
2. `不是用那种简陋的多物品挡住，而是一个巨大物件直接挡住，像是被掩埋了一样`
3. `找不到就去网上下载合适的` → `素材要网上免费可下载声明使用的`
4. `你位置放错了，根本没有堵住路`
5. `死路，切换到没有被挡住的夜晚才能过去`
6. `需要完全把路挡住，不能留下可以通过的路径`
7. `厂房整面墙塌下来（推荐）`
8. 素材选定：「后三个不行，你用前三个」（tevy 三档碎石堆）
9. 落地决定：三个 glb 复制进工程并做成预制件；主封堵体就用这三个碎石堆，体积不够就放大；`Rockfall` 删掉；`Factory1Wall01` 必要时也可删

### 1.3 验收标准（QA 可直接照写测试）

| # | 条目 | 判定方法 |
|---|---|---|
| A1 | 白班 z=42、z=44 两个横截面，x 从 −9 到 8 **每 1m 全部被阻挡** | §7.1 网格测试，两行必须全是 `#` |
| A2 | 白班 z=38 及更外侧仍可走（玩家能走到屏障前，不被提前挡住） | §7.1 中 z=38 行应有连续 `.` |
| A3 | 夜班同一 XZ 有连续通路 | §7.2 网格测试，z=42/44 行存在连续 `.` |
| A4 | 屏障可站立顶面高度 ≥ 地面 +6.0m（super jump 极限 5.81m 之上） | §7.3 |
| A5 | 第一人称视角看得到大体量碎石，且**碰撞位置与可见碎石重合**（不是空气墙） | §7.4 截图 |
| A6 | 场景内 `CollapseWall`、`CollapseCore` 已不存在 | §7.5 |
| A7 | 昼夜两层互不影响：白班摆件不改动夜班任何对象 | §7.2 同时验证 |

---

## 2. 硬约束（违反会白干）

| 约束 | 值 | 出处 / 说明 |
|---|---|---|
| **不提交** | — | 用户说「先不提交」。**不要 commit** |
| 地面 | y = **−12102.1** | 实测 |
| 屋顶 | y = **−12092.57** | 净高 9.53m |
| 地板 X 范围 | **−9.8 … 8.2**（宽 18.0，中心 −0.8） | 超出范围 = 在墙外，无效 |
| 玩家坡度 | `slopeLimit = 45°` | `Assets/Prefab/player.prefab` L149 |
| 玩家台阶 | `stepOffset = 0.30m` | 同上 L150 |
| 玩家胶囊 | height 2.0 / radius 0.3 / skinWidth 0.08 | 同上 |
| 普通跳跃 | `jumpHeight = 1.2m` | `PlayerMovement.cs` L14 |
| **蓄力跳（super jump）** | 最高 **≈5.81m** | `PlayerMovement.Jump.cs`：`superJumpHeightScale=2.2`，`verticalVelocity = normalV × Lerp(1, 2.2, charge)`，`gravity = −20` → v₀ = √(2·20·1.2)=6.93，蓄满 15.24 → h = 15.24²/40 = **5.81m** |
| 层掩码 | 排除 9(Night)、2(IgnoreRaycast) → `~((1<<9)|(1<<2))` | 用 `~0` 会打到地底夜层地板，全部误判为「堵」 |
| 层归属 | 白班一切 = **layer 8**；夜班 = layer 9 | |

> **A4 的由来**：只要玩家身上还带着 super jump 齿轮（`PlayerGear.HasSuperJump`），5.81m 以内的平台都能跳上去。所以屏障的**可站立顶面**必须高过 5.81m，本方案按 ≥6.0m 设计（§6.3 实际约 6.45m）。这一条是本任务最容易被漏掉的失败点。

---

## 3. 素材：三个 glb（已转换完毕，直接可用）

### 3.1 在哪

成品在临时目录，**尚未复制进工程**：

```
C:\Users\xiaoming\AppData\Local\Temp\thr\final\rubble-heap-large.glb    3,990,292 B
C:\Users\xiaoming\AppData\Local\Temp\thr\final\rubble-heap-medium.glb   3,803,080 B
C:\Users\xiaoming\AppData\Local\Temp\thr\final\rubble-heap-small.glb    1,520,544 B
```

**先确认这三个文件还在**（临时目录可能被清理）；若不在，按 §3.4 重新转换。

### 3.2 规格

| 文件 | 三角面 | 顶点 | 原始包围盒 (X×Y×Z, m) | 材质数 |
|---|---:|---:|---|---:|
| `rubble-heap-large.glb` | 16,154 | 24,873 | **9.603 × 3.069 × 9.25** | 1 |
| `rubble-heap-medium.glb` | 10,582 | 15,262 | **5.972 × 1.830 × 6.291** | 1 |
| `rubble-heap-small.glb` | 5,628 | 7,849 | **3.927 × 0.894 × 3.549** | 1 |

- `extensionsRequired` 只剩 **`KHR_mesh_quantization`** —— glTFast 原生支持，不需要额外包。
- 贴图已全部转成 **PNG 内嵌**（不再是 ktx2），工程里已装 `com.unity.cloud.gltfast 6.14.1`（`Packages/manifest.json` L5），可直接导入。
- large 与 medium **共用同一套贴图**（字节数一致），这是 tevy「一模型三档 LOD」的做法，不是错误。

### 3.3 许可

| 项 | 值 |
|---|---|
| 来源 | tevy.dev（`https://tevy.dev`） |
| 许可 | **CC0-1.0**（`models.json` 内 `"license":"CC0-1.0"`，`llms.txt` 同样声明全站 CC0） |
| 要求 | 免登录、纯 HTTPS GET、**无需署名**、允许商用与随游戏分发 |
| 已排除的候选 | Poly Haven `rock_face_01/02`（写实岩壁，与混凝土厂房语义冲突，用户否）；3dassets.dev（白模，且带 `EXT_texture_webp`，glTFast 6.14 不支持，判死） |

> 施工完成后应把这段许可信息追加到 `Docs/ASSET-SOURCING.md`（建议新增 `### 2.7 工厂封路碎石堆`），格式照该文件既有小节。

### 3.4 转换流水线（仅在 glb 丢失时需要复现）

原始 tevy 文件同时带 `EXT_meshopt_compression` + `KHR_texture_basisu`，本工程 `2022.3.62f3c1` **装不了** `com.unity.meshopt.decompress`（0.2.0-exp.1 要求 2022.3.67f2，0.3.0-exp.1 要求 6000.0），所以走离线转换，把依赖降到零：

1. 在 `C:\Users\xiaoming\AppData\Local\Temp\thr` 里 `npm i @gltf-transform/cli @gltf-transform/core @gltf-transform/extensions @gltf-transform/functions meshoptimizer`
2. `NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({'meshopt.decoder': MeshoptDecoder})` 读入，在 `root.listExtensionsUsed()` 里 **dispose 文档级** `EXT_meshopt_compression`
3. 装 KTX-Software 4.4.2，`ktx.exe` 落在 `C:\Program Files\KTX-Software\bin\ktx.exe`；`ktx extract <in.ktx2> <out.png>` 解出 9 张 PNG（中间产物在 `thr\pngdec\`）
4. **先 dispose 文档级 `KHR_texture_basisu`**，再对每个 texture 调 `setImage(pngBytes)` + `setMimeType('image/png')`
5. 写回 glb

⚠️ **唯一必须记住的 API 坑**：`KHR_texture_basisu` 是**文档级**扩展（`root.listExtensionsUsed()`），不是 texture 级。只 dispose texture 的 extensions 无效，`setImage` 不会顶掉文件里的 ktx2 —— 第一次转换就是因此失败（extRequired 里还挂着 basisu）。

---

## 4. 场景事实（2026-11-22 现场复核）

### 4.1 昼夜是**两层 Y 轴错开**，不是 SetActive 切换

这一点决定了「白班加物体，夜班自动可通」，**不需要任何额外开关**。

| | 白班（Day） | 夜班（Night） |
|---|---|---|
| 载体 | 场景内的普通 GameObject `Day` + 控制器 `排班中枢` | **预制件实例** `guid e0f99c520dad19f43b564bcaa380f977` |
| `FactoryShiftController.world` | `0`（Day） | 预制件覆写 |
| `zoneCenter` | `(1.012175, −12097.098, 35.521343)` | `(1.029547, −11996.975, 35.508926)` |
| `zoneSize` | `(44.695, 30.738, 143.119)` | 同 |
| 层 | **8** | **9**（预制件内逐个子物体覆写 `m_Layer: 9`） |

- 两层 **XZ 几乎完全相同**（x 差 0.017，z 差 0.012），**Y 相差 ≈100.12m**。
- 因此：把碎石堆放进白班 → 玩家在白班撞死路；切到夜班后玩家站在 y≈−11997 的那一层，白班的碎石在脚下 100m，天然不相干 → **夜班可通，且零代码改动**。
- 旧文档 §2 写「Night y≈−12002」，是夜层地面的粗测，与上表的 zoneCenter 不冲突。

### 4.2 关键几何（实测）

```
地面            y = −12102.1   （Factory1Floor03）
屋顶            y = −12092.57   （净高 9.53m）
地板 x 范围     −9.8 … 8.2     （宽 18.0m，中心 −0.8）
门（入口）      anywhere-door-Factory-A @ (−0.6, −12102.0, 58.9)
吊车            Crane01_2 @ (−0.84, −12101.89, 42.99)
                包围盒 x[−6.6, 5.0] z[41.3, 44.6]  ← x 方向不连续，挡不住路
```

玩家从 z≈58.9 的门进来，沿 −Z 走，在 z≈41~46 的吊车区被挡 → 死路。

### 4.3 父节点与坐标换算

要挂的父节点是 `Day/[时空差异]`（场景根 `Day` 下、`[时空差异]` 下已有 3 个 Barrel + 1 个 MetalCabinet01_1，都是白班独有物）。

| 对象 | fileID | 局部变换 |
|---|---|---|
| `Day`（GameObject / Transform） | `1936935377` / `1936935378` | localPos **`(0, −12100.5, 13)`**，rot 单位，scale 1 |
| `[时空差异]`（GameObject / Transform） | `659773432` / `659773433` | localPos `(0, 0, 0)`，rot 单位，scale 1，`m_Father: 1936935378` |

所以 **世界坐标 → `[时空差异]` 局部坐标**：`local = world − (0, −12100.5, 13)`
例：世界地面上 `(x, −12102.1, z)` → 局部 `(x, −1.6, z − 13)`。

⚠️ **不要用中文名去 grep 场景文件**：Unity 把这类名字写成转义形式 —— 场景 YAML 里的真实文本是
`m_Name: "[\u65F6\u7A7A\u5DEE\u5F02]"`，直接 grep「时空差异」**搜不到**（我因此一度误判它不存在）。

### 4.4 必须删除的残留物（上一轮遗留）

两者都是 `m_Father: {fileID: 0}`（挂在**场景根**，不在 `Day` 下），`layer 8`：

| 对象 | GameObject / Transform fileID | 当前状态 | 为什么必须删 |
|---|---|---|---|
| `CollapseWall` | `695006614` / `695006618` | pos `(−2.1, −12102.2, 34)`，rot **绕 Y 90°**，scale 1，`MeshCollider convex:0`，网格 `guid ef9217f32fa650b459b64b3ec7b090a4` fileID `4300000` | 位置/朝向都不对，实际落在 z≈33 且只盖住右半边，就是「没堵住」的原因 |
| `CollapseCore` | `224775706` / `224775709` | pos `(−0.8, −12100.1, 43)`，scale `(18.4, 4, 4)`，BoxCollider `m_Size (1,1,1)`，**`m_IsActive: 0`** | 不可见碰撞体 —— 玩家撞空气，用户明确否决 |

> 更正旧文档一处：`CollapseCore` 的 18.4×4×4 是 **Transform 的 localScale**，BoxCollider 本身是单位立方。不要按「collider 尺寸」去理解。

> 说明：旧文档 §5 说「已删除干净 `Rockfall_Blocker` / `CollapseBeam_*`」——已核实，场景文件里这些名字 0 次，确实删干净了。

### 4.5 更正旧文档 `HANDOVER-FACTORY-BLOCKER.md` 两处错误

| 位置 | 旧文档写法 | 实测应为 |
|---|---|---|
| §4.4 | `Factory1Wall01` 网格局部中心 `(−9.0, 5.0, 1.1)` | **`(1.1, 4.9, 9.0)`**。反证：旧文档自己的实测例 `pos=(−2.1,−12102.2,34) + identity → 世界中心(−1.0,−12097.3,43.0)`，差额正好是 `(1.1, 4.9, 9.0)`。按表格里的数摆会整体摆反 |
| §5 | `CollapseCore`「玩家撞空气」（即认为它在生效） | 场景里 `m_IsActive: 0`，**当前是关闭的**；它没有 Renderer，即使打开也只是隐形方块 |

（本次不使用 `Factory1Wall01`，改为 tevy 碎石堆，所以第 1 条只作史料更正。）

---

## 5. 施工步骤

> 全部在 **FYP 的 Unity 编辑器**里做（`mcpforunity://instances` 必须显示 `FYP@…`）。
> 纯手改 `.prefab` / `.unity` 被 `AGENTS.md` §7 列为禁忌，别做。

### 步骤 1 · 复制模型进工程

目标目录（需新建）：

```
Assets/Art/Worlds/Factory/Collapse/Models/
```

把 §3.1 的三个 `.glb` 原样复制进去（**文件名不要改**，后面代码按名字找）。然后 `assets-refresh`（`scope: "all"`），等 glTFast 导入完成。导入后 Unity 会为每个 glb 生成一个模型预制件资产。

### 步骤 2 · 删除残留物

删 `CollapseWall`、`CollapseCore`（§4.4 的表）。用 `gameobject-find` → `gameobject-destroy`，或 `execute_code`：

```csharp
string[] names = { "CollapseWall", "CollapseCore" };
var sb = new System.Text.StringBuilder();
foreach (var n in names) {
    var go = GameObject.Find(n);
    if (go != null) { UnityEngine.Object.DestroyImmediate(go); sb.Append(n + "=deleted "); }
    else sb.Append(n + "=notfound ");
}
return sb.ToString();
```

**删完用独立一次调用复查**（`gameobject-find` 返回空），不要相信同一次调用的返回值。

### 步骤 3 · 做三个预制件

目标目录：

```
Assets/Art/Worlds/Factory/Collapse/Prefabs/
  RubbleHeap_Large.prefab
  RubbleHeap_Medium.prefab
  RubbleHeap_Small.prefab
```

做法（每个模型一次）：从 glb 模型预制件实例化到场景 → **不改 scale/rot** → `assets-prefab-create` 存成上表的预制件 → 删除场景里的临时实例。
**碰撞体在步骤 5 才加**（预制件里加碰撞体更省事，但那样每个实例的 scale 会被烘进碰撞体，改起来绕；统一放步骤 5 用代码按实例算，最稳）。

### 步骤 4 · 摆位（先摆 Large，再叠两件装饰）

**摆位一律用 `Renderer.bounds` 反推，不要手算枢轴** —— glb 的枢轴位置未知，旧文档 §4.4 的枢轴坑就是这么踩的。下面这段设 scale/rot 后，把「包围盒底面中心」对齐到目标点：

```csharp
// 在 [时空差异] 下摆一个碎石堆：底面贴地，XZ 居中到 targetXZ
static string Place(Transform parent, string prefabName, Vector3 scale, float rotY, Vector3 targetXZ) {
    // 1) 找 [时空差异]：用方括号特征匹配，避开中文编码问题
    //    （调用方传入 parent）
    Object asset = null;
    foreach (var g in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(
                 "Assets/Art/Worlds/Factory/Collapse/Prefabs/" + prefabName + ".prefab"))
        if (g is GameObject) { asset = g; break; }
    var go = (GameObject)Object.Instantiate(asset);
    go.name = prefabName + "_inst";
    go.transform.SetParent(parent, false);
    go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
    go.transform.localScale = scale;

    Physics.SyncTransforms();                       // ← 少这行，bounds 是旧值
    var r = go.GetComponentInChildren<Renderer>();
    if (r == null) return prefabName + ": NO RENDERER";
    Bounds b = r.bounds;
    Vector3 delta = new Vector3(targetXZ.x - b.center.x, -12102.1f - b.min.y, targetXZ.z - b.center.z);
    go.transform.position += delta;
    Physics.SyncTransforms();
    return b.size.ToString();
}
```

**Large（唯一有碰撞体、唯一承重的封堵体）**

| 参数 | 值 | 理由 |
|---|---|---|
| `scale` | **`(1.875, 2.2, 1.0)`** | X：9.603×1.875 = **18.01m**，正好等于走廊宽 18.0；Y：3.069×2.2 = **6.75m** 高；Z 保持 9.25m 深 |
| `rotY` | **0** | 拉伸后已是矩形轮廓，旋转反而会在墙角留缝 |
| `targetXZ` | **`(−0.8, 44.0)`** | 走廊中心 + 吊车区正中 |
| 结果占位 | x **−9.81 … 8.21**，z **39.38 … 48.63**，y 地面→**−12095.35** | X 两侧各溢出墙 0.01m（无害）；Z 从 39.4 到 48.6，玩家从 z=58.9 的门走过来，在 z≈48.6 撞上 |

**Medium（装饰，无碰撞）**

| 参数 | 值 |
|---|---|
| `scale` | `(1.0, 1.0, 1.0)` → 5.97 × 1.83 × 6.29 |
| `rotY` | **18°** |
| 摆法 | **叠在 Large 顶部**：先按 §步骤 4 的 `Place` 把它底面贴到 **y = −12095.5**（约等于 Large 顶 −12095.35，略埋 0.15m），`targetXZ = (−4.0, 44.0)` |

**Small（装饰，无碰撞）**

| 参数 | 值 |
|---|---|
| `scale` | `(1.2, 1.2, 1.2)` → 4.71 × 1.07 × 4.26 |
| `rotY` | **−25°** |
| 摆法 | 底面贴 **y = −12095.6**，`targetXZ = (2.6, 43.4)` |

叠完视觉最高点约 **−12093.5**（≈8.6m），离屋顶 9.53m 还有 0.9m 余量 —— 正好「整面墙塌进厂房」的样子，且不会穿顶。

> ⚠️ Medium / Small **故意不给 Collider**。理由见 §6.1：任何低于 6.0m 的可站立顶面都会变成玩家 super jump 的跳板，逐级跳上去就越过了。它们只负责视觉层叠。

### 步骤 5 · 加碰撞体（只给 Large）

规则见 §6.2。落地代码：

```csharp
// 给某个实例挂一个"内切"的 BoxCollider
//   insetWorld  : 四周与顶面往内缩多少（世界米），保证玩家先碰到可见碎石
//   extraBottom : 底面往地下多伸多少（世界米），防止从底部钻
static string FitBox(GameObject go, float insetWorld, float extraBottom) {
    var mf = go.GetComponentInChildren<MeshFilter>();
    if (mf == null || mf.sharedMesh == null) return "NO MESH";

    Bounds lb = mf.sharedMesh.bounds;                 // 局部空间 AABB，与枢轴无关
    Vector3 s = go.transform.lossyScale;
    float ax = Mathf.Max(0.001f, Mathf.Abs(s.x));
    float ay = Mathf.Max(0.001f, Mathf.Abs(s.y));
    float az = Mathf.Max(0.001f, Mathf.Abs(s.z));

    var box = go.GetComponent<BoxCollider>();
    if (box == null) box = go.AddComponent<BoxCollider>();

    // 世界内的缩进换算到局部单位
    float ix = insetWorld / ax;
    float iy = insetWorld / ay;
    float iz = insetWorld / az;

    // 尺寸：X/Z 两边各内缩；Y 顶面内缩、底面外扩
    box.size = new Vector3(
        Mathf.Max(0.05f, lb.size.x - ix * 2f),
        Mathf.Max(0.05f, lb.size.y - iy + extraBottom / ay),
        Mathf.Max(0.05f, lb.size.z - iz * 2f));

    // 中心：X/Z 对齐网格 AABB 中心；Y 相应下移（顶面内缩、底面外扩后中心并不在原点）
    box.center = new Vector3(
        lb.center.x,
        lb.center.y - (insetWorld * 0.5f + extraBottom * 0.5f) / ay,
        lb.center.z);

    Physics.SyncTransforms();
    Bounds wb = box.bounds;
    return string.Format("boxTop={0:F3} (need>={1:F3}) boxBottom={2:F3} size={3}",
        wb.max.y, -12096.1f, wb.min.y, wb.size.ToString("F2"));
}
```

> 推导（照抄实现前先核对）：盒顶 = 网格顶 − `insetWorld`；盒底 = 网格底 − `extraBottom`。
> 因此盒高 = `lb.size.y·ay − insetWorld + extraBottom`，中心相对网格 AABB 中心下移 `(insetWorld + extraBottom)/2`（世界米）→ 局部除以 `ay`。
> 按 §5 参数：网格高 6.75m、inset 0.30、extraBottom 0.50 → 盒高 6.95m，盒顶 6.45m，盒底 −0.50m。

调用：`FitBox(largeInstance, 0.30f, 0.50f);`

**断言之值**：返回里的 `boxTop` 必须 **≥ −12096.1**（= 地面 +6.0m）。按上表参数预期 ≈ **−12095.65**（6.45m）。若返回更小，说明 scale 被改过或 `mesh.bounds` 不含全部顶点，先查这两个再继续。

### 步骤 6 · 保存

保存场景（`scene-save`），**不要 commit**。

---

## 6. 碰撞设计：内切 Box 骨架 + 视觉外溢

### 6.1 为什么不能只靠碎石的自然形状（核心推理，别跳过）

三个约束叠在一起，结论是唯一的：

1. 玩家 `slopeLimit = 45°` → 碎石堆的自然坡面（本模型高宽比 0.32 → 约 **33°**）**可以走上去**；
2. 单个碎石堆只有 3.07m 高，玩家爬上去再从另一侧下来，**等于穿过了**，堵不住；
3. 把 Y 拉高到坡度超 45° 也没用 —— 因为玩家还有 **super jump（≈5.81m）**，任何低于 5.81m 的顶面都能直接跳上去，逐级跳能翻过整座山。

所以「堵死」只能靠**竖直面**：坡度 90° 的墙，无论多矮都爬不上（`slopeLimit` 对竖直面无效），但要防跳就必须**高过 5.81m**。而如果用不可见的盒子去挡，就退回用户已经否决的「撞空气」。

**解法**：把 Large 堆拉伸成「18m 宽 × 6.75m 高」的墙体形状（这本身就是用户要的「整面墙塌下来」），碰撞用一个**比可见轮廓小 0.3m** 的 BoxCollider：
- 玩家永远先碰到比它更外面的**可见碎石** → 不会撞空气（误差 0.3m，肉眼看不出）；
- 盒顶 6.45m > super jump 5.81m → 跳不上去；
- 盒是竖直四面 → 爬不上去；
- Medium / Small 纯装饰且无碰撞体 → 不产生任何可站立跳板。

### 6.2 规则（照抄进实现）

| 规则 | 值 |
|---|---|
| 内缩量（世界米，四周 + 顶面） | **0.30m** |
| 底面额外下探（埋进地板） | **0.50m** |
| 盒顶高度下限 | 地面 + **6.00m**（= −12096.1） |
| 允许有碰撞体的对象 | **仅 Large**（Medium/Small 一律无 Collider） |
| 必须有碰撞体的对象 | **Large，且只有它** |
| 反例（禁止） | 任何高度 < 6.0m 的可站立顶面；任何 `isTrigger = true` 的阻挡体 |

### 6.3 预期数值（用来对照实测）

| 量 | 算式 | 期望值 |
|---|---|---|
| Large 拉伸后 X 宽 | 9.603 × 1.875 | 18.01 m |
| Large 拉伸后 Y 高 | 3.069 × 2.2 | 6.75 m |
| 可见顶点 | −12102.1 + 6.75 | **−12095.35** |
| 盒顶 | 可见顶点 − 0.30 | **≈ −12095.65**（6.45m） |
| 盒底 | 地面 − 0.50 | −12102.60 |

---

## 7. 验证（照做，别猜）

### 7.1 白班堵死网格（A1 / A2）

```csharp
Physics.SyncTransforms();                       // ← 必须
int mk = ~((1 << 9) | (1 << 2));                // 排除 Night(9) 和 IgnoreRaycast(2)
var sb = new System.Text.StringBuilder();
for (float z = 38f; z <= 50f; z += 2f) {
    sb.Append("z" + (int)z + " ");
    for (float x = -9f; x <= 8f; x += 1f) {
        bool free = Physics.OverlapCapsule(
            new Vector3(x, -12101.7f, z),
            new Vector3(x, -12100.4f, z),
            0.32f, mk).Length == 0;
        sb.Append(free ? "." : "#");
    }
    sb.Append("|\n");
}
return sb.ToString();
```

**合格**：`z42` 与 `z44` 两行**全部是 `#`**（18 个 `#`，一个 `.` 都不许有）；`z38` 行应有连续 `.`（说明没有提前挡住玩家）。

### 7.2 夜班可通（A3 / A7）

同一张网格，换夜层高度与掩码：

```csharp
int mk = ~((1 << 8) | (1 << 2));                // 排除 Day(8)
// y 取夜层：−11997.0 附近，胶囊底 −11996.6 / 顶 −11995.3
```

**合格**：`z42` / `z44` 行存在**连续 `.` 通路**（从左到右能走通）。

### 7.3 屏障顶高度（A4）

```csharp
Physics.SyncTransforms();
float top = float.MinValue;
foreach (var c in Object.FindObjectsOfType<Collider>())
    if (c.enabled && c.gameObject.layer == 8)
        top = Mathf.Max(top, c.bounds.max.y);
return "topmostDayCollider=" + top.ToString("F2") + "  need>=-12096.10  clearance=" + (top + 12102.1f).ToString("F2") + "m";
```

**合格**：`clearance ≥ 6.00`（m）。注意这个值会被场景里**其他白班碰撞体**抬高（吊车、屋顶），所以同时用 §6.3 的盒顶值单独断言一次更准确。

### 7.4 视觉截图（A5，**这一步不能省**）

上一轮最大的教训就是只测物理不看画面 —— 物理说「堵死」时，玩家看到的可能是半透明桁架加一堵空气墙。

```csharp
GameObject tmp = new GameObject("SC");
Camera c = tmp.AddComponent<Camera>();
c.transform.position = new Vector3(-0.9f, -12099.9f, 56f);          // 门内侧，玩家视角
c.transform.LookAt(new Vector3(-0.9f, -12101.2f, 43f));
c.fieldOfView = 70f;
c.cullingMask = 256;                                                 // 只画 Day 层(8)
c.clearFlags = CameraClearFlags.SolidColor;
c.backgroundColor = new Color(0.1f, 0.1f, 0.13f);
RenderTexture rt = new RenderTexture(960, 600, 24);
c.targetTexture = rt; c.Render();
RenderTexture.active = rt;
var tx = new Texture2D(960, 600, TextureFormat.RGB24, false);
tx.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
tx.Apply();
RenderTexture.active = null;
string p = System.IO.Path.Combine(
    System.Environment.GetEnvironmentVariable("TEMP"), "factory_collapse.png");
System.IO.File.WriteAllBytes(p, tx.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(tmp);
return p;
```

然后用 `read_image` 看这张图。**判定**：画面里应看到**填满走廊宽、高度接近厂房 2/3 的混凝土碎石墙**；看不到大体量障碍 = 没做完；看到碎石却「撞在碎石外面一截」= 内缩量给大了。

再补一张斜侧视角（`position = (7f, −12098f, 52f)`，看 x 方向覆盖）确认没有侧缝。

### 7.5 场景文件确认（绕过不可靠的 MCP）

MCP 的 `execute_code` 会**无声失败**（返回 `null` 或 `{"success":false}`，但操作已部分生效）。最终确认直接读场景文件：

```powershell
Select-String -Path "Assets/Scenes/Factory.unity" -Pattern "CollapseWall|CollapseCore"   # 期望 0 次
Select-String -Path "Assets/Scenes/Factory.unity" -Pattern "RubbleHeap_"                  # 期望 ≥3 次
```

⚠️ **`git diff` 在这里是瞎的**（见 §8.4）。要判断场景是否被改过，用文件 SHA256 或 LFS 对象对比，不要用 `git diff`。

---

## 8. 五个坑（都踩过）

### 8.1 `Physics.autoSyncTransforms = False`（本项目实测值）

**这是本任务反复失败的头号原因。** 改完 transform 后碰撞体不立即更新，此时读 `Collider.bounds` / 做 `Physics.Overlap*` 拿到的是**旧数据**。症状：石头放大 2.3 倍，bounds 纹丝不动，于是你去补一个根本不存在的缝。

**规则：每次改完几何，显式 `Physics.SyncTransforms()` 再测量。**

### 8.2 `mcp__unity__execute_code` 会无声失败

经常返回 `null` 或 `{"success":false}`，但操作**有时已经部分生效**；也曾出现「以为删掉了、实际什么都没做」。

**规则**：① 每次改动后用**独立的一次调用**验证；② 关键节点直接读场景文件确认；③ 加失败重试包装：

```js
async function ux(code, tries = 10) {
  for (let i = 0; i < tries; i++) {
    try {
      const r = await tools["mcp__unity__execute_code"]({ action: "execute", code });
      if (r?.structuredContent?.success) return r.structuredContent.data?.result;
    } catch (e) {}
    await new Promise(r => setTimeout(r, 1500));
  }
  return "__FAIL__";
}
```

工具名也会瞬时消失（`tools.X is not a function`）—— 重试即可。

### 8.3 对象名可能不在场景 YAML 里

**预制件实例不把名字写进场景文件**（名字来自源预制件，或只作为 `m_Modifications` 里的覆写值）。实测：grep `Crane01_2` 在 `Factory.unity` 里 **0 次**，但吊车确实存在（场景里能看到 `Crane01_Wires04 (2)`、`Crane01_Rail4 (1)` 这类名字覆写）。同理 `[时空差异]` 被写成 `"\u65F6\u7A7A\u5DEE\u5F02]"`。

**规则：查对象存在性用 `gameobject-find` / `GameObject.Find`，不要用文本 grep 下结论。**

### 8.4 `git diff` 看不到场景改动（Git LFS）

`.gitattributes` L2–L3：`*.prefab` / `*.unity` 都是 `filter=lfs diff=lfs merge=lfs`。

- 仓库里存的是 LFS 指针，`git diff` 走 LFS driver，输出为空 —— **即使文件真的变了**；
- `git status` 又会因为 stat 缓存把没变的文件报成 ` M`（假信号）；
- 实测：`HEAD:Assets/Scenes/Factory.unity` 的 LFS 对象 **1,519,273 B / 38,380 行**，而磁盘工作副本 **1,467,016 B / 37,130 行**，SHA256 不同 —— 即工作副本**确实与 HEAD 不一致**，但 `git diff --numstat` 什么都不显示。

**规则**：判断场景/预制件是否被改，用 `(Get-FileHash … -Algorithm SHA256).Hash` 或直接读文件，不要信 `git diff`。动工前若想有干净基线，先让用户决定是否提交。

### 8.5 中文在终端命令里会吞输出

在 PowerShell 里把中文写进命令行参数（尤其配合 `Select-String -Pattern`）时，输出常常整段消失、命令看起来「跑了但什么都没有」。**规则**：终端命令只用 ASCII；中文匹配交给 `grep` 工具或写成 `.ps1` 文件再执行。

---

## 9. 待拍板（我没替你决定，施工前请先答）

| # | 问题 | 我的建议 | 影响 |
|---|---|---|---|
| Q1 | **super jump 是否要防？** 若玩家在工厂一定拿不到 `PlayerGear.HasSuperJump`，屏障可降到 4.8m 高（碎石堆只拉伸 1.56×），视觉更自然 | **按要防做（6.75m）** —— 最坏情况更安全，且「整面墙塌下来」本来就要高 | 决定 §5 步骤 4 的 `scale.y`：2.2 vs 1.56 |
| Q2 | **Medium / Small 要不要也给碰撞？** 给了更像「一堆碎石」，但会在 <6m 处产生可站立顶面，成为 super jump 跳板 | **不给**（纯装饰） | 决定 §6.2 的「仅 Large」规则 |
| Q3 | **`Rockfall/` 目录现在删还是留档？** 用户已表态「删」，但它是 10MB 的 CC0 岩壁素材 | **删**（用户已定），若要留档先 `git mv` 到 `Assets/Art/_archive/` | 涉及 `Assets/Art/Worlds/Factory/Rockfall/`（5 文件 + 2 meta，约 10MB） |
| Q4 | **`Factory1Wall01` 是否删？** 用户说「必要时也可删」 | **保留** —— 本次不使用它，删了可能影响别处 | 场景中该预制件实例 |
| Q5 | **32k 三角面**（三件合计）放进一个封堵体，是否接受？ | 接受（厂房场景已有大量预制件） | 性能 |

---

## 10. 文件清单

### 要新建

| 路径 | 内容 |
|---|---|
| `Assets/Art/Worlds/Factory/Collapse/Models/rubble-heap-large.glb` | 源模型（复制自 §3.1） |
| `Assets/Art/Worlds/Factory/Collapse/Models/rubble-heap-medium.glb` | 同上 |
| `Assets/Art/Worlds/Factory/Collapse/Models/rubble-heap-small.glb` | 同上 |
| `Assets/Art/Worlds/Factory/Collapse/Prefabs/RubbleHeap_Large.prefab` | 含 BoxCollider（步骤 5） |
| `Assets/Art/Worlds/Factory/Collapse/Prefabs/RubbleHeap_Medium.prefab` | 无碰撞 |
| `Assets/Art/Worlds/Factory/Collapse/Prefabs/RubbleHeap_Small.prefab` | 无碰撞 |
| （Unity 自动）`Collapse/Models/` 下各 glb 的 `.meta`、导入产物 | 不要手改 |

### 要修改

| 路径 | 改动 |
|---|---|
| `Assets/Scenes/Factory.unity` | 删 `CollapseWall` / `CollapseCore`；在 `Day/[时空差异]` 下加 3 个碎石堆实例。**这是 LFS 文件** |
| `Docs/ASSET-SOURCING.md` | 追加 §2.7 记录 tevy CC0 来源与落位（施工完成后写） |

### 要删除

| 路径 | 说明 |
|---|---|
| `Assets/Art/Worlds/Factory/Rockfall/` | 5 文件 + 2 meta，约 10MB，场景未引用（用户已定删） |
| 场景内 `CollapseWall`（fileID 695006614） | 位置/朝向错误 |
| 场景内 `CollapseCore`（fileID 224775706） | 隐形碰撞体 |

### 不要碰

| 路径 | 原因 |
|---|---|
| `Assets/Scripts/World/FactoryShiftController.cs` | 昼夜逻辑正确，本任务零代码改动 |
| `Assets/Scripts/World/ShiftGate.cs` | 同上 |
| `Assets/Prefab/player.prefab` | 若真要改 `slopeLimit` 等于改关卡设计，先拍板 |
| `Assets/Scenes/Factory.unity` 里的 `Day` / `排班中枢` / 夜层预制件实例 | 昼夜双层结构，动了会破坏 A3/A7 |

---

## 11. 最短路径（TL;DR）

1. 确认 `%TEMP%\thr\final\*.glb` 三个文件还在；
2. FYP 编辑器连上 MCP（`mcpforunity://instances` 显示 `FYP@…`）；
3. 三个 glb → `Assets/Art/Worlds/Factory/Collapse/Models/` → refresh(scope all)；
4. 删 `CollapseWall` + `CollapseCore`；
5. 三个模型各存一个预制件；
6. Large 摆 `scale=(1.875,2.2,1.0)`、`rotY=0`、底面贴地、XZ=(−0.8, 44.0)；
7. Large 加 BoxCollider：内缩 0.30m、底面下探 0.50m，断言盒顶 ≥ −12096.1；
8. Medium（`rotY=18°`）、Small（`rotY=−25°`）叠在顶面，**不加碰撞**；
9. 跑 §7.1 / §7.2 / §7.3；
10. **截图看画面**（§7.4）——别跳；
11. 保存场景，**不提交**。