Shader "FYP/Player/YF Display"
{
    Properties
    {
        [NoScaleOffset] _Glyph ("53 by 31 linear LED map", 2D) = "black" {}
        _Output ("Output", Range(.1, 2)) = .91
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="Always" }
            Cull Back
            ZTest LEqual
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct InVertex { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings
            {
                float4 position:SV_POSITION;
                float2 uv:TEXCOORD0;
                half grazing:TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            sampler2D _Glyph;
            half _Output;
            Varyings vert(InVertex v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                half3 N = UnityObjectToWorldNormal(v.normal);
                half3 V = normalize(WorldSpaceViewDir(v.vertex));
                o.grazing = pow(1.0h - saturate(dot(N,V)), 3);
                UNITY_TRANSFER_FOG(o,o.position);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // One physical screen with a bevel cut at each corner. Close up,
                // resolve the diffuser on each LED. Far away, preserve integrated
                // light with a filtered version of the complete expression.
                const float2 grid = float2(53,31);
                float2 f = i.uv * grid;
                float2 p = abs(f - .5 * grid);
                float2 width = fwidth(f);
                float footprint = max(width.x, width.y);
                half3 integrated = tex2D(_Glyph, i.uv).rgb;
                half3 pixel = tex2Dlod(_Glyph, float4((floor(f)+.5) / grid,0,0)).rgb;
                clip(39.7 - p.x - p.y);
                float2 corner = max(abs(frac(f) - .5) - .298, 0);
                float d = length(corner) - .111;
                float coverage = saturate(.5 - d / max(.025, footprint));
                float resolve = 1 - smoothstep(.30, 1.02, footprint);
                half3 light = lerp(integrated * .88, pixel * (.075 + .925 * coverage), resolve);
                light *= 2.35h * _Output;
                half peak = max(light.x, max(light.y,light.z));
                light *= rcp(1.0h + 1.03h * max(0.0h, peak - .45h));
                half3 black = half3(.0045h,.008h,.011h) + half3(.008h,.013h,.015h) *
                              (lerp(.55h,coverage,resolve) + .6h * i.grazing);
                half4 col = half4(black + light, 1);
                UNITY_APPLY_FOG(i.fogCoord,col);
                return col;
            }
            ENDCG
        }
    }
    FallBack Off
}
