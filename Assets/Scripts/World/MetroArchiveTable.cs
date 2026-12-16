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
            "站厅两座钟停在 03:15。检修科来换过三次机芯，换完第二天又停回 03:15。后来就不换了。",
            "哪天它走了，就别站在轨道上。"));

        ArchiveLog.Register(new ArchiveLog.Entry(
            "metro_b6", "末班记录", "行车记录员 · 最后一页", "Metro",
            "送电以后轨排是活的。过轨，走板子。别信“就两步”。",
            "南头配电柜合闸那一刻，整条隧道的钢轨都会带电——这是老线的毛病，切断馈线也没用。",
            "板子在检修区口和车厢门口。踩着板子走，别的都别踩。"));
    }
}
