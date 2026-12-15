using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 世界音频隔离：常驻世界（开局即装载并激活的那几个）里的音源只允许"玩家当前所在世界"发声。
///
/// 为什么需要它：为了让穿门没有装载/激活成本，链式世界开局就常驻并全部激活
/// （见 WorldStreamer.ChainWorlds）。场景一激活，它自带的音源就开始播——
/// 玩家还站在实验室里，地铁的风压轰鸣、水淹区的风声就已经在响了。
///
/// 做法：按"场景"整批静音，而不是逐个世界去猜哪个音源该关：
///   · 场景名 == 当前世界 → 不静音；
///   · DontDestroyOnLoad（全局 UI / 提示条 / 玩家常驻件）→ 永不静音；
///   · 其它场景 → AudioSource.mute = true（保留播放进度，回去时接着响，不重启循环）。
/// 特例：玩家自己挂在根对象下的音源（脚步、电量提示）永远放行——玩家对象的归属场景
/// 永远是最初的实验室，进地铁后实验室整体被静音，但玩家自己的声音不能跟着哑。
///
/// 2026-12-16 修的两个漏音根因：
///   ① **装载中的场景不计数**——异步装载开始时 sceneCount 就 +1，但那时场景还没激活
///      （isLoaded = false），第一次扫描跳过了它；等它真正激活，sceneCount 不变，
///      "数量没变就不重扫"的判断让这批音源永远没被静音。现在改为跟踪"已装载场景的句柄签名"，
///      激活那一刻签名就变，立即重扫。
///   ② **音源藏在预制件实例里 / 运行时才生成**——一次性缓存列表会漏掉后加的音源。
///      现在每 <see cref="RescanSeconds"/> 秒重扫一次（含预制件实例），并且每次 Sync
///      都把缓存里的音源逐帧核对一遍（几十个布尔判断，可忽略）。
///
/// 另外订阅 sceneLoaded：场景刚激活时就地静音，不等下一次 Tick，避免开头半秒的环境声。
/// </summary>
public static class WorldAudioGate
{
    private const string PersistentScene = "DontDestroyOnLoad";

    /// <summary>重扫周期（秒）：覆盖运行中才生成的音源。</summary>
    private const float RescanSeconds = 0.5f;

    private static string appliedWorld;
    private static int appliedSignature = int.MinValue;
    private static float nextScan;
    private static bool dirty = true;
    private static bool hooked;

    /// <summary>单个场景的音源清单（场景句柄作键；场景更新时原地重建）。</summary>
    private sealed class Entry
    {
        public Scene scene;
        public string name;
        public readonly List<AudioSource> sources = new List<AudioSource>(32);
    }

    private static readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>();
    private static readonly List<int> stale = new List<int>(8);
    private static readonly List<GameObject> roots = new List<GameObject>(256);
    private static readonly List<AudioSource> found = new List<AudioSource>(512);

    /// <summary>下次 Sync 强制重扫（运行中新增音源后调用）。</summary>
    public static void MarkDirty() { dirty = true; }

    private static void EnsureHooked()
    {
        if (hooked) return;
        hooked = true;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        SceneManager.sceneUnloaded += HandleSceneUnloaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        dirty = true;
        // 场景刚激活就地静音（预制件里的 PlayOnAwake 音源在这一刻起播）：
        // 不等下一次 Sync，否则开头半秒的环境声会漏出来。
        if (string.IsNullOrEmpty(appliedWorld) || IsAudible(scene.name)) return;
        ScanScene(scene);
        Entry entry;
        if (entries.TryGetValue(scene.handle, out entry)) MuteEntry(entry);
    }

    private static void HandleSceneUnloaded(Scene scene)
    {
        dirty = true;
        entries.Remove(scene.handle);
    }

    private static bool IsAudible(string sceneName)
    {
        return sceneName == appliedWorld || sceneName == PersistentScene;
    }

    /// <summary>
    /// 按当前世界静音/放行各场景音源。幂等；每次都做一遍"核对"，
    /// 重扫按周期或场景签名变化触发。
    /// </summary>
    public static void Sync(string currentWorld)
    {
        if (string.IsNullOrEmpty(currentWorld)) return;
        EnsureHooked();

        int signature = SceneSignature();
        bool needScan = dirty
                        || currentWorld != appliedWorld
                        || signature != appliedSignature
                        || Time.unscaledTime >= nextScan;

        appliedWorld = currentWorld;

        if (needScan)
        {
            dirty = false;
            appliedSignature = signature;
            nextScan = Time.unscaledTime + RescanSeconds;
            Rescan();
        }

        Enforce();
    }

    /// <summary>已装载场景的句柄签名：装载中的场景激活时（sceneCount 不变）也会变。</summary>
    private static int SceneSignature()
    {
        int hash = 17;
        int count = SceneManager.sceneCount;
        for (int i = 0; i < count; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            hash = hash * 31 + scene.handle;
        }
        return hash * 31 + count;
    }

    /// <summary>把每个已装载场景的音源重新收集一遍（含预制件实例与运行时生成的音源）。</summary>
    private static void Rescan()
    {
        int count = SceneManager.sceneCount;
        stale.Clear();
        foreach (var kv in entries) stale.Add(kv.Key);

        for (int i = 0; i < count; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            stale.Remove(scene.handle);
            ScanScene(scene);
        }

        for (int i = 0; i < stale.Count; i++) entries.Remove(stale[i]);
    }

    private static void ScanScene(Scene scene)
    {
        Entry entry;
        if (!entries.TryGetValue(scene.handle, out entry))
        {
            entry = new Entry();
            entries[scene.handle] = entry;
        }

        entry.scene = scene;
        entry.name = scene.name;
        entry.sources.Clear();

        roots.Clear();
        scene.GetRootGameObjects(roots);
        for (int i = 0; i < roots.Count; i++)
        {
            var root = roots[i];
            if (root == null) continue;
            found.Clear();
            root.GetComponentsInChildren(true, found);
            for (int s = 0; s < found.Count; s++)
                if (found[s] != null) entry.sources.Add(found[s]);
        }
        roots.Clear();
    }

    /// <summary>
    /// 一句状态摘要（开局部署完成时打进控制台）：每个已装载场景是放行还是静音、静音几个音源。
    /// 排查「开局还能听见别的世界的声音」时先看这一行。
    /// </summary>
    public static string Describe()
    {
        var sb = new System.Text.StringBuilder(128);
        foreach (var kv in entries)
        {
            var e = kv.Value;
            if (!e.scene.isLoaded) continue;
            if (sb.Length > 0) sb.Append(" · ");
            sb.Append(e.name).Append(IsAudible(e.name) ? " 放行" : " 静音").Append(e.sources.Count);
        }
        return sb.Length == 0 ? "（还没有装载场景）" : sb.ToString();
    }

    /// <summary>逐帧核对：不该响的场景里，所有音源保持 mute。</summary>
    private static void Enforce()
    {
        foreach (var kv in entries)
        {
            if (IsAudible(kv.Value.name)) ReleaseEntry(kv.Value);
            else MuteEntry(kv.Value);
        }
    }

    private static void MuteEntry(Entry entry)
    {
        var list = entry.sources;
        for (int s = 0; s < list.Count; s++)
        {
            var a = list[s];
            if (a == null || a.mute) continue;
            // 玩家自己的声音永远放行（玩家对象归在初始世界场景里）
            if (PlayerRef.Root != null && a.transform.IsChildOf(PlayerRef.Root)) continue;
            a.mute = true;
        }
    }

    private static void ReleaseEntry(Entry entry)
    {
        var list = entry.sources;
        for (int s = 0; s < list.Count; s++)
        {
            var a = list[s];
            if (a != null && a.mute) a.mute = false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        appliedWorld = null;
        appliedSignature = int.MinValue;
        nextScan = 0f;
        dirty = true;
        hooked = false;
        entries.Clear();
    }
}