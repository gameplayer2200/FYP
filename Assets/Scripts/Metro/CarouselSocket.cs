using System.Collections.Generic;
using UnityEngine;

/// <summary>Front suitcase insert. The station shader reads the material tag from vertex alpha.</summary>
public sealed class CarouselSocket : MonoBehaviour
{
    static CarouselSocket current;
    Mesh mesh;
    Color32[] colors;
    int lamps;

    public static void Install(Transform anchor)
    {
        if (!anchor || anchor.GetComponent<CarouselSocket>()) return;
        var station = anchor.GetComponentInParent<MetroReverse>();
        if (!station || !station.trolley) return;
        var paint = station.trolley.GetComponent<MeshRenderer>();
        if (!paint || !paint.sharedMaterial) return;
        current = anchor.gameObject.AddComponent<CarouselSocket>();
        current.Build(paint);
        Signal(false, false);
    }

    void Build(MeshRenderer paint)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        var tags = new List<Color32>();
        var steel = new Color32(154, 177, 176, 0);
        var graphite = new Color32(43, 58, 63, 0);
        var black = new Color32(10, 17, 19, 0);
        // Millimetres from the interaction anchor. The front faces local -Z.
        void Panel(float x, float y, float depth, float w, float h, float thick, Color32 tint)
        {
            var centre = new Vector3(x, y, -depth);
            var size = new Vector3(w, h, thick) * .5f;
            for (int axis=0; axis<3; ++axis)
            for (int sign=-1; sign<=1; sign+=2)
            {
                int start = vertices.Count;
                for (int i=0; i<4; ++i)
                {
                    var corner = Vector3.zero;
                    corner[axis] = sign;
                    corner[(axis+1)%3] = i==1 || i==2 ? 1 : -1;
                    corner[(axis+2)%3] = i<2 ? -sign : sign;
                    vertices.Add((centre + Vector3.Scale(size,corner)) * .001f);
                    tags.Add(tint);
                }
                indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
        }
        Panel(0,0,11,466,218,38,graphite);
        Panel(0,0,32,448,200,10,steel);
        Panel(0,0,39,390,167,9,graphite);
        foreach (int x in new[]{-208,208})
        foreach (int y in new[]{-84,84}) Panel(x,y,40,14,14,8,black);
        Panel(-35,-18,48,264,76,17,steel);
        Panel(-35,-18,58,242,53,6,black);
        for (int i=0;i<9;i++) Panel(-115+i*20,-36,62,9,11,3,new Color32(182,139,92,0));
        for (int i=0;i<6;i++) Panel(146,-54+i*20,45,55,10,5,black);
        lamps=tags.Count;
        for (int i=0;i<3;i++) Panel(-122+i*87,52,46,75,21,8,black);
        colors=tags.ToArray();
        mesh=new Mesh { name="03 Carousel / REC" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=paint.sharedMaterial;
    }

    public static void Signal(bool armed,bool playing)
    {
        if (!current || !current.mesh) return;
        current.GetComponent<InteractionLabel>().Text=armed ? "行李转盘 · 取消预录" :
            playing ? "行李转盘 · 正在外放" : "行李转盘 · 预录脚步 +20%";
        int active=playing ? 3 : armed ? 2 : 1;
        var tint=armed ? new Color32(255,112,55,1) : new Color32(96,235,226,1);
        for (int i=current.lamps;i<current.colors.Length;i++)
            current.colors[i]=i-current.lamps<24*active ? tint : new Color32(39,68,75,0);
        current.mesh.colors32=current.colors;
    }

    void OnDestroy()
    {
        if (current==this) current=null;
        if (mesh) Destroy(mesh);
    }
}
