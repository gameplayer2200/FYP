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

    /// <summary>axis: 0=X, 1=Y, 2=Z（Blender 索引）；layer: -1/0/1；sign: ±1（90°）</summary>
    public void Twist(int axis, int layer, int sign)
    {
        if (sign == 0) return;
        sign = sign > 0 ? 1 : -1;
        for (int i = 0; i < stickers.Length; i++)
        {
            var s = stickers[i];
            if (s.cell[axis] != layer) continue;
            s.cell = Rotate90(s.cell, axis, sign);
            s.normal = Rotate90(s.normal, axis, sign);
            stickers[i] = s;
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

    /// <summary>轻度打乱：默认只打乱少数几步，玩家能在二维展开图上逆向还原，不劝退</summary>
    public void Scramble(int steps, System.Random rng)
    {
        int lastAxis = -1, lastLayer = 0;
        for (int s = 0; s < steps; s++)
        {
            int axis, layer;
            do
            {
                axis = rng.Next(0, 3);
                layer = rng.Next(-1, 2);
            } while (axis == lastAxis && layer == lastLayer);
            Twist(axis, layer, rng.Next(0, 2) == 0 ? 1 : -1);
            lastAxis = axis; lastLayer = layer;
        }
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

    private static Vector3Int Rotate90(Vector3Int p, int axis, int sign)
    {
        int x = p.x, y = p.y, z = p.z;
        if (axis == 0) return sign > 0 ? new Vector3Int(x, -z, y) : new Vector3Int(x, z, -y);
        if (axis == 1) return sign > 0 ? new Vector3Int(z, y, -x) : new Vector3Int(-z, y, x);
        return sign > 0 ? new Vector3Int(-y, x, z) : new Vector3Int(y, -x, z);
    }
}
