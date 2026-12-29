#if UNITY_EDITOR || FYP_METRO_CHECK
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Kind = HardwareMotion.Instrument;

/// <summary>Optional in-place close-ups for the isolated Windows review player only.</summary>
static class MetroHardwareReel
{
    internal static readonly bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-fypHardware") >= 0;

    internal static IEnumerator Record(HardwareMotion device, string folder)
    {
        if (!Enabled) yield break;
        const int w = 1280, h = 720;
        Vector3 start, end, aim;
        int frames = 72;
        float fov = 36;
        var subject = device.transform;
        switch (device.kind)
        {
            case Kind.Ticket:
                start = new Vector3(-.124f,.59f,-.30f);
                end = new Vector3(.14f,.64f,-.19f);
                aim = new Vector3(0,.064f,0);
                fov = 40;
                break;
            case Kind.Telephone:
                start = new Vector3(.27f,.69f,-.59f);
                end = new Vector3(-.26f,.64f,-.64f);
                aim = new Vector3(0,.174f,0);
                fov = 41;
                frames = 120;
                break;
            case Kind.Meter:
                start = new Vector3(-.33f,.48f,-1.17f);
                end = new Vector3(.24f,.36f,-1.15f);
                aim = new Vector3(0,.284f,-.115f);
                frames = 108;
                break;
            case Kind.Optics:
                subject = device.robot.transform;
                start = new Vector3(-.60f,1.86f,2.50f);
                end = new Vector3(.31f,1.72f,2.29f);
                aim = new Vector3(0,1.54f,.04f);
                fov = 51;
                frames = 92;
                break;
            case Kind.Rain:
                start = new Vector3(.25f,.28f,-1.31f);
                end = new Vector3(-.27f,.15f,-1.24f);
                aim = new Vector3(0,.135f,0);
                fov = 66;
                break;
            default:
                start = new Vector3(.82f,1.09f,2.68f);
                end = new Vector3(.17f,1.53f,1.12f);
                aim = new Vector3(0,1.05f,.17f);
                fov = 50;
                frames = 46;
                break;
        }
        string dir = Path.Combine(folder, device.kind.ToString());
        Directory.CreateDirectory(dir);
        var camera = new GameObject("Review lens").AddComponent<Camera>();
        camera.enabled = false;
        camera.nearClipPlane = .018f;
        camera.farClipPlane = 65;
        // The inspection lens is outside the avatar. Draw only the device's world layer.
        camera.cullingMask = 1 << device.gameObject.layer;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.01f,.02f,.03f);
        camera.fieldOfView = fov;
        camera.allowMSAA = true;
        var rt = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var pixels = new Texture2D(w,h,TextureFormat.RGB24,false);
        var step = Time.captureDeltaTime;
        var after = new WaitForEndOfFrame();
        try
        {
            camera.targetTexture = rt;
            Time.captureFramerate = 24;
            for (int i = 0; i < frames; i++)
            {
                yield return after;
                float t = Mathf.SmoothStep(0,1,i/(float)(frames-1));
                camera.transform.position = subject.TransformPoint(Vector3.Lerp(start,end,t));
                var goal = device.kind == Kind.Surveyor ? aim + Vector3.up * (.51f * t) : aim;
                camera.transform.LookAt(subject.TransformPoint(goal));
                var prior = RenderTexture.active;
                try
                {
                    camera.Render();
                    RenderTexture.active = rt;
                    pixels.ReadPixels(new Rect(0,0,w,h),0,0);
                }
                finally { RenderTexture.active = prior; }
                File.WriteAllBytes(Path.Combine(dir, $"{i:D3}.jpg"), pixels.EncodeToJPG(97));
            }
        }
        finally
        {
            Time.captureDeltaTime = step;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(pixels);
            UnityEngine.Object.Destroy(camera.gameObject);
        }
    }
}
#endif
