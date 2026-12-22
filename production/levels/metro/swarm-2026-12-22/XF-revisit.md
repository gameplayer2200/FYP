# XF-revisit · 第二次进站审计：穿门回实验室再进 Metro，各组件状态是否复位

> 审计员：M1-mechanics · 任务 t11 · 2026-12-22 · **只读**（未改任何文件；未进 Play；全部结论来自代码与场景序列化值）
> 服务对象：`XF-final.md` §4 **Q1**（第二次进站的 Metro 是什么）及其依赖项：P1-4 街机备用电容「本次进站」复位钩子 · Q5=B AFTERIMAGE 第二次进站落地 · P2-4 风险分级重访梯度 · canon §5 TH-005「Metro 复明」重复计数 · X2 §7「每次穿门都在给 AFTERIMAGE 计数」· V-5 门口暂存。
> 术语按 `GLOSSARY.md`。证据缩写：`文件:行`（`Assets/Scripts/` 下省略前缀）；场景值 `Metro.unity:行`。

---

## 0. 直接回答 Q1

**穿门回实验室不会复位 Metro 的任何玩法状态；再推门进站 = 回到离开那一刻的站，唯一重武装的是撤离窗口。** 两条复位路径都不经过穿门：

| 路径 | 何时跑 | 复位什么 | 穿门时是否跑 |
|---|---|---|---|
| `WorldStreamer.NotifyCrossed` | `PortalWindow.TryCross` 成功 / 读档落位 | **不复位任何东西**：只写 `currentWorld`、`graphDirty`、0.5 s 静默窗、`WorldPresence.SetCurrent`、`WorldAudioGate.Sync`（`WorldStreamer.cs:342-349`；调用点 `PortalWindow.cs:684`、`GameFlow.cs:260`） | ✅ 跑，但只是登记 |
| `WorldStreamer.ResetSession` | 仅 `GameFlow.OnSceneLoaded` 且 `LoadSceneMode.Single`（读档 / 新游戏 / 回主菜单 / 编辑器直开时瘫倒）（`GameFlow.cs:300-306`、`WorldStreamer.Session.cs:47-82`） | 装卸器账目 + `homeWorld/currentWorld`；随后的 `ResetSessionStatics` 复位 `ExtractionClock / Tension / Glitch / EmfStorm / FloodedLoopState`（`GameFlow.cs:357-365`） | ❌ 不跑（穿门是 Additive 常驻，无 Single 装载） |
| `WorldStreamer.HandleCollapseBackHome` | 瘫倒重启且传送回了实验室 | 同 NotifyCrossed，只改登记（`:353-360`） | — |

Metro 是 `ChainWorlds` 常驻（`WorldStreamer.cs:113-119`），开局装完永不卸载（`:449, :740`），所以 **Metro 场景里的每个实例字段与 `MetroBlackout.PowerRestored` 这个静态快照都活到整场景切换为止**。由此：

- 第一次进站**复明后**离开 → 第二次进站是一座**全亮、无谜题、无暗影、无末班、无幽灵进站 / 风暴、无值班播报、街机代币已兑完**的空站（只剩 03:15 报时的余量、归途敲击、继电柱接地、充电桩、未被拿走的拾取物）。XF-final Q1=B 的「空站」**成立**。
- 第一次进站**停电中**离开（提前回室 / 实验室开局下瘫倒）→ 第二次进站是**停电进度的延续**：已熄的灯不亮回来、90 s 计时器接着走、耗电立刻恢复、暗影门槛不变。这是更苛刻的一态，且**没有播报提示**。

**顺带发现（P0 级，影响第一次进站）**：末班冲刺的拾取触发已断——`MetroLastTrainRush.Update` 等 `carriageSpecimen == null`（`MetroLastTrainRush.cs:50`，注释「拾取后会 Destroy」），但 `SpecimenPickup.Interact` 自 2026-12-16 起改为 `SetActive(false)` 不销毁（`SpecimenPickup.cs:60-61`；`Inventory.AddSpecimen` 保留 source 以便丢出放回，`Inventory.cs:166-177`）。隐藏不等于 null → **真实游玩里拾取软盘不会触发冲刺，末班进站随之不会发生**；PT 用 `rush.TriggerNow()` 直驱（`MetroSceneDev.Tests.cs:182-189`），所以验收全过。详见 §3。

---

## 1. 状态表

列：第一次进站末态 → 穿门回实验室时发生什么 → 第二次进站初态 → 是否复位 → 证据。「未找到复位路径」= 在该组件与全局 grep 里都没有把它恢复初值的代码（搜索方法见附录）。

| 组件 / 字段 | 第一次进站末态 | 穿门回实验室时 | 第二次进站初态 | 复位？ | 证据 |
|---|---|---|---|---|---|
| **WorldStreamer** `currentWorld` / 常驻名单 / 账目 | Metro 常驻、已激活 | `NotifyCrossed("SpecimenLab")`：改登记、静默 0.5 s、HUD / 音频切回 | `NotifyCrossed("Metro")`：同上；无装载 / 卸载 / 激活 | 不需要（账目无状态可复） | `WorldStreamer.cs:113-119, 342-349, 449, 740`；`PortalWindow.cs:682-694` |
| **MetroBlackout** `killedCount` / `timer` / `restored` / 静态 `PowerRestored` | 停电中：killed 0–4、timer 0–90；复明后：`restored=true`、`killedCount=0`、`PowerRestored=true` | `PlayerInZone=false` → `SetDrain(0)` 后 `return`（`:125-130`）；**timer 不走、killedCount 保留、restored 不变** | 停电中：同末态，timer 接着走；复明后：`Update` 在 `if (restored) return` 早退，**永久全亮、零耗电** | **否**（只在 `OnDestroy` / Single 装载时 `ResetStaticState`，`:66-71, 95-98, 107-111`） | `MetroBlackout.cs:21, 113-152, 185-207` |
| MetroBlackout 环境耗电 | 1/s（暗 1.5）或 0（复明后） | 清零（`SetDrain(0f)`） | 停电中**第一帧即恢复**（`killedCount>0`）；复明后 0 | 否（按进度重算，不按新局） | `MetroBlackout.cs:145-151, 179-182` |
| **MetroLightController** `baseLit[]` | 与逻辑供电一致 | 不变 | 不变 | 否 | `MetroLightController.cs:30, 73-86` |
| **MetroShadowStalker** `manifest` / `moveTimer` / `hideTimer` / `blockHintShown` | 显形或隐藏，`blockHintShown` 可能已 true | `ShouldBeActive()` 为假 → `Banish(0f)`（隐藏、`hideTimer=0`）；`moveTimer` 保留 | 停电中且 killed≥2：≤18 s 内重新出没；复明后：永不出没（**例外见下行**）；`blockHintShown` 仍 true → 堵路提示不再弹 | **否** | `MetroShadowStalker.cs:66-73, 97-104, 194-199, 329-340` |
| MetroShadowStalker × 冲刺标记 | 若冲刺曾触发：`IsRushing` 真 | 离站 → `IsRushing` 假（含 `PlayerInZone`） | **`IsRushing` 又变真** → 复明后的空站里暗影可以出没、报时被压制 | 否（根源是 `triggered` 不复位） | `MetroLastTrainRush.cs:28`；`MetroShadowStalker.cs:197`；`MetroClockAnomaly.cs:100` |
| **MetroLastTrainRush** `triggered` | 未触发，或 true | `OnDisable` 不触发（世界不卸载）；`triggered` 不变 | 不变 | **否**（`OnDisable` 只停协程 / 清覆写 / 停警报，`:35-41`） | `MetroLastTrainRush.cs:24-28, 35-41, 43-51` |
| **MetroLastArrival** `Fired` / `Running` | 未发生，或 `Fired=true`、钟停 03:15 | 不变 | 不变：**末班进站本会话不再发生** | **否**（`OnDisable` 只 `Cleanup`，`:66-71`） | `MetroLastArrival.cs:55-57, 66-71, 73-87` |
| **MetroStationClock** 指针 | 平时 03:12；末班后停 03:15 | 不变 | 末班后的第二次进站**钟面是 03:15**（`OnEnable` 的回 03:12 不会再跑） | 否 | `MetroStationClock.cs:23-31, 82-87` |
| **MetroArcadeSnake** `rewardedThisVisit` / `sokobanBatteryBonusGiven` | 代币已兑 / 未兑；+30 已给 / 未给 | 不变 | 代币已兑 → 标签「本次代币已兑完」、再玩 80 分不吐币；+30 同理 | **否**（两者只在 `Awake` 归零，`:120-127`）→「每次进站 1 枚」实为「每次世界装载 1 枚」 | `MetroArcadeSnake.cs:95-99, 120-127, 158-159, 458-463, 501-520` |
| **MetroArcadeSokoban** 关卡 / 步数 | 任一 | 不变（`sokoban` 是 `readonly` 实例字段） | 进度保留；`StartNewGame` 只在开局 / R 时清 | 不需要（按局内语义） | `MetroArcadeSnake.cs:72`；`MetroArcadeSokoban.cs:137-143` |
| **MetroClockAnomaly** `spawnsThisVisit` / `nextIn` / `ResolvedCount` | 铜铃 0–2 枚；`nextIn` 0–210 | `Update` 早退（`!PlayerInZone`），`nextIn` **冻结** | `nextIn` 接着倒数（例：离站时剩 100 s → 再进站 100 s 后报时）；铜铃上限**不按进站重置** → 「每局最多 2 枚」实为「每次世界装载 2 枚」 | **否**（`nextIn=firstDelay` 只在 `OnEnable`，`:61-68`） | `MetroClockAnomaly.cs:40-52, 61-68, 98-107, 223-230` |
| **ExtractionClock / ExtractionTimer** `Armed` / `Remaining` / `locked` | 武装中，或已锁门 | 回实验室：`ExtractionClock.Reset()` + `Unlock()`（门恢复 E 可开）（`:81-89`） | `PlayerInZone` → **重新武装 600 s**；门可开；锁门状态清 | **是**（唯一复位的玩法状态） | `ExtractionTimer.cs:72-108`；`ExtractionClock.cs:21-45` |
| **SpecimenPickup**（软盘 #1 / 车厢软盘 / 磁带） | 拾取 → `SetActive(false)`，对象保留 | 不变 | **不回来**（只有整场景重载才重建） | 否（无重生路径；AGENTS §4「随世界重载重新出现」= 整场景 Single 重载，不是穿门） | `SpecimenPickup.cs:52-61`；`Inventory.cs:168-177, 404-409` |
| **ScrapPickup**（废料 / 代币 / 铜铃 / 相位核心） | 同上，`SetActive(false)` + 注销交互 | 不变 | 不回来；丢出时 `ReturnToWorld` 放回 | 否 | `ScrapPickup.cs:82-93, 120, 124-133`；`Inventory.cs:380, 395` |
| **ArchivePickup**（残档） | 不消费，可重读 | 不变 | 仍在原位；`ArchiveLog.read` 为内存静态 | 不需要；**已读集合不存档**（`ResetRead` 无游戏内调用） | `ArchivePickup.cs:48-64`；`ArchiveLog.cs:79-101` |
| **HeldItem**（手电 / 万用表） / **DroppedGearPickup** | 随身（`PlayerGear` 持有状态存档） | 随人走；瘫倒则 `PlayerDeathDrop` 在**倒地处**生成 `DroppedGearPickup` | 道具仍在身上；瘫倒掉落的躺在 Metro 原地（常驻 → 再进站可捡回；拾取即 `Destroy`） | 不需要 | `PlayerDeathDrop.cs:24-53`；`DroppedGearPickup.cs:151` |
| **PowerCabinet** `liveIndex` / `selectedIndex` / `HasUpstreamPower` | 带电线已定（Start 随机）、已选线、副闸已合 | 不变 | 不变：带电线同一根、`IsLive` 同一答案 | 否（`liveIndex` 只在 `Start`，`:41-48`） | `PowerCabinet.cs:28-32, 41-48, 76-79, 101-104` |
| **BreakerSwitch** `closed` / `enabled` | 合闸后 `closed=true, enabled=false` | 不变 | 不变（`OnEnable` 会再登记，但 `Interact` 对 closed 早退） | 否 | `BreakerSwitch.cs:18, 25-29, 32-38, 62-63` |
| **MetroSubBreaker** `closed` / 交互登记 | 合上后注销交互 | 不变 | 不变：副闸保持合闸、不可再交互 | 否 | `MetroSubBreaker.cs:30, 45-49, 63-76` |
| **MetroPoweredReveal** `Revealed` / 显形组 | 复明后 `Apply(true)`，拾取物可能已拿 | 不变 | 显形组保持启用；拿走的已拿，没拿的还在 | 否（`OnEnable` 的静态快照对齐只会保持 true） | `MetroPoweredReveal.cs:14, 21-25, 37-43` |
| **PowerLockedDoor**（车厢门） `opened` / `enabled` | 复明后 `opened=true, enabled=false`，阻挡碰撞已关 | 不变 | 车厢门保持敞开 | 否 | `PowerLockedDoor.cs:17, 41-49` |
| **RequiresPower / ChargeStation / MetroArcadeStatusLamp** | 复明后充电桩可用、灯条冷青 | 不变 | 同上 | 否（跟随 `PowerRestored` 静态） | `RequiresPower.cs:41-45`；`MetroArcadeStatusLamp.cs:21-40` |
| **MetroGuideController** 对话 / `metro_b9` | 对话随 `talking=false` 收起（离站 `CloseDialogue(true)`）；`metro_b9` 已读 | 自动收起并还原输入锁 | 台词按当前状态三选一（停电 / 复电 / 报时），无「进度」概念；`firstUnlockThisTalk` 不再弹「已收录」 | 不需要 | `MetroGuideController.cs:81-87, 151, 216-251` |
| **DutyBriefing** 值班播报 | 已播过 Metro | — | **不重播**（`played` 静态 HashSet，每世界每会话一次） | 否 | `DutyBriefing.cs:12, 38-47` |
| **MetroTrackHazard** `TaughtArrival` / `IsLive` / `Hits` / 接地区 | 教学已教 / 轨排带电 / 接地区已过期 | 接地区只按时间过期，与人在哪无关 | 教学标记保留；轨排带电与否随 `PowerRestored` | 否（`OnDisable` 才清接地区） | `MetroTrackHazard.cs:78-95, 97-118, 120-130` |
| **GhostArrivalEvent / EmfStormAnomaly / MetroKnockAnomaly** `nextIn` / `running` | 各自倒计时 | `Update` 早退（不在站），`nextIn` 冻结；进行中的协程继续到结束 | 复明后：幽灵 / 风暴永久停（`IsRestored` 早退）；停电中：接着倒数；敲击**任何时候都在**（只看门关 + 距离） | 否 | `GhostArrivalEvent.cs:29-30, 66-84`；`EmfStormAnomaly.cs:22-23, 44-63`；`MetroKnockAnomaly.cs:27-31, 83-98` |
| **ChalkTrail** `scared` | 逆行惊吓已触发一次 | 不变 | 不再触发 | 否 | `ChalkTrail.cs:23, 53-66` |
| **MetroHiddenAnomaly** `revealed` / `hintGiven` | 显形 / 已提示 | 不变 | 不变；未显形的仍在原地发青光 | 否 | `MetroHiddenAnomaly.cs:31-34, 83-98` |
| **MetroSignalRelay** `cooldownUntil` / `activationCount` | 冷却中 / 可用 | 时间照走（`Time.time` 基准） | 冷却已过、可用；计数保留 | 不需要 | `MetroSignalRelay.cs:39-51` |
| **GameFlow 自动存档** | — | 回实验室上升沿 → `SaveSystem.Write()`（`GameFlow.cs:220-224`）：存装备 / 点数 / 委托（含 `MetroPower` 事实）/ 图鉴 / 电量 / 落点（实验室门口）；**不存任何 Metro 内部状态** | 第二次进站与存档无关；但**读档**后：Metro 全新（Single 重载）而 `MetroPower` 事实仍在 → TH-002「恢复供电」显示已完成、站却是黑的 | 按规则（AGENTS §4「只存已落袋进度 + 实时处境」） | `GameFlow.cs:130-133, 220-224, 276-298`；`CoreSaveSections.cs:17, 31, 46`；`ContractSystem.cs:99-106` |
| **ContractSystem** `MetroPower` 事实 | 已置位 | 存档 | 不变；`NotifyFact` 幂等（位或），`RestoreAll` 有 `if (restored) return` → **重访不会重复计数** | 不需要 | `MetroBlackout.cs:187, 204`；`ContractSystem.cs:99-106` |

---

## 2. 「每次进站」类文案与代码的口径偏差（给 Q1=B 的改写清单）

| 文案位置 | 写的是 | 代码实际 |
|---|---|---|
| `MetroArcadeSnake.cs:52-54` 标签、`MetroArchiveTable.cs:32`（b7）、`gameplay-v2.md:208` | 代币「每次进站一次」 | `rewardedThisVisit` 只在 `Awake` 归零 → **每次世界装载一次**（常驻 = 每会话一次） |
| `MetroClockAnomaly.cs:10, 32`、`MetroArchiveTable.cs:33`（b7） | 铜铃「每次进站最多 2 次」 | `spawnsThisVisit` 从不复位 → 每会话 2 枚 |
| `MetroLastArrival.cs:54`、`gameplay-v2.md:179` | 末班进站「每局只发生一次」 | `Fired` 从不复位 → 每会话一次（且 §3 的断链让它连第一次都不会发生） |
| `MetroLastTrainRush` | 「末班车撤离冲刺」 | 同上，`triggered` 每会话一次 |
| `MetroShadowStalker.cs:9`、`canon.md:92` | 「全站复明后退散」 | 复明后退散 ✅；但若冲刺曾触发，`IsRushing` 在再次进站时变真 → **复明后也会出没** |

---

## 3. 顺带发现：末班冲刺的拾取触发已断（P0 级）

- `MetroLastTrainRush.cs:15` Tooltip：「拾取后会 Destroy，据此无侵入感知拾取」；`:50` `if (carriageSpecimen == null) TriggerNow();`
- 场景里 `carriageSpecimen` = `Specimen_软盘`（`Metro.unity:44938` → `:27742`），挂的是 `SpecimenPickup`（guid `681baf57…`，`:27789`；`SpecimenPickup.cs.meta:2`）
- `SpecimenPickup.Interact`：`AddSpecimen(arch, gameObject)` 后 **`gameObject.SetActive(false)`**，注释「不销毁：隐藏并记进物品栏，丢出时原样放回世界」（`SpecimenPickup.cs:52-61`）；`Inventory.AddSpecimen` 保留 `source` 引用（`Inventory.cs:166-177`）
- Unity 的假 null 只对已销毁对象成立；`SetActive(false)` 的对象 `!= null` → **`TriggerNow()` 在真实游玩里永远等不到**
- 验收 `PT_SolvePuzzle` 第 5 项直接 `rush.TriggerNow()`（`MetroSceneDev.Tests.cs:182-189`），`PT_Hazards` 第 10 项也是直驱 → 全过
- 后果链：无冲刺 → 无窗口压缩 → 无末班进站（`MetroLastArrival.Update` 要求 `rush.IsRushing`，`:84`）→ 无「列车已进站」→ 站钟永远不走 → 暗影冲刺返场永不发生。**v2 §5 的「峰 2」在真实游玩里不存在。** 这与重访无关，但它决定了第二次进站「末班已发生」这一行的前提本身不成立。
- 修法（任选）：`carriageSpecimen == null || !carriageSpecimen.activeSelf`（World 读 GameObject 状态，不碰 Content）；或 `SpecimenPickup` 拾取时广播事件由 `MetroLastTrainRush` 订阅（Content → World 方向合法）。

---

## 4. 第二次进站的玩家体验推演

### 4.1 情形甲：第一次进站已复明（TH-002 完成 / 半完成）后离开

推门进站：**灯全亮**（`restored=true` 早退），没有值班播报（`played` 含 Metro），没有渐熄、没有耗电、没有幽灵进站 / 风暴（`IsRestored` 早退），暗影退散。站钟若经历过末班会停在 03:15（现实里末班没发生过，见 §3，所以还是 03:12）。归途门西侧街机能进，但标签写「本次代币已兑完」；推箱子若没通完还能玩，通了就什么都没有。安全岛上的继电柱是接地模式（−8 电换 15 s 横穿轨排），轨排带电、过轨板依旧是唯一通道——但没有理由过轨：车厢门敞开着，车厢里的软盘若拿过就没了；复明显形的信号灯核心 / 绝缘子若拿过也没了。充电桩可用（而电量无处可花）。03:15 报时若 `nextIn` 还有余量会响一两次（铜铃看 `spawnsThisVisit`），但若冲刺曾触发则被 `IsRushing` 压制、且暗影会在这座亮着的站里出没。撤离窗口**静默重武装 600 s**（播报不重播；HUD 只有开着任务提示板才看得见），倒计时归零同样锁门——复明后没耗电，只能踩轨自残（M1 牙级 3 的软锁在第二次进站原样存在）。归途敲击还会偶尔响。**一句话：一座亮着、安静、什么都不缺也什么都没有的站，唯一的压力是一个看不见的 10 分钟倒计时。**

### 4.2 情形乙：第一次进站停电中离开（提前回室充电 / 放东西；或实验室开局下瘫倒——瘫倒只传送不清站）

以 4:00 离开、2 组灯已熄、计时器 60 s 为例：推门进站**第一帧**环境耗电恢复 1/s（最近灯组已熄 → 1.5/s），**30 秒后第三组灯在玩家脚下熄灭**，没有任何「欢迎回来」的缓冲；暗影（门槛 2 组）≤18 s 内重新出没，第四组熄后开始堵路，但「它站在路中间」的提示因 `blockHintShown` 已 true 不再弹。若黄线教学已在第一次进站教过，下一次幽灵进站峰值直接扣 25。街机仍是「没电」。撤离窗口重武装 600 s——比第一次进站宽松，可是站比第一次更黑。瘫倒过的玩家还要先去倒地处捡回手电 / 万用表（`DroppedGearPickup` 留在原地），电量 30。**一句话：更黑、更狠、没有任何提示的「继续」，窗口却像新的一局一样大方。**

### 4.3 对六条「重访前提」的影响

| 条目 | 前提 | 审计结论 |
|---|---|---|
| P1-4 街机备用电容「本次进站断电」 | 第二次进站应能再拉一次 | 现状：`rewardedThisVisit` / 任何「进站」标记都不复位 → 若照 X2 写成「本进站断电」，实现时必须有复位钩子（见 §5 B）；否则第二次进站街机仍断电 |
| Q5=B AFTERIMAGE 第二次进站落地 | 第二次进站有可看的东西 | 情形甲 = 空站（无末班、无暗影、无播报）；落地的是「一座亮着的空站」——XF-final Q5 的警告成立。要让它有内容，必须先有 §5 B 的重武装 |
| P2-4 风险分级「重访价值梯度」 | 重访有独立价值层 | 现状：重访价值 = 未拿走的拾取物 + 报时余量；没有「按访问次数」的梯度字段 |
| TH-005「Metro 复明」重复计数 | 重访可能重复上报 | **不会**：`NotifyFact` 幂等 + `RestoreAll` 被 `restored` 守住；只有读档（世界重载）后才可能再合一次闸，仍是同一位 |
| X2 §7「每次穿门都在给 AFTERIMAGE 计数」 | 穿门计数无上限 | 现状没有任何穿门计数代码（AFTERIMAGE 未实现）；实现后用 `NotifyCrossed` 即可，与重访无关 |
| V-5 门口暂存 | 多次进站才有暂存动机 | 情形甲下重访动机弱（空站）；情形乙下动机强（更黑）——取决于第一次怎么离开 |

---

## 5. 三个修复口径的改动范围

### A · 完全复位（穿门即重置 Metro 为新的一局）

**语义**：再进站 = 第一次进站（全亮、谜题未解、拾取物齐全、代币 / 铜铃 / 末班全部重来）。

| 要动的 | 内容 | 公共代码？ |
|---|---|---|
| 钩子 | `WorldStreamer.NotifyCrossed`（`WorldStreamer.cs:342`）加一个 `arrivedWorld == "Metro"` 的静态事件，或新建 World 脚本订阅 `WorldPresence.OnChanged` | `WorldStreamer` 在 **World 程序集**（非 Core），但为所有世界共用 → 算公共代码（一处事件，无行为改动） |
| MetroBlackout | 新增 `ResetForNewVisit()`：`restored=false; killedCount=0; timer=0; lightController.RestoreAllBase(); PowerRestored=false;`（`OnPowerRestored` 订阅者不动） | Metro 专属 |
| 谜题链 | PowerCabinet `selectedIndex=-1` + 重掷 `liveIndex`；BreakerSwitch `closed=false; enabled=true` + 闸杆回位；MetroSubBreaker `closed=false` + 重新 `Register` + LED 红 | Metro 专属 |
| 复明消费者 | MetroPoweredReveal `Apply(false)`；PowerLockedDoor `opened=false; enabled=true` + 阻挡碰撞开 + 门板回位；RequiresPower 断电；MetroArcadeStatusLamp 重涂 | Metro 专属 |
| 异常 / 一次性标记 | LastArrival `Fired=false`；LastTrainRush `triggered=false`；ShadowStalker `blockHintShown=false`；ClockAnomaly `spawnsThisVisit=0; nextIn=firstDelay`；Arcade `rewardedThisVisit=false; sokobanBatteryBonusGiven=false`；TrackHazard `TaughtArrival=false; IsLive=false`；ChalkTrail `scared=false`；HiddenAnomaly `revealed=false`；Ghost / Storm / Knock `nextIn=0`；StationClock `StopHands` | Metro 专属（约 12 个脚本各加一个复位方法） |
| 值班播报 | `DutyBriefing.played.Remove("Metro")` | `DutyBriefing` 在 **Content** 程序集，World 不能反向调用 → 需 DutyBriefing 自己订阅 World 事件（Content → World 合法） |
| **拾取物** | 已拾取的被 `SetActive(false)`，**没有登记表可查** → 要么新建 `MetroPickupRegistry`（Start 时记录每个拾取物根与初始 active，复位时恢复；跳过随身中的 source 与 `DroppedGearPickup`），要么**只重载 Metro 场景**（`UnloadSceneAsync` + `LoadSceneAsync(Additive)`） | 新脚本（Metro 专属）；单场景重载要与 WorldStreamer 的常驻 / 账目 / 激活、`PortalWindow.OnWorldLoaded` 自愈、光照 / 音频隔离、开局部署逐个对齐——**风险最高** |
| 替代实现 | 回实验室时走 `GameFlow.Queue(HomeSceneName, RestartAtLab)` 整场景重载 | 公共代码（GameFlow）；代价 = 每次回室一张 ≥4.5 s 装载页（AGENTS §4 `MinBootSeconds`），**违背「穿门 = 纯瞬移」**（AGENTS §3） |

**风险**：中高。静态 `PowerRestored` 翻回 false 时所有已订阅组件的状态要对齐；拾取物复制 / 丢失的边界多（随身、已入账、瘫倒掉落）；与存档口径一致（读档也是全新 Metro）是它唯一的优点。

### B · 保留进度但重武装威胁（推荐）

**语义**：灯 / 谜题 / 显形 / 拾取物 = 进度，留着；威胁层 = 每次进站重武装：窗口（已有）、末班进站、报时铜铃、街机代币、暗影返场标记、堵路提示。

| 要动的 | 内容 | 公共代码？ |
|---|---|---|
| 钩子 | `MetroBlackout.Update` 已每帧算 `PlayerInZone`（`:119-121`）→ 加上升沿静态事件 `OnVisitBegin`；停电中重进站时把 `timer` 夹到 `segmentInterval − 10`（给 10 s 缓冲）+ 一条「站还是你离开时的样子」提示 | **否**（Metro 专属） |
| 末班进站 | `LastArrival.Fired=false`；并把触发条件从「冲刺中」改为「撤离窗口剩余 ≤75 s，每次进站一次」（去掉 `rush.IsRushing` 前置，`:84`）——车厢软盘不会重生，冲刺不能再靠拾取触发 | Metro 专属 |
| 冲刺断链 | `MetroLastTrainRush.cs:50` 改为 `carriageSpecimen == null \|\| !carriageSpecimen.activeSelf`（§3）；`triggered=false` 随 `OnVisitBegin` 复位 | Metro 专属（修的是第一次进站的 P0 缺陷） |
| 报时 / 街机 | `spawnsThisVisit=0; nextIn=firstDelay`；`rewardedThisVisit=false`（`sokobanBatteryBonusGiven` 建议保持每会话一次：复明后电量可在充电桩退款，+30 不构成农场，但每会话一次更保守） | Metro 专属 |
| 暗影 | `blockHintShown=false`；`triggered=false` 后 `IsRushing` 不再粘真 → 复明后的空站不再出没暗影（canon「复明后退散」成立） | Metro 专属 |
| 播报 | 可选：DutyBriefing 自订阅 `OnVisitBegin` 重播一次（Content → World 合法） | 否（若做） |
| 不动的 | WorldStreamer / GameFlow / 门系统 / 拾取物 / 谜题 / 显形 / 存档 | — |

**风险**：低–中。情形甲的重访仍是「亮站 + 末班 + 报时 + 代币」，内容不多但有闭环；情形乙得到 10 s 缓冲；`OnVisitBegin` 与各组件 `OnEnable` 的先后要用静态快照对齐（照 `PowerRestored` 的写法）。

### C · 单次访问设计（TH-002 交差即封站）

**语义**：TH-002 完成（`MetroPower` + 复读磁带入账 + 回室）后，实验室侧的 Metro 门不再响应 E（看得见、进不去）；停电中的重进站（含瘫倒掉落物取回）在交差前仍允许。

| 要动的 | 内容 | 公共代码？ |
|---|---|---|
| 封站门闩 | 新 World 脚本 `MetroSealGate`（挂实验室常驻物）：读 `ContractSystem` 的 TH-002 完成态 → `anywhere-door-Metro-A.SetRespondToKey(false)` + `InteractionLabel`「线路停运」 | 否（`SetRespondToKey` 是现成 API，`ExtractionTimer.cs:98` 先例；`ContractSystem` 为 Core，World 可读） |
| 窗口锁门 | 不动（`ExtractionTimer` 已在归零时锁 Metro 侧门） | — |
| 文案 | 所有「每次进站一次」改「本局一次」（§2 清单）；`gameplay-v2.md` §4.6 / §5 补「封站」一句 | 文档 |
| 连带 | Q5=B 作废（第二次进站不存在 → AFTERIMAGE 只能 Q5=A 实验室首登，或阈值 3 也落不进 Metro）；P1-4「本次进站」=「本局」；P2-4 / V-5 作废 | — |

**风险**：代码低；**设计风险中**——一次进站必须拿得完所有一次性内容（磁带、软盘 ×2、铜铃 ×2、代币、2 处相位残迹、复明显形），漏了就永远没有；「瘫倒后道具掉在 Metro」必须在交差前可取回（封站条件不能早于交差）；读档后 Metro 重载为黑站但门已封（一致）。

---

## 6. 一句话推荐

**选 B**：在 `MetroBlackout.PlayerInZone` 上升沿发 `OnVisitBegin`，只复位威胁层（`Fired / triggered / spawnsThisVisit / rewardedThisVisit / blockHintShown`），末班进站改成「窗口剩 75 s 必来一次」并顺手修掉冲刺的拾取断链（§3）——它保住「穿门 = 纯瞬移」、不碰 WorldStreamer / GameFlow / 拾取物、与设计稿「每次进站一次」的原意一致，并且让 Q5=B 的第二次进站有东西可看；若总监认为重访不该有内容，则选 **C** 并把所有「每次进站」改写成「本局」。**A 不建议**（要么破坏纯瞬移，要么要为拾取物建登记表）。

---

## 附录 · 搜索方法（「未找到复位路径」是怎么确认的）

1. **复位入口全集**：`grep -n "ResetSession\|ResetStaticState\|ResetAll\|ResetForNewRun\|BeginRestore"` → 只命中 `GameFlow.OnSceneLoaded`（Single）、`MetroBlackout.ResetStaticState`（Single / OnDestroy）、`FloodedLoopState.ResetAll`（Session）、读档落位。
2. **穿门时跑了什么**：`grep -n "NotifyCrossed("` → `PortalWindow.cs:684`、`GameFlow.cs:260`、`FactoryTimeSwap.cs:250`；读 `PortalWindow.cs:682-694` 确认穿门尾段只有 `Teleport` + `NotifyCrossed` + 两侧 `ResetCrossBaseline/InvalidatePhoto`。
3. **每个组件的复位可能性**：读其 `Awake / Start / OnEnable / OnDisable / OnDestroy`，找「把字段写回初值」的语句；只有 `OnEnable` 写初值的字段（`rewardedThisVisit` 在 Awake、`nextIn=firstDelay` 在 OnEnable、`spawnsThisVisit` 从未）在常驻世界里不会重跑。
4. **一次性标记**：`grep -n "Fired\|triggered\|scared\|revealed\|blockHintShown\|rewardedThisVisit\|spawnsThisVisit"`，逐个看赋值点。
5. **拾取物**：`grep -n "Destroy(gameObject)\|SetActive(false)" Assets/Scripts/Content` → `SpecimenPickup.cs:61`、`ScrapPickup.cs:120`、`DroppedGearPickup.cs:151`（后者是拾取掉落物时销毁）；无任何 `Respawn` / 进站重生钩子。
6. **播报**：`DutyBriefing.cs:12` 静态 `played`，`grep -n "played\." ` 只有 `Add` 与 `Contains`，无 `Remove`。
7. **存档**：`CoreSaveSections.cs:11-33` 的 `CoreProgress` 四字段（gear / points / recycled / contracts）+ `PlayerSaveSections`（电量）+ `InventorySaveSections`（图鉴）；无 Metro 节。
