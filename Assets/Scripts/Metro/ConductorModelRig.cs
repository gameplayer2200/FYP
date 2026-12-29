using UnityEngine;

/// <summary>查票员的刚性关节。BlenderSource/MetroReverse/conductor.py 写入米制局部轴心和网格。</summary>
public sealed class ConductorModelRig : ScriptableObject
{
    [System.Serializable]
    public struct Part
    {
        public Mesh mesh;
        public int parent;
        public Vector3 pivot;
    }

    public Material finish;
    public Part[] parts;
}
