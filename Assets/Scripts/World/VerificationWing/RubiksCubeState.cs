using System;
using UnityEngine;

/// <summary>
/// 标准三阶魔方的纯逻辑状态（54 枚贴纸）。
///
/// 拓扑降维的核心表示：每枚贴纸只用 (格点 cell, 法线 normal) 标记。
/// 一次 90° 拧动 = 把该层 12 枚贴纸的 cell 与 normal 一起绕轴旋转，
/// 在二维展开图上就等价于「一条 12 格环带循环移位」，无需在三维里追踪复杂公式。
/// 六个面的 3×3 展开图与库状态始终一一对应，可直接驱动内墙与 HUD。
/// </summary>
public class RubiksCubeState
{
    public struct Sticker
    {
        public Vector3Int cell;    // (-1,0,1)^3 的外表面格点
        public Vector3Int normal;  // 面法线
        public int color;          // 0白 1黄 2红 3橙 4绿 5蓝
    }

    // 与 Blender STICKER_COLORS / Inner_* 材质顺序一致
    public static readonly string[] FaceNames = { "Top", "Bottom", "Right", "Left", "Front", "Back" };
    public static readonly Vector3Int[] FaceNormals =
    {
        new Vector3Int( 0, 0, 1), // Top    白
        new Vector3Int( 0, 0,-1), // Bottom 黄
        new Vector3Int( 1, 0, 0), // Right  红
        new Vector3Int(-1, 0, 0), // Left   橙
        new Vector3Int( 0, 1, 0), // Front  绿
        new Vector3Int( 0,-1, 0)  // Back   蓝
    };

    public readonly Sticker[] stickers = new Sticker[54];

    public RubiksCubeState() { Reset(); }

    public void Reset()
    {
        int k = 0;
        for (int f = 0; f < 6; f++)
        {
            Vector3Int n = FaceNormals[f];
            Vector3Int u = TangentU(n), v = Cross(n, u);
            for (int r = -1; r <= 1; r++)
                for (int c = -1; c <= 1; c++)
                    stickers[k++] = new Sticker { cell = n + u * r + v * c, normal = n, color = f };
        }
    }

    /// <summary>指定面的二维展开图第 (r,c) 格（r,c ∈ 0..2）的当前颜色</summary>
    public int ColorOnFace(Vector3Int normal, int r, int c)
    {
        Vector3Int u = TangentU(normal), v = Cross(normal, u);
        Vector3Int cell = normal + u * (r - 1) + v * (c - 1);
        return ColorAt(cell, normal);
    }

    public int ColorAt(Vector3Int cell, Vector3Int normal)
    {
        for (int i = 0; i < stickers.Length; i++)
            if (stickers[i].cell == cell && stickers[i].normal == normal)
                return stickers[i].color;
        return -1;
    }

    public int[] FaceGrid(int faceIndex)
    {
        var g = new int[9];
        Vector3Int n = FaceNormals[faceIndex];
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
                g[r * 3 + c] = ColorOnFace(n, r, c);
        return g;
    }

    /// <summary>六面各自九格同色即为还原（中心块固定，等价于标准魔方复原）</summary>
    public bool IsSolved()
    {
        for (int f = 0; f < 6; f++)
        {
            var g = FaceGrid(f);
            int first = g[0];
            for (int i = 1; i < 9; i++)
                if (g[i] != first) return false;
        }
        return true;
    }

    /// <summary>逻辑面内 r 向的基向量（同时供控制器把几何位置映射回本状态机）。</summary>
    public static Vector3Int TangentU(Vector3Int n)
    {
        return Mathf.Abs(n.z) < 1 ? new Vector3Int(0, 0, 1) : new Vector3Int(1, 0, 0);
    }

    public static Vector3Int Cross(Vector3Int a, Vector3Int b)
    {
        return new Vector3Int(a.y * b.z - a.z * b.y,
                              a.z * b.x - a.x * b.z,
                              a.x * b.y - a.y * b.x);
    }
}
