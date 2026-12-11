using UnityEngine;

/// <summary>
/// <see cref="WorldStreamer"/> 的"整局切换"那一半：读档 / 返回主菜单要把所有世界一次性换掉，
/// 装卸器的逐帧裁决管不了这种整场景替换，这里负责切换前排队排空、切换后清账。
///
/// 为什么要排空再切：装卸器会把邻居世界预载到 0.9 停着（allowSceneActivation = false，见 BeginLoad）。
/// Unity 的场景激活按 op 创建顺序串行放行——有一个 op 停在 0.9，后面任何场景装载
/// （包括整场景替换的那一次 LoadScene）都激活不了。所以切换前先让装卸器把在途的世界全部激活落地。
/// </summary>
public static partial class WorldStreamer
{
    /// <summary>整场景切换排队中：装卸器不再发起新的装载，只等在途的落地。</summary>
    public static bool SceneSwitchPending { get; private set; }

    /// <summary>开始为整场景切换排队（读档 / 返回主菜单）。之后每帧调 <see cref="DrainForSceneSwitch"/> 直到它返回 true。</summary>
    public static void BeginSceneSwitch()
    {
        SceneSwitchPending = true;
    }

    /// <summary>
    /// 排空在途的装载 / 卸载。返回 true = 已经没有在途操作，可以安全做整场景替换。
    ///
    /// 放行走装卸器自己的激活路径：把"待激活"的世界记成门主动请求，下一帧 Tick 就会激活它，
    /// 并把 op 从账上摘干净。直接去改 allowSceneActivation 会留下一条谁也清不掉的记录。
    /// </summary>
    public static bool DrainForSceneSwitch()
    {
        foreach (string w in preloaded) forced.Add(w);

        return pending.Count == 0 && preloaded.Count == 0 && activating.Count == 0 && unloading.Count == 0
            && preloadOps.Count == 0 && preloadedOps.Count == 0;
    }

    /// <summary>排空超时后的兜底：把还停着的 op 直接放行，免得它挡住后面的整场景替换。</summary>
    public static void ForceReleaseParkedOps()
    {
        foreach (var kv in preloadOps) if (kv.Value != null) kv.Value.allowSceneActivation = true;
        foreach (var kv in preloadedOps) if (kv.Value != null) kv.Value.allowSceneActivation = true;
    }

    /// <summary>
    /// 整场景替换之后清账：在途 op、逐帧记账、起始世界登记全部作废，等下一次 Tick 按玩家所在场景重新认起始世界。
    /// 只能在新场景装载完成之后调。登记表只摘掉已销毁的门，不整表清空——新场景的门在装载时就已经登记进去了。
    /// </summary>
    public static void ResetSession()
    {
        SceneSwitchPending = false;

        pending.Clear();
        preloaded.Clear();
        activating.Clear();
        unloading.Clear();
        blocked.Clear();
        forced.Clear();
        outstanding.Clear();
        preloadOps.Clear();
        preloadedOps.Clear();
        nearestDist.Clear();
        nearestRadius.Clear();
        wanted.Clear();
        nearWanted.Clear();
        pinned.Clear();
        neighborhood.Clear();
        neighborhoodNext.Clear();

        for (int i = windows.Count - 1; i >= 0; i--)
            if (windows[i] == null) windows.RemoveAt(i);

        homeWorld = null;
        currentWorld = null;
        neighborhoodOrigin = null;
        graphDirty = true;
        framesSinceActivate = 999;
        calmFrames = 0;
        activateGateFrames = 0;

        ScheduleUnloadSweep();   // 整局换掉之后，把上一局的纹理网格真正还给内存
    }
}
