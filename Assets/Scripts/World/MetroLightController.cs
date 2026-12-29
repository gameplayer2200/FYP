using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Metro 灯光仲裁中枢（World）：把 <see cref="MetroBlackout"/> 的「逻辑供电状态」
/// 与各异常演出的「瞬态视觉覆写」解耦，根治异常重叠或跨过熄灯/复明时刻时把灯组写脏的问题。
///
/// 规则：
///   1. <see cref="MetroBlackout"/> 是每组灯逻辑真值（baseLit）的唯一写入者；
///   2. 异常演出（电磁风暴 / 幽灵进站 / 粉笔惊吓 / 暗影 / 末班冲刺）只提交带优先级的临时覆写；
///   3. 演出结束或 OnDisable 时清空自己的覆写，系统自动还原到当前真实的 baseLit（不会复活死灯，也不会把刚复明的灯再关黑）；
///   4. 互斥事件锁（TryAcquireEventLock）确保电磁风暴与幽灵进站不会同时撞车。
/// </summary>
public class MetroLightController : MonoBehaviour
{
    public const int PriorityAmbient = 10;     // 暗影潜行局部闪动
    public const int PriorityAnomaly = 20;     // 电磁风暴 / 幽灵进站
    public const int PriorityHighScare = 30;   // 粉笔逆行惊吓 / 末班车撤离追闪

    private struct OverrideEntry
    {
        public Object owner;
        public int priority;
        public int groupIndex; // -1 表示全部灯组
        public bool lit;
    }

    [SerializeField] private LightGroup[] groups;

    private bool[] baseLit;
    private readonly List<OverrideEntry> overrides = new List<OverrideEntry>();
    private Object activeEventOwner;
    private Object activeEmfStormOwner;

    public int GroupCount { get { return groups == null ? 0 : groups.Length; } }

    public LightGroup GetGroup(int index)
    {
        if (groups == null || index < 0 || index >= groups.Length) return null;
        return groups[index];
    }

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnEnable()
    {
        EnsureInitialized();
    }

    private void OnDisable()
    {
        // 组件卸载/场景切换时兜底释放 EmfStorm，防止 HUD 永久乱码
        if (activeEmfStormOwner != null)
        {
            EmfStorm.Set(false);
            activeEmfStormOwner = null;
        }
        activeEventOwner = null;
        overrides.Clear();
    }

    /// <summary>供 MetroBlackout 绑定或同步灯组列表。</summary>
    public void BindGroups(LightGroup[] lightGroups)
    {
        // 复用同一批灯时必须保留逻辑供电，不能把临时闪烁或电表覆盖重新读成底态。
        if (groups == lightGroups && baseLit != null && baseLit.Length == GroupCount) return;
        groups = lightGroups;
        baseLit = null;
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (groups == null || groups.Length == 0)
        {
            var mb = GetComponent<MetroBlackout>();
            if (mb != null && mb.Groups != null && mb.Groups.Length > 0)
                groups = mb.Groups;
        }
        int n = groups == null ? 0 : groups.Length;
        if (baseLit != null && baseLit.Length == n) return;
        baseLit = new bool[n];
        for (int i = 0; i < n; i++)
            baseLit[i] = groups[i] == null || groups[i].IsOn;
    }

    /// <summary>查询某灯组的逻辑供电状态（不受临时闪烁影响）。</summary>
    public bool GetBaseLit(int index)
    {
        EnsureInitialized();
        if (baseLit == null || index < 0 || index >= baseLit.Length) return true;
        return baseLit[index];
    }

    /// <summary>唯一由 MetroBlackout 调用：更新单个灯组的逻辑供电状态。</summary>
    public void SetBaseState(int index, bool lit, bool flicker = true)
    {
        EnsureInitialized();
        if (baseLit == null || index < 0 || index >= baseLit.Length) return;
        baseLit[index] = lit;
        ApplyGroup(index, flicker);
    }

    /// <summary>全站瞬时复明并清理所有旧异常覆写：MetroBlackout.RestoreAll 的非 Play 路径与级联收尾兜底。</summary>
    public void RestoreAllBase()
    {
        EnsureInitialized();
        if (baseLit == null) return;
        ClearRestoreBlocks();
        for (int i = 0; i < baseLit.Length; i++) baseLit[i] = true;
        for (int i = 0; i < baseLit.Length; i++)
        {
            if (groups[i] != null) groups[i].SetOn(true, false);
        }
    }

    /// <summary>
    /// 复明级联的第一步（走查 2026-12-20 第 17 条）：只清掉异常覆写 / EMF / 事件锁，逻辑供电不动——
    /// 轮到的灯组由 MetroBlackout 逐组 SetBaseState(true) 再闪两下。
    /// 不能像瞬时复明那样提前把 baseLit 全置真：级联期间任何 ApplyGroup（暗影退场的 ClearOverrides、
    /// 继电柱收尾……）都会把还没轮到的组直接点亮，级联就散了。
    /// </summary>
    public void BeginRestoreCascade()
    {
        EnsureInitialized();
        ClearRestoreBlocks();
    }

    private void ClearRestoreBlocks()
    {
        overrides.Clear();
        if (activeEmfStormOwner != null)
        {
            EmfStorm.Set(false);
            activeEmfStormOwner = null;
        }
        activeEventOwner = null;
    }

    /// <summary>大型异常互斥锁（电磁风暴 / 幽灵进站），同一时刻只放行一个。</summary>
    public bool TryAcquireEventLock(Object owner)
    {
        if (owner == null) return false;
        if (activeEventOwner != null && activeEventOwner != owner) return false;
        activeEventOwner = owner;
        return true;
    }

    public void ReleaseEventLock(Object owner)
    {
        if (activeEventOwner == owner) activeEventOwner = null;
    }

    /// <summary>由仲裁中枢代管 EmfStorm 归属，OnDisable 时自动清理。</summary>
    public void SetEmfStorm(Object owner, bool on)
    {
        if (on)
        {
            activeEmfStormOwner = owner;
            EmfStorm.Set(true);
        }
        else if (activeEmfStormOwner == owner || activeEmfStormOwner == null)
        {
            activeEmfStormOwner = null;
            EmfStorm.Set(false);
        }
    }

    /// <summary>提交单组临时视觉覆写（同 owner + 同组直接更新）。</summary>
    public void SetOverride(Object owner, int priority, int groupIndex, bool lit)
    {
        EnsureInitialized();
        if (owner == null || groups == null || groupIndex < 0 || groupIndex >= groups.Length) return;

        for (int i = 0; i < overrides.Count; i++)
        {
            if (overrides[i].owner == owner && overrides[i].groupIndex == groupIndex)
            {
                var e = overrides[i];
                e.priority = priority;
                e.lit = lit;
                overrides[i] = e;
                ApplyGroup(groupIndex, false);
                return;
            }
        }
        overrides.Add(new OverrideEntry { owner = owner, priority = priority, groupIndex = groupIndex, lit = lit });
        ApplyGroup(groupIndex, false);
    }

    /// <summary>提交全部灯组的临时视觉覆写。</summary>
    public void SetAllOverride(Object owner, int priority, bool lit)
    {
        EnsureInitialized();
        if (owner == null || groups == null) return;
        for (int i = 0; i < groups.Length; i++)
            SetOverride(owner, priority, i, lit);
    }

    /// <summary>清除某个异常提交的全部覆写，并将受影响的灯组立刻对齐到当前真实逻辑状态。</summary>
    public void ClearOverrides(Object owner)
    {
        EnsureInitialized();
        if (owner == null) return;
        bool removed = false;
        for (int i = overrides.Count - 1; i >= 0; i--)
        {
            if (overrides[i].owner == owner || overrides[i].owner == null)
            {
                overrides.RemoveAt(i);
                removed = true;
            }
        }
        if (removed && groups != null)
        {
            for (int i = 0; i < groups.Length; i++)
                ApplyGroup(i, false);
        }
    }

    /// <summary>返回距世界坐标最近的灯组下标（无则 -1）。</summary>
    public int FindNearestGroupIndex(Vector3 worldPos)
    {
        EnsureInitialized();
        if (groups == null || groups.Length == 0) return -1;
        int best = -1;
        float bestSqr = float.MaxValue;
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] == null) continue;
            float d = (groups[i].transform.position - worldPos).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = i; }
        }
        return best;
    }

    private void ApplyGroup(int index, bool allowFlicker)
    {
        if (groups == null || index < 0 || index >= groups.Length || groups[index] == null) return;

        int topPriority = int.MinValue;
        bool targetLit = baseLit[index];
        bool hasOverride = false;

        for (int i = overrides.Count - 1; i >= 0; i--)
        {
            var e = overrides[i];
            if (e.owner == null) { overrides.RemoveAt(i); continue; }
            if (e.groupIndex != -1 && e.groupIndex != index) continue;
            if (e.priority >= topPriority)
            {
                topPriority = e.priority;
                targetLit = e.lit;
                hasOverride = true;
            }
        }

        // 有瞬态覆写时直接切灯不走慢闪；恢复到基础态且明确允许慢闪时才播熄灭动画
        groups[index].SetOn(targetLit, !hasOverride && allowFlicker);
    }
}
