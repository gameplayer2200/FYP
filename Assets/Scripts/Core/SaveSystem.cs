using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 进度存档（Core 静态）：把"已落袋"的进度写成一份 JSON，读档时原样还原。
///
/// 【存什么】只存回到实验室也带得走的东西：回收点数、拿到过的装备、已收容的异常物档案。
/// 随身但还没收容的异常物与废料不存——它们本来就"只有带回实验室才算收益"，与瘫倒散失是同一条规则。
///
/// 【不存什么】异世界的状态（渐熄进度、昼夜班次、水淹区闭环、撤离倒计时、门的开闭）一概不存：
/// 读档一律回到实验室重新出发，异世界按新的一局重置。这样存档与世界装卸互不纠缠，
/// 不会出现"读档后 Metro 熄到一半、可灯组对象还没装载"这类时序问题。
///
/// 【为什么是分节登记】要存的状态分散在几个程序集里（Core 的装备与点数、Content 的收容档案），
/// 而 ADR-0004 规定依赖单向，这里不能反向引用它们。所以各程序集各自登记一个分节
/// （<see cref="ISaveSection"/>），存档只负责拼文件、读文件、按节分发——同 EmfStorm / SalvageLedger 的静态桥思路。
/// </summary>
public static class SaveSystem
{
    private const int CurrentVersion = 1;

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
        public List<Entry> sections;
    }

    private static readonly Dictionary<string, ISaveSection> sections = new Dictionary<string, ISaveSection>();

    private static SaveFile pending;   // 已读入、等待还原的存档
    private static bool infoLoaded;
    private static SaveFile info;      // 只为回答"有没有存档、什么时候存的"

    public static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "save.json"); }
    }

    /// <summary>登记一个分节。同名重复登记以最后一次为准。</summary>
    public static void Register(ISaveSection section)
    {
        if (section == null || string.IsNullOrEmpty(section.Key)) return;
        sections[section.Key] = section;
    }

    /// <summary>存档文件是否存在且读得出来。</summary>
    public static bool HasSave
    {
        get { EnsureInfo(); return info != null; }
    }

    /// <summary>存档的保存时刻（本地时间）；没有存档为 null。</summary>
    public static DateTime? SavedAt
    {
        get { EnsureInfo(); return info != null ? (DateTime?)(new DateTime(info.ticks, DateTimeKind.Utc).ToLocalTime()) : null; }
    }

    /// <summary>存档时刻的短文本（如 12-12 02:11）；没有存档返回空串。</summary>
    public static string SavedAtText
    {
        get { DateTime? t = SavedAt; return t.HasValue ? t.Value.ToString("MM-dd HH:mm") : string.Empty; }
    }

    /// <summary>保存：把全部分节写成一份文件。写失败只记一条警告，返回 false。</summary>
    public static bool Write()
    {
        var file = new SaveFile { version = CurrentVersion, ticks = DateTime.UtcNow.Ticks, sections = new List<Entry>() };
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
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(file, true));
            File.Copy(tmp, FilePath, true);
            File.Delete(tmp);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] 存档写入失败：" + e.Message);
            return false;
        }

        info = file;
        infoLoaded = true;
        return true;
    }

    /// <summary>读入存档，等待 <see cref="Apply"/> 还原。没有存档或文件损坏时返回 false。</summary>
    public static bool Read()
    {
        var file = LoadFile();
        if (file == null) return false;
        pending = file;
        return true;
    }

    /// <summary>还原 <see cref="Read"/> 读入的存档。存档里没有的分节按新游戏清零（异世界进度不存）。</summary>
    public static void Apply()
    {
        var file = pending;
        pending = null;
        if (file == null) return;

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
    }

    /// <summary>新游戏：全部分节清回开局状态。</summary>
    public static void ResetAll()
    {
        pending = null;
        foreach (var kv in sections)
        {
            try { kv.Value.Reset(); }
            catch (Exception e) { Debug.LogWarning("[Save] 分节 " + kv.Key + " 复位失败：" + e.Message); }
        }
    }

    /// <summary>删除存档文件（设置文件不动）。</summary>
    public static void Delete()
    {
        pending = null;
        info = null;
        infoLoaded = true;
        try { if (File.Exists(FilePath)) File.Delete(FilePath); }
        catch (Exception e) { Debug.LogWarning("[Save] 存档删除失败：" + e.Message); }
    }

    private static SaveFile LoadFile()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(FilePath));
            if (file == null || file.version > CurrentVersion || file.sections == null) return null;
            return file;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] 存档读取失败：" + e.Message);
            return null;
        }
    }

    private static void EnsureInfo()
    {
        if (infoLoaded) return;
        info = LoadFile();
        infoLoaded = true;
    }
}
