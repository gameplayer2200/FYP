using System;

/// <summary>委托进度所依赖的世界事实。只放跨程序集可见、可被 World 层上报的离散事件。</summary>
[Flags]
public enum ContractWorldFact
{
    None = 0,
    MetroPower = 1 << 0,
    FactorySolved = 1 << 1,
    FactoryLockedNight = 1 << 2,
    FloodedSafe = 1 << 3,
    FloodedDoor = 1 << 4,
    All = MetroPower | FactorySolved | FactoryLockedNight | FloodedSafe | FloodedDoor
}

[Serializable]
public sealed class ContractDefinition
{
    public string id;
    public string title;
    public string issuer;
    public string world;
    public string summary;
    public string fieldHint;
    public int reward;
    public int bonus;
    public string bonusText;
    public int requiredScrapPoints;
    public int requiredSpecimens;
    public string requiredSpecimen;
    public ContractWorldFact requiredFacts;
    public bool requireReturn;
}

public struct ContractObjectiveStatus
{
    public string label;
    public string detail;
    public bool done;
}

/// <summary>
/// 主线委托目录。当前做成 C# 静态目录，先把玩法闭环落地；
/// 以后要扩成 ScriptableObject 时，ContractSystem 只依赖这张表的字段形状，UI 不用改。
/// </summary>
public static class ContractCatalog
{
    public static readonly ContractDefinition[] Definitions =
    {
        new ContractDefinition
        {
            id = "TH-001", title = "落袋为安", issuer = "资产回收科", world = "任意层域",
            summary = "第一次独立值班。把可回收物和至少一件异常物带回实验室，证明你知道什么该捡、什么该封。",
            fieldHint = "先找废料，再找异常物；两样都要在收容台结算后才能交差。",
            reward = 30, bonus = 10, bonusText = "无瘫倒完成",
            requiredScrapPoints = 15, requiredSpecimens = 1, requireReturn = true
        },
        new ContractDefinition
        {
            id = "TH-002", title = "复明证词", issuer = "Metro 调度室", world = "Metro 站",
            // 走查 2026-12-20 第 8 / 20 条：磁带在站厅北口站钟旁、不在车厢侧；配电室在南端平台、不在上层——
            // 订单是玩家接到的第一份指路，两处都不能指错（只改描述，目标物与磁带位置不动）
            summary = "站台正在逐段熄灭。恢复全站供电，并从站厅北口带回一盘「复读磁带」。",
            fieldHint = "先上东侧楼梯到上层合副闸、取万用表，再南下到南端配电室接通带电线路。",
            reward = 45, bonus = 15, bonusText = "无瘫倒完成",
            requiredSpecimen = "复读磁带", requiredFacts = ContractWorldFact.MetroPower, requireReturn = true
        },
        new ContractDefinition
        {
            id = "TH-003", title = "17:59 交接", issuer = "工厂值班室", world = "工厂·昼 / 夜",
            summary = "深区里有一张停在 17:59 的考勤卡。把它带回来。",
            fieldHint = "深区在厂房最里头。最近那边路不太平。",
            reward = 60, bonus = 20, bonusText = "无瘫倒完成",
            requiredSpecimen = "停在 17:59 的考勤卡",
            requiredFacts = ContractWorldFact.FactorySolved,
            requireReturn = true
        },
        new ContractDefinition
        {
            id = "TH-004", title = "水线以下", issuer = "水务封存组", world = "水淹区",
            summary = "入口会在身后锁死。找到工具和燃料打开保险箱，拿钥匙开闸，再活着回到实验室。",
            fieldHint = "先找修理工具，再找燃料；保险箱打开后拿钥匙，出口门的锁孔会认它。",
            reward = 75, bonus = 25, bonusText = "无瘫倒完成",
            requiredFacts = ContractWorldFact.FloodedSafe | ContractWorldFact.FloodedDoor,
            requireReturn = true
        },
        new ContractDefinition
        {
            id = "TH-005", title = "阈限总账", issuer = "门阈校准委员会", world = "全部层域",
            summary = "一次结清三项旧账：Metro 复明、夜班抵达工厂深区、水淹区开闸，并带回两件异常物。",
            fieldHint = "顺序不限。完成全部目标后经任意门回实验室，在任务提示板上按 C 交差。",
            reward = 120, bonus = 40, bonusText = "无瘫倒完成",
            requiredSpecimens = 2,
            requiredFacts = ContractWorldFact.MetroPower | ContractWorldFact.FactorySolved
                | ContractWorldFact.FloodedSafe | ContractWorldFact.FloodedDoor,
            requireReturn = true
        }
    };

    public static string FactLabel(ContractWorldFact fact)
    {
        switch (fact)
        {
            case ContractWorldFact.MetroPower: return "恢复 Metro 全站供电";
            case ContractWorldFact.FactorySolved: return "夜班抵达工厂深区";
            case ContractWorldFact.FactoryLockedNight: return "把排班钟锁定在夜班";
            case ContractWorldFact.FloodedSafe: return "打开水淹区保险箱";
            case ContractWorldFact.FloodedDoor: return "用钥匙打开水淹区出口门";
            default: return "未知世界事件";
        }
    }
}
