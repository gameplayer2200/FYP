using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class MetroEcho
{
    MaterialPropertyBlock current;
    int lit = -1;

    void SetLights(bool first, bool second)
    {
        int next = (first ? 1 : 0) | (second ? 2 : 0) | (InSync ? 4 : 0);
        if (next == lit) return;
        lit = next;
        Switch(plateA, first);
        Switch(plateB, second);
    }

    void Switch(Renderer plate, bool on)
    {
        current.SetFloat("_InstrumentPower", on ? 1.17f : .36f);
        current.SetFloat("_InstrumentSearch", on && !InSync ? .96f : 0);
        plate.SetPropertyBlock(current);
    }

    // 两块板嵌入现有换乘厅地砖。机壳与灯条共用检修机的材质，顶点第四通道标记表面处理。
    MeshRenderer Plate(Vector3 center, bool second)
    {
        var points = new List<Vector3>();
        var tint = new List<Color32>();
        var faces = new List<int>();
        var rubber = new Color32(22, 32, 36, 3);
        var steel = new Color32(118, 145, 144, 2);
        var graphite = new Color32(49, 69, 74, 0);
        var ink = new Color32(192, 206, 201, 6);
        var lamp = new Color32(75, 234, 232, 5);

        void Strip(Vector3 a, Vector3 b, float width, Color32 color)
        {
            int i = points.Count;
            Vector3 d = Vector3.Cross(Vector3.up, b-a).normalized * (width *.5f);
            points.Add(a-d); points.Add(b-d); points.Add(b+d); points.Add(a+d);
            for (int n = 0; n < 4; n++) tint.Add(color);
            faces.Add(i); faces.Add(i+1); faces.Add(i+2);
            faces.Add(i); faces.Add(i+2); faces.Add(i+3);
        }

        void Bar(float x, float z, float h, float w, float depth, Color32 c) =>
            Strip(new Vector3(x - w*.5f, h, z), new Vector3(x + w*.5f, h, z), depth, c);

        // 切角双框、沉头铆钉和防滑踏面。没有新增碰撞体，也不与原有灯组争用开关。
        Bar(0, 0, .004f, 1.23f, 1.03f, rubber);
        Bar(0, 0, .005f, 1.03f, 1.23f, rubber);
        Bar(0, 0, .008f, 1.01f, 1.01f, graphite);
        for (int i = 0; i < 4; i++)
        {
            Quaternion q = Quaternion.Euler(0, 90*i, 0);
            Vector3 a = q * new Vector3(-.50f, .012f, .58f);
            Vector3 b = q * new Vector3(.50f, .012f, .58f);
            Vector3 c = q * new Vector3(.58f, .012f, .50f);
            Strip(a, b, .07f, steel);
            Strip(b, c, .07f, steel);
            Strip(q * new Vector3(-.42f, .014f, .58f), q * new Vector3(.42f, .014f, .58f), .035f, lamp);
            Vector3 rivet = q * new Vector3(.476f, 0, .476f);
            Bar(rivet.x, rivet.z, .014f, .055f, .055f, rubber);
            Bar(rivet.x, rivet.z, .016f, .025f, .025f, steel);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            for (int k = 0; k < 12; k++)
            {
                float z = -.411f + k * .075f;
                Bar(side*.38f, z, .013f, .17f, .037f, rubber);
                Bar(side*.38f, z+.018f, .015f, .17f, .008f, steel);
            }
            Bar(0, side*.405f, .012f, .41f, .026f, ink);
            if (second)
                for (int k = 0; k < 9; k++)
                    Bar(side*.17f, .81f + k*.278f, .009f, .036f, .157f, lamp);
        }
        for (int i = 0; i <= (second ? 1 : 0); i++)
        {
            float x = second ? -.112f + i*.224f : 0;
            Bar(x, 0, .014f, .16f, .65f, rubber);
            Bar(x, 0, .016f, .094f, .594f, lamp);
        }
        var mesh = new Mesh { name = second ? "签退 II" : "签退 I" };
        mesh.SetVertices(points);
        mesh.SetColors(tint);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateNormals();
        var plate = Node(mesh.name, boards);
        plate.position = new Vector3(center.x, 99.03f, center.z);
        plate.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var render = plate.gameObject.AddComponent<MeshRenderer>();
        render.sharedMaterial = station.metal;
        render.shadowCastingMode = ShadowCastingMode.Off;
        return render;
    }
}
