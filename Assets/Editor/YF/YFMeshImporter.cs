using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

// The packed source has a single rig in Unity metres followed by the hard surface
// body and 18 source patterns for the integrated chest display. No Blender installation is needed on import.
[ScriptedImporter(2, "yfmesh")]
public sealed class YFMeshImporter : ScriptedImporter
{
    internal const string Model = "Assets/Art/Characters/YF/YF.yfmesh";
    internal struct Bone
    {
        internal string name;
        internal int parent;
        internal Vector3 local, world;
    }

    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    static Bone[] ReadRig(BinaryReader r)
    {
        if (r.ReadUInt32() != 0x314D4659 || r.ReadInt32() != 44) throw new InvalidDataException("Expected YFM1");
        var bones = new Bone[44];
        for (int k = 0; k < bones.Length; ++k)
        {
            int length = r.ReadInt32();
            if (length < 1 || length > 128) throw new InvalidDataException("Bone name length");
            string name = Encoding.UTF8.GetString(r.ReadBytes(length));
            int parent = r.ReadInt32();
            if (k == 0 ? parent != -1 : parent < 0 || parent >= k) throw new InvalidDataException(name);
            var local = V(r);
            bones[k] = new Bone { name = name == "head" ? "Head" : name, local = local, parent = parent,
                world = local + (parent < 0 ? Vector3.zero : bones[parent].world) };
        }
        return bones;
    }

    internal static Bone[] GetRig()
    {
        using var r = new BinaryReader(new GZipStream(File.OpenRead(Model), CompressionMode.Decompress));
        return ReadRig(r);
    }

    internal const string ScreenShader = "Assets/Art/Characters/YF/YFDisplay.shader";

    static string[] GatherDependenciesFromSourceFile(string path) => new[] { ScreenShader };

    const int Width = 53, Height = 31;
    const float Pitch = .00512f, Center = 1.538f, FaceZ = .1701f;

    // Use exactly the same diode centres for every expression. Per-glyph
    // bounding boxes have different widths and would make the image shift.
    static int Pixel(Vector3 p)
    {
        int x = Mathf.RoundToInt(p.x / Pitch) + Width / 2;
        int y = Mathf.RoundToInt((p.y - Center) / Pitch) + Height / 2;
        if ((uint)x >= Width || (uint)y >= Height) throw new InvalidDataException("Outside LED matrix");
        return y * Width + x;
    }

    public override void OnImportAsset(AssetImportContext ctx)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ScreenShader);
        if (!shader) throw new InvalidDataException("Missing YF display shader");
        using var r = new BinaryReader(new GZipStream(File.OpenRead(ctx.assetPath), CompressionMode.Decompress));
        var bones = ReadRig(r);
        int chest = Array.FindIndex(bones, b => b.name == "chest");
        if (chest < 0 || r.ReadUInt32() != 0x31474659 || r.ReadInt32() != 19)
            throw new InvalidDataException("Expected YFG1 shell and 18 LED patterns");
        int count = 0;
        var xyz = Array.Empty<Vector3>();
        var normals = Array.Empty<Vector3>();
        var lights = Array.Empty<Vector3>();
        var colors = Array.Empty<Color32>();
        var finish = Array.Empty<Vector2>();
        var weights = Array.Empty<BoneWeight>();
        var shell = new System.Collections.Generic.List<int>();
        for (int id = 0; id < 19; ++id)
        {
            if (r.ReadInt32() != id) throw new InvalidDataException("Unexpected mesh block");
            int n = r.ReadInt32(), indices = r.ReadInt32();
            if (n < 3 || n > (id == 0 ? 2000000 : 50000) || indices < 3 || indices > n * 24 || indices % 3 != 0)
                throw new InvalidDataException("Invalid mesh size");
            if (id == 0)
            {
                count = n;
                xyz = new Vector3[n+4];
                normals = new Vector3[n+4];
                lights = new Vector3[n+4];
                colors = new Color32[n+4];
                finish = new Vector2[n+4];
                weights = new BoneWeight[n+4];
                shell.Capacity = indices;
            }
            var pattern = new Color32[Width * Height];
            int lit = 0;
            for (int j = 0; j < n; j++)
            {
                var p = V(r);
                var normal = V(r);
                var c = V(r);
                var surface = new Vector2(r.ReadSingle(), r.ReadSingle());
                var emit = V(r);
                float w = r.ReadSingle();
                r.ReadSingle();
                int first = r.ReadInt32(), second = r.ReadInt32();
                if ((uint)first >= bones.Length || (uint)second >= bones.Length || !(w >= .4999f && w <= 1f))
                    throw new InvalidDataException("Invalid joint weight");
                if (id == 0)
                {
                    xyz[j] = p;
                    normals[j] = normal;
                    colors[j] = new Color(c.x, c.y, c.z, 1f);
                    finish[j] = surface;
                    lights[j] = emit;
                    weights[j] = new BoneWeight { boneIndex0 = first, boneIndex1 = second, weight0 = w, weight1 = 1f-w };
                }
                else
                {
                    if (first != chest || w != 1f || emit.sqrMagnitude < .001f)
                        throw new InvalidDataException("Expected an illuminated chest cell");
                    int cell = Pixel(p);
                    if (pattern[cell].a == 0) lit++;
                    pattern[cell] = new Color(emit.x / 2.35f, emit.y / 2.35f, emit.z / 2.35f, 1f);
                }
            }
            for (int i = 0; i < indices; i += 3)
            {
                int a = r.ReadInt32(), b = r.ReadInt32(), c = r.ReadInt32();
                if ((uint)a >= n || (uint)b >= n || (uint)c >= n) throw new InvalidDataException("Invalid triangle");
                if (id != 0) continue;
                // Replaced by the diode shader below. Don't leave an almost
                // coplanar layer of 1,631 dark pixels behind the lit ones.
                if (weights[a].boneIndex0 == chest && Mathf.Abs(xyz[a].z - .16917f) < 1e-6f &&
                    Mathf.Abs(xyz[b].z - .16917f) < 1e-6f && Mathf.Abs(xyz[c].z - .16917f) < 1e-6f)
                    continue;
                shell.Add(a); shell.Add(b); shell.Add(c);
            }
            if (id == 0) continue;
            if (lit < 10) throw new InvalidDataException("Blank expression");
            string key = $"Face{id:00}";
            var led = new Texture2D(Width, Height, TextureFormat.RGBA32, true, true)
            {
                name = key + "_Leds", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear,
                anisoLevel = 2
            };
            led.SetPixels32(pattern);
            led.Apply(true, true);
            var mat = new Material(shader) { name = key };
            mat.SetTexture("_Glyph", led);
            ctx.AddObjectToAsset(led.name, led);
            ctx.AddObjectToAsset("Display_" + key, mat);
        }

        var bindDetail = new Vector4[count + 4];
        int firstByte = r.BaseStream.ReadByte();
        bool hasAO = firstByte >= 0;
        if (hasAO && (firstByte != 65 || r.ReadByte() != 79 || r.ReadByte() != 48 ||
                      r.ReadByte() != 49 || r.ReadInt32() != count))
            throw new InvalidDataException("Invalid AO01 trailer.");
        for (int i = 0; i < count; ++i)
        {
            var p = xyz[i];
            bindDetail[i] = new Vector4(p.x,p.y,p.z,hasAO ? r.ReadByte() / 255f : 1f);
        }
        if (r.BaseStream.ReadByte() != -1) throw new InvalidDataException("Trailing bytes in YF mesh");

        // Both passes share one SkinnedMeshRenderer, bone table, bounds,
        // animation sample and culling decision. No LateUpdate synchronisation.
        for (int corner = 0; corner < 4; ++corner)
        {
            int i = count + corner;
            var uv = new Vector2(corner == 1 || corner == 2 ? 1 : 0, corner >= 2 ? 1 : 0);
            xyz[i] = new Vector3((uv.x-.5f)*Pitch*Width, Center + (uv.y-.5f)*Pitch*Height, FaceZ);
            finish[i] = uv;
            normals[i] = Vector3.forward;
            colors[i] = Color.white;
            weights[i] = new BoneWeight { weight0=1f, boneIndex0=chest };
        }
        var mesh = new Mesh { name = "Shell", indexFormat = IndexFormat.UInt32 };
        mesh.vertices = xyz;
        mesh.normals = normals;
        mesh.colors32 = colors;
        mesh.uv = finish;
        mesh.SetUVs(1, lights);
        mesh.SetUVs(2, bindDetail);
        mesh.bindposes = Array.ConvertAll(bones, b => Matrix4x4.Translate(-b.world));
        mesh.boneWeights = weights;
        mesh.subMeshCount = 2;
        mesh.SetTriangles(shell, 0, false);
        mesh.SetTriangles(new[] {count, count+1, count+2, count, count+2, count+3}, 1, false);
        mesh.RecalculateBounds();
        ctx.AddObjectToAsset("Shell", mesh);
        ctx.SetMainObject(mesh);
    }
}
