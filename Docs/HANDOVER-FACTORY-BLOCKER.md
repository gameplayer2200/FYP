# 交接：工厂吊车区封路（Factory.unity）

> 写给下一个会话的 agent。**先读这份，不要重新摸索。**
> 生成时间：本会话结束时 · 工作目录 `C:\Users\xiaoming\Downloads\FYP` · 分支 `main`

---

## 1. 任务是什么

用户原话，按时间顺序：

1. `我希望Crane01_2附近的路被挡住`
2. `不是用那种简陋的多物品挡住，而是一个巨大物件直接挡住，像是被掩埋了一样`
3. `找不到就去网上下载合适的` → `素材要网上免费可下载声明使用的`
4. `你位置放错了，根本没有堵住路`
5. `死路，切换到没有被挡住的夜晚才能过去`
6. `需要完全把路挡住，不能留下可以通过的路径`
7. `你自己测试，挡路效果不好`
8. `厂房整面墙塌下来（推荐）` ← 用户从三个方案里选了这个

**验收标准**：
- 白天：吊车区（z≈42~44）**完全走不通**，任何 x 位置都不能过；
- 夜晚：同一 XZ **可以正常通过**；
- 观感：**巨大物件**塌在通道上，不是小杂物堆，不是低矮土坡；
- 用**场景现有资产**（用户明确偏好），不要自制丑陋多边形。

---

## 2. 硬约束（违反会白干）

| 约束 | 值 | 说明 |
|---|---|---|
| **不提交** | — | 用户说「先不提交」。**不要 commit** |
| **昼夜物理解耦** | Day y≈−12102 / Night y≈−12002 | 两层相差 ~100m，靠 Y 轴隔离，不是靠 SetActive |
| **玩家爬坡极限** | `slopeLimit = 45°` | 任何可站立面**倾角必须 > 45°**，否则玩家长上去 |
| **玩家台阶** | `stepOffset = 0.30m` | 单级台阶低于 0.3m 可直接迈过 |
| **地板范围** | x ∈ [−9.8, 8.2] | 中心 −0.8，宽 18m。**超出这个范围的摆放都在墙外，无效** |
| **净高** | 9.53m | 屋顶 y = −12092.57，地面 y = −12102.1 |
| **层掩码** | 排除 9(Night) 和 2(IgnoreRaycast) | `~((1<<9)|(1<<2))`。用 `~0` 会打到地底夜层地板，全部误判为"堵" |

---

## 3. 两个必踩的坑（我已经踩过，别再踩）

### 3.1 `Physics.autoSyncTransforms = False`（本项目实测值）

**这是本任务反复失败的头号原因。**

改完 transform 后，**碰撞体不会立即更新**。此时读 `Collider.bounds` 或做 `Physics.Overlap*`，拿到的是**旧数据**。

症状：你把石头放大 2.3 倍，bounds 却纹丝不动；你以为有缝，反复去补一个根本不存在的缝。

**规则：每次改完几何，必须显式调用 `Physics.SyncTransforms()` 再测量。**

```csharp
Physics.SyncTransforms();          // ← 少了这行，后面全是幻觉
Renderer r = go.GetComponentInChildren<Renderer>(true);
Bounds b = r.bounds;               // 现在才是真的
```

### 3.2 `mcp__unity__execute_code` 会无声失败

它经常返回 `null` 或 `{"success":false}`，但**操作有时已经部分生效**。

更坑的是：我一度以为删掉了岩体、建好了梁，实际场景文件里什么都没有——**直到我直接读 `.unity` 文件才发现**。

**规则**：
- 每次改动后，用**独立的一次调用**验证状态，不要相信同一个脚本的返回值；
- 关键节点**直接读场景文件**（见 §7 的 YAML 解析法）做最终确认；
- 加失败重试包装：

```js
async function ux(code, tries=10){
  for (let i=0;i<tries;i++){
    try {
      const r = await tools["mcp__unity__execute_code"]({ action:"execute", code });
      if (r?.structuredContent?.success) return r.structuredContent.data?.result;
    } catch(e){}
    await new Promise(r => setTimeout(r, 1500));
  }
  return "__FAIL__";
}
```

工具名也会瞬时消失（`tools.mcp__unity__manage_camera is not a function`）——重试即可。

---

## 4. 关键实测数据（省你重新测量）

### 4.1 工厂几何

```
地面 y        = -12102.1   （Factory1Floor03）
屋顶 y        = -12092.57  （净高 9.53m）
地板 x 范围   = [-9.8, 8.2]（宽 18m，中心 x=-0.8）
门            anywhere-door-Factory-A @ (-0.6, -12102.0, 58.9)
吊车          Crane01_2 @ (-0.84, -12101.89, 42.99)
              包围盒 x[-6.6, 5.0] z[41.3, 44.6]  ← x 方向不连续，挡不住路
```

### 4.2 白天通行图（已删岩体，当前基线）

```
x = -9 ......... 8
z38 #######......#####
z40 ###.......#...#..#
z42 ####......##.#####
z44 ####..#.#.##.#####
z46 #.............####
z48 #.....##......####
```
`.  = 可走   # = 阻挡`

注意 z46/z48 几乎全是通点——**玩家可以贴着吊车北侧绕过去**，所以只堵 z=43 一条横截面没用，必须堵住 z≈41~46 这一整片。

### 4.3 场景里可用的实心大件

| 对象名 | 尺寸 (x,y,z) | 位置 | 备注 |
|---|---|---|---|
| **`Factory1Wall01`** | **18.0 × 9.9 × 2.2** | (8, −12102, 95) | **用户指定用它**，实心墙，尺寸正好等于走廊宽 |
| `Factory1RoofBase01 (4)` | 17.6 × 2.4 × 0.5 | (−0.8, −12093.8, 40.7) | ⚠️ **镂空钢桁架**，只有骨架没有面，**不要用**（我踩过） |
| `Factory2Columns01` | 12.0 × 4.3 × 0.7 | 多个 | 厂房立柱 |
| `Factory1Roof01` | 19.6 × 0.4 × 18.0 | (9, −12093, 23) | 屋顶板 |

### 4.4 `Factory1Wall01` 的枢轴坑

它的网格**局部中心是 (−9.0, 5.0, 1.1)**，枢轴在**墙脚一端**，不在中心。

按"物体位置 = 世界中心"摆放会整体偏 9m。正确做法：

```csharp
// 想让墙的世界中心落在 target 时：
// pos = target - R * localCenter
```

实测参考：设 `position=(−2.1, −12102.2, 34)` + `rotation=identity` → 世界中心落在 `(−1.0, −12097.3, 43.0)`，尺寸 `18.0 × 9.9 × 2.2`（正确横跨走廊）。

---

## 5. 当前场景状态（重要：是脏的）

`Assets/Scenes/Factory.unity`（1.40 MB，已保存，git LFS 跟踪）

场景里**残留两个我造的物体，都必须清理**：

| 对象 | 组件 | 状态 |
|---|---|---|
| `CollapseWall` | Transform + MeshRenderer + MeshFilter + **MeshCollider** | 位置/朝向**不对**，挡不住路 |
| `CollapseCore` | Transform + BoxCollider（Renderer 已移除） | **不可见方块**，玩家撞空气。必须删 |

两者都是 `layer = 8`（Day）。

**已确认删除干净**：`Rockfall_Blocker` / `_Mid` / `_Right` / `Rockfall_Seal` / 所有 `CollapseBeam_*` —— 场景文件里 0 次。

**建议第一步**：删掉 `CollapseWall` 和 `CollapseCore`，从零开始摆。

---

## 6. 推荐做法（用户已选方案）

用 `Factory1Wall01`（18×9.9×2.2m 实心墙）**横倒**在 z≈42~44 通道上，表现为厂房整面墙塌下来。

要点：

1. **横跨方向**：墙的长边（本地上 18m）要沿世界 **X 轴**铺开，即 `rotation = identity`（不要绕 Y 转 90°，那就顺着走廊了）；
2. **高度**：墙高 9.9m ≈ 净高 9.53m，会顶到天花板——**这正是想要的"完全封死"效果**，稍矮一点（比如 scale.y=0.95）避免穿顶；
3. **倾角**：如果要做出"倒下"的倾斜感，绕 **X 轴**（`rotation.x`）倾斜，**不要绕 Z 轴**（绕 Z 会把 17.6m 长边转到垂直方向，直接穿出屋顶——我踩过）；
4. 加 `BoxCollider` 或 `MeshCollider`（MeshCollider 更贴合，但要用 `convex` 或直接非凸静态也行）；
5. 挂到 `Day/[时空差异]` 下，与既有 `封路柜_*` 一致；
6. layer 保持 **8**。

**视觉增强建议**（让"塌下来"可信）：
- 在墙脚加一点既有 `Debris01_*` 碎石（场景里很多，z=30/47 附近都有）；
- 保留墙顶与天花板之间的缝隙用其他碎块补，但**碰撞必须靠主墙**；
- 可以让另一面墙（`Factory1Wall01 (1)`）以不同角度斜靠，形成层叠感。

---

## 7. 验证方法（照做，别猜）

### 7.1 物理封堵验证

```csharp
Physics.SyncTransforms();                       // ← 必须
int mk = ~((1 << 9) | (1 << 2));                // 排除 Night 和 IgnoreRaycast
string s = "";
float z = 38f;
while (z <= 50f) {
  s += "z" + (int)z + " ";
  float x = -9f;
  while (x <= 8f) {
    bool free = Physics.OverlapCapsule(
      new Vector3(x, -12101.7f, z),
      new Vector3(x, -12100.4f, z),
      0.32f, mk).Length == 0;
    s += free ? "." : "#";
    x += 1f;
  }
  s += "|";
  z += 2f;
}
return s;
```

**白天合格标准**：z=42 和 z=44 两行**全部为 `#`**（x=−9..8 一个点都没有）。

### 7.2 夜晚可通验证

同样的网格，但换成夜层：`y = −12001.5 / −12000.2`，掩码 `~((1<<8)|(1<<2))`（排除 **Day 层 8**）。

**合格标准**：z=42/44 行有连续 `.` 通路。

### 7.3 视觉验证（**这一步不能省**）

我最大的教训就是**只测物理不看画面**——物理显示"堵死"时，玩家看到的可能是一根半透明桁架加一堵空气墙。

渲染一张第一人称视角：

```csharp
GameObject tmp = new GameObject("SC");
Camera c = tmp.AddComponent<Camera>();
c.transform.position = new Vector3(-0.9f, -12099.9f, 56f);
c.transform.LookAt(new Vector3(-0.9f, -12101.2f, 43f));
c.fieldOfView = 70f;
c.cullingMask = 256;                    // 只画 Day 层(8)
c.clearFlags = CameraClearFlags.SolidColor;
c.backgroundColor = new Color(0.1f, 0.1f, 0.13f);
RenderTexture rt = new RenderTexture(960, 600, 24);
c.targetTexture = rt;
c.Render();
RenderTexture.active = rt;
Texture2D tx = new Texture2D(960, 600, TextureFormat.RGB24, false);
tx.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
tx.Apply();
RenderTexture.active = null;
string p = System.IO.Path.Combine(
  System.Environment.GetEnvironmentVariable("TEMP"), "view.png");
System.IO.File.WriteAllBytes(p, tx.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(tmp);
return p;
```

然后 `read_image` 看这张图。**图里看不到大体量障碍 = 没做完。**

### 7.4 最终确认（绕过不可靠的 MCP）

```js
const fs = await import("node:fs");
const sc = fs.readFileSync("C:\\Users\\xiaoming\\Downloads\\FYP\\Assets\\Scenes\\Factory.unity", "utf8");
// 按 "--- !u!" 切块，找 m_Name，读 m_LocalPosition / m_Layer / m_Father
```

场景是 git LFS 文件，`git diff` 只看得到指针，**必须直接读文件内容**。

---

## 8. 用户已否定的方案（别再提）

| 方案 | 为什么被否 |
|---|---|
| 一堆小杂物挡路 | 「简陋的多物品挡住」——用户明确不要 |
| `rock_face_01` 岩体（Poly Haven CC0） | 压扁成 4m 高的平台，像土坡不像塌落物 |
| `Factory1RoofBase01` 屋顶梁 | **镂空桁架**，只有骨架没面，看不见也不挡路 |
| 不可见 Cube 挡板 | 玩家撞空气，比杂物更糟 |
| 外部素材下载 | 用户最终选了"用场景现有资产" |

---

## 9. 相关文件

| 路径 | 状态 |
|---|---|
| `Assets/Scenes/Factory.unity` | **已修改未提交**，含上述两个残留物体 |
| `Assets/Art/Worlds/Factory/Rockfall/` | 岩体素材（gltf + 3 张贴图），**目前场景未引用**，可保留可删 |
| `Docs/ASSET-SOURCING.md` | 已记录岩体来源与落位表（含 §2.6 和两个坑的教训） |
| `Assets/Scripts/World/FactoryTimeSwap.cs` | **不要改**，昼夜逻辑正确 |

其他未提交改动（与本任务无关）：`AGENTS.md`、`InventoryUI.cs`、`Crosshair.cs`、`PlayerGear.cs`、`EmfDetector.cs`、`Flashlight.cs`、`HeldItem.cs`、`OrderTerminal.cs`、`PowerWire.cs`。

未跟踪新文件：`ScanHighlighter.cs`、`ScanHighlight.shader`、`StaticStateAudit.cs`（都是本次会话之外的既有工作）。

---

## 10. 下一步建议

1. 删掉 `CollapseWall`、`CollapseCore`；
2. 从 `Factory1Wall01` 复制一面墙，按 §6 摆到 (−1, −12097, 43)，`rotation = identity`，加碰撞体；
3. 按 §7.1 验白天堵死；
4. 按 §7.2 验夜晚可通；
5. **按 §7.3 渲染看画面**——这是之前一直漏掉的一步；
6. 满意后保存场景，**不要提交**。

如果 MCP 工具持续不稳定，备选方案是让用户在 Unity Inspector 里手动拖：目标数值已经在 §4.4 给出。