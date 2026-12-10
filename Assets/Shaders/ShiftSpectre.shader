// 换班演出：把"刚离开的那一层"叠加回去。
//
// 用途：FactoryTimeSwap 换班后，ShiftGhostLayer 用副相机把玩家离开的那一层渲进一张 RT，
// 本着色器把它加叠到主画面上，0.8 秒内淡出——读作"两个时间层短暂地同时可见"
// （参照泰坦陨落2《因果》）。
//
// 为什么用「加叠」而不是「交叉溶解」：
//   幽灵 RT 的 alpha 通道不可靠（不透明材质写出的 alpha 取决于各 shader，不能当覆盖掩码）。
//   取亮度过零、暗部归零的加叠，既不需要任何 alpha 约定，又天然是
//   "另一条时间线在发光渗过来"的观感——对心理恐怖题材是加分项。
//   副相机以纯黑 SolidColor 清屏，未覆盖的像素加 0，背景自然消失。
//
// 写法与 ScanWaveOverlay.shader 保持一致（同一条管线：OnRenderImage + Graphics.Blit）。

Shader "FYP/ShiftSpectre"
{
    Properties
    {
        // Blit 会把源画面塞进 _MainTex，所以幽灵层必须用另一个名字，
        // 由 ShiftGhostLayer 手动 SetTexture("_GhostTex", rt)。
        _MainTex ("Scene", 2D) = "white" {}
        _GhostTex ("Ghost Layer", 2D) = "black" {}

        // 以下均由脚本在运行时喂值。写在 Properties 里是为了 Inspector 能看到、Material.GetFloat 能读。
        _Weight ("Weight", Range(0, 1)) = 0
        _Peak ("Peak", Range(0, 2)) = 0.75
        _Tint ("Tint", Color) = (1, 0.86, 0.62, 1)
        _Veil ("Veil", Range(0, 1)) = 0.92
        _EdgeRift ("Edge Rift", Range(0, 0.02)) = 0.0016
        _Flip ("Flip Y", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Overlay"
            "RenderType" = "Overlay"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _GhostTex;
            float _Weight;
            float _Peak;
            float4 _Tint;
            float _Veil;
            float _EdgeRift;
            float _Flip;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float w = saturate(_Weight);

                // 幽灵层采样坐标：副相机渲出的 RT 在部分图形 API 上相对 _MainTex 是上下颠倒的，
                // 由脚本的 flipGhostY 开关决定是否翻回来（默认翻，若叠加后上下镜像就关掉它）。
                float2 guv = i.uv;
                guv.y = lerp(guv.y, 1.0 - guv.y, step(0.5, _Flip));

                // 红蓝微分离：只裂幽灵层，不动主画面。读作"现实的边缘在撕"，
                // 也顺便盖掉两层因层根错位产生的轻微重影。
                float2 d = float2(_EdgeRift, 0.0) * w;
                float3 ghost;
                ghost.r = tex2D(_GhostTex, guv - d).r;
                ghost.g = tex2D(_GhostTex, guv).g;
                ghost.b = tex2D(_GhostTex, guv + d).b;

                fixed4 scene = tex2D(_MainTex, i.uv);

                // 主画面压暗一档，让幽灵浮起来；压暗量跟着包络走，起止两端回到原样。
                float veil = lerp(1.0, _Veil, w);

                float3 outc = saturate(scene.rgb * veil + ghost * _Tint.rgb * (_Peak * w));

                return fixed4(outc, scene.a);
            }
            ENDCG
        }
    }

    Fallback Off
}
