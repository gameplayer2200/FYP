using UnityEngine;

/// <summary>
/// Metro 专属残档条目（World）：v2「轨道规则」用残档教规则，而不是用箭头。
/// ArchiveLog 是 Core 的静态表（公共代码），这里在运行时把 Metro 自己的条目注册进去，
/// 不改公共文件；id 以 metro_ 开头，与既有的 metro_b1~b3 同组（world = Metro）。
/// </summary>
public static class MetroArchiveTable
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Register()
    {
        ArchiveLog.Register(new ArchiveLog.Entry(
            "metro_b4", "夜班须知", "夜班值班员 · 12 月 14 日", "Metro",
            "车要进站的时候，退到黄线后面。不管你听没听见车。",
            "这条线的末班车停运十一年了。可轨道隔一阵还是会震，风会从北口压过来，像有什么东西要进站。",
            "别去数它什么时候来。你只要记得：震的时候，脚底下不能是钢轨。"));

        ArchiveLog.Register(new ArchiveLog.Entry(
            "metro_b5", "站钟", "站务日志 · 摘抄", "Metro",
            "站厅两座钟停在 03:12，差三分钟到 03:15；旁边的数码牌是末班的点——11:55，一直没变。检修科来换过三次机芯，换完第二天又停回 03:12。后来就不换了。",
            "哪天它走了，就别站在轨道上。"));

        ArchiveLog.Register(new ArchiveLog.Entry(
            "metro_b6", "末班记录", "行车记录员 · 最后一页", "Metro",
            "送电以后轨排是活的。过轨，走板子。别信“就两步”。",
            "南头配电柜合闸那一刻，整条隧道的钢轨都会带电——这是老线的毛病，切断馈线也没用。",
            "检修楼梯口有一块，西走道南北各一块，车厢门前还有一块。认准板上的双箭头。"));

        ArchiveLog.Register(new ArchiveLog.Entry(
            "metro_b7", "03:15 调度室备忘", "值班调度 · 内部便签", "Metro",
            "北口街机里留了一套《轨箱调度》考核程序，过第 3 关机器会吐一枚旧代币，全 5 关还能借备用电容给机体补电。",
            "另外：隧道里每隔一阵会响起 03:15 的报时回声。别跑——停在黄线里面等它响完，钢轨边会凝出遗失的东西。",
            "你一跑，钟就会咬掉你的电。"));

        ArchiveLog.Register(new ArchiveLog.Entry(
            "metro_b8", "信号继电柱操作手册", "工务段 · 应急规程", "Metro",
            "安全岛中段与北段各立了一台信号继电柱（耗 8 电触发）：",
            "1. 停电期间拉响强闪：22 米内的黑暗轮廓会被频闪直接逼退，手电没电时救命用；",
            "2. 复电以后拍下接地：48 米内的带电轨排会临时短路断电 15 秒，来不及绕板子时可直接急穿！",
            "注意：每次接地都会引发短路巨响并闪烁站灯，40 秒冷却内不可连拍。"));

        ArchiveLog.Register(new ArchiveLog.Entry(
            "metro_b9", "03:15 车头值班员", "站台观察记录 · 编号 0315", "Metro",
            "安全岛西侧立着一具由退役列车驾驶室与站厅构件拼成的拟人机偶——表盘死停在 03:15，额前亮着青色的 EXIT 字样。",
            "它没有攻击性，也不会追逐活人，只会在有人经过时缓缓转过头，用下颌的 PA 广播重复停电与复电后的站台守则。",
            "没人知道是谁把它焊在这里的。每次想问它出口在哪，它只会轻轻点一下头。"));
    }
}
