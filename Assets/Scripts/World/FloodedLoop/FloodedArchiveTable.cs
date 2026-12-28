using UnityEngine;

/// <summary>
/// 水淹区专属残档条目（World）：与 <see cref="MetroArchiveTable"/> 同一范式——
/// 在运行时把水淹区自己的条目注册进 Core 的 ArchiveLog，不改公共文件。
/// id 以 flood_ 开头（world = 水淹区）。
///
/// 两篇都承担「教规则」的职责（Metro 用残档教轨道规则，这里教水位与漏电）：
///   · flood_b1 —— 水位会涨、保险箱与排水泵四步怎么做；
///   · flood_b2 —— 合闸之后一层水域带电（对应 FloodedLiveWire），要走二楼。
///
/// 注意：正典 §6 曾把「未投放的 flood_b1/flood_b2」列为已删除；现在两篇已真正投放进
/// Flooded_Grounds.unity（由 ArchivePickup 读取），重新成为正典条目。
/// </summary>
public static class FloodedArchiveTable
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Register()
    {
        ArchiveLog.Register(new ArchiveLog.Entry(
            "flood_b1", "温室值班表（浸水页）", "温室值班员 · 交接班", "水淹区",
            "雨停之后水没退，反倒慢慢往上涨。白天看不出来，隔一个班次，花坛就只剩沿了。",
            "二层北墙的配电箱得先补一枚保险丝、合上闸，排水泵才有电。别急着去转手轮——管路那头还有一道旁通阀，在南边卧室两张床的中间，不关死，手轮是咬不住的。",
            "水涨到一楼窗沿之前把手轮转起来，水就退得下去。转完别留在一楼。"));

        ArchiveLog.Register(new ArchiveLog.Entry(
            "flood_b2", "合闸须知", "水务封存组 · 现场卡", "水淹区",
            "合闸以后，泡在一楼水里的线都带电。水一没过脚踝，人站在里面就是在挨电。",
            "能走二楼就走二楼。非下水不可的话别停——蹚过去，别在水里站着。",
            "手轮转起来，泵一开，线路跟着一起断电，水也退。那枚保险丝是最后一道保险，别拔。"));
    }
}
