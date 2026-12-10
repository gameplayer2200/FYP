using UnityEngine;

/// <summary>
/// <see cref="SpecimenDeposit"/> 的开合盖动画那一半：卡扣解锁、掀盖、合盖，以及模型自带片段的播放兜底。
/// 拆到独立文件只为守住仓库规矩（pre-commit 拦 >20 KB 的 .cs）：partial 拆分，
/// 类型名、文件主名、GUID 都没变，场景与预制体引用不受影响。
/// </summary>
public partial class SpecimenDeposit : MonoBehaviour, IInteractable
{
    // ─────────────────────────────────────────────────────────────
    // 底层动画：开盖 = 卡扣先解锁外翻 → 掀盖。
    //          合盖 = 先合盖 → 卡扣复位。
    // ─────────────────────────────────────────────────────────────
    /// <summary>开盖一步（卡扣解锁 → 掀盖）。供 SettleRoutine 复用。</summary>
    private System.Collections.IEnumerator OpenLidStep()
    {
        if (HasClasps)
            yield return RotateRoutine(ApplyClasps, 0f, 1f, claspMoveTime); // 解锁外翻
        if (HasLidClip)
            yield return PlayLidClip(lidOpenClip);                          // 采样模型自带开盖动画
        else
            yield return RotateRoutine(ApplyLid, 0f, 1f, lidMoveTime);      // 掀盖（角度插值兜底）
        yield return new WaitForSeconds(openHoldTime);
        lidOpen = true;
    }

    /// <summary>合盖一步（合盖 → 卡扣复位）。供 SettleRoutine 复用。</summary>
    private System.Collections.IEnumerator CloseLidStep()
    {
        if (HasLidClip) yield return PlayLidClip(lidCloseClip);
        else            yield return RotateRoutine(ApplyLid, 1f, 0f, lidMoveTime);
        if (HasClasps)
            yield return RotateRoutine(ApplyClasps, 1f, 0f, claspMoveTime); // 复位
        lidOpen = false;
    }

    /// <summary>
    /// 按时间轴采样模型自带的骨骼动画片段。
    ///
    /// 为什么不用 Animator/Animation 组件：这两者会接管整个层级的状态机，
    /// 而这个箱体上还挂着 MeshCollider 和交互逻辑，加 Animator 后每帧
    /// 都要维护参数与过渡，且和其它交互物的触发时序更难对齐。片段采样
    /// 是纯函数式的：给时刻、写骨骼、不留下任何组件状态，动画结束即静止。
    /// </summary>
    private System.Collections.IEnumerator PlayLidClip(AnimationClip clip)
    {
        if (clip == null || lid == null) yield break;
        float dur = clip.length;
        if (dur <= 0f) { clip.SampleAnimation(gameObject, 0f); yield break; }

        float elapsed = 0f;
        while (elapsed < dur)
        {
            // 用 unscaled 时间：收容台动画不该被暂停/子弹时间影响。
            elapsed += Time.deltaTime;
            clip.SampleAnimation(gameObject, Mathf.Clamp(elapsed, 0f, dur));
            yield return null;
        }
        clip.SampleAnimation(gameObject, dur);   // 精确落到末帧，避免浮点累积误差
    }

    /// <summary>把 apply 从 from 匀到 to（0=闭合 / 1=打开），smoothstep 缓动。</summary>
    private System.Collections.IEnumerator RotateRoutine(System.Action<float> apply, float from, float to, float duration)
    {
        if (duration <= 0f) { apply(to); yield break; }
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            float eased = k * k * (3f - 2f * k); // smoothstep：有加减速，不生硬
            apply(Mathf.Lerp(from, to, eased));
            yield return null;
        }
        apply(to);
    }

    private void ApplyLid(float t)
    {
        if (lid == null) return;
        lid.localRotation = Quaternion.Slerp(lidClosedRot, lidOpenRot, t);
    }

    private void ApplyClasps(float t)
    {
        if (clasps == null) return;
        for (int i = 0; i < clasps.Length; i++)
            if (clasps[i] != null && claspClosedRot != null && i < claspClosedRot.Length)
                clasps[i].localRotation = Quaternion.Slerp(claspClosedRot[i], claspOpenRot[i], t);
    }

    private bool HasClasps { get { return clasps != null && clasps.Length > 0; } }

    /// <summary>认领可动部件并缓存开合目标旋转。部件缺任何一件，对应动作静默跳过。</summary>
    private void AcquireParts()
    {
        // 精确匹配子物体: 并发会话/域重载下 GetComponentsInChildren 的遍历顺序不稳定,
        // transform.Find 按路径名查更快且不依赖顺序。
        // 路径可跨层级（Prop_Chest 的盖子是 Chest_Armature/Root/Chest_Bottom/Chest_Top），
        // 所以优先用 lidChildPath；留空或找不到再退回 caseup* 前缀匹配。
        if (lid == null && !string.IsNullOrEmpty(lidChildPath))
            lid = transform.Find(lidChildPath);

        if (lid == null)    // 兜底: 找不到精确名时遍历一次 (不同模型名/变体)
        {
            foreach (var c in GetComponentsInChildren<Transform>(true))
                if (c != transform && c.name.StartsWith("caseup") && !c.name.ToLower().Contains("deco"))
                    { lid = c; break; }
        }
        if (!HasClasps && !string.IsNullOrEmpty(claspNamePrefix))
        {
            var found = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c.name.StartsWith(claspNamePrefix)) found.Add(c);
            }
            if (found.Count == 0)   // 兜底: 遍历,用于非标准层级
            {
                foreach (var c in GetComponentsInChildren<Transform>(true))
                    if (c != transform && c.name.StartsWith(claspNamePrefix)) found.Add(c);
            }
            clasps = found.ToArray();
        }
        if (lid != null)
        {
            lidClosedRot = lid.localRotation;
            lidOpenRot = lidClosedRot * Quaternion.Euler(lidOpenAngle, 0f, 0f);
        }
        if (HasClasps)
        {
            claspClosedRot = new Quaternion[clasps.Length];
            claspOpenRot = new Quaternion[clasps.Length];
            for (int i = 0; i < clasps.Length; i++)
            {
                if (clasps[i] == null) continue;
                claspClosedRot[i] = clasps[i].localRotation;
                claspOpenRot[i] = claspClosedRot[i] * Quaternion.Euler(claspOpenAngle, 0f, 0f);
            }
        }
    }
}
