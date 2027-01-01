using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Device = HardwareMotion.Instrument;

/// <summary>Reapply the removable hardware layer after rebuilding either station.</summary>
public static class MetroHardwareImporter
{
    const string Folder = "Assets/Art/Props/MetroHardware/";
    const string Reverse = "Assets/Scenes/MetroReverse.unity";
    [Serializable] class Manifest { public Part[] parts = null; }
    [Serializable] class Part
    {
        public string key = "";
        public float x = 0, y = 0, z = 0;
        public Vector3 Position => new Vector3(x, y, z);
    }

    static Material Finish(string name, string shaderName)
    {
        var shader = Shader.Find("FYP/Metro/" + shaderName);
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException(shaderName);
        string path = Folder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(shader), path);
        m.shader = shader;
        if (m.HasProperty("_Wear"))
        {
            var wear = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Props/MetroReverse/Wear.png");
            if (!wear) throw new InvalidDataException("Missing MetroReverse/Wear");
            m.SetTexture("_Wear", wear);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static Mesh Target(string key, int count)
    {
        string path = Folder + key + ".asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Mesh { name = key }, path);
        m.Clear(false);
        m.indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static Mesh LoadMesh(string path, string key, bool transient = false)
    {
        using var f = new BinaryReader(File.OpenRead(path));
        int count = f.ReadInt32();
        if (count <= 0 || count % 3 != 0 || f.BaseStream.Length != 4 + 30L * count)
            throw new InvalidDataException(path);
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color32>();
        var indices = new int[count];
        var lookup = new Dictionary<(Vector3, Vector3, Color32), int>();
        for (int j = 0; j < count; ++j)
        {
            var p = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            var n = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            var c = new Color32(f.ReadByte(), f.ReadByte(), f.ReadByte(), f.ReadByte());
            f.ReadUInt16(); // V2 reserves two atlas bytes. Grain uses object-space coordinates.
            if (!lookup.TryGetValue((p, n, c), out int index))
            {
                index = points.Count;
                lookup.Add((p, n, c), index);
                points.Add(p);
                normals.Add(n);
                colors.Add(c);
            }
            indices[j] = index;
        }
        Mesh mesh = transient ? new Mesh { name = key } : Target(key, points.Count);
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices, 0, true);
        return mesh;
    }

    // One batched, depth-tested optical effect per instrument.
    static Mesh Effect(Device kind)
    {
        var vertices = new List<Vector3>();
        var corners = new List<Vector2>();
        var shapes = new List<Vector4>();
        var colors = new List<Color32>();
        var tris = new List<int>();
        var ice = new Color32(9, 192, 255, 98);
        var red = new Color32(255, 42, 9, 117);
        void Halo(Vector3 p, float w, float h, Color32 tint, int mode = 0, float id = 0)
        {
            int j = vertices.Count;
            for (int k = 0; k < 4; ++k)
            {
                vertices.Add(p);
                corners.Add(new Vector2(k == 0 || k == 3 ? -1 : 1, k < 2 ? -1 : 1));
                shapes.Add(new Vector4(w, h, mode, id));
                colors.Add(tint);
            }
            tris.AddRange(new[] { j,j+1,j+2, j,j+2,j+3 });
        }
        switch (kind)
        {
            case Device.Ticket:
                for (int k = -6; k <= 6; ++k)
                    Halo(new Vector3(k*.0123f,.001f,0),.019f,.012f,ice);
                break;
            case Device.Telephone:
                Halo(new Vector3(0,.197f,-.043f),.059f,.054f,ice);
                break;
            case Device.Meter:
                Halo(new Vector3(.055f,.213f,-.158f),.041f,.029f,red);
                break;
            case Device.Optics:
                Halo(new Vector3(0,0,.014f),.27f,.098f,ice,1);
                break;
            case Device.Surveyor:
                Halo(new Vector3(0,0,.058f+.294f),.52f,.19f,red,1);
                Halo(new Vector3(0,0,.351f),.29f,.29f,red);
                break;
            case Device.Rain:
                for (int k = 0; k < 26; ++k)
                {
                    float a = 2.4f*k;
                    float r = .123f + .013f*(k%5);
                    Halo(new Vector3(r*Mathf.Sin(a),-.53f,r*Mathf.Cos(a)),.006f,.027f+.007f*(k%6),
                         new Color32(46,197,255,205),2,Mathf.Repeat(.618034f*k,1));
                }
                Halo(new Vector3(0,-.575f,0),.12f,.1f,ice);
                break;
        }
        var m = Target("FX_" + kind, vertices.Count);
        m.SetVertices(vertices);
        m.SetUVs(0, corners);
        m.SetUVs(1, shapes);
        m.SetColors(colors);
        m.SetTriangles(tris, 0);
        m.bounds = new Bounds(Vector3.zero, Vector3.one*2);
        return m;
    }

    [MenuItem("FYP/地铁/更新异常物与检修设备")]
    public static void Run() => Debug.Log(Apply());

    public static string Apply()
    {
        var station = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || station.path != "Assets/Scenes/Metro.unity" ||
            station.isDirty || SceneManager.sceneCount != 1)
            throw new InvalidOperationException("请单独打开已保存的 Metro 场景。");

        var parts = new Dictionary<string, Part>();
        var paths = new Dictionary<string, string>();
        foreach (string group in new[] { "Relic", "Service", "Reverse" })
        {
            string cache = "Library/Metro" + group + "V2/";
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(cache + "manifest.json"));
            foreach (var part in manifest.parts)
            {
                parts.Add(part.key, part);
                string path = cache + part.key + ".bin";
                if (!File.Exists(path)) throw new FileNotFoundException(path);
                paths.Add(part.key, path);
            }
        }
        if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Art/Props", "MetroHardware");
        Material metal = Finish("Instrument", "Instrument");
        Material optic = Finish("Optics", "Optical return");
        var mesh = paths.ToDictionary(p => p.Key, p => LoadMesh(p.Value, p.Key));
        var effects = Enum.GetValues(typeof(Device)).Cast<Device>().ToDictionary(k => k, Effect);
        foreach (var item in mesh.Values.Concat(effects.Values)) AssetDatabase.SaveAssetIfDirty(item);
        AssetDatabase.SaveAssetIfDirty(metal);
        AssetDatabase.SaveAssetIfDirty(optic);

        void Bind(Transform t, string key)
        {
            t.GetComponent<MeshFilter>().sharedMesh = mesh[key];
            t.GetComponent<MeshRenderer>().sharedMaterial = metal;
        }

        Transform PartAt(Transform parent, string key, string relativeTo = null)
        {
            Transform t = parent.Find(key);
            if (!t)
            {
                t = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                t.SetParent(parent, false);
            }
            t.gameObject.layer = parent.gameObject.layer;
            t.localPosition = parts[key].Position - (relativeTo == null ? Vector3.zero : parts[relativeTo].Position);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            Bind(t, key);
            var r = t.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return t;
        }

        HardwareMotion Wire(Transform t, Device mode, Transform moving)
        {
            Bind(t, mode.ToString());
            if (!t.TryGetComponent(out HardwareMotion h)) h = t.gameObject.AddComponent<HardwareMotion>();
            h.kind = mode;
            h.spindle = moving;
            h.glints = effects[mode];
            h.optics = optic;
            return h;
        }

        var hall = UnityEngine.Object.FindObjectOfType<MetroConcourse>();
        var bench = UnityEngine.Object.FindObjectOfType<MetroServiceRobot>();
        Scene lower = EditorSceneManager.OpenScene(Reverse, OpenSceneMode.Additive);
        try
        {
            var claims = lower.GetRootGameObjects().Select(o => o.GetComponent<MetroReverse>()).Single(x => x);
            var rain = claims.umbrella.transform;
            var cart = claims.trolley.transform;
            var turret = PartAt(cart, "SurveyorHead");
            var surveyor = Wire(cart, Device.Surveyor, PartAt(turret, "SurveyorIris", "SurveyorHead"));
            surveyor.inspector = claims.trolley;
            surveyor.wheels = new[] {"FL","FR","RL","RR"}.Select(s => PartAt(cart, "SurveyorWheel" + s)).ToArray();
            Wire(rain, Device.Rain, PartAt(rain, "RainCollar"));

            var ticket = hall.ticket.transform;
            var phone = hall.telephone.transform;
            var meter = hall.meter.transform;
            Wire(ticket, Device.Ticket, PartAt(ticket, "TicketScan"));
            Wire(phone, Device.Telephone, PartAt(phone, "TelephoneDial"));
            Wire(meter, Device.Meter, PartAt(meter, "MeterNeedle"));
            foreach (var key in new[] {"Bench","Core","Clamp","Probe","Drive"})
                Bind(bench.transform.Find(key), key);
            var lens = bench.optics.transform;
            Wire(lens, Device.Optics, PartAt(lens, "Iris", "Optics")).robot = bench;
            EditorSceneManager.MarkSceneDirty(station);
            EditorSceneManager.MarkSceneDirty(lower);
            if (!EditorSceneManager.SaveScene(lower) || !EditorSceneManager.SaveScene(station))
                throw new IOException("Could not save both station scenes.");
        }
        finally
        {
            EditorSceneManager.CloseScene(lower, true);
            SceneManager.SetActiveScene(station);
        }
        return $"Metro 硬件更新完成，{mesh.Count} 个实体网格，{effects.Count} 组局部特效。";
    }
}
