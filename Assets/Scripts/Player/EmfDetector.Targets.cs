using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// <see cref="EmfDetector"/> 的目标接管那一半：解析着色器与材质资源、白噪声图，把 ScanTarget 换材质并在扫描结束后还原。
/// 拆到独立文件只为守住仓库规矩（pre-commit 拦 >20 KB 的 .cs）：partial 拆分，
/// 类型名、文件主名、GUID 都没变，场景与预制体引用不受影响。
/// </summary>
public partial class EmfDetector : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // 目标接管
    // ─────────────────────────────────────────────────────────────

    private bool ResolveAssets()
    {
        if (string.IsNullOrEmpty(shaderName)) shaderName = "FYP/ScanMatrix";
        scanShader = Shader.Find(shaderName);
        if (scanShader == null)
        {
            Debug.LogWarning("[EmfDetector] 找不到着色器 " + shaderName + "，扫描不生效", this);
            return false;
        }
        if (whiteNoiseGenerator == null) whiteNoiseGenerator = Resources.Load<ComputeShader>("Scan/GenerateWhiteNoise");
        if (fontTexture == null) fontTexture = Resources.Load<Texture>("Scan/fonts_textures");
        if (whiteNoiseGenerator == null || fontTexture == null)
        {
            Debug.LogWarning("[EmfDetector] 缺少 Resources/Scan 下的 GenerateWhiteNoise / fonts_textures，扫描不生效", this);
            return false;
        }
        return true;
    }

    private void BuildWhiteNoise()
    {
        whiteNoise = new RenderTexture(NoiseSize, NoiseSize, 0);
        whiteNoise.name = "EmfScanNoise";
        whiteNoise.enableRandomWrite = true;
        whiteNoise.useMipMap = false;
        whiteNoise.filterMode = FilterMode.Point;
        whiteNoise.wrapMode = TextureWrapMode.Repeat;
        whiteNoise.Create();
    }

    private void BuildMaterial()
    {
        scanMaterial = new Material(scanShader);
        scanMaterial.name = "EmfScan (Runtime)";
        scanMaterial.hideFlags = HideFlags.DontSave;
        scanMaterial.SetFloat("_Scan_Radius_Scale", shortRadius);
        scanMaterial.SetFloat("_Scan_Softness", edgeSoftness);
        scanMaterial.SetFloat("_Scan_Intensity", intensity);
    }

    private static bool IsDrawable(Renderer r)
    {
        return r is MeshRenderer || r is SkinnedMeshRenderer;
    }

    private static bool BelongsToPlayer(Renderer r)
    {
        var root = PlayerRef.Root;
        return root != null && r.transform.IsChildOf(root);
    }

    /// <summary>
    /// 门的一部分。门洞内板挂的是实时投影屏（Custom/PortalPanelProj，
    /// mainTexture 是对面世界的 RenderTexture），换成扫描材质会让传送门取景失效；
    /// 而且门本身是要走过去的关键物，被扫描材质吞掉就看不见了。
    /// 所以门整体排除在接管范围之外。
    ///
    /// 这里按类型名向上找 PortalWindow 而不是直接写 PortalWindow：
    /// 本组件在 FYP.Player，PortalWindow 在 FYP.World，而依赖方向是 World → Player
    /// （ADR-0004 单向依赖）。为了不反向引用，只能用名字判断。
    /// </summary>
    private static bool IsDoorPart(Renderer r)
    {
        var t = r.transform;
        while (t != null)
        {
            var comps = t.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] != null && comps[i].GetType().Name == "PortalWindow") return true;
            }
            t = t.parent;
        }
        return false;
    }

    /// <summary>把当前已加载世界里所有 ScanTarget（以及可选的 targetRoot）接管成显隐材质。</summary>
    private void CollectTargets()
    {
        RestoreTargets();

        var seen = new HashSet<Renderer>();

        var marked = UnityEngine.Object.FindObjectsOfType<ScanTarget>(true);
        for (int i = 0; i < marked.Length; i++)
        {
            var r = marked[i].GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < r.Length; j++) seen.Add(r[j]);
        }

        if (targetRoot != null)
        {
            var r = targetRoot.GetComponentsInChildren<Renderer>(true);
            for (int j = 0; j < r.Length; j++) seen.Add(r[j]);
        }

        foreach (var r in seen)
        {
            if (r == null || !IsDrawable(r) || BelongsToPlayer(r) || IsDoorPart(r)) continue;
            var originals = r.sharedMaterials;
            var swap = new Material[originals.Length];
            for (int k = 0; k < swap.Length; k++) swap[k] = scanMaterial;
            targetSwapped.Add(r);
            targetOriginals.Add(originals);
            r.sharedMaterials = swap;
        }
    }

    private void RestoreTargets()
    {
        for (int i = 0; i < targetSwapped.Count; i++)
        {
            var r = targetSwapped[i];
            if (r != null) r.sharedMaterials = targetOriginals[i];
        }
        targetSwapped.Clear();
        targetOriginals.Clear();
    }

    private void BeginEnvSwap()
    {
        EndEnvSwap();
        if (envRoot == null) return;

        var all = envRoot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < all.Length && envSwapped.Count < envMaxRenderers; i++)
        {
            var r = all[i];
            if (r == null || !IsDrawable(r) || BelongsToPlayer(r) || IsDoorPart(r)) continue;
            var originals = r.sharedMaterials;
            var swap = new Material[originals.Length];
            for (int k = 0; k < swap.Length; k++) swap[k] = scanMaterial;
            envSwapped.Add(r);
            envOriginals.Add(originals);
            r.sharedMaterials = swap;
        }
    }

    private void EndEnvSwap()
    {
        for (int i = 0; i < envSwapped.Count; i++)
        {
            var r = envSwapped[i];
            if (r != null) r.sharedMaterials = envOriginals[i];
        }
        envSwapped.Clear();
        envOriginals.Clear();
    }

    private void OnGUI()
    {
        if (!showDebugOsd) return;
        string state;
        switch (phase)
        {
            case Phase.Expand: state = "扩散"; break;
            case Phase.Hold: state = "停留"; break;
            case Phase.Retract: state = "收回"; break;
            default: state = "待机"; break;
        }
        GUI.Label(new Rect(12f, 12f, 720f, 22f),
            "[探测器] 按 F 短按=近距脉冲  长按" + holdThreshold.ToString("0.0") + "s=深度扫描   状态=" + state
            + "   目标=" + targetSwapped.Count + "   环境=" + envSwapped.Count);
    }
}
