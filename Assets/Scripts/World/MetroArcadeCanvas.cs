using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Metro 街机共享的 96×64 终端风点阵画布与 8-bit 音效缓存（World）。
/// 供 <see cref="MetroArcadeSnake"/>（选单 / 轨道贪吃蛇）与 <see cref="MetroArcadeSokoban"/>（轨箱调度推箱子）共用：
///   · 96×64 Point 采样画布，通过 MaterialPropertyBlock 喂给屏幕的 _MainTex 与 _EmissionMap；
///   · 完整 3×5 点阵终端字体 + 终端双线边框 + CRT 隔行扫描线；
///   · 预缓存方波 8-bit 音效，彻底消除游玩期间每次吃食物 / 移动重复 AudioClip.Create + float[] 的 GC 分配。
/// </summary>
public sealed class MetroArcadeCanvas
{
    public const int Width = 96;
    public const int Height = 64;

    // 终端风调色板（冷青磷光 + 烧橙警示 + 冷白高光，呼应 CrtTheme 工业终端视觉）
    public static readonly Color32 Bg = new Color32(4, 10, 13, 255);
    public static readonly Color32 PanelBg = new Color32(8, 20, 24, 255);
    public static readonly Color32 Teal = new Color32(57, 242, 200, 255);
    public static readonly Color32 TealMid = new Color32(30, 152, 126, 255);
    public static readonly Color32 TealDim = new Color32(18, 86, 72, 255);
    public static readonly Color32 TealFaint = new Color32(11, 44, 38, 255);
    public static readonly Color32 Amber = new Color32(255, 179, 71, 255);
    public static readonly Color32 AmberDim = new Color32(142, 92, 30, 255);
    public static readonly Color32 Danger = new Color32(255, 88, 76, 255);
    public static readonly Color32 GreenDone = new Color32(132, 255, 190, 255);
    public static readonly Color32 White = new Color32(239, 255, 250, 255);

    public Texture2D Texture { get; private set; }
    public readonly Color32[] Pixels = new Color32[Width * Height];

    private static Dictionary<char, string> font35;

    public MetroArcadeCanvas(string texName)
    {
        Texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
        {
            name = texName,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
    }

    public void Clear()
    {
        for (int i = 0; i < Pixels.Length; i++) Pixels[i] = Bg;
    }

    public void Set(int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return;
        Pixels[y * Width + x] = c;
    }

    public void FillRect(int x, int y, int w, int h, Color32 c)
    {
        int x0 = Mathf.Max(0, x), y0 = Mathf.Max(0, y);
        int x1 = Mathf.Min(Width, x + w), y1 = Mathf.Min(Height, y + h);
        for (int yy = y0; yy < y1; yy++)
        {
            int row = yy * Width;
            for (int xx = x0; xx < x1; xx++) Pixels[row + xx] = c;
        }
    }

    public void DrawRect(int x, int y, int w, int h, Color32 c)
    {
        int x1 = x + w - 1, y1 = y + h - 1;
        for (int xx = x; xx <= x1; xx++) { Set(xx, y, c); Set(xx, y1, c); }
        for (int yy = y; yy <= y1; yy++) { Set(x, yy, c); Set(x1, yy, c); }
    }

    /// <summary>双线工业终端边框（四角像素切口 + 内细框）。</summary>
    public void DrawTerminalBox(int x, int y, int w, int h, Color32 border, Color32 fill)
    {
        FillRect(x, y, w, h, fill);
        int x1 = x + w - 1, y1 = y + h - 1;
        for (int xx = x + 1; xx <= x1 - 1; xx++)
        {
            Set(xx, y, border); Set(xx, y1, border);
            Set(xx, y + 1, TealFaint); Set(xx, y1 - 1, TealFaint);
        }
        for (int yy = y + 1; yy <= y1 - 1; yy++)
        {
            Set(x, yy, border); Set(x1, yy, border);
            Set(x + 1, yy, TealFaint); Set(x1 - 1, yy, TealFaint);
        }
    }

    public void DrawText(string text, int x0, int y0, Color32 col, int scale = 1)
    {
        EnsureFont();
        int x = x0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = char.ToUpperInvariant(text[i]);
            string g;
            if (!font35.TryGetValue(ch, out g)) { x += 4 * scale; continue; }
            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    if (g[r * 3 + c] != '1') continue;
                    for (int sy = 0; sy < scale; sy++)
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int xx = x + c * scale + sx;
                            int yy = y0 + (4 - r) * scale + sy;
                            if (xx >= 0 && xx < Width && yy >= 0 && yy < Height)
                                Pixels[yy * Width + xx] = col;
                        }
                }
            }
            x += 4 * scale;
        }
    }

    public void DrawTextCentered(string text, int y0, Color32 col, int scale = 1)
    {
        int x = (Width - TextWidth(text, scale)) / 2;
        DrawText(text, x, y0, col, scale);
    }

    public static int TextWidth(string text, int scale = 1)
    {
        return text.Length <= 0 ? 0 : text.Length * 4 * scale - scale;
    }

    /// <summary>隔行扫描线：奇数行适度压暗，呈现老式绿青显像管终端质感。</summary>
    public void DrawScanlines(int fromY, int toY, float dimFactor = 0.68f)
    {
        int y0 = Mathf.Max(0, fromY), y1 = Mathf.Min(Height - 1, toY);
        for (int y = y0; y <= y1; y++)
        {
            if ((y & 1) == 0) continue;
            int row = y * Width;
            for (int x = 0; x < Width; x++)
            {
                var c = Pixels[row + x];
                Pixels[row + x] = new Color32(
                    (byte)(c.r * dimFactor),
                    (byte)(c.g * dimFactor),
                    (byte)(c.b * dimFactor),
                    255);
            }
        }
    }

    public void ApplyTo(Renderer screenRenderer, MaterialPropertyBlock block, float emission)
    {
        Texture.SetPixels32(Pixels);
        Texture.Apply(false, false);
        if (screenRenderer == null) return;
        block.SetTexture("_MainTex", Texture);
        block.SetTexture("_EmissionMap", Texture);
        // 压低漫反射反照率：避免车站粉红/红光把 CRT 屏幕洗白或染粉，画面纯由自发光磷光呈现
        block.SetColor("_Color", new Color(0.05f, 0.05f, 0.05f, 1f));
        block.SetColor("_EmissionColor", Color.white * emission);
        screenRenderer.SetPropertyBlock(block);
    }

    private static void EnsureFont()
    {
        if (font35 != null) return;
        font35 = new Dictionary<char, string>();
        string table =
            "A=111101111101101|B=110101110101110|C=111100100100111|D=110101101101110|E=111100110100111|F=111100110100100|" +
            "G=111100101101111|H=101101111101101|I=111010010010111|J=001001001101111|K=101101110101101|L=100100100100111|" +
            "M=101111111101101|N=101111111101101|O=111101101101111|P=111101111100100|Q=111101101111001|R=111101110101101|" +
            "S=111100111001111|T=111010010010010|U=101101101101111|V=101101101101010|W=101101111111101|X=101101010101101|" +
            "Y=101101010010010|Z=111001010100111|0=111101101101111|1=010110010010111|2=111001111100111|3=111001111001111|" +
            "4=101101111001001|5=111100111001111|6=111100111101111|7=111001001010010|8=111101111101111|9=111101111001111|" +
            "-=000000111000000|.=000000000000010|:=000010000010000|!=010010010000010|/=100100010001001|>=100010001010100|" +
            "<=001010100010001|[=110100100100110|]=011001001001011|+=000010111010000|=000010111010000|#=101111101111101|" +
            "_=000000000000111|*=000101010101000|%=101001010100101|,=000000000000010|?=111001010000010";
        foreach (var entry in table.Split('|'))
        {
            int eq = entry.IndexOf('=');
            if (eq == 1) font35[entry[0]] = entry.Substring(2);
        }
    }
}

/// <summary>
/// 街机 8-bit 终端方波音效池：按 (频率, 时长) 缓存 AudioClip，游玩期间零堆分配、零实时波形合成尖峰。
/// </summary>
public static class MetroArcadeSfxCache
{
    private struct Key : IEquatable<Key>
    {
        public int freq;
        public int ms;
        public Key(float f, float sec) { freq = Mathf.RoundToInt(f); ms = Mathf.RoundToInt(sec * 1000f); }
        public bool Equals(Key other) { return freq == other.freq && ms == other.ms; }
        public override bool Equals(object obj) { return obj is Key && Equals((Key)obj); }
        public override int GetHashCode() { return freq * 397 ^ ms; }
    }

    private static readonly Dictionary<Key, AudioClip> Cache = new Dictionary<Key, AudioClip>();

    public static void Play(AudioSource sfx, float freq, float seconds, float volume)
    {
        if (sfx == null) return;
        var key = new Key(freq, seconds);
        AudioClip clip;
        if (!Cache.TryGetValue(key, out clip) || clip == null)
        {
            clip = BuildClip(freq, seconds);
            Cache[key] = clip;
        }
        sfx.PlayOneShot(clip, 1f);
    }

    private static AudioClip BuildClip(float freq, float seconds)
    {
        int sr = AudioSettings.outputSampleRate;
        int n = Mathf.Max(1, (int)(sr * seconds));
        var clip = AudioClip.Create("arcade_tone_" + Mathf.RoundToInt(freq), n, 1, sr, false);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((seconds - t) / (seconds * 0.6f));
            float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t)) * 0.6f
                         + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.2f;
            data[i] = square * env * 0.35f;
        }
        clip.SetData(data, 0);
        return clip;
    }
}
