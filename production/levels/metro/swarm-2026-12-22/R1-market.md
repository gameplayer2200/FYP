# R1 · 竞品调研：地铁站恐怖关卡的空间节拍与规则型恐怖套路

> 调研员：R1-market · 2026-12-22 · 纯网络调研（未改 `Assets/`、`production/`，本文件是唯一产物）
> 现状依据：`production/levels/metro/gameplay-v2.md` §1-5、§9（四个否决项）；`design/narrative/canon.md` §0-2。术语按 `GLOSSARY.md`：世界 / 层域 / 门 / 门洞 / 电量 / 瘫倒 / 异常 / 类怪物的异常 / 异常物 / 撤离 / 交互物。提到**竞品**时沿用竞品自己的词（level / 关卡 / facility），提到《门阈行动》一律用术语表。
> 调研对象：Lethal Company · Signalis · Metro 2033 / Exodus · SCP: Containment Breach 与 SCP 基金会 · The Exit 8（8 号出口）· FNAF / Alien: Isolation / Amnesia·SOMA（Frictional 设计文）· Resident Evil 9 节奏访谈 · 规则怪谈类游戏评述。

---

## 0. 调研方法与限制（先读）

| 项 | 结论 |
|---|---|
| tavily-search 技能 | **不可用**。脚本 `scripts/tavily_search.py` 只读环境变量 `TAVILY_API_KEY`；本会话的子进程环境里没有该变量（`HKCU\Environment` 与 `HKLM\...\Session Manager\Environment` 均无），脚本按设计直接报 `Missing TAVILY_API_KEY`。已向队长报告，未伪造任何 Tavily 结果。 |
| 替代发现路径 | 360 搜索（`so.com`，3 轮后被验证码拦）、Bing 国内版 RSS（英文查询质量差，仅用于个别站点）。 |
| 核验方式 | **每条来源都由本会话直接抓取**：HTTP 200 + 正文命中关键词（引文见 §5）。抓不到的站点（Wikipedia / Reddit / YouTube / Steam 社区 / Fandom / wiki.gg / 知乎问答 / 百度百科 / GameDeveloper / GitHub）一律不作为依据，列在 §6。 |
| 本机网络环境 | 中国大陆出口；`store.steampowered.com` 可访问但连续请求会被限流，部分 Steam 页（World of Horror / Iron Lung / Metro 2033 Redux）最后一次抓取失败，**未采用**。 |

---

## 1. 给终审的 10 条结论（先看这里）

1. **「末班只有头灯没有车体」有理论背书，而且正是教科书做法**。Frictional 的 Thomas Grip 把「怪物曝光让恐怖变熟悉」列为恐怖游戏两大难题之一，原话是「最有效的恐怖是看不见的恐怖」；玩家被迫长时间盯着威胁看，最终会看穿 AI 与动画的破绽（《Alien: Isolation》复盘，来源 F）。Metro 现在的「灯里永远没有东西」+「暗影堵路 25 秒自行让开、掠袭后闪退」属于同一路线，**别加近景、别加特写**。
2. **规则型恐怖的核心动作是「辨识」，不是「吓」**。《8 号出口》整条规则只有两句（有异常回头、无异常前进），没有任何 jumpscare；网易的规则怪谈评述把这条线从《SCP 收容失效》讲到《8 号出口》，指出早期作品「只把怪谈当背景板、仍靠 jumpscare 和氛围取胜」是失败路径（来源 D、E）。Metro 的「同一空间、规则随进度反转」天然是辨识型——**关键是给回程留可辨识的差异**（见 P5）。
3. **「先教一次之后才算数」的三种教法都有先例**：① 公文式规程（SCP-173「保持直视、眨眼前互相示意」）；② 故事即教程 + 直觉先行（FNAF：背景故事讲完时你也学会了玩法；机制先是模糊的，直觉足以活命但不至于看穿系统）；③ 一句话规则 + 反复经过（8 号出口）。Metro 现在三种都有影子（残档 / 第一次只掀不罚 / 站钟与指示灯），缺的是把三者**对齐到同一条规则的同一顺序**（见 §2-③）。
4. **「自愿进入的黑暗」比「强制进入的黑暗」吓人，枢纽式多路径比线性更吓人**（Grip 九课之第 9 课，来源 F；Amnesia 的 hub 地图 vs SOMA 的线性——「恐怖感明显下降」）。这是 Metro 保留西走道 / L2 / 车厢为**纯可选**且**只给模糊线索**的直接依据；反过来，把支线标进订单板或任务提示板会把焦虑变成待办。
5. **缓和段必须「有事做」，否则只是空走**。RE9 总监访谈：「恐惧—缓和」循环 + 「不可能始终维持最高强度，否则玩家身心疲惫」（来源 L）；Lethal Company 的缓和段发生在设施门外（暂存、扫描、分赃）（来源 B）。Metro 的复明喘息（谷 2）已经有街机 + 4 处复明显形 + 充电桩，方向对；**进站喘息（谷 1）目前只有「读 + 按一下没电的街机」，可考虑把「暂存区」放进去**（见 P1）。
6. **「列车来了」的恐怖不靠车体，靠远端观测者**。Lethal Company 的威胁由船上队友用雷达「喊出来」；FNAF 把玩家钉在原地、整局都是「观测别的东西怎么动」（来源 A、H）。Metro 的值班播报「末班车即将进站」+ 站钟走动 + 北口头灯，就是这条「观测链条」；**建议让站钟成为唯一需要盯的仪表**——盯钟就不能盯轨（见 ⑥-5）。
7. **地标与无箭头引导：用「唯一色」和「视觉重量」，不用图标**。《地铁离去》关卡分析：目标点用全场唯一的蓝青色灯、敌区用多处黄色篝火、友/敌镭射线绿/红二分、教堂与低屋做大小对比、人形与人类痕迹靠「熟悉度」吸睛（来源 M）。Metro 现在的「归途门冷青 / 带电指示灯 / 黄线」已经是一套唯一色系统，缺的是**暗影存在 = 全站唯一的人形剪影**这一条（它正好吃「熟悉度」心理）（见 P10）。
8. **Lethal Company 最值得借的不是随机，是「固定入口 + 可变内部」**。设施内部每局随机重置，但正门（白双开）与后门（红单开）位置固定；门口是暂存点，物品堆在设施内会被搬走（来源 B）。Metro 否决了局内随机，**只借「入口固定 = 认知锚」**：归途门 = 正门，车厢门 = 后门（见 P1）。
9. **「有牙但没有追击怪」的压力清单里，Metro 目前只用了「扣电 + 冷却」一种**。至少还有五种不需要追击怪的压力：硬时钟（配额 / 撤离窗口）、进度回退（8 号出口的「回头」）、资源消耗（黑暗区段耗电 ×1.5）、观测负担（FNAF 的感官剥夺）、自愿风险（Grip 第 9 课）。详见 §4。
10. **Signalis 与 Metro 2033 本轮只能借「气质」，借不到「拆解」**：Signalis 官方页与 Steam 页只给出「箱庭生存恐怖 + 谜题 + 搜刮政府设施」的自述（来源 N），Metro 2033 的可核验拆解文章本机抓不到（见 §6）。**本报告不替它们编造「站厅—隧道」节拍数据**；① 的节拍结论改由 Lethal Company / 8 号出口 / RE9 / Grip 四条已核验来源支撑。

---

## 2. 六个问题的调研结论（每条附来源）

### ① 站厅—隧道—列车三段空间各自承担什么节拍、怎么分配紧张与喘息

| 段 | 竞品做法 | 来源 | 对 Metro 的读法 |
|---|---|---|---|
| **站厅**（门外 / 缓和） | Lethal Company：缓和发生在**设施门外**——扫描定价、把多出来的废料「放在正门的出口，一定要放在外面」、堆在设施内会被怪物搬走。缓和段 = 决策段（带什么、走哪个门、下一颗卫星去哪）。 | B、A | 站厅应承担「读规程 + 暂存 + 选路」，而不是只做出生点。 |
| **隧道**（设施内 / 高压） | Lethal Company：「躲避怪物在迷宫般的设施内拾取各种值钱的物品」；8 号出口：整局都在一条地下通道里，「向前走的同时还需要时刻保持专注去观察看似不变的场景」——**没有缓和段的短篇（15–60 分钟）才撑得住全程紧张**。 | B、D、E | 隧道深潜（峰 1）是 Metro 唯一「持续观察」段，不宜拖过 2.5 分钟；再长就得插一次缓和（Grip：强制进入的隧道不吓人，见 ④）。 |
| **列车**（第二次高峰） | RE9 访谈：「先通过一段高压、紧张的恐怖场景让玩家感受到强烈的压迫感，随后安排一个相对轻松或偏向战斗的阶段」；「不可能始终维持最高强度」。 | L | 末班进站（峰 2）必须紧接一个真正的缓和（复明喘息），不能峰 1 → 峰 2 直连；gameplay-v2 §5 的六段曲线符合，但 M1 审计指出峰 2 现实最早 ≥7:30——**缓和段（谷 2）实际被拉长到 1.5 分钟以上，里面没有新事发生就会变成死时间**。 |
| 枢纽 vs 线性 | Grip：Amnesia 的 hub 地图「没有唯一路径或正确顺序，这些选择增加了焦虑」；SOMA 的地图更线性，「我们注意到恐怖感明显下降」。 | F（第 9 课） | 站厅天然是枢纽（归途门 / 过轨板·站厅 / 安全岛 / 街机 / 上层楼梯），这是资产，不是缺陷。 |

### ② 「列车不来 / 列车来了」怎么用作恐怖装置（缺席 vs 在场）

| 装置 | 做法 | 来源 | 迁移要点 |
|---|---|---|---|
| **缺席 = 最强** | 「最有效的恐怖是看不见的恐怖」；怪物一旦被迫长时间直视，就会从「心理图景」退化成「实现细节」。 | F（Alien: Isolation 难题 2）、F（第 7 课 Keep it vague：「恐怖很大程度上来自不确定你看到的是什么」） | 末班进站不出车体是对的；**暗影存在同样不能给近景**。 |
| **在场 = 只给「观测证据」** | Lethal Company：威胁由船上队友「用雷达喊出陷阱和……」，在场是转述而不是目视；FNAF：没有移动、整局是「观测其它生物怎么移动」。 | A、H | 值班播报 + 站钟走动 + 轨排跳火花 = 三路独立证据，互相对时；这比一盏头灯更像「真的有车」。 |
| **在场 = 可辨识的差异** | 8 号出口：异常不是怪物，是场景里「带着诡异的不同之处」；发现即回头，不发现即前进。 | D、E | 回程时同一块过轨板旁的警示牌翻面、指示灯亮，是「它来过」的证据，不是新物件。 |
| **缺席的代价 = 进度而不是伤害** | 8 号出口没有伤害，判错方向的代价是「回头」。 | D | 末班进站时过轨板失效 → 必须在安全岛等 15 秒 → 撤离窗口流失：这是 Metro 已有的「进度型压力」，比 −40 电更接近 8 号出口。 |

### ③ 规则型恐怖「先教一次之后才算数」怎么教、怎么让玩家自己推出规则

| 教法 | 原作做法 | 来源 | Metro 对应 / 建议 |
|---|---|---|---|
| **规程式公文** | SCP-173 收容规程：「两人始终保持直视」「视线任何时候不得中断」「进入收容间的人员被指示在眨眼前互相提醒」——规则以冷冰冰的 SOP 写出，怪物只是规则的执行者。 | I（SCP-173）、J（SCP-096：看到脸即触发，直接 / 录像 / 照片都算）、K（SCP:CB 官网自述「基于 SCP 基金会社区作品的免费生存恐怖」） | 三条规则统一写成「站务规程」口吻的黄线告示；残档只补「为什么」，与正典 §0「对异常讲规程而不是对抗」同气质。 |
| **故事即教程** | FNAF：「随着背景故事被讲出来你也学会了怎么玩，两者是一回事」；「机制一开始几乎无法弄懂，只能靠直觉；直觉足以让你活下来，但不足以让你看穿底层系统」。 | H | 残档 metro_b4/b5/b6 已是故事即教程；**第一次只掀不罚 = 直觉先行**，不要再加面板或箭头解释。 |
| **一句话规则 + 反复经过** | 8 号出口全部规则两句话，之后全靠玩家自己比对。 | D、E | 「进站别站轨道上」在复明前教、复电后规则反转、「钟走即离轨」在冲刺段第三次反转——**同一条规则的三个版本按同一顺序出现**（先退线 → 再走板 → 最后哪都不能站），玩家自己就能推出「它一步步收回轨道」。 |

### ④ 可选支线（小游戏 / 额外搜刮）如何不拖垮主循环与撤离压力

| 原则 | 做法 | 来源 | 对 Metro 的建议 |
|---|---|---|---|
| **自愿才吓人** | 「如果进入黑暗隧道是自愿的，或者至少被包装成自愿……游戏模糊地说那里可能有重要的东西——但你不知道，也可能是死路。隧道一下子就没那么安全了。」 | F（第 9 课） | 西走道 / L2 / 车厢只给光、给残档、给「对面的灯」，不进订单板、不上任务提示板。 |
| **风险分级而不是支线树** | 「用赚到的钱去风险与回报更高的卫星」；配额是硬时钟，「绝不能错过配额」。 | A | 把三处可选搜刮做成「卫星」：绝缘子 15 点（近、暗）/ 末班残页（远）/ 信号灯核心 25 点（暗角、全站最值钱）——价值与危险同向递增，不另开任务。 |
| **缓和段里的事必须是「有奖励的小事」** | 门外暂存、扫描定价、决定下一颗卫星。 | B、A | 街机（15 点代币）+ 复明显形 + 充电桩已经构成「有奖励的喘息」；**但 M1 指出推箱子全通要 2–5 分钟而复明后窗口只剩约 4 分钟**——街机的「一次进站一次」要保留，让它是 30 秒的小事而不是 5 分钟的大事。 |
| **暂存点 = 主循环的安全阀** | 「物品栏满了先把物品放在正门出口，一定要放在外面」。 | B | 归途门前托盘做成「暂存区」：放下不丢、不入账、瘫倒才掉——让玩家敢把废料先卸在门口再去配电室（见 P1）。 |

### ⑤ 地标与无箭头引导（光 / 色 / 视线走廊 / 剪影）在昏暗垂直空间里的套路

| 套路 | 《地铁离去》做法 | 来源 | 对 Metro 的建议 |
|---|---|---|---|
| **唯一色标目标** | 偷船关卡「目标点使用了唯一一个蓝青色灯光，拥有更大的『视觉重量』」；「多处篝火的黄色标记出敌人的活动区域」。 | M | 全站只允许三种彩色光：归途门冷青、带电指示灯红、头灯冷白；其余光源压成单色。 |
| **友 / 敌二分色** | 「伙伴的镭射线都是绿色，敌人狙击手的镭射线都是红色」。 | M | 安全道（过轨板 / 地垫 / 安全岛）统一黄黑；危险面（轨排）统一红 LED——玩家不需要读字就能二分。 |
| **大小对比做地标** | 「教堂建筑与低矮的房屋形成对比，成为玩家视野中的焦点」。 | M | 隧道里唯一的「高大物」是站钟落地柱与配电柜；让它们在南北两端各自成为视线尽头的焦点。 |
| **熟悉度吸睛** | 「玩家会在场景中寻找长得像人的事物，会下意识寻找人类的痕迹」。 | M | 暗影存在 = 全站唯一的人形剪影，正好利用这条心理；反过来说，**不要再放第二个人形物件**（假人、模特），否则分散焦点。 |
| **固定入口 = 认知锚** | 设施内部随机，但正门 / 后门位置固定。 | B | 归途门（正门）与车厢门（后门）是 Metro 的两个固定锚；粉笔箭头只画在安全岛上是对的（它是「人类痕迹」，不是 HUD）。 |
| **反例：循环通道不需要地标** | 8 号出口整局只有一条通道。 | D | Metro 不是循环结构，地标必须存在；但「南下 → 回程」两次经过同一路径，可以借循环的「第二次读法」（P5）。 |

### ⑥ 「有牙但没有追击怪」的压力来源还能有哪些

见 §4 清单（每条附来源）。

---

## 3. 可迁移模式（10 条）

> 四个否决项：**追击怪 ✗ · 列车模型 ✗ · 局内随机 ✗ · 挪复读磁带 / 改订单目标 ✗**。成本口径：低 = 只改文案 / 灯色 / 一个提示；中 = 新脚本或新物件但不动公共代码；高 = 要动门 / 世界装卸 / 公共 UI。

| # | 模式 | 原作做法（一句） | 来源 | 能否迁移（对照否决项） | 成本 | 一句话落地设想 |
|---|---|---|---|---|---|---|
| P1 | **固定双入口 + 门口暂存** | 设施内部随机重置，但正门 / 后门位置固定；门口是暂存点，堆在设施内会被搬走。 | B、A | 可迁移，**不迁移随机**（否决项 3 不碰）、不碰订单与磁带。 | 低 | 归途门前托盘 = 暂存区（放下不入账、瘫倒才掉）；《夜班须知》加一句「东西先卸在门口，站里的东西会挪位」。 |
| P2 | **风险分级「卫星」** | 赚到的钱拿去更高风险 / 回报的卫星；配额是硬时钟。 | A | 可迁移；不改订单目标（只是废料分布与价值，不新增委托）。 | 低 | 三处可选搜刮按「近暗 15 / 远 15 / 暗角 25」排价值梯度，值班播报只报「今日高价值废料 3 件」不报位置。 |
| P3 | **直觉先行 + 一次豁免** | 机制先模糊，直觉足以活命但看不穿系统。 | H | 可迁移；与「先教一次之后才算数」完全一致。 | 低 | 复电后**第一次**踩轨只弹回 + 指示灯闪红 + 提示，不扣电；第二次起 −15（黄线规则已有同样的 teach 标志）。 |
| P4 | **规程即规则** | 收容规程用公文写出规则，怪物只是执行者。 | I、J、K | 可迁移；与正典 §0「对异常讲规程」同气质。 | 低 | 站厅黄线旁立三块规程牌：① 进站退到黄线后 ② 送电后过轨走板 ③ 钟走时轨道与板都不是你的；残档只补「为什么」。 |
| P5 | **循环通道的「第二次读法」** | 同一条通道反复经过，差异即信息，没有 jumpscare。 | D、E | 可迁移；布局不变（否决项 3 不碰）。 | 中 | 回程时每块过轨板旁的警示牌翻成「已送电」面、轨指示灯亮；南下时见过的同一块板，回程变成唯一通道。 |
| P6 | **不给近景** | 长时间直视威胁会让怪物退化成「木偶」；最有效的恐怖是看不见的。 | F（难题 2）、F（第 7 课） | 可迁移；不新增任何模型。 | 低 | 暗影存在加「被连续直视 > 6 秒后轮廓虚化退入暗处」的上限；末班头灯永远不挂模型。 |
| P7 | **伤害不是解脱** | 死亡让玩家不再恐惧，变成「我要打过这段」。 | F（难题 1） | 可迁移；瘫倒规则不改。 | 低 | 轨排 / 末班伤害后只保留震屏 + 掀退 + 冷却，不加「倒地演出」；瘫倒回实验室已丢全部随身物，这已是代价。 |
| P8 | **自愿进入的黑暗** | 自愿进入的隧道比强制进入的更吓人；枢纽式多路径比线性更吓人。 | F（第 9 课） | 可迁移；支线保持纯可选。 | 低 | 复明显形只给「光」不给图标：信号灯核心的笼式灯头在暗角里微亮，对面的灯只在对面的隧道亮。 |
| P9 | **恐惧—缓和循环，缓和段有事做** | 高压段后安排轻松段；不可能一直最高强度。 | L、B | 可迁移；与 §5 六段曲线一致。 | 低 | 复明喘息的 60 秒 = 街机 + 4 处复明显形 + 充电桩同时可用；进站喘息加「暂存区 + 读规程牌」两件小事。 |
| P10 | **唯一色 + 视觉重量 + 人形剪影** | 目标点用全场唯一的蓝青灯，敌区用黄篝火，友 / 敌二分色，高大地标做焦点，人形靠熟悉度吸睛。 | M、B | 可迁移；只动灯色与材质关键字（注意 `MC_` 自制材质规则，见 AGENTS.md §7 第 21 条）。 | 中 | 全站彩色光只留三种：归途门冷青 / 带电指示灯红 / 头灯冷白；暗影存在 = 全站唯一人形剪影，不再放第二个人形物件。 |

---

## 4. 「有牙但没有追击怪」：压力来源清单（给红队 / 组合员）

| # | 压力来源 | 原作 | 来源 | Metro 现状 | 可加的一刀 |
|---|---|---|---|---|---|
| 1 | **规则伤害 + 冷却**（扣电、掀退、不连续） | Alien: Isolation 复盘的「死亡 = 解脱」反推 | F | 已有（−15 / −25 / −40 + 冷却） | 伤害后加 2 秒耳鸣黑边，但**不加倒地动画**（P7）。 |
| 2 | **硬时钟**（配额 / 撤离窗口） | Lethal Company「绝不能错过配额」 | A、B（3 天凑够 130，否则被丢进太空、存档消失） | 已有 600 秒窗口；M1 指出窗口归零 = 软锁 | 窗口归零要有失败态（这属于 M1 / 组合员的拍板项，此处只记来源）。 |
| 3 | **进度回退** | 8 号出口：判错就「回头」 | D、E | 末班进站时过轨板失效 → 等待 15 秒 = 窗口流失 | 把「掀退 3 m」改成「推回最近一块安全岛 / 地垫」，让回退可见。 |
| 4 | **资源消耗** | （Lethal Company 的手电 / 扫描耗电本机未核验，不作依据） | — | 黑暗区段耗电 ×1.5、手电耗电、任务提示板 1.2 电/秒（M1） | 已足够，不建议再加。 |
| 5 | **观测负担**（盯 A 就不能盯 B） | FNAF：没有移动、感官剥夺，剩余注意力全部用来担心 | H | 站钟走动只是演出 | 让站钟成为唯一需要盯的仪表：末班进站 20 秒内指针指到 03:15 的那一刻才是安全信号——盯钟就不能盯轨。 |
| 6 | **自愿风险** | 自愿进入的黑暗 | F（第 9 课） | 西走道 / L2 / 车厢可选 | 只给模糊线索，不进提示板（P8）。 |
| 7 | **被观测感**（只看不追） | SCP-173 / 096 的「视线即触发」 | I、J | 暗影「直视即静止、背对即逼近」 | 已是同类；可加「附近灯组闪动 = 空间预警」（正典 §2.1 已写，确认实机可见）。 |

---

## 5. 来源核验表（本会话直接抓取，HTTP 200 + 正文命中）

| 代号 | 来源 | URL | 抓到的关键原文（节选） |
|---|---|---|---|
| A | Lethal Company · Steam 商店页（Zeekerss 官方描述） | https://store.steampowered.com/app/1966720/Lethal_Company/ | 「collect scrap from abandoned, industrialized moons to meet the Company's profit quota. You can use the cash you earn to travel to new moons with higher risks and rewards」「rummage through their derelict, steel and concrete underbellies. Just never miss the quota」「guide your crewmates from your ship, using the radar to call out traps」 |
| A' | Lethal Company · Steam 新闻接口（Zeekerss 补丁说明） | https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=1966720&count=60 | V80（2026-04-05）：「a few new rooms for the facility interior」；V60（2024-08-17）：「Coilheads now enter a recharge phase after chasing you for a certain distance」 |
| B | 游民星空《致命公司》新手入门指南 · 设施玩法介绍（2023-12-05，镜像：游侠网 gl.ali213.net/html/2023-12/1246593.html） | https://www.gamersky.com/handbook/202312/1679679_3.shtml | 「每个设施都有两个入口，分别是白色双开门（正门）与红色单开门（后门）。每个地图的入口位置都不同，虽然设施内部每次都会随机重置，但是入口的位置都是固定的」「如果物品已经将物品栏占满，可以先将物品放置在正门的出口，一定要放在外面！将物品堆在设施内会吸引来某些怪物将物品带走」；游侠镜像：「躲避怪物在迷宫般的设施内拾取各种值钱的物品……我们有3天时间来拾取价值超过130的物品」 |
| D | The Exit 8 · Steam 商店页（KOTAKE CREATE 官方描述） | https://store.steampowered.com/app/2653790/The_Exit_8/ | 「You are trapped in an endless underground passageway. Observe your surroundings carefully to reach 'The Exit 8'. Don't overlook any anomalies. If you find anomalies, turn back immediately. If you don't find anomalies, do not turn back.」「inspired by Japanese underground passageways, liminal spaces and back rooms」「Play Time 15-60 minutes」 |
| E | 网易 ·《怪谈游戏的出路，是大家来找茬》 | https://www.163.com/dy/article/J7TF07MC0526D7MA.html | 「从最早的《SCP收容失效》到最近的《池核》，很多以怪谈为原型的游戏仍然遵循着传统恐怖游戏的设计准则……只把它们当作背景板，仍试图以传统恐怖游戏里的Jumpscare和场景氛围取胜」；「《8号出口》……并没有多么惊艳的场景和吓人的Jumpscare，玩家只需要一圈圈走在循环的地下通道里，找出每个场景里出现的异常之处……在向前走的同时，还需要时刻保持着专注去观察看似不变的场景」 |
| F | Thomas Grip · 9 Years, 9 Lessons on Horror（Frictional Games 博客，2019） | https://frictionalgames.com/2019-10-9-years-9-lessons-on-horror/ | 第 7 课：「much of the horror comes from simply not being sure what the hell you're looking at」；第 9 课：「what if entering this dark tunnel was voluntary … The game vaguely tells you that there might be something important there – but you don't know」「In Amnesia: The Dark Descent, the game was divided into hub maps, so there was no one path or right order to do things. These choices increased anxiety. Whereas maps in SOMA were way more streamlined, and we noticed a considerable drop in scariness」 |
| F' | Thomas Grip · Alien: Isolation and The Two Hardest Problems in Horror（2014） | https://frictionalgames.com/2014-05-alien-isolation-and-the-two-hardest-problems-in-horror/ | 难题 1「Death Means Relief and Repetition」：「It's gone from tense terror to 'I need to beat this gameplay section'」；难题 2「Monster Exposure Makes The Horror Familiar」：「their mental picture of the beast breaks down into the prosaic reality of the implementation」「It's well known that the most effective horrors are the unseen ones」 |
| H | Thomas Grip · Thoughts on Five Nights at Freddy's（2017） | https://frictionalgames.com/2017-05-thoughts-on-five-nights-at-freddys/ | 「As the background story of the game is told you also learn how to play the game. They are really one and the same」「your intuition is pretty good at letting you survive, but not so good that you start understanding any underlying systems」「No traversal … the game is all about observation and seeing how other creatures move about」 |
| I | SCP-173 · SCP 基金会 wiki | https://scp-wiki.wikidot.com/scp-173 | 「At all times, two persons must maintain direct eye contact with SCP-173 …」「The object cannot move while within a direct line of sight. Line of sight must not be broken at any time」「Personnel assigned to enter container are instructed to alert one another before blinking」 |
| J | SCP-096 · SCP 基金会 wiki | https://scp-wiki.wikidot.com/scp-096 | 「when someone views SCP-096's face, whether it be directly, via video recording, or even a photograph, it will enter a stage of considerable emotional distress」 |
| K | SCP: Containment Breach 官网 | https://www.scpcbgame.com/ | 「SCP - Containment Breach is a free survival horror game based on the works of the SCP Foundation community」 |
| L | 中关村在线 ·《生化危机9：安魂曲总监揭秘恐惧—缓和节奏设计》（2025-09-14） | https://news.zol.com.cn/1045/10457547.html | 「着重营造『恐惧—缓和』的循环体验……先通过一段高压、紧张的恐怖场景让玩家感受到强烈的压迫感，随后安排一个相对轻松或偏向战斗的阶段」「一款游戏不可能始终维持最高强度的紧张感，否则会导致玩家身心疲惫」 |
| M | 哔哩哔哩专栏 ·《地铁离去》的关卡设计与美术分析（cv22753326，正文经 bilibili 文章接口抓取核验） | https://www.bilibili.com/read/cv22753326/ | 「目标点使用了唯一一个蓝青色灯光，拥有更大的『视觉重量』」「通过多处篝火的黄色标记出敌人的活动区域」「伙伴的镭射线都是绿色的，而敌人狙击手的镭射线都是红色的」「教堂建筑与低矮的房屋形成对比，成为玩家视野中的焦点」「玩家会在场景中寻找长得像人的事物，会下意识寻找人类的痕迹」 |
| N | SIGNALIS · 官方页 + Steam 页 | http://rose-engine.org/signalis/ · https://store.steampowered.com/app/1262350/SIGNALIS/ | 官方：「A classic survival horror experience … solve puzzles, fight off nightmarish creatures and navigate through dystopian, surreal worlds」；Steam：「scavenge an off-world government facility」「challenging puzzles … cosmic dread and classic psychological survival horror」 |
| O | Metro Exodus · Steam 页（4A Games） | https://store.steampowered.com/app/412020/Metro_Exodus/ | 「Flee the shattered ruins of the Moscow Metro … Explore vast, non-linear levels」 |

---

## 6. 未核验 / 未采用（不要在终审里当依据）

| 对象 | 状态 |
|---|---|
| Metro 2033 / Redux 的「站与隧道连接、Khan 隧道」拆解 | 本机抓不到可核验文章（Fandom / Wikipedia / Steam 该页均失败），**未采用**；`gameplay-v2` 里的「末班车」立意不依赖它。 |
| Signalis 的「地铁 / 矿井 / 站厅-隧道」拆解、网易《在恐怖游戏〈信号〉里我看到了老生化系列的影子》 | 360 第一轮命中但未能解析出最终 URL；之后 360 被验证码拦截。只有官方自述（N）可引用。 |
| Silent Hill 3 地铁「幽灵列车」 | 只搜到百度知道 / 贴吧级来源，**不作依据**。 |
| World of Horror / Iron Lung / P.T. | Steam 页最后一次抓取失败、知乎 403；**不作依据**。 |
| GDC「10 Principles of Good Level Design」等演讲 | bilibili 搬运视频已失效、gdconf.com 搜索无结果；**不作依据**。 |
| Lethal Company wiki（miraheze）Facility 页 | 403；设施结构只引用游民 / 游侠攻略（B）。 |
| 任何 Tavily 返回 | 无（密钥不可用）。 |

---

## 7. 建议交给组合员配对的「一石多鸟」候选（仅供配对，不是拍板）

- **P1 + P4 + P9**：站厅一次性补齐「暂存区 + 三块规程牌 + 街机」——进站喘息从「零压力死时间」变成「有奖励的决策段」，且不碰订单板（否决项 4）。
- **P3 + P5 + P7**：同一条「轨排规则」在复电瞬间完成「教学豁免 → 回程差异 → 可见回退」，只动 `MetroTrackHazard` 的 teach 标志与警示牌材质，不加模型。
- **P6 + P10**：暗影「虚化上限」+「唯一人形剪影」是一组：既防穿帮，又把它变成全站唯一的地标级剪影。
- **⑥-5（站钟仪表化）**：零新增物件，把已有站钟从演出变成必须盯的仪表；可与 M1 的「03:15 报时是奖励披着惩罚」一并处理。
