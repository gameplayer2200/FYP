using UnityEngine;
using UnityEngine.Rendering;

/// <summary>00 号柜的可见部件。交互、背包与进度由失物登记逻辑持有。</summary>
[DisallowMultipleComponent]
public sealed class ClaimCabinet : MonoBehaviour
{
    const string Folder = "ClaimCabinet/";
    static readonly int Restored = Shader.PropertyToID("_Restored");
    // BlenderSource/MetroReverse/ClaimCabinet.py 导出的局部轴心，单位米。
    static readonly Vector3 Hinge = new Vector3(-.539f, 1.2f, -.376f);
    static readonly Vector3 Socket = new Vector3(-.263f, 1.107f, .006f);
    static readonly Vector3 Cradle = new Vector3(-.370f, 1.158f, -.241f);

    Transform door, hand, badge;
    MeshRenderer shell, palm;
    MaterialPropertyBlock state;
    bool repaired;

    public static Transform Build(Transform anchor)
    {
        if (!anchor) return null;
        if (anchor.TryGetComponent(out ClaimCabinet existing)) return existing.door;
        var station = anchor.GetComponentInParent<MetroReverse>();
        if (!station || !station.latch) return null;
        var enamel = station.latch.GetComponent<MeshRenderer>().sharedMaterial;
        var skin = Resources.Load<Material>(Folder + "Chassis");
        var unit = anchor.gameObject.AddComponent<ClaimCabinet>();
        unit.Part("Housing", enamel);
        unit.door = unit.Part("Leaf", enamel).transform;
        unit.door.localPosition = Hinge;
        MetroLockerDoors.FitLeaf(unit.door);
        unit.badge = unit.Part("Badge", enamel).transform;
        unit.shell = unit.Part("Noname", skin);
        unit.palm = unit.Part("Hand", skin);
        unit.hand = unit.palm.transform;
        unit.state = new MaterialPropertyBlock();
        unit.ApplyRepair(false);
        return unit.door;
    }

    MeshRenderer Part(string key, Material finish)
    {
        var part = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
        part.layer = gameObject.layer;
        part.transform.SetParent(transform, false);
        part.GetComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>(Folder + key);
        var renderer = part.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = finish;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    public static void SetTagVisible(Transform anchor, bool visible)
    {
        if (anchor && anchor.TryGetComponent(out ClaimCabinet unit) && unit.badge)
            unit.badge.gameObject.SetActive(visible);
    }

    public static void SetRestored(Transform anchor, bool restored)
    {
        if (anchor && anchor.TryGetComponent(out ClaimCabinet unit) && unit.repaired != restored)
            unit.ApplyRepair(restored);
    }

    void ApplyRepair(bool restored)
    {
        repaired = restored;
        // 托架中陈列的就是断腕上的同一只手。装回后留空，不再创建副本。
        hand.localPosition = restored ? Socket : Cradle;
        hand.localRotation = restored ? Quaternion.identity : Quaternion.Euler(0, -68, 176);
        state.SetFloat(Restored, restored ? 1 : 0);
        state.SetFloat("_RepairedAt", Time.timeSinceLevelLoad);
        shell.SetPropertyBlock(state);
        palm.SetPropertyBlock(state);
    }
}
