using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class MetroWorkshop
{
    // 只投射原网格。绝不实例化带有拾取脚本的副本，也不改变源物体的层级或激活态。
    struct SampleMesh
    {
        public Mesh mesh;
        public Material[] surfaces;
        public Matrix4x4 local;
    }
    readonly List<SampleMesh> meshes = new List<SampleMesh>();
    Vector3 resting;
    Matrix4x4 fit;
    MaterialPropertyBlock glow;

    void ClearSample()
    {
        if (arm) arm.localPosition = resting;
        meshes.Clear();
        sample = null;
    }

    void PrepareSample()
    {
        meshes.Clear();
        if (!sample || !tray) return;
        Bounds bounds = default;
        foreach (var filter in sample.GetComponentsInChildren<MeshFilter>(true)) {
            if (!filter.sharedMesh || !filter.TryGetComponent(out MeshRenderer r) || !r.enabled) continue;
            var t = filter.transform;
            while (t != sample.transform && t.gameObject.activeSelf) t = t.parent;
            if (t != sample.transform) continue;
            var m = sample.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var b = filter.sharedMesh.bounds;
            if (meshes.Count == 0) bounds = new Bounds(m.MultiplyPoint3x4(b.center),Vector3.zero);
            for (int i=0;i<8;i++) {
                var p = new Vector3((i&1)==0?b.min.x:b.max.x, (i&2)==0?b.min.y:b.max.y, (i&4)==0?b.min.z:b.max.z);
                bounds.Encapsulate(m.MultiplyPoint3x4(p));
            }
            meshes.Add(new SampleMesh { mesh=filter.sharedMesh, surfaces=r.sharedMaterials, local=m });
        }
        Vector3 size = bounds.size;
        float scale = 1 / Mathf.Max(.001f, Mathf.Max(size.y/.205f, Mathf.Max(size.x/.32f,size.z/.30f)));
        fit = Matrix4x4.Translate(Vector3.up * (.08f+scale * bounds.extents.y)) *
              Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Translate(-bounds.center);
        glow ??= new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        if (page != Page.Sample && page != Page.Quote) return;
        float seconds = Time.time-scanStart;
        float sweep = -.156f * Mathf.Cos(seconds * Mathf.PI / ScanSeconds);
        if (arm) arm.localPosition = resting + Vector3.forward * sweep;
        if (!tray || !sample || meshes.Count == 0 || !PlayerRef.Camera) return;
        var pose = tray.localToWorldMatrix * QuaternionMatrix(seconds) * fit;
        glow.SetFloat("_InstrumentPower", .98f + .21f*Mathf.Cos(5*seconds));
        glow.SetFloat("_InstrumentSearch", 0);
        foreach (var piece in meshes) {
            var model = pose * piece.local;
            Vector3 line = model.inverse.MultiplyPoint3x4(tray.TransformPoint(0,.08f,sweep));
            glow.SetFloat("_ScanZ", line.z);
            for (int i=0; i<piece.surfaces.Length && i<piece.mesh.subMeshCount; i++)
                if (piece.surfaces[i]) Graphics.DrawMesh(piece.mesh,model,piece.surfaces[i],tray.gameObject.layer,
                    PlayerRef.Camera,i,glow,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
        }
    }

    static Matrix4x4 QuaternionMatrix(float seconds) =>
        Matrix4x4.Rotate(Quaternion.Euler(0,180f+6f*Mathf.Sin(seconds*1.25f),0));
}
