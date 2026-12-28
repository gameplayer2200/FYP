using System.Collections;
using UnityEngine;

/// <summary>复原奖励：不毁掉已复原的巨魔方，掌心魔方从圆盘正中心缓慢升起，之后可反复拾取/放回。</summary>
public partial class FreeTwistMazeController
{
    private IEnumerator RaisePalmCube(bool announce)
    {
        collapsing = true;
        held = false;
        ReleaseDragCursor();
        ReleaseInputLock();
        RefreshLabel();

        Transform extRoot = externalCube != null ? externalCube : transform;
        extRoot.rotation = mazeRoot.rotation;
        extRoot.localScale = Vector3.one;
        SetItemVisible(true);
        Transform discNode = consoleRoot != null ? consoleRoot.Find("Console_DiscPlate") : null;
        Renderer plate = discNode != null ? discNode.GetComponent<Renderer>() : null;
        if (plate == null) { collapsed = false; collapsing = false; SetItemVisible(false); RefreshLabel(); yield break; }
        Bounds pb = plate.bounds;
        float halfH = 0f;
        if (itemRenderers != null) foreach (var r in itemRenderers) if (r != null && r.enabled) halfH = Mathf.Max(halfH, r.bounds.extents.y);
        Vector3 center = new Vector3(pb.center.x, pb.max.y, pb.center.z);
        Vector3 start = center + Vector3.up * (0.012f - halfH); // 完全藏在圆盘表面以下
        Vector3 end = center + Vector3.up * (halfH + 0.24f);   // 在圆盘正中心上方悬停，便于准心瞄准拾取
        homeRotation = mazeRoot.rotation;
        extRoot.position = start;
        extRoot.rotation = homeRotation;
        float duration = Mathf.Max(0.2f, rewardRiseDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            extRoot.position = Vector3.Lerp(start, end, k);
            yield return null;
        }
        extRoot.position = end;
        extRoot.rotation = homeRotation;
        homePosition = end;
        holdingItem = false;
        collapsed = true;
        collapsing = false;
        RefreshLabel();
        if (announce) HintToast.Show("六面归一 · 掌心魔方从圆盘中心升起 · 对准它按 E 拾取，再按 E 可放回", 7f);
    }
}
