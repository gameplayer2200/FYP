using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class MetroService
{
    // 失物厅全用本地坐标。柜顶和雨幕没有碰撞体，不更改巡检车的通道图。
    static readonly Vector3[] Racks = {
        new Vector3(3.92f, 2.41f, 10), new Vector3(4.17f, 2.41f, 16.1f)
    };
    static readonly Vector3[] Rain = {
        new Vector3(1.36f, 0, 6.88f), new Vector3(-5.47f, 0, 8.1f), new Vector3(1.33f, 0, 15.1f)
    };
    Transform display;
    readonly Transform[] cases = new Transform[Racks.Length];
    readonly float[] readyAt = new float[Racks.Length];
    AudioSource sounder;
    Mesh detail;
    Vector3[] drops;
    int ringing = -1;
    float due, echoReady;
    Vector3 echoPoint;

    static Transform Display(Transform parent, string label, Mesh model, Material paint, Vector3 position)
    {
        var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.layer = parent.gameObject.layer;
        go.GetComponent<MeshFilter>().sharedMesh = model;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = paint;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    void ClearHall()
    {
        if (display) { display.gameObject.SetActive(false); Destroy(display.gameObject); }
        if (detail) Destroy(detail);
        display = null;
        sounder = null;
        detail = null;
        drops = null;
        due = echoReady = 0;
        ringing = -1;
        System.Array.Clear(readyAt, 0, readyAt.Length);
    }

    void SetupHall(MetroReverse station)
    {
        display = new GameObject(Title).transform;
        display.SetParent(station.transform, false);
        display.gameObject.layer = station.gameObject.layer;
        var speaker = new GameObject("局部回声");
        speaker.transform.SetParent(display, false);
        sounder = speaker.AddComponent<AudioSource>();
        sounder.playOnAwake = false;
        sounder.spatialBlend = 1;
        sounder.minDistance = 2;
        sounder.maxDistance = 13;
        sounder.rolloffMode = AudioRolloffMode.Linear;
        if (applied == 3)
        {
            sounder.clip = station.lockerKnock;
            StackCases(station);
        }
        else
        {
            var kit = Resources.Load<StabilityInstrument>("StabilityInstrument");
            if (kit) sounder.clip = kit.rain;
            BuildRain(station.trolley.GetComponent<MeshRenderer>().sharedMaterial);
        }
    }

    void TickHall(MetroReverse station)
    {
        if (!display) SetupHall(station);
        if (drops != null) AnimateRain();
        if (station.Transiting || station.Hidden) { StopEcho(); return; }
        if (!Live || !PlayerRef.Root) return;
        if (applied == 3) TickCases();
        if (due <= 0 || Time.time < due) return;
        due = 0;
        if (ringing >= 0)
        {
            cases[ringing].localRotation = Quaternion.identity;
            ringing = -1;
        }
        sounder.transform.position = echoPoint;
        if (sounder.clip) sounder.Play();
        NoiseBus.Emit(echoPoint, applied == 3 ? 1 : .88f);
    }

    void StopEcho()
    {
        if (sounder && sounder.isPlaying) sounder.Stop();
        due = 0;
        if (ringing >= 0 && cases[ringing]) cases[ringing].localRotation = Quaternion.identity;
        ringing = -1;
    }

    // claims.py 的行李转盘与箱子合并为一张网格。只取前排单箱的三角面，原网格不动。
    void StackCases(MetroReverse station)
    {
        var luggage = station.transform.Find("Luggage");
        if (!luggage) return;
        var model = luggage.GetComponent<MeshFilter>().sharedMesh;
        if (!model || !model.isReadable) return;
        Vector3 origin = new Vector3(-2.17f, .8545f, 16.23f);
        var bounds = new Bounds(origin + Vector3.up * .39f, new Vector3(.98f, .796f, .76f));
        var points = model.vertices;
        var colors = model.colors32;
        var faces = model.triangles;
        var verts = new List<Vector3>();
        var shades = new List<Color32>();
        var tris = new List<int>();
        for (int i = 0; i < faces.Length; i += 3)
        {
            if (!bounds.Contains(points[faces[i]]) || !bounds.Contains(points[faces[i + 1]]) ||
                !bounds.Contains(points[faces[i + 2]])) continue;
            for (int k = i; k < i + 3; k++)
            {
                tris.Add(verts.Count);
                verts.Add(points[faces[k]] - origin);
                shades.Add(colors[faces[k]]);
            }
        }
        if (tris.Count == 0) return;
        detail = new Mesh { name = "失物厅 · 旅行箱" };
        detail.SetVertices(verts);
        detail.SetColors(shades);
        detail.SetTriangles(tris, 0);
        detail.RecalculateNormals();
        var paint = luggage.GetComponent<MeshRenderer>().sharedMaterial;
        for (int i = 0; i < cases.Length; i++)
        {
            var t = cases[i] = new GameObject("滞留行李").transform;
            t.SetParent(display, false);
            t.gameObject.layer = display.gameObject.layer;
            t.localPosition = Racks[i];
            for (int j = -1; j <= 1; j++)
            {
                var bag = Display(t, "旅行箱", detail, paint, new Vector3(j * 1.04f, 0, 0));
                bag.localRotation = Quaternion.Euler(0, j * (i == 0 ? 7 : -5), 0);
            }
            var top = Display(t, "无人认领", detail, paint, new Vector3(i == 0 ? -.53f : .53f, .696f, 0));
            top.localScale = Vector3.one * .83f;
            top.localRotation = Quaternion.Euler(0, 9, 0);
        }
    }

    void TickCases()
    {
        if (ringing >= 0)
        {
            var wobble = Mathf.Sin(19 * (due - Time.time)) * 1.7f;
            cases[ringing].localRotation = Quaternion.Euler(0, 0, wobble);
            return;
        }
        var feet = display.InverseTransformPoint(PlayerRef.Root.position);
        if (Mathf.Abs(feet.y) > .85f) return;
        for (int i = 0; i < Racks.Length; i++)
        {
            var d = Racks[i] - feet;
            if (!cases[i] || readyAt[i] > Time.time || d.z < 0 || d.z > 2.2f || Mathf.Abs(d.x) > 2.08f) continue;
            ringing = i;
            readyAt[i] = Time.time + 26;
            due = Time.time + 2.5f;
            echoPoint = display.TransformPoint(Racks[i] + new Vector3(0, -1.16f, -1.08f));
            HintToast.Show("柜顶的行李在摇晃 · 赶在响声前离开。", 2.3f);
            return;
        }
    }

    void WetStep(NoiseBus.Noise noise)
    {
        if (!display || WorldPresence.Current != MetroReverse.World || noise.Loudness <= .2f ||
            echoReady > Time.time || due > 0 || !PlayerRef.Controller || !PlayerRef.Controller.isGrounded) return;
        var p = display.InverseTransformPoint(noise.Position);
        foreach (var patch in Rain)
        {
            var d = p - patch;
            if (Mathf.Abs(d.x) > .92f || Mathf.Abs(d.z) > .9f || Mathf.Abs(d.y) > .48f) continue;
            echoPoint = noise.Position;
            due = Time.time + .63f;
            echoReady = Time.time + 2.8f;
            break;
        }
    }

    const int Strands = 84;
    void BuildRain(Material paint)
    {
        int n = Strands * Rain.Length;
        drops = new Vector3[n * 4];
        var tint = new Color32[drops.Length];
        var indices = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            int a = i * 4, t = i * 6;
            indices[t] = indices[t+3] = a;
            indices[t+1] = a+1;
            indices[t+2] = indices[t+4] = a+2;
            indices[t+5] = a+3;
            tint[a] = tint[a+3] = new Color32(32, 72, 79, 1);
            tint[a+1] = tint[a+2] = new Color32(125, 217, 211, 1);
        }
        detail = new Mesh { name = "失物厅 · 逆雨" };
        detail.MarkDynamic();
        detail.vertices = drops;
        detail.colors32 = tint;
        detail.triangles = indices;
        detail.bounds = new Bounds(new Vector3(-2, 2, 11), new Vector3(12, 5, 13));
        Display(display, "逆雨", detail, paint, Vector3.zero);
    }

    void AnimateRain()
    {
        var right = PlayerRef.Camera ? PlayerRef.Camera.transform.right : Vector3.right;
        for (int i = 0; i < drops.Length / 4; i++)
        {
            int k = i * 4;
            float h = Mathf.Repeat(i * 1.481f + Time.time * (1.17f + .09f * (i % 7)), 3.84f);
            var p = Rain[i / Strands] + new Vector3(Mathf.Repeat(i * .633f, 1.82f) - .91f,
                .026f + h, Mathf.Repeat(i * .471f, 1.74f) - .87f);
            var q = p + Vector3.up * (.08f + (i % 5) * .022f);
            drops[k] = p - right * .002f;
            drops[k+1] = q - right * .007f;
            drops[k+2] = q + right * .007f;
            drops[k+3] = p + right * .002f;
        }
        detail.SetVertices(drops);
    }
}
