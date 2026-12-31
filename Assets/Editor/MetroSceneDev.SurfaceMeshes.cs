// Metro 表世界的 Blender 往返工具。仅在编辑模式显式执行，不注册菜单。
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public static partial class MetroSceneDev
{
    private const string SurfaceArt = "Assets/Art/Props/MetroSurface/";
    private const string SurfaceCache = "Library/MetroSurface/";

    private static Transform SurfaceRoot()
    {
        var sc = SceneManager.GetActiveScene();
        if (Application.isPlaying || sc.path != "Assets/Scenes/Metro.unity")
            throw new InvalidOperationException("只允许在 Metro 编辑模式执行");
        return sc.GetRootGameObjects().Single(o => o.name == "MetroGameplay").transform;
    }

    private static IEnumerable<MeshFilter> SurfaceProps(Transform root)
    {
        return new[] { "废料", "残档" }
            .SelectMany(n => root.Find(n).GetComponentsInChildren<MeshFilter>(true))
            .Where(f => f.sharedMesh && f.sharedMesh.vertexCount > 2500 &&
                        f.gameObject.activeInHierarchy && f.TryGetComponent<MeshRenderer>(out var r) && r.enabled &&
                        !f.name.StartsWith("SurfaceLOD_") &&
                        !AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith("Assets/Art/Props/MetroHardware/"));
    }

    // 只导出绘制数据。原模型、原材质和碰撞体均保留在近景。
    public static string SurfaceExport()
    {
        var root = SurfaceRoot();
        Directory.CreateDirectory(SurfaceCache);
        var meshes = SurfaceProps(root).Select(f => f.sharedMesh).Distinct().ToArray();
        foreach (var m in meshes)
        {
            using (var w = new BinaryWriter(File.Create(SurfaceCache + m.name + ".source")))
            {
                var verts = m.vertices;
                var uv = m.uv;
                w.Write(verts.Length);
                for (int i = 0; i < verts.Length; ++i)
                {
                    w.Write(verts[i].x); w.Write(verts[i].y); w.Write(verts[i].z);
                    w.Write(uv[i].x); w.Write(uv[i].y);
                }
                w.Write(m.subMeshCount);
                for (int j = 0; j < m.subMeshCount; ++j)
                {
                    var tris = m.GetTriangles(j);
                    w.Write(tris.Length);
                    foreach (int t in tris) w.Write(t);
                }
            }
        }
        return string.Join(", ", meshes.Select(m => m.name));
    }

    private static T SaveSurfaceAsset<T>(T asset, string path) where T : UnityEngine.Object
    {
        T prior = AssetDatabase.LoadAssetAtPath<T>(path);
        if (prior == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
        // CopySerialized 单独覆盖 Mesh 后编辑器可能继续绘制旧的 GPU 缓冲。
        // 让 Unity 以同一 GUID 的原资源重新创建顶点和索引缓冲。
        if (asset is Mesh src && prior is Mesh dst)
        {
            dst.Clear(false);
            dst.indexFormat = src.indexFormat;
            dst.vertices = src.vertices;
            dst.normals = src.normals;
            dst.tangents = src.tangents;
            dst.uv = src.uv;
            dst.subMeshCount = src.subMeshCount;
            for (int i = 0; i < src.subMeshCount; i++)
                dst.SetTriangles(src.GetTriangles(i), i);
            if (src.bindposes.Length > 0)
            {
                dst.bindposes = src.bindposes;
                dst.boneWeights = src.boneWeights;
            }
            dst.bounds = src.bounds;
        }
        else EditorUtility.CopySerialized(asset, prior);
        EditorUtility.SetDirty(prior);
        UnityEngine.Object.DestroyImmediate(asset);
        return prior;
    }

    // Blender 输出逐三角形角点，按坐标、法线和 UV 焊接，保留硬边与接缝。
    private static Mesh ReadSurfaceMesh(string key)
    {
        string path = SurfaceCache + key + ".mesh";
        using (var r = new BinaryReader(File.OpenRead(path)))
        {
            int n = r.ReadInt32();
            int groups = r.ReadInt32();
            var tris = Enumerable.Range(0, groups).Select(_ => new List<int>()).ToArray();
            var unique = new Dictionary<(Vector3, Vector3, Vector2), int>();
            var pos = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int i = 0; i < n; ++i)
            {
                int sub = r.ReadInt32();
                for (int corner = 0; corner < 3; ++corner)
                {
                    var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    var normal = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    var tex = new Vector2(r.ReadSingle(), r.ReadSingle());
                    var token = (p, normal, tex);
                    if (!unique.TryGetValue(token, out int index))
                    {
                        index = pos.Count;
                        unique[token] = index;
                        pos.Add(p); normals.Add(normal); uv.Add(tex);
                    }
                    tris[sub].Add(index);
                }
            }
            var mesh = new Mesh { name = key };
            mesh.SetVertices(pos);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = groups;
            for (int j = 0; j < groups; ++j) mesh.SetTriangles(tris[j], j);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return SaveSurfaceAsset(mesh, SurfaceArt + key + ".asset");
        }
    }
}
