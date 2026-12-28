using System.Collections.Generic;
using UnityEngine;

/// <summary>复原帮助：记录从已复原态到当前的全部合法整环转动。累计失败10次后解锁；不谈文字，暖橙=顺时针、冷蓝=逆时针，沿环流动的亮段也指示方向。</summary>
public partial class FreeTwistMazeController
{
    private struct RingMove { public int circle; public int dir; }
    private readonly List<RingMove> restoreHistory = new List<RingMove>();
    public const int RestoreFailuresToUnlock = 10;
    public static readonly Color RestoreClockwiseColor = new Color(1f, 0.50f, 0.08f, 1f); // 暖橙
    public static readonly Color RestoreCounterClockwiseColor = new Color(0.16f, 0.74f, 1f, 1f); // 冷蓝
    private int restoreFailureCount;
    private bool restoreHelpUnlocked;
    private bool restoreHintVisible;
    private int restoreHintDirection;
    private Color restoreHintTint = Color.white;
    private LineRenderer restoreHintLine;
    private Material restoreHintMaterial;
    public int RestorePathLength { get { return restoreHistory.Count; } }
    public int RestoreFailureCount { get { return restoreFailureCount; } }
    public bool IsRestoreHelpUnlocked { get { return restoreHelpUnlocked; } }
    public bool IsRestoreHintVisible { get { return restoreHintVisible; } }
    public int RestoreHintDirection { get { return restoreHintDirection; } }
    public Color RestoreHintColor { get { return restoreHintTint; } }
    public static Color RestoreColorForDirection(int clockwiseDir) { return clockwiseDir > 0 ? RestoreClockwiseColor : RestoreCounterClockwiseColor; }

    private void RotateColorsByRingMove(int circle, int dir)
    {
        int[] ord = ringOrder[circle]; int n = ord.Length; int[] old = new int[n];
        for (int i = 0; i < n; i++) old[i] = nodeColors[ord[i]];
        for (int i = 0; i < n; i++) nodeColors[ord[TriadDest(circle, i, dir)]] = old[i];
    }

    private void InitializeRestorationHistory()
    {
        restoreHistory.Clear(); restoreFailureCount = 0; restoreHelpUnlocked = false;
        var rng = new System.Random(System.DateTime.Now.Millisecond + 7919);
        int lastCircle = -1; int target = Mathf.Max(1, scrambleSteps);
        for (int s = 0; s < target; s++)
        {
            int circle = rng.Next(0, 9); int guard = 0;
            while (circle == lastCircle && guard++ < 20) circle = rng.Next(0, 9);
            int dir = rng.Next(0, 2) == 0 ? 1 : -1;
            RotateColorsByRingMove(circle, dir); restoreHistory.Add(new RingMove { circle = circle, dir = dir }); lastCircle = circle;
        }
        HideRestoreHint();
    }

    /// <summary>每次明确失败记一次：未过半程松手回弹，或成功转动却让复原路径变长。满10次才永久解锁帮助。</summary>
    private void RegisterRestoreFailure()
    {
        restoreFailureCount++;
        if (!restoreHelpUnlocked && restoreFailureCount >= RestoreFailuresToUnlock) restoreHelpUnlocked = true;
    }

    private void RecordRestorationMove(int circle, int dir)
    {
        int before = restoreHistory.Count;
        bool reduced = false;
        if (restoreHistory.Count > 0)
        {
            RingMove last = restoreHistory[restoreHistory.Count - 1];
            if (last.circle == circle && last.dir == -dir) { restoreHistory.RemoveAt(restoreHistory.Count - 1); reduced = true; }
        }
        if (!reduced)
        {
            int c = restoreHistory.Count;
            if (c >= 3 && restoreHistory[c - 1].circle == circle && restoreHistory[c - 1].dir == dir && restoreHistory[c - 2].circle == circle && restoreHistory[c - 2].dir == dir && restoreHistory[c - 3].circle == circle && restoreHistory[c - 3].dir == dir)
            { restoreHistory.RemoveRange(c - 3, 3); reduced = true; }
        }
        if (!reduced) restoreHistory.Add(new RingMove { circle = circle, dir = dir });
        int after = restoreHistory.Count;
        if (after == 0) { HideRestoreHint(); return; }
        if (after > before) RegisterRestoreFailure(); // 走错方向、让复原路径变长
        // 做对一步后不清除解锁状态：下一帧直接用新颜色标出新的应动环。
    }

    private void TickRestorationHint()
    {
        if (!held || !restoreHelpUnlocked || restoreHistory.Count == 0) { HideRestoreHint(); return; }
        RingMove last = restoreHistory[restoreHistory.Count - 1]; int undoDir = -last.dir; restoreHintDirection = undoDir;
        restoreHintTint = RestoreColorForDirection(undoDir); restoreHintVisible = true;
        DrawRestoreHintLine(last.circle, undoDir);
    }

    private void EnsureRestoreHintLine()
    {
        if (restoreHintLine != null) return;
        var go = new GameObject("CUBE-03_复原方向高光环"); restoreHintLine = go.AddComponent<LineRenderer>();
        restoreHintLine.useWorldSpace = true; restoreHintLine.loop = true; restoreHintLine.positionCount = 128; restoreHintLine.textureMode = LineTextureMode.Stretch; restoreHintLine.numCornerVertices = 4; restoreHintLine.numCapVertices = 4;
        restoreHintLine.widthMultiplier = 0.064f; restoreHintLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; restoreHintLine.receiveShadows = false; restoreHintLine.alignment = LineAlignment.View;
        Shader sh = Shader.Find("Sprites/Default"); restoreHintMaterial = new Material(sh != null ? sh : Shader.Find("Unlit/Color")); restoreHintLine.sharedMaterial = restoreHintMaterial; restoreHintLine.enabled = false;
    }

    private void DrawRestoreHintLine(int circle, int clockwiseDir)
    {
        EnsureRestoreHintLine(); restoreHintLine.enabled = true;
        float pulse = 0.72f + 0.24f * Mathf.Sin(Time.unscaledTime * 4.6f);
        Color hot = restoreHintTint; hot.a = 0.62f + 0.30f * pulse;
        restoreHintLine.startColor = hot; restoreHintLine.endColor = new Color(Mathf.Lerp(hot.r, 1f, 0.35f), Mathf.Lerp(hot.g, 1f, 0.35f), Mathf.Lerp(hot.b, 1f, 0.35f), hot.a);
        Vector2 cc = CircleScreenCenter(circle); float r = CircleRadii[CircleRadiusTier[circle]] * overheadWorldScale;
        for (int i = 0; i < restoreHintLine.positionCount; i++)
        {
            float a = (i / (float)restoreHintLine.positionCount) * Mathf.PI * 2f;
            float wx = overheadPlateCenter.x - cc.x * overheadWorldScale - Mathf.Cos(a) * r;
            float wz = overheadPlateCenter.z + cc.y * overheadWorldScale + Mathf.Sin(a) * r;
            restoreHintLine.SetPosition(i, new Vector3(wx, overheadPlateTop + 0.014f, wz));
        }
    }

    private void HideRestoreHint()
    {
        restoreHintVisible = false; if (restoreHintLine != null) restoreHintLine.enabled = false;
    }
}
