using System;

/// <summary>遗留任务进度所依赖的世界事实。只放跨程序集可见、可被 World 层上报的离散事件。</summary>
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

/// <summary>旧系统遗留任务的一条静态定义。没有签发方、没有排序、没有接单 / 交差。</summary>
[Serializable]
public sealed class ContractDefinition
{
    public string id;
    public string title;
    public string world;
    public string summary;
    public string fieldHint;
    /// <summary>难度档（易 / 中 / 难 / 综合）；同难度档同酬，奖励与编号、完成顺序无关。</summary>
    public string difficulty;
    public int reward;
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
/// 旧系统遗留任务目录（C# 静态表）。五条起步全部可见可做，编号只是旧系统记录号，
/// 不代表先后；完成条件挂在全局事实与收容台已入账条目上，条件满足后自动核验。
/// 奖励按难度档统一定价（易 40 / 中 70 / 难 110 / 综合 150，合计 440）。
/// </summary>
public static class ContractCatalog
{
    public static readonly ContractDefinition[] Definitions =
    {
        new ContractDefinition
        {
            id = "TH-001", title = "落袋为安", world = "任意层域", difficulty = "易",
            summary = "把可回收物和至少一件异常物带回实验室入账，证明你知道什么该捡、什么该封。",
            fieldHint = "先找废料，再找异常物；两样都要在收容台结算后自动核验。",
            reward = 40,
            requiredScrapPoints = 15, requiredSpecimens = 1, requireReturn = true
        },
        new ContractDefinition
        {
            id = "TH-002", title = "复明证词", world = "Metro 站", difficulty = "中",
            // 走查 2026-12-20 第 8 / 20 条：磁带在站厅北口站钟旁、不在车厢侧；配电室在南端平台、不在上层——
            // 任务记录是玩家第一份指路，两处都不能指错（只改描述，目标物与磁带位置不动）
            summary = "站台正在逐段熄灭。恢复全站供电，并从站厅北口带回一盘「复读磁带」。",
            fieldHint = "先上东侧楼梯到上层合副闸、取万用表，再南下到南端配电室接通带电线路。",
            reward = 70,
            requiredSpecimen = "复读磁带", requiredFacts = ContractWorldFact.MetroPower, requireReturn = true
        },
        new ContractDefinition
        {
            id = "TH-003", title = "17:59 交接", world = "工厂·昼 / 夜", difficulty = "中",
            summary = "深区里有一张停在 17:59 的考勤卡。把它带回来。",
            fieldHint = "深区在厂房最里头。最近那边路不太平。",
            reward = 70,
            requiredSpecimen = "停在 17:59 的考勤卡",
            requiredFacts = ContractWorldFact.FactorySolved,
            requireReturn = true
        },
        new ContractDefinition
        {
            id = "TH-004", title = "水线以下", world = "水淹区", difficulty = "难",
            summary = "入口会在身后锁死。找到工具和燃料打开保险箱，拿钥匙开闸，再活着回到实验室。",
            fieldHint = "先找修理工具，再找燃料；保险箱打开后拿钥匙，出口门的锁孔会认它。",
            reward = 110,
            requiredFacts = ContractWorldFact.FloodedSafe | ContractWorldFact.FloodedDoor,
            requireReturn = true
        },
        new ContractDefinition
        {
            id = "TH-005", title = "阈限总账", world = "全部层域", difficulty = "综合",
            summary = "旧系统总账：一次结清三项旧账——Metro 复明、夜班抵达工厂深区、水淹区开箱与开闸，并带回两件异常物。",
            fieldHint = "顺序不限。全部条件满足并回到实验室后自动核验入账。",
            reward = 150,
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
