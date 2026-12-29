using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 进度存档（Core 静态）：三个档位，每个档位一份 JSON；读档时原样还原。
///
/// 【档位】档位 1~3 各一个文件（save_1.json …）。一局开始时绑定一个档位（主菜单的「继续 / 新游戏」选的那个），
/// 自动存档只写绑定的那个。编辑器里直接 Play 的调试会话没有绑定档位——那种会话不自动存，
/// 否则每按一次 Play 就把正式存档覆盖成开局的空状态（2026-12-12 实测踩过）。
/// 手动「保存进度」仍然可以选任意档位写入，写完这一局就改绑到它。
///
/// 【快照】每份档位带一份 <see cref="Snapshot"/>：保存时人在哪个世界、站在哪、朝哪、工厂上的是哪一班、
/// 累计玩了多久。这是「保存当前情况」的依据——读档不是回实验室重新出发，而是由 World 层的落位器
/// 按快照把那个世界装出来、把人放回原位。世界内部的谜题 / 门 / 拾取物 / 计时不存（见下），读档后是初始状态。
///
/// 【存什么】分两类。已落袋的进度：回收点数、拿到过的装备、已收容的异常物档案（各分节负责）。
/// 随身状态：电量、镜头俯仰（各分节负责）+ 上面的快照。
/// 随身但还没收容的异常物与废料不存——它们本来就"只有带回实验室才算收益"，与瘫倒散失是同一条规则。
///
/// 【不存什么】异世界内部的状态（渐熄进度、机器与谜题、门的开闭、拾取物、撤离倒计时、敌人）一概不存：
/// 读档时那个世界按新的一局重新装载。这样存档与世界装卸互不纠缠，
/// 不会出现"读档后 Metro 熄到一半、可灯组对象还没装载"这类时序问题。
///
/// 【为什么是分节登记】要存的状态分散在几个程序集里（Core 的装备与点数、Player 的电量、Content 的收容档案），
/// 而 ADR-0004 规定依赖单向，这里不能反向引用它们。所以各程序集各自登记一个分节
/// （<see cref="ISaveSection"/>），存档只负责拼文件、读文件、按节分发——同 EmfStorm / SalvageLedger 的静态桥思路。
/// </summary>
public static class SaveSystem
{
    private const int CurrentVersion = 1;

    /// <summary>档位数。主菜单 / 暂停菜单的档位卡按它画。</summary>
    public const int SlotCount = 3;

    /// <summary>一个可存档的模块。Capture / Restore / Reset 都由登记方在自己的程序集里实现。</summary>
    public interface ISaveSection
    {
        /// <summary>分节名，存档文件里按它对号。</summary>
        string Key { get; }

        /// <summary>取出要落盘的内容（JSON）；没有要存的返回 null。</summary>
        string Capture();

        /// <summary>读档：把片段还原成状态。</summary>
        void Restore(string json);

        /// <summary>新游戏：清回开局状态。</summary>
        void Reset();
    }

    /// <summary>
    /// 玩家处境快照：保存在档位文件头上的"当时的情况"。只记"人在哪、朝哪、哪一班"，
    /// 世界内部状态不在这里（读档后世界是初始状态，见类注释）。
    /// </summary>
    [Serializable]
    public class Snapshot
    {
        /// <summary>所在世界（场景名）；空 = 实验室。</summary>
        public string world;

        /// <summary>有没有落点。保存时玩家不在场（理论上不会）就为 false，读档按出生点。</summary>
        public bool hasPosition;

        public float x, y, z;

        /// <summary>身体朝向（度，绕世界 Y）。</summary>
        public float yaw;

        /// <summary>镜头俯仰（度，正值 = 低头）。</summary>
        public float pitch;

        /// <summary>工厂班次（<see cref="FactoryShift.Phase"/> 的整数值）。不在工厂时无意义。</summary>
        public int phase;

        /// <summary>累计游玩时长（秒）。只用来在档位卡上显示。</summary>
        public float playedSeconds;

        /// <summary>存档那一刻的回收点数——只为档位卡显示，真正的点数在 core 分节。</summary>
        public int points;
    }

    /// <summary>档位卡要显示的内容（不还原存档也能读）。</summary>
    public struct Summary
    {
        public bool exists;
        public DateTime savedAt;

        /// <summary>存档里的快照；旧版单档存档没有快照，为 null（按实验室出生点处理）。</summary>
        public Snapshot snapshot;
    }

    [Serializable]
    private class Entry
    {
        public string key;
        public string json;
    }

    [Serializable]
    private class SaveFile
    {
        public int version;
        public long ticks;          // DateTime.UtcNow.Ticks
        public Snapshot snapshot;
        public List<Entry> sections;
    }

    private static readonly Dictionary<string, ISaveSection> sections = new Dictionary<string, ISaveSection>();

    private static SaveFile pending;   // 已读入、等待还原的存档
    private static Snapshot placement; // Apply 取出的快照，等落位器（World）来领

    /// <summary>本局绑定的档位（1 起）；0 = 没绑定（编辑器直接 Play 的调试会话）。</summary>
    public static int Slot { get; private set; }

    public static bool IsBound { get { return Slot > 0; } }

    /// <summary>这一局累计游玩时长（秒）。GameFlow 在游玩时累加，这里只负责存与还原。</summary>
    public static float PlayedSeconds { get; set; }

    /// <summary>
    /// 镜头俯仰的读取器，由 Player 程序集在启动时挂上（Core 不能反向引用 PlayerMovement）。
    /// 没挂上时快照里的俯仰记 0（落位器按默认视角处理）。
    /// </summary>
    public static Func<float> PitchProvider { get; set; }

    /// <summary>绑定档位：之后自动存档都写它。</summary>
    public static void Bind(int slot)
    {
        Slot = Mathf.Clamp(slot, 1, SlotCount);
    }

    public static void Unbind()
    {
        Slot = 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // 不清 sections：各程序集的分节在同一时机登记，清了可能落在它们后面。
        // PitchProvider 是无状态的静态方法组，留着无妨（清了反而可能清掉 Player 刚挂上的那个）。
#if UNITY_EDITOR
        editorTestDirectory = null;
#endif
        Slot = 0;
        pending = null;
        placement = null;
        PlayedSeconds = 0f;
        for (int i = 0; i <= SlotCount; i++) cache[i] = default(CacheEntry);
    }

#if UNITY_EDITOR
    private static string editorTestDirectory;

    /// <summary>仅用于编辑器独立验收。启动游戏前显式启用，本次 Play 的所有档位都在新目录中。</summary>
    public static string BeginIsolatedEditorTest()
    {
        if (!Application.isPlaying || IsBound || pending != null || placement != null)
            throw new InvalidOperationException("只能在未绑定档位、未开始读档的 Play 会话中启用验收目录。");
        if (editorTestDirectory != null) return editorTestDirectory;
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library",
            "SaveTests", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(root);
        editorTestDirectory = root;
        Array.Clear(cache, 0, cache.Length);
        Debug.Log("[Save] 编辑器验收目录，本次 Play 与正式档位隔离 " + root);
        return root;
    }
#endif

    // 只有本地验收包使用独立目录。启动时分配一次，菜单重进和读档沿用同一份。
#if FYP_METRO_CHECK && !UNITY_EDITOR
    private static string checkProfile;
    internal static string ProfileDirectory
    {
        get
        {
            if (checkProfile == null)
            {
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Checks", Guid.NewGuid().ToString("N")));
                Directory.CreateDirectory(path);
                checkProfile = path;
            }
            return checkProfile;
        }
    }
#else
    internal static string ProfileDirectory => Application.persistentDataPath;
#endif

    public static string SlotPath(int slot)
    {
#if UNITY_EDITOR
        if (editorTestDirectory != null)
            return Path.Combine(editorTestDirectory, "save_" + slot + ".json");
#endif
        MigrateLegacy();
        return Path.Combine(ProfileDirectory, "save_" + slot + ".json");
    }

    private static bool legacyMigrated;

    /// <summary>
    /// 旧版只有一个 save.json（2026-12-12 之前）。第一次用到档位时把它挪成档位 1，旧进度不丢。
    /// 只在档位 1 还不存在时挪，绝不覆盖已有的档位文件。
    /// </summary>
    private static void MigrateLegacy()
    {
        if (legacyMigrated) return;
        legacyMigrated = true;
        try
        {
            string legacy = Path.Combine(ProfileDirectory, "save.json");
            string first = Path.Combine(ProfileDirectory, "save_1.json");
            if (File.Exists(legacy) && !File.Exists(first)) File.Move(legacy, first);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] 旧存档迁移到档位 1 失败（不影响游戏）：" + e.Message);
        }
    }

    /// <summary>登记一个分节。同名重复登记以最后一次为准。</summary>
    public static void Register(ISaveSection section)
    {
        if (section == null || string.IsNullOrEmpty(section.Key)) return;
        sections[section.Key] = section;
    }

    // ─────────────────────────────────────────────────────────────
    // 档位卡信息（不还原，只读文件头）
    // ─────────────────────────────────────────────────────────────

    private struct CacheEntry
    {
        public bool probed;
        public DateTime stamp;
        public SaveFile file;
    }

    private static readonly CacheEntry[] cache = new CacheEntry[SlotCount + 1];

    /// <summary>某个档位有没有存档、什么时候存的、里面是什么情况。slot 越界按空档位返回。</summary>
    public static Summary GetSummary(int slot)
    {
        var s = new Summary();
        if (slot < 1 || slot > SlotCount) return s;
        var file = LoadFileCached(slot);
        if (file == null) return s;
        s.exists = true;
        s.savedAt = new DateTime(file.ticks, DateTimeKind.Utc).ToLocalTime();
        s.snapshot = file.snapshot;
        return s;
    }

    /// <summary>任意档位里有存档。</summary>
    public static bool HasAnySave
    {
        get { for (int i = 1; i <= SlotCount; i++) if (GetSummary(i).exists) return true; return false; }
    }

    /// <summary>某个档位的保存时刻短文本（如 12-12 22:15）；没有存档返回空串。</summary>
    public static string SavedAtText(int slot)
    {
        var s = GetSummary(slot);
        return s.exists ? s.savedAt.ToString("MM-dd HH:mm") : string.Empty;
    }

    private static SaveFile LoadFileCached(int slot)
    {
        DateTime stamp;
        try { stamp = File.GetLastWriteTimeUtc(SlotPath(slot)); }
        catch (Exception) { stamp = DateTime.MinValue; }

        // 菜单每帧都要画档位卡：按文件修改时间缓存，文件没动就不重复读盘
        if (!cache[slot].probed || cache[slot].stamp != stamp)
        {
            cache[slot] = new CacheEntry { probed = true, stamp = stamp, file = LoadFile(slot) };
        }
        return cache[slot].file;
    }

    private static void Invalidate(int slot)
    {
        if (slot >= 0 && slot <= SlotCount) cache[slot] = default(CacheEntry);
    }

    // ─────────────────────────────────────────────────────────────
    // 存 / 读 / 还原
    // ─────────────────────────────────────────────────────────────

    /// <summary>保存到本局绑定的档位。没绑定档位（调试会话）返回 false，什么都不写。</summary>
    public static bool Write()
    {
        return IsBound && Write(Slot);
    }

    /// <summary>保存到指定档位（覆盖已有存档由调用方先确认）。写失败只记一条警告，返回 false。</summary>
    public static bool Write(int slot)
    {
        if (slot < 1 || slot > SlotCount) return false;

        var file = new SaveFile
        {
            version = CurrentVersion,
            ticks = DateTime.UtcNow.Ticks,
            snapshot = CaptureSnapshot(),
            sections = new List<Entry>()
        };
        foreach (var kv in sections)
        {
            string json;
            try { json = kv.Value.Capture(); }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] 分节 " + kv.Key + " 取数失败，按空处理：" + e.Message);
                json = null;
            }
            if (json != null) file.sections.Add(new Entry { key = kv.Key, json = json });
        }

        try
        {
            // 先写临时文件再覆盖：写到一半断电 / 崩溃时，旧存档还在。
            string tmp = SlotPath(slot) + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(file, true));
            File.Copy(tmp, SlotPath(slot), true);
            File.Delete(tmp);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] 存档写入失败：" + e.Message);
            return false;
        }

        Invalidate(slot);
        return true;
    }

    private static Snapshot CaptureSnapshot()
    {
        var s = new Snapshot
        {
            world = WorldPresence.Current,
            phase = (int)FactoryShift.Current,
            playedSeconds = PlayedSeconds,
            points = SalvageLedger.Points
        };

        var root = PlayerRef.Root;
        if (root != null)
        {
            Vector3 p = root.position;
            s.hasPosition = true;
            s.x = p.x; s.y = p.y; s.z = p.z;
            s.yaw = root.eulerAngles.y;
        }
        if (PitchProvider != null)
        {
            try { s.pitch = PitchProvider(); }
            catch (Exception) { /* 读不到就按默认视角 */ }
        }
        return s;
    }

    /// <summary>读入某个档位，等待 <see cref="Apply"/> 还原。没有存档或文件损坏时返回 false。</summary>
    public static bool Read(int slot)
    {
        var file = LoadFile(slot);
        if (file == null) return false;
        pending = file;
        return true;
    }

    /// <summary><see cref="Read"/> 已读入、尚未 <see cref="Apply"/> 的快照（给读档流程预判目标世界用）。</summary>
    public static Snapshot PendingSnapshot { get { return pending != null ? pending.snapshot : null; } }

    /// <summary>
    /// 还原 <see cref="Read"/> 读入的存档。存档里没有的分节按新游戏清零（异世界进度不存）。
    /// 快照不在这里消费：它被存进 <see cref="Placement"/>，等场景装载完成后由落位器来领。
    /// </summary>
    public static void Apply()
    {
        var file = pending;
        pending = null;
        if (file == null) return;

        placement = file.snapshot;
        PlayedSeconds = placement != null ? placement.playedSeconds : 0f;

        // 工厂班次要赶在工厂场景装载之前拨好：FactoryTimeSwap 在 Awake 里就按当前班次设相机遮罩，
        // 晚一步玩家会先看见另一层。只拨静态状态、不发事件——订阅方这时都还没出生。
        if (placement != null)
            FactoryShift.RestorePhase(placement.phase == (int)FactoryShift.Phase.Night
                ? FactoryShift.Phase.Night : FactoryShift.Phase.Day);

        foreach (var kv in sections)
        {
            Entry hit = file.sections.Find(e => e.key == kv.Key);
            try
            {
                if (hit != null && !string.IsNullOrEmpty(hit.json)) kv.Value.Restore(hit.json);
                else kv.Value.Reset();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] 分节 " + kv.Key + " 还原失败，改按新游戏处理：" + e.Message);
                kv.Value.Reset();
            }
        }

        // 电子幽灵 R5：存档再读取视为玩家「完全停止观测」——
        // 观测链断开、幽灵消失、穿门出没计数清零、电量道具禁用解除。
        Afterimage07State.NotifyLoadReset();
    }

    /// <summary>读档快照（Apply 之后才有；旧版存档为 null）。落位器用 <see cref="TakePlacement"/> 领走。</summary>
    public static Snapshot Placement { get { return placement; } }

    public static Snapshot TakePlacement()
    {
        var s = placement;
        placement = null;
        return s;
    }

    /// <summary>新游戏：全部分节清回开局状态。</summary>
    public static void ResetAll()
    {
        pending = null;
        placement = null;
        PlayedSeconds = 0f;
        foreach (var kv in sections)
        {
            try { kv.Value.Reset(); }
            catch (Exception e) { Debug.LogWarning("[Save] 分节 " + kv.Key + " 复位失败：" + e.Message); }
        }
        Afterimage07State.NotifyLoadReset();
    }

    /// <summary>删除某个档位（设置文件不动）。</summary>
    public static void Delete(int slot)
    {
        try { if (File.Exists(SlotPath(slot))) File.Delete(SlotPath(slot)); }
        catch (Exception e) { Debug.LogWarning("[Save] 存档删除失败：" + e.Message); }
        Invalidate(slot);
    }

    private static SaveFile LoadFile(int slot)
    {
        try
        {
            string path = SlotPath(slot);
            if (!File.Exists(path)) return null;
            var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));
            if (file == null || file.version > CurrentVersion || file.sections == null) return null;
            return file;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] 存档读取失败：" + e.Message);
            return null;
        }
    }
}
