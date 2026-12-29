using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 失物厅三扇可动柜门。Blender 源模型只把 17 号门做成了独立件，
/// 09、20 从同一排静态柜体中拆出，复用 17 号五金与原来的搪瓷号码牌。
/// </summary>
internal sealed class MetroLockerDoors
{
    readonly Transform front, left, right;
    Mesh cabinet, door09, door20;
    Mesh echo;
    Material finish;
    float echoUntil;

    public MetroLockerDoors(Transform root, Transform latch)
    {
        front = latch;
        var body = root.Find("Lockers").GetComponent<MeshFilter>();
        // Only this resident scene owns the copies. Never edit an imported shared asset.
        cabinet = body.mesh;
        var vertices = cabinet.vertices;
        var triangles = cabinet.triangles;
        int count = 0;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 p = (vertices[triangles[i]] + vertices[triangles[i+1]] + vertices[triangles[i+2]]) / 3f;
            if (p.z > 9.47f && p.z < 9.595f && (OnPanel(p, 2.52f, .609f) || OnPanel(p, 5.32f, 1.735f)))
                continue;
            for (int j = 0; j < 3; j++) triangles[count++] = triangles[i+j];
        }
        cabinet.SetTriangles(triangles, 0, count, 0);
        left = ReuseFront(9, new Vector3(2.257f, .609f, 9.55f), out door09);
        right = ReuseFront(20, new Vector3(5.057f, 1.735f, 9.55f), out door20);
    }

    static bool OnPanel(Vector3 p, float x, float y) =>
        Mathf.Abs(p.x-x) < .27f && Mathf.Abs(p.y-y) < .55f;

    Transform ReuseFront(int number, Vector3 origin, out Mesh mesh)
    {
        var door = Object.Instantiate(front, front.parent, false);
        door.name = "Latch" + number.ToString("00");
        door.localPosition = origin;
        mesh = door.GetComponent<MeshFilter>().mesh;
        // hardparts.stamp packs the tile index + 10 in COLOR.a; tiles 08–39 are 01–32.
        const int plateOffset = 17;
        var colors = mesh.colors32;
        for (int i = 0; i < colors.Length; i++)
            if (colors[i].a == 17 + plateOffset) colors[i].a = (byte)(number + plateOffset);
        mesh.colors32 = colors;
        return door;
    }

    public Transform Door(int number) => number == 9 ? left : number == 20 ? right : front;

    public void Dispose()
    {
        Object.Destroy(cabinet);
        Object.Destroy(door09);
        Object.Destroy(door20);
    }

    // ScrapPickup emits on impact, after the dropped item has rejoined the interaction registry.
    public bool RememberImpact(Vector3 point)
    {
        var items = InteractionRegistry.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (!(items[i] is ScrapPickup piece) || !piece || (piece.transform.position-point).sqrMagnitude > 1f)
                continue;
            if (!piece.TryGetComponent(out Rigidbody body) || body.isKinematic || body.IsSleeping()) continue;
            var shape = piece.GetComponentInChildren<MeshFilter>();
            if (!shape || !shape.sharedMesh || !shape.TryGetComponent(out MeshRenderer renderer)) continue;
            echo = shape.sharedMesh;
            finish = renderer.sharedMaterial;
            echoUntil = Time.time + 45;
            return true;
        }
        return false;
    }

    public bool HasEcho => echo && finish && Time.time < echoUntil;

    // Only draw a reflection. No duplicate pickup, registry entry, rigidbody or inventory source.
    public void DrawEcho(Transform door, GameObject umbrella, bool dropped, float phase)
    {
        var model = dropped && echo ? echo : umbrella.GetComponent<MeshFilter>().sharedMesh;
        var material = dropped && finish ? finish : umbrella.GetComponent<MeshRenderer>().sharedMaterial;
        if (!model || !material) return;
        var bounds = model.bounds;
        float size = Mathf.Min(.31f / Mathf.Max(.001f, Mathf.Max(bounds.size.x, bounds.size.z)),
                               .73f / Mathf.Max(.001f, bounds.size.y));
        var p = door.position + new Vector3(.32f, .036f * Mathf.Sin(phase * 4f), -.16f);
        var rotation = Quaternion.Euler(0, phase * 105f, 180);
        var matrix = Matrix4x4.TRS(p, rotation, Vector3.one * size) * Matrix4x4.Translate(-bounds.center);
        Graphics.DrawMesh(model, matrix, material, door.gameObject.layer, null, 0, null,
            ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
    }
}
