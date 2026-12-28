using System.Collections;
using UnityEngine;

/// <summary>圆盘正中心的掌心魔方是常驻展品：透明舱罩住、颜色实时同步；六面还原后舱体消散、魔方缩小到真实掌心尺寸方可拾取。</summary>
public partial class FreeTwistMazeController
{
    public const float PalmDisplayScale = 4.0f;
    public const float PalmCabinRadius = 0.225f;
    private Transform palmCabin;
    private Material palmCabinGlass;
    private Color palmCabinTint = new Color(0.42f, 0.90f, 1f, 0.26f);

    private void EnsurePalmCabin(Vector3 center, float radius)
    {
        if (palmCabin == null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "CUBE-03_掌心魔方透明舱";
            var col = go.GetComponent<Collider>(); if (col != null) { col.enabled = false; Object.Destroy(col); }
            Shader sh = Shader.Find("Standard");
            GameObject room = GameObject.Find("CUBE-03_透明活动舱");
            Renderer src = room != null ? room.GetComponentInChildren<Renderer>() : null;
            palmCabinGlass = new Material(src != null && src.sharedMaterial != null ? src.sharedMaterial.shader : sh);
            palmCabinGlass.CopyPropertiesFromMaterial(src != null && src.sharedMaterial != null ? src.sharedMaterial : palmCabinGlass);
            palmCabinGlass.SetColor("_Color", palmCabinTint);
            palmCabinGlass.SetFloat("_Mode", 3f); palmCabinGlass.SetOverrideTag("RenderType", "Transparent");
            palmCabinGlass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            palmCabinGlass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            palmCabinGlass.SetInt("_ZWrite", 0); palmCabinGlass.SetFloat("_Glossiness", 0.90f); palmCabinGlass.SetFloat("_Metallic", 0.08f);
            palmCabinGlass.EnableKeyword("_ALPHABLEND_ON"); palmCabinGlass.DisableKeyword("_ALPHATEST_ON");
            palmCabinGlass.SetColor("_EmissionColor", new Color(0.05f, 0.26f, 0.34f, 1f) * 0.55f); palmCabinGlass.EnableKeyword("_EMISSION");
            palmCabinGlass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 10;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = palmCabinGlass; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            palmCabin = go.transform; palmCabin.SetParent(null, true);
        }
        palmCabin.gameObject.SetActive(true);
        palmCabin.position = center;
        palmCabin.rotation = Quaternion.identity;
        palmCabin.localScale = Vector3.one * (radius * 2f);
        if (palmCabinGlass != null) palmCabinGlass.SetColor("_Color", palmCabinTint);
    }

    private IEnumerator DissolvePalmCabin()
    {
        if (palmCabin == null || !palmCabin.gameObject.activeSelf) yield break;
        const float duration = 0.72f; float elapsed = 0f; Vector3 full = palmCabin.localScale; Color tint = palmCabinTint;
        while (elapsed < duration)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            palmCabin.localScale = full * Mathf.Lerp(1f, 1.35f, k);
            if (palmCabinGlass != null) { tint.a = Mathf.Lerp(this.palmCabinTint.a, 0f, k); palmCabinGlass.SetColor("_Color", tint); }
            yield return null;
        }
        palmCabin.gameObject.SetActive(false);
        if (palmCabinGlass != null) { Color reset = this.palmCabinTint; palmCabinGlass.SetColor("_Color", reset); }
    }

    private IEnumerator RaisePalmCube(bool announce)
    {
        collapsing = true; held = false; RefreshLabel(); // 俯视机位先保留，让玩家看见透明舱消散
        yield return StartCoroutine(DissolvePalmCabin());
        ReleaseDragCursor(); ReleaseInputLock();

        Transform extRoot = externalCube != null ? externalCube : transform;
        extRoot.rotation = mazeRoot.rotation;
        SetItemVisible(true);
        Transform discNode = consoleRoot != null ? consoleRoot.Find("Console_DiscPlate") : null;
        Renderer plate = discNode != null ? discNode.GetComponent<Renderer>() : null;
        if (plate == null) { collapsed = false; collapsing = false; SetItemVisible(false); RefreshLabel(); yield break; }
        Bounds pb = plate.bounds;
        float halfH = 0f; float currentScale = Mathf.Max(0.01f, Mathf.Abs(extRoot.lossyScale.x));
        if (itemRenderers != null) foreach (var r in itemRenderers) if (r != null) halfH = Mathf.Max(halfH, r.bounds.extents.y / currentScale);
        Vector3 center = new Vector3(pb.center.x, pb.max.y, pb.center.z);
        Vector3 startPos = extRoot.position; Quaternion fixedRot = mazeRoot.rotation;
        Vector3 end = center + Vector3.up * (halfH + 0.24f); // 缩回真实掌心尺寸后悬停在盘心上方，便于拾取
        homeRotation = fixedRot;
        float duration = Mathf.Max(0.3f, rewardRiseDuration); float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            extRoot.position = Vector3.Lerp(startPos, end, k);
            extRoot.localScale = Vector3.Lerp(Vector3.one * PalmDisplayScale, Vector3.one, k);
            extRoot.rotation = fixedRot;
            yield return null;
        }
        extRoot.position = end; extRoot.rotation = homeRotation; extRoot.localScale = Vector3.one;
        homePosition = end; holdingItem = false; collapsed = true; collapsing = false;
        RefreshLabel();
        if (announce) HintToast.Show("六面归一 · 透明舱已消散 · 掌心魔方可以拾取（对准按 E，再按 E 放回）", 7f);
    }
}
