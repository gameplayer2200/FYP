using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 把休眠舱改造成可走进去的舱体（无坡道、自然嵌入式）：
/// 1) Prefab：去掉封死门洞的 CapsuleCollider；Pod_Body / Pod_Canopy 改用 MeshCollider 真实碰撞；
///    加舱内冷青点光源；交互锚点移到门洞中心（舱内舱外都能交互）；清理旧的 Pod_EntryRamp。
/// 2) SpecimenLab 场景：舱保持原位置/朝向，缩放调宽门洞；整舱下沉嵌进中央圆台（dais），
///    使舱内地面与门槛分别落在圆台面 ±7cm 内（角色 stepOffset=0.3 直接跨入，无需坡道）；
///    玩家出生点放进舱内地面、面朝舱门。
/// 3) 胶囊扫掠验证 圆台→门洞→舱内 全程可通行。
/// </summary>
public static class HibernationPodWalkInSetup
{
    private const string PrefabPath = "Assets/Prefab/HibernationPod.prefab";
    private const string ScenePath = "Assets/Scenes/SpecimenLab.unity";
    private const string OldRampMeshPath = "Assets/Art/Props/LabCustom/HibernationPod/Pod_EntryRamp.asset";
    private const string OldRampMatPath = "Assets/Material/LabCustom/HibernationPod_Ramp.mat";

    // Pod-root local units (root scale in scene: 2.42, 2.09, 2.15)
    private const float FloorLocalY = 0.378f; // interior floor top (raycast-measured)
    private const float SillLocalY = 0.445f;  // doorway bottom lip
    private static readonly Vector3 SceneScale = new Vector3(2.42f, 2.09f, 2.15f);

    [MenuItem("FYP/Setup Hibernation Pod Walk-In (SpecimenLab)")]
    public static string Apply()
    {
        var sb = new StringBuilder();

        // ---------- 1. Prefab ----------
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (var c in root.GetComponents<Collider>()) Object.DestroyImmediate(c);

            // Remove legacy ramp child if present
            var oldRamp = root.transform.Find("Pod_EntryRamp");
            if (oldRamp != null) Object.DestroyImmediate(oldRamp.gameObject);

            var body = root.transform.Find("Pod_Body");
            var hinge = root.transform.Find("Pod_Canopy_Hinge");
            var canopy = hinge.Find("Pod_Canopy");

            EnsureMeshCollider(body.gameObject);
            EnsureMeshCollider(canopy.gameObject);

            var lightT = root.transform.Find("Pod_InteriorLight");
            if (lightT == null)
            {
                var lgo = new GameObject("Pod_InteriorLight");
                lgo.transform.SetParent(root.transform, false);
                lightT = lgo.transform;
            }
            lightT.localPosition = new Vector3(0f, 1.12f, 0.04f);
            lightT.localRotation = Quaternion.identity;
            var li = lightT.GetComponent<Light>();
            if (li == null) li = lightT.gameObject.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = new Color(0.55f, 0.86f, 1.0f, 1f);
            li.intensity = 1.45f;
            li.range = 5.5f;
            // 必须开阴影：关闭阴影时点光会穿透外壳照亮外壁沟槽/倒角背面，从外面看就是左侧一条条蓝光“裂缝”
            li.shadows = LightShadows.Soft;
            li.shadowStrength = 1f;
            li.shadowBias = 0.02f;
            li.shadowNormalBias = 0.15f;

            var ip = root.transform.Find("InteractionPoint");
            if (ip == null)
            {
                var igo = new GameObject("InteractionPoint");
                igo.transform.SetParent(root.transform, false);
                ip = igo.transform;
            }
            ip.localPosition = new Vector3(0f, 0.95f, 0.40f);

            var door = root.GetComponent<HibernationPodDoor>();
            if (door != null)
            {
                var so = new SerializedObject(door);
                so.FindProperty("hinge").objectReferenceValue = hinge;
                so.FindProperty("interactionPoint").objectReferenceValue = ip;
                so.FindProperty("openAngle").floatValue = 105f;
                so.FindProperty("interactionRange").floatValue = 3.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            sb.AppendLine("PREFAB OK: MeshCollider(body+canopy), interior light, interactionPoint at doorway; ramp removed");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        // Remove legacy ramp assets
        if (AssetDatabase.LoadAssetAtPath<Mesh>(OldRampMeshPath) != null) AssetDatabase.DeleteAsset(OldRampMeshPath);
        if (AssetDatabase.LoadAssetAtPath<Material>(OldRampMatPath) != null) AssetDatabase.DeleteAsset(OldRampMatPath);

        // ---------- 2. Scene placement ----------
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
        var podGo = GameObject.Find("HibernationPod");
        var playerGo = GameObject.Find("player");
        if (podGo == null || playerGo == null) return sb.AppendLine("FAIL: HibernationPod or player not found in " + scene.path).ToString();

        var pod = podGo.transform;
        pod.localScale = SceneScale;
        var hingeScene = pod.Find("Pod_Canopy_Hinge");
        hingeScene.localEulerAngles = Vector3.zero; // start closed
        Physics.SyncTransforms();

        // Measure dais/ground top just outside pod footprint (along pod forward, 2.4m out, still on the 6m dais)
        Vector3 groundProbe = pod.position + pod.forward * 2.4f + Vector3.up * 2.0f;
        RaycastHit gh;
        float groundTopY = pod.position.y;
        if (Physics.Raycast(groundProbe, Vector3.down, out gh, 8f, ~0, QueryTriggerInteraction.Ignore))
            groundTopY = gh.point.y;

        // Sink pod into dais so interior floor & doorway sill straddle the dais top (+-~7cm)
        float sinkOffset = 0.5f * (FloorLocalY + SillLocalY) * pod.localScale.y;
        Vector3 pos = pod.position;
        pos.y = groundTopY - sinkOffset;
        pod.position = pos;
        Physics.SyncTransforms();

        // Measure actual interior floor top after sink
        Vector3 probeWorld = pod.TransformPoint(new Vector3(0f, 1.05f, 0.05f));
        RaycastHit hit;
        float floorWorldY;
        if (Physics.Raycast(probeWorld, Vector3.down, out hit, 4f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(pod))
            floorWorldY = hit.point.y;
        else
            floorWorldY = pod.TransformPoint(new Vector3(0f, FloorLocalY, 0.05f)).y;

        Vector3 spawnPos = pod.TransformPoint(new Vector3(0f, 0f, 0.04f));
        spawnPos.y = floorWorldY + 0.03f;
        playerGo.transform.position = spawnPos;
        playerGo.transform.rotation = Quaternion.Euler(0f, pod.eulerAngles.y, 0f);
        Physics.SyncTransforms();

        sb.AppendLine($"SCENE: pod pos={pod.position} yaw={pod.eulerAngles.y:F2} scale={pod.localScale} groundTopY={groundTopY:F3} sink={sinkOffset:F3}m");
        sb.AppendLine($"PLAYER spawn={playerGo.transform.position} (floorWorldY={floorWorldY:F3}) yaw={playerGo.transform.eulerAngles.y:F2}");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        sb.AppendLine(Verify(podGo, playerGo, groundTopY));
        return sb.ToString();
    }

    private static void EnsureMeshCollider(GameObject go)
    {
        var mf = go.GetComponent<MeshFilter>();
        var mc = go.GetComponent<MeshCollider>();
        if (mc == null) mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = mf != null ? mf.sharedMesh : null;
        mc.convex = false;
    }

    private static string Verify(GameObject podGo, GameObject playerGo, float groundTopY)
    {
        var sb = new StringBuilder();
        var pod = podGo.transform;
        var hinge = pod.Find("Pod_Canopy_Hinge");
        Vector3 s = pod.localScale;
        const float ccR = 0.30f, ccH = 2.0f, stepOffset = 0.30f;

        // 验证期间先关掉玩家自身的 CharacterController：否则从舱内原点发出的射线/胶囊扫掠会先打到玩家自己
        var cc = playerGo.GetComponent<CharacterController>();
        bool ccWasEnabled = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        Physics.SyncTransforms();
        try
        {
            return VerifyCore(sb, pod, hinge, s, groundTopY, ccR, ccH, stepOffset, cc, ccWasEnabled);
        }
        finally
        {
            if (cc != null) cc.enabled = ccWasEnabled;
            Physics.SyncTransforms();
        }
    }

    private static string VerifyCore(StringBuilder sb, Transform pod, Transform hinge, Vector3 s, float groundTopY,
        float ccR, float ccH, float stepOffset, CharacterController cc, bool ccWasEnabled)
    {
        var bodyCol = pod.Find("Pod_Body") != null ? pod.Find("Pod_Body").GetComponent<MeshCollider>() : null;
        if (bodyCol != null)
            sb.AppendLine($"VERIFY Pod_Body MeshCollider bounds center={bodyCol.bounds.center} size={bodyCol.bounds.size} convex={bodyCol.convex} mesh={(bodyCol.sharedMesh != null ? bodyCol.sharedMesh.triangles.Length / 3 + " tris" : "NULL")}");

        Vector3 insideWorld = pod.TransformPoint(new Vector3(0f, FloorLocalY, 0.04f));
        float floorWorldY = insideWorld.y;
        RaycastHit h;
        float headroom = -1f;
        if (Physics.Raycast(insideWorld + Vector3.up * 0.1f, Vector3.up, out h, 6f)) headroom = h.point.y - floorWorldY;
        float sillWorldY = pod.TransformPoint(new Vector3(0f, SillLocalY, 0f)).y;
        float podTopY = pod.TransformPoint(new Vector3(0f, 2.30f, 0f)).y;
        float ceilY = -1f;
        // 从舱顶上方起射，否则会打到舱体自身穹顶内表面
        if (Physics.Raycast(new Vector3(pod.position.x, podTopY + 0.05f, pod.position.z), Vector3.up, out h, 10f)) ceilY = h.point.y;

        sb.AppendLine($"VERIFY ground(dais)TopY={groundTopY:F3} floorY={floorWorldY:F3} (floor-dais={floorWorldY - groundTopY:+0.000;-0.000}m)");
        sb.AppendLine($"VERIFY doorway sill above dais = {sillWorldY - groundTopY:+0.000;-0.000}m (CC stepOffset={stepOffset:F2})");
        sb.AppendLine($"VERIFY interior headroom = {headroom:F2}m (need >= {ccH:F2}) hit={h.collider?.name}");
        sb.AppendLine($"VERIFY pod top clearance to ceiling = {ceilY - podTopY:F2}m (top={podTopY:F2} ceil={ceilY:F2})");

        // Closed door blocks / open door passes
        hinge.localEulerAngles = Vector3.zero;
        Physics.SyncTransforms();
        RaycastHit dh;
        bool dhHit = Physics.Raycast(insideWorld + Vector3.up * 0.95f, pod.forward, out dh, 3f);
        string dhTxt = dhHit ? dh.collider.name + "@" + dh.distance.ToString("F2") : "none";
        sb.AppendLine($"VERIFY closed door blocks exit = {dhHit && dh.collider.name.Contains("Pod_Canopy")} (hit {dhTxt})");

        hinge.localEulerAngles = new Vector3(0f, 105f, 0f);
        Physics.SyncTransforms();
        RaycastHit dl, dr;
        float dlDist = Physics.Raycast(insideWorld + Vector3.up * 0.95f, -pod.right, out dl, 1.5f) ? dl.distance : -1f;
        float drDist = Physics.Raycast(insideWorld + Vector3.up * 0.95f, pod.right, out dr, 1.5f) ? dr.distance : -1f;
        sb.AppendLine($"VERIFY doorway jamb rays @0.95m: left={dlDist:F2}m right={drDist:F2}m");

        // Walk path on dais -> doorway -> interior center (capsule lifted 0.17m to model step-up over the 7cm sill)
        var wp = new List<Vector3>();
        Vector3 outside = pod.TransformPoint(new Vector3(0f, 0f, 1.0f));
        RaycastHit fh;
        float outY = groundTopY;
        if (Physics.Raycast(outside + Vector3.up * 2f, Vector3.down, out fh, 6f)) outY = fh.point.y;
        wp.Add(new Vector3(outside.x, outY, outside.z));
        wp.Add(pod.TransformPoint(new Vector3(0f, 0f, 0.34f)) + Vector3.up * (outY - pod.TransformPoint(new Vector3(0f, 0f, 0.34f)).y));
        wp.Add(insideWorld);
        bool pathClear = true;
        for (int i = 0; i < wp.Count - 1; i++)
        {
            Vector3 a = wp[i], b = wp[i + 1];
            Vector3 dir = b - a;
            float dist = dir.magnitude; dir /= dist;
            Vector3 lift = Vector3.up * 0.17f;
            Vector3 p1 = a + lift + Vector3.up * ccR;
            Vector3 p2 = a + lift + Vector3.up * (ccH - ccR);
            RaycastHit ch;
            bool hitAny = Physics.CapsuleCast(p1, p2, ccR, dir, out ch, dist + 0.01f, ~0, QueryTriggerInteraction.Ignore);
            if (hitAny) { pathClear = false; sb.AppendLine($"  path seg {i}: BLOCKED by {ch.collider.name} at {ch.distance:F2}/{dist:F2}m"); }
            else sb.AppendLine($"  path seg {i}: clear ({dist:F2}m)");
        }
        sb.AppendLine($"VERIFY walk path (dais->doorway->inside) clear with CC r={ccR} h={ccH}: {pathClear}");

        // 门洞净宽 = 能双向通过的最大胶囊半径 × 2
        float maxPassR = 0f;
        foreach (float rr in new[] { 0.30f, 0.35f, 0.40f, 0.45f, 0.50f, 0.55f })
        {
            bool ok = true;
            for (int i = wp.Count - 1; i >= 1 && ok; i--)
            {
                Vector3 a = wp[i], b = wp[i - 1];
                Vector3 dir = b - a;
                float dist = dir.magnitude; dir /= dist;
                Vector3 lift = Vector3.up * 0.17f;
                Vector3 p1 = a + lift + Vector3.up * rr;
                Vector3 p2 = a + lift + Vector3.up * (ccH - rr);
                RaycastHit ch2;
                if (Physics.CapsuleCast(p1, p2, rr, dir, out ch2, dist + 0.01f, ~0, QueryTriggerInteraction.Ignore)) ok = false;
            }
            if (ok) maxPassR = rr; else break;
        }
        sb.AppendLine($"VERIFY doorway clear width >= {maxPassR * 2f:F2}m (max capsule r={maxPassR:F2} passes inside<->outside; CC diameter={ccR * 2f:F2}m)");

        RaycastHit oh;
        bool ohHit = Physics.Raycast(insideWorld + Vector3.up * 0.95f, pod.forward, out oh, 1.2f);
        string ohTxt = ohHit ? oh.collider.name + "@" + oh.distance.ToString("F2") : "none";
        sb.AppendLine($"VERIFY open door lets ray exit (1.2m) = {!ohHit} (hit {ohTxt})");
        hinge.localEulerAngles = Vector3.zero;
        Physics.SyncTransforms();

        if (cc != null)
        {
            sb.AppendLine($"VERIFY player pos={cc.transform.position} cc={cc.height}x{cc.radius} forward={cc.transform.forward} (cc re-enabled={ccWasEnabled})");
            sb.AppendLine($"VERIFY spawn distance to interactionPoint = {Vector3.Distance(cc.transform.position, pod.TransformPoint(new Vector3(0f, 0.95f, 0.40f))):F2}m");
        }
        return sb.ToString();
    }
}
