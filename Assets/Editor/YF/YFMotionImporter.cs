#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

// A .yfmotion file is exactly one gzip stream containing the complete Blender
// YFM1 motion.bin. No work folder or external JSON is needed on a clean import.
[ScriptedImporter(2, "yfmotion")]
public sealed class YFMotionImporter : ScriptedImporter
{
    internal const string Model = "Assets/Art/Characters/YF/YF.yfmotion";

    // Motion 06 player_clips.json, plus in-place Slide (03) and Gesture (07).
    // Frame counts are intervals at 30 Hz. Bump the importer version if edited.
    private static readonly Dictionary<string, (int frames, bool loop)> States =
        new Dictionary<string, (int, bool)>(StringComparer.Ordinal)
        {
            { "Idle",       (75, true) },  { "Walk",       (40, true) },
            { "Run",        (20, true) },  { "Backward",   (40, true) },
            { "CrouchIdle", (88, true) },  { "CrouchWalk", (60, true) },
            { "JumpStart",  (40, false) }, { "JumpLoop",   (75, true) },
            { "JumpLand",   (38, false) }, { "Charging",   (63, true) },
            { "TorchIdle",  (38, true) },  { "PickUp",     (25, false) },
            { "SpellEnter", (16, false) }, { "SpellExit",  (13, false) },
            { "Hit",        (10, false) }, { "Dead",       (72, false) },
            { "Interact",   (60, false) }, { "SitIdle",    (50, true) },
            { "Dance",      (30, true) },  { "Roll",       (44, false) },
            { "GetUp",      (46, false) }, { "Slide",      (60, false) },
            { "Gesture",   (100, false) }
        };

    private sealed class Take
    {
        public string key;
        public float duration;
        public bool loop;
        public float[] time;
        public int[] face;
        public Vector3[][] position;
        public Quaternion[][] rotation;
    }

    // Keep all components of each vector on the SAME knot sequence. Limit
    // quaternion error by chord length, since Quaternion.Angle rounds sub-
    // millidegree differences to zero. Source units are metres and seconds.
    private const float PositionError = .000004f;
    private const float RotationErrorDeg = .0005f;
    private const int JointCount = 44;

    // Import the mesh first, including on a clean checkout. A later change
    // to a glyph or pivot invalidates this bundle, never the other way round.
    private static string[] GatherDependenciesFromSourceFile(string path)
    {
        return new[] { YFMeshImporter.Model };
    }

    public static Dictionary<string, AnimationClip> LoadClips()
    {
        var clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
        foreach (var item in AssetDatabase.LoadAllAssetsAtPath(Model))
        {
            if (!(item is AnimationClip clip)) continue;
            if (!States.TryGetValue(clip.name, out var state) || clip.legacy || clip.humanMotion ||
                Math.Abs(clip.length - state.frames / 30f) > .0001f ||
                AnimationUtility.GetAnimationClipSettings(clip).loopTime != state.loop)
                throw new InvalidDataException("Unexpected YF clip " + clip.name);
            clips.Add(clip.name, clip);
        }
        if (clips.Count != States.Count)
            throw new InvalidDataException("Expected 23 YF clips in " + Model);
        return clips;
    }

    public override void OnImportAsset(AssetImportContext ctx)
    {
        var patterns = new Dictionary<string, Material>(StringComparer.Ordinal);
        foreach (var item in AssetDatabase.LoadAllAssetsAtPath(YFMeshImporter.Model))
            if (item is Material pattern) patterns.Add(pattern.name, pattern);
        var faces = new Material[18];
        for (int f = 0; f < faces.Length; f++)
            if (!patterns.TryGetValue($"Face{f+1:00}", out faces[f]) || !faces[f])
                throw new InvalidDataException("Missing YF expression " + (f+1));

        var bones = YFMeshImporter.GetRig();
        using var file = File.OpenRead(ctx.assetPath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new BinaryReader(gzip);
        if (reader.ReadUInt32() != 0x314d4659 || reader.ReadInt32() != JointCount ||
            bones.Length != JointCount)
            throw new InvalidDataException("Expected YFM1 with 44 pivots.");

        // These are paths from the Animator on YFBody. The .yfmesh rig has
        // identity rest rotations. Its only renamed bone is head -> Head.
        var paths = new string[JointCount];
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (int b = 0; b < JointCount; b++)
        {
            string name = Text(reader);
            if (name == "head") name = "Head";
            int parent = reader.ReadInt32();
            Vector3 rest = Vec(reader);
            if (name != bones[b].name || parent != bones[b].parent || name.Contains("/") ||
                (b == 0 && name != "root") || !used.Add(name) ||
                (rest - bones[b].local).sqrMagnitude > 1e-10f)
                throw new InvalidDataException("YF motion/mesh mismatch at " + name);
            paths[b] = parent < 0 ? name : paths[parent] + "/" + name;
        }
        int count = reader.ReadInt32();
        if (count != 33) throw new InvalidDataException("Expected the 33 YF 06 takes.");
        used.Clear();
        var names = new List<string>(States.Count);
        var scratch = new byte[32 * 1024];
        long remaining = 32L * 1024 * 1024;
        for (int i = 0; i < count; i++)
        {
            string key = Text(reader);
            float duration = Number(reader);
            int n = reader.ReadInt32();
            long bytes = (long)n * (8 + JointCount * 28);
            if (!used.Add(key) || duration <= 0 || n < 2 || bytes > remaining)
                throw new InvalidDataException("Invalid motion record " + key);
            remaining -= bytes;
            if (!States.TryGetValue(key, out var state))
            {
                // GZipStream isn't seekable. Discard the 10 review-only takes
                // in bounded chunks instead of copying the entire file to RAM.
                while (bytes > 0)
                {
                    int read = reader.Read(scratch, 0, (int)Math.Min(bytes, scratch.Length));
                    if (read == 0) throw new EndOfStreamException();
                    bytes -= read;
                }
                continue;
            }
            if (Math.Abs(duration - state.frames / 30f) > .00001f)
                throw new InvalidDataException("Unexpected duration for " + key);
            var take = ReadTake(reader, key, duration, n, state.loop, bones);
            var clip = new AnimationClip { name = key, legacy = false, frameRate = 30f };
            try
            {
                Build(clip, take, paths, faces);
                // Stable identifiers keep controller references on re-import.
                ctx.AddObjectToAsset(key, clip);
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(clip);
                throw;
            }
            names.Add(key);
        }
        if (names.Count != States.Count || gzip.ReadByte() != -1)
            throw new InvalidDataException("Missing required clips or trailing YFM1 bytes.");

        // The main object's file name must not rename a playable clip.
        names.Sort(StringComparer.Ordinal);
        var index = new TextAsset(string.Join("\n", names)) { name = "YF" };
        ctx.AddObjectToAsset("YFM1_Index", index);
        ctx.SetMainObject(index);
    }

    private static float Number(BinaryReader reader)
    {
        float x = reader.ReadSingle();
        if (float.IsNaN(x) || float.IsInfinity(x)) throw new InvalidDataException("Non-finite YFM1 value.");
        return x;
    }

    private static Vector3 Vec(BinaryReader reader)
    {
        return new Vector3(Number(reader), Number(reader), Number(reader));
    }

    private static string Text(BinaryReader reader)
    {
        int n = reader.ReadInt32();
        if (n < 1 || n > 1024) throw new InvalidDataException("Invalid YFM1 string size.");
        var bytes = reader.ReadBytes(n);
        if (bytes.Length != n) throw new EndOfStreamException();
        return new UTF8Encoding(false, true).GetString(bytes);
    }

    private static Take ReadTake(BinaryReader r, string key, float length, int n,
        bool loop, YFMeshImporter.Bone[] bones)
    {
        var t = new Take
        {
            key = key, duration = length, loop = loop, time = new float[n], face = new int[n],
            position = new Vector3[JointCount][], rotation = new Quaternion[JointCount][]
        };
        for (int b = 0; b < JointCount; b++)
        {
            t.position[b] = new Vector3[n];
            t.rotation[b] = new Quaternion[n];
        }
        for (int i = 0; i < n; i++)
        {
            t.time[i] = Number(r);
            t.face[i] = r.ReadInt32();
            if ((i == 0 ? t.time[i] != 0f : t.time[i] <= t.time[i-1]) ||
                (i == n-1 && t.time[i] != length) || t.face[i] < 1 || t.face[i] > 18)
                throw new InvalidDataException("Invalid time or face at " + key + " sample " + i);
            for (int b = 0; b < JointCount; b++)
            {
                var p = Vec(r);
                var q = new Quaternion(Number(r), Number(r), Number(r), Number(r));
                if (Math.Abs(Quaternion.Dot(q, q)-1f) > .0001f)
                    throw new InvalidDataException("Non-unit rotation in " + key);
                q = q.normalized;
                if (i > 0 && Quaternion.Dot(t.rotation[b][i-1], q) < 0f)
                    q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                // Only hips have independent translation in these in-place takes.
                if (bones[b].name != "hips")
                {
                    if ((p-bones[b].local).sqrMagnitude > 1e-10f)
                        throw new InvalidDataException("Unexpected translation: " + key + "/" + bones[b].name);
                    p = bones[b].local;
                }
                if (b == 0)
                {
                    if (Math.Abs(q.x)+Math.Abs(q.y)+Math.Abs(q.z) > .0001f)
                        throw new InvalidDataException("Unexpected root turn: " + key);
                    q = Quaternion.identity;
                }
                t.position[b][i] = p;
                t.rotation[b][i] = q;
            }
        }
        return t;
    }

    private static void Build(AnimationClip clip, Take t, string[] paths, Material[] faces)
    {
        var bindings = new List<EditorCurveBinding>();
        var curves = new List<AnimationCurve>();
        for (int b = 0; b < JointCount; b++)
        {
            // Rigid children inherit their rest offsets from the prefab. Emit
            // every rotation, even a static one, to reset fingers across states.
            if (b == 0 || paths[b].EndsWith("/hips", StringComparison.Ordinal))
            {
                var p = t.position[b];
                var keep = Reduce(t.time, p, null);
                for (int j = 0; j < 3; j++)
                {
                    int axis = j;
                    bindings.Add(EditorCurveBinding.FloatCurve(paths[b], typeof(Transform),
                        "m_LocalPosition." + "xyz"[j]));
                    curves.Add(Linear(t.time, keep, i => p[i][axis]));
                }
            }
            var q = t.rotation[b];
            var indices = Reduce(t.time, null, q);
            for (int j = 0; j < 4; j++)
            {
                int axis = j;
                bindings.Add(EditorCurveBinding.FloatCurve(paths[b], typeof(Transform),
                    "m_LocalRotation." + "xyzw"[j]));
                curves.Add(Linear(t.time, indices, i => q[i][axis]));
            }
        }
        AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());

        var faceKeys = new List<ObjectReferenceKeyframe>();
        // Unity extends a PPtr track by one display frame after its last key.
        // A duplicate end key would make every 2 s slide last 2.0333 s.
        float lastFrame = t.duration - 1f / clip.frameRate;
        for (int i = 0; i < t.time.Length; i++)
        {
            if (i > 0 && t.face[i] == t.face[i-1]) continue;
            var key = new ObjectReferenceKeyframe { time = Mathf.Min(t.time[i], lastFrame), value = faces[t.face[i]-1] };
            int last = faceKeys.Count - 1;
            if (last >= 0 && faceKeys[last].time >= key.time) faceKeys[last] = key;
            else faceKeys.Add(key);
        }
        var faceBinding = EditorCurveBinding.PPtrCurve("Shell", typeof(SkinnedMeshRenderer), "m_Materials.Array.data[1]");
        AnimationUtility.SetObjectReferenceCurve(clip, faceBinding, faceKeys.ToArray());
        var options = AnimationUtility.GetAnimationClipSettings(clip);
        options.startTime = 0;
        options.stopTime = t.duration;
        options.loopTime = t.loop;
        options.loopBlend = false;
        options.keepOriginalOrientation = true;
        options.keepOriginalPositionY = true;
        options.keepOriginalPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(clip, options);
        if (Math.Abs(clip.length-t.duration) > .0001f || clip.legacy || clip.humanMotion)
            throw new InvalidDataException($"{t.key} duration {clip.length}/{t.duration}, legacy={clip.legacy}, human={clip.humanMotion}");
    }

    private static AnimationCurve Linear(float[] times, int[] keep, Func<int, float> value)
    {
        var keys = new Keyframe[keep.Length];
        for (int i = 0; i < keep.Length; i++)
        {
            int a = keep[i];
            float v = value(a);
            float left = i == 0 ? 0f : (v-value(keep[i-1])) / (times[a]-times[keep[i-1]]);
            float right = i+1 == keep.Length ? 0f :
                (value(keep[i+1])-v) / (times[keep[i+1]]-times[a]);
            keys[i] = new Keyframe(times[a], v, left, right);
        }
        return new AnimationCurve(keys);
    }

    // Time-aware polyline simplification. Test every omitted sample against
    // the final segment in physical units. Quaternion samples are normalized
    // after component interpolation and must stay in one hemisphere.
    private static int[] Reduce(float[] time, Vector3[] p, Quaternion[] q)
    {
        int n = time.Length;
        var keep = new bool[n];
        keep[0] = keep[n-1] = true;
        var stack = new Stack<int>();
        stack.Push(0);
        stack.Push(n-1);
        double limit = p != null ? PositionError : RotationErrorDeg*Math.PI/360.0;
        while (stack.Count != 0)
        {
            int b = stack.Pop(), a = stack.Pop();
            if (b <= a+1) continue;
            int split = -1;
            double peak = limit*limit;
            if (q != null && Quaternion.Dot(q[a], q[b]) < .97f)
                split = (a+b)/2;
            else
            {
                for (int i = a+1; i < b; i++)
                {
                    float u = (time[i]-time[a])/(time[b]-time[a]);
                    double err;
                    if (p != null)
                        err = (Vector3.LerpUnclamped(p[a], p[b], u)-p[i]).sqrMagnitude;
                    else
                    {
                        var v = Quaternion.LerpUnclamped(q[a], q[b], u);
                        double x=v.x-q[i].x, y=v.y-q[i].y, z=v.z-q[i].z, w=v.w-q[i].w;
                        err = x*x + y*y + z*z + w*w;
                    }
                    if (err > peak) { peak = err; split = i; }
                }
            }
            if (split < 0) continue;
            keep[split] = true;
            stack.Push(a); stack.Push(split);
            stack.Push(split); stack.Push(b);
        }
        var result = new List<int>();
        for (int i = 0; i < n; i++) if (keep[i]) result.Add(i);
        return result.ToArray();
    }
}
#endif
