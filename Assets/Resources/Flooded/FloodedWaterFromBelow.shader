// 水淹区·从水下往上看的水面（给「WaterPlane 2」在运行时挂的一块翻转半透明片）。
// 原水面材质 Flooded_Grounds/PBR_Water 是单面不透明，从水下完全看不见 —— 这块片子补上「水下的水面」：
// 青白透光 + 流动涟漪 + 正向上看更亮（类斯涅尔窗）。挂在水面 Transform 下、绕 X 轴转 180°。
Shader "FYP/FloodedWaterFromBelow"
{
    Properties
    {
        _Color ("水面颜色(水下看)", Color) = (0.62, 0.86, 0.80, 1)
        _Alpha ("不透明度", Range(0,1)) = 0.55
        _WaveFreq ("波浪频率", Float) = 20
        _WaveHeight ("波浪高度", Float) = 0.25
        _RippleScale ("涟漪密度", Float) = 2.2
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Alpha;
            float _WaveFreq;
            float _WaveHeight;
            float _RippleScale;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                float phase = _Time * _WaveFreq;
                float offset = (v.vertex.x + (v.vertex.z * 2.0)) * 8.0;
                v.vertex.y = sin(phase + offset) * _WaveHeight;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = normalize(_WorldSpaceCameraPos - o.wpos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.wpos.xz * _RippleScale;
                float n = sin(p.x * 1.7 + _Time.y * 1.3) * sin(p.y * 1.9 - _Time.y * 1.1);
                float n2 = sin(p.x * 0.6 - _Time.y * 0.7 + p.y * 0.4) * 0.5 + 0.5;
                n = n * 0.5 + 0.5;

                float up = saturate(i.viewDir.y);
                float steep = smoothstep(0.25, 0.95, up);   // 越正向上看越通透（斯涅尔窗）

                fixed3 c = _Color.rgb * (0.55 + 0.5 * n) * (0.8 + 0.35 * n2);
                c = lerp(c * 0.5, c * 1.3, steep);

                float a = _Alpha * (0.45 + 0.55 * steep) * (0.75 + 0.35 * n);
                a = saturate(a);
                return fixed4(c, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
