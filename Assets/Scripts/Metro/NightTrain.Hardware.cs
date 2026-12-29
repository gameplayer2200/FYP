using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using K = NightTrainControl.Kind;

public sealed partial class NightTrain
{
    // 每个能单独活动的部件合并成一个网格。使用站内验票器的顶点颜色，末字节是表面工艺。
    readonly List<Mesh> hardware = new List<Mesh>();
    static readonly Color32 Coal = new Color32(12, 20, 25, 3), Steel = new Color32(51, 72, 80, 2),
        Paint = new Color32(40, 97, 94, 0), Aluminium = new Color32(154, 178, 175, 2),
        Brass = new Color32(178, 139, 90, 2), Orange = new Color32(202, 83, 49, 0),
        Paper = new Color32(221, 219, 190, 6), Ice = new Color32(125, 239, 225, 1),
        Amber = new Color32(245, 94, 46, 1), Glass = new Color32(25, 41, 55, 4);

    Transform Node(Transform parent, string title, float x, float y, float z, float yaw = 0)
    {
        var t = new GameObject(title).transform;
        t.SetParent(parent, false);
        t.localPosition = new Vector3(x, y, z);
        t.localRotation = Quaternion.Euler(0, yaw, 0);
        t.gameObject.layer = station.trolley.gameObject.layer;
        return t;
    }

    void Bind(Transform t, string id, string title, K kind, int index = 0)
    {
        var key = t.gameObject.AddComponent<NightTrainControl>();
        key.owner = this;
        key.label = t.GetComponent<InteractionLabel>();
        key.label.Text = title;
        key.action = kind;
        key.index = index;
        controls.Add(id, key);
    }

    sealed class Parts
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<int> faces = new List<int>();
        readonly List<Color32> colors = new List<Color32>();

        // 毫米，正对 -Z。以部件中心为原点，避免站内世界坐标的精度损失。
        public void Box(float x, float y, float z, float w, float h, float d, Color32 color)
        {
            var centre = new Vector3(x, y, z);
            var half = new Vector3(w, h, d) * .5f;
            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int k = points.Count;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = Vector3.zero;
                    p[axis] = sign;
                    p[(axis + 1) % 3] = i == 1 || i == 2 ? 1 : -1;
                    p[(axis + 2) % 3] = i < 2 ? -sign : sign;
                    points.Add((centre + Vector3.Scale(p, half)) * .001f);
                    colors.Add(color);
                }
                faces.Add(k); faces.Add(k + 1); faces.Add(k + 2);
                faces.Add(k); faces.Add(k + 2); faces.Add(k + 3);
            }
        }

        // 段码和纸条印刷均由薄片组成，能被车门和乘客正常遮挡。
        public void Ink(float x, float y, float z, float w, float h, Color32 color)
        {
            int k = points.Count;
            points.Add(new Vector3(x - w / 2, y - h / 2, z) * .001f);
            points.Add(new Vector3(x - w / 2, y + h / 2, z) * .001f);
            points.Add(new Vector3(x + w / 2, y + h / 2, z) * .001f);
            points.Add(new Vector3(x + w / 2, y - h / 2, z) * .001f);
            for (int i = 0; i < 4; i++) colors.Add(color);
            faces.Add(k); faces.Add(k + 1); faces.Add(k + 2);
            faces.Add(k); faces.Add(k + 2); faces.Add(k + 3);
        }

        static readonly int[] Segments = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
        public void Number(int number, float x, float y, float z, float unit, Color32 color)
        {
            for (int j = 0; j < 2; j++)
            {
                int mask = Segments[j == 0 ? number / 10 : number % 10];
                float a = x + (j == 0 ? -3.7f : 3.7f) * unit;
                void Segment(int flag, int u, float v, bool vertical)
                {
                    if ((mask & flag) == 0) return;
                    Ink(a + u * unit, y + v * unit, z,
                        (vertical ? 1 : 3.9f) * unit, (vertical ? 3.7f : 1) * unit, color);
                }
                Segment(1, 0, 4.6f, false);
                Segment(2, 2, 2.3f, true);
                Segment(4, 2, -2.3f, true);
                Segment(8, 0, -4.6f, false);
                Segment(16, -2, -2.3f, true);
                Segment(32, -2, 2.3f, true);
                Segment(64, 0, 0, false);
            }
        }

        public void Timetable(float x, float y, float z, float u, Color32 color)
        {
            Number(2, x - 17 * u, y, z, u, color);
            Number(17, x - 1 * u, y, z, u, color);
            Number(3, x + 17 * u, y, z, u, color);
            for (int i = -1; i <= 1; i += 2)
                Ink(x - 9 * u, y + 2 * i * u, z, u, u, color);
            Ink(x + 8 * u, y, z, .45f * u, 10 * u, color);
        }

        public void Fit(NightTrain train, Transform target)
        {
            var mesh = new Mesh { name = "03 · " + target.name };
            train.hardware.Add(mesh);
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = target.gameObject.AddComponent<MeshRenderer>();
            draw.sharedMaterial = train.station.trolley.GetComponent<MeshRenderer>().sharedMaterial;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            draw.receiveShadows = false;
            points.Clear();
            colors.Clear();
            faces.Clear();
        }
    }
}
