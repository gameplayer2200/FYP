#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 临时验证探针（仅编辑器 Play 且 Temp/pod_probe.txt 存在时生效）：
/// 1) 开局部署结束、画面亮起后记录玩家/相机朝向并截一帧第一人称画面；
/// 2) 触发一次瘫倒，等重启 + 起身完成后记录落点/朝向/舱盖状态并再截一帧；
/// 3) 自动退出 Play。验证完可整文件删除。
/// </summary>
public class PodSpawnProbe : MonoBehaviour
{
    private static readonly string FlagPath = Path.Combine(Application.dataPath, "..", "Temp", "pod_probe.txt");
    private static readonly string ShotDir = Path.Combine(Application.dataPath, "..", "Screenshots");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!File.Exists(FlagPath)) return;
        var go = new GameObject("PodSpawnProbe");
        DontDestroyOnLoad(go);
        go.AddComponent<PodSpawnProbe>();
        Debug.Log("[PodProbe] boot");
    }

    private int phase;
    private float t0;
    private bool shotA, collapsed, shotB;

    private void Update()
    {
        if (phase == 0)
        {
            if (!PlayerRef.IsReady || PlayerInputGate.Locked) return;
            phase = 1; t0 = Time.unscaledTime;
            return;
        }
        if (phase == 1 && !shotA && Time.unscaledTime - t0 > 1.2f)
        {
            shotA = true;
            LogState("START");
            Capture("pod_probe_start.png");
            collapsed = true;
            var bs = BatterySystem.Instance;
            Debug.Log("[PodProbe] trigger collapse: battery=" + (bs != null ? bs.Battery.ToString("F0") : "null"));
            if (bs != null) bs.Drain(1000f);
            phase = 2; t0 = Time.unscaledTime;
            return;
        }
        if (phase == 2 && !shotB && Time.unscaledTime - t0 > 7.0f)
        {
            shotB = true;
            LogState("AFTER_RESTART");
            Capture("pod_probe_after_restart.png");
            phase = 3; t0 = Time.unscaledTime;
            return;
        }
        if (phase == 3 && Time.unscaledTime - t0 > 0.5f)
        {
            Debug.Log("[PodProbe] done, exit play");
            File.Delete(FlagPath);
            EditorApplication.isPlaying = false;
            phase = 4;
        }
    }

    private void LogState(string tag)
    {
        var root = PlayerRef.Root;
        var cam = root != null ? root.GetComponentInChildren<Camera>() : null;
        var pod = GameObject.Find("HibernationPod");
        string s = "[PodProbe] " + tag + " pos=" + (root != null ? root.position.ToString("F2") : "null")
                   + " euler=" + (root != null ? root.eulerAngles.ToString("F1") : "null")
                   + " fwd=" + (root != null ? root.forward.ToString("F2") : "null");
        if (cam != null) s += " cam=" + cam.name + " camPos=" + cam.transform.position.ToString("F2") + " camFwd=" + cam.transform.forward.ToString("F2");
        var pm = root != null ? root.GetComponent<PlayerMovement>() : null;
        if (pm != null) s += " pitch=" + pm.LookPitch.ToString("F1");
        var bs = BatterySystem.Instance;
        if (bs != null) s += " battery=" + bs.Battery.ToString("F0") + " dead=" + bs.IsDead + " recovering=" + bs.IsRecovering;
        if (pod != null && root != null)
        {
            Vector3 door = pod.transform.TransformPoint(new Vector3(0f, 0.95f, 0.34f));
            Vector3 to = door - root.position; to.y = 0f;
            s += " angleRootFwdToDoor=" + Vector3.Angle(root.forward, to).ToString("F1");
            if (cam != null)
            {
                Vector3 camFlat = cam.transform.forward; camFlat.y = 0f;
                s += " angleCamFwdToDoor=" + Vector3.Angle(camFlat, to).ToString("F1");
                Vector3 eye = cam.transform.position;
                float horiz = new Vector2(door.x - eye.x, door.z - eye.z).magnitude;
                float wantPitch = Mathf.Atan2(eye.y - door.y, Mathf.Max(0.01f, horiz)) * Mathf.Rad2Deg;
                s += " doorCenter=" + door.ToString("F2") + " eye=" + eye.ToString("F2") + " pitchToDoorCenter=" + wantPitch.ToString("F1");
            }
            var hinge = pod.transform.Find("Pod_Canopy_Hinge");
            if (hinge != null) s += " hingeY=" + hinge.localEulerAngles.y.ToString("F0");
            var d = pod.GetComponent<HibernationPodDoor>();
            if (d != null) s += " podOpen=" + d.IsOpen;
        }
        Debug.Log(s);
    }

    private void Capture(string fileName)
    {
        Camera cam = null;
        if (PlayerRef.Root != null)
        {
            foreach (var c in PlayerRef.Root.GetComponentsInChildren<Camera>())
                if (c != null && c.enabled && c.gameObject.activeInHierarchy) { cam = c; break; }
        }
        if (cam == null) { Debug.LogWarning("[PodProbe] no active camera"); return; }
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
        var prevTarget = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = prevTarget;
        File.WriteAllBytes(Path.Combine(ShotDir, fileName), tex.EncodeToPNG());
        Destroy(tex);
        rt.Release();
        Destroy(rt);
        Debug.Log("[PodProbe] captured " + fileName + " from " + cam.name);
    }
}
#endif
