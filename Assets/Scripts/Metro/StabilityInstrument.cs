using UnityEngine;

/// <summary>SG-05 的 Blender 网格和已导入的录音。仅在玩家首次持有受监测物品时加载。</summary>
public sealed class StabilityInstrument : ScriptableObject
{
    public Mesh[] meshes;
    public Vector3[] pivots;
    public Material finish;
    public AudioClip ring,voice,echo,steps,rain,click,snap,alarm,surge,stamp;
}
