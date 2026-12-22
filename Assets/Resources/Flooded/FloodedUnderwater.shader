// 水淹区·水下全屏后处理（由 FloodedUnderwaterFx 在玩家相机上 OnRenderImage 驱动）。
// 只做「水下的观感」：青绿偏色 + 按视距加深的蓝绿水雾 + 轻微折射扰动 + 稀疏悬浮颗粒 + 暗角。
Shader "FYP/FloodedUnderwater"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Tint ("浅水色调", Color) = (0.74, 0.93, 0.86, 1)
        _DeepColor ("深水色", Color) = (0.06, 0.15, 0.16, 1)
        _FogStart ("雾起点(米)", Float) = 3.0
        _FogEnd ("雾终点(米)", Float) = 26
        _Wobble ("扰动强度", Float) = 1
        _Specks ("悬浮颗粒", Float) = 1
        _Intensity ("总强度", Float) = 1
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _CameraDepthTexture;
            fixed4 _Tint;
            fixed4 _DeepColor;
            float _FogStart;
            float _FogEnd;
            float _Wobble;
            float _Specks;
            float _Intensity;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 origUv = i.uv;
                float2 uv = origUv;
                float t = _Time.y;

                // 折射扰动：像被水晃动的画面（很轻，避免眩晕）
                float2 wob;
                wob.x = sin(uv.y * 42.0 + t * 2.1) * 0.0016 + sin(uv.y * 9.0 - t * 1.3) * 0.0012;
                wob.y = cos(uv.x * 47.0 + t * 1.7) * 0.0014 + cos(uv.x * 11.0 + t * 1.1) * 0.0011;
                uv += wob * _Wobble * _Intensity;

                fixed4 col = tex2D(_MainTex, uv);

                // 深度雾：越远越暗、越蓝绿（缓起，近处几乎不压暗）
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv);
                float eye = LinearEyeDepth(raw);
                float fog = saturate((eye - _FogStart) / max(0.05, _FogEnd - _FogStart));
                fog = fog * fog;

                fixed3 water = col.rgb * _Tint.rgb;
                fixed3 deep = _DeepColor.rgb + col.rgb * _DeepColor.rgb * 1.5;
                fixed3 c = lerp(water, deep, fog);

                // 悬浮颗粒（稀疏亮点，缓慢上浮）
                float2 gp = uv * float2(19.0, 11.0);
                gp.y += t * 0.35;
                float2 cell = floor(gp);
                float2 f = frac(gp) - 0.5;
                float h = hash21(cell);
                float2 off = float2(hash21(cell + 17.3), hash21(cell + 91.7)) - 0.5;
                float d = length(f - off * 0.55);
                float speck = smoothstep(0.055, 0.012, d) * step(0.82, h);
                float2 gp2 = uv * float2(31.0, 17.0);
                gp2.y += t * 0.55 + 3.7;
                float2 cell2 = floor(gp2);
                float2 f2 = frac(gp2) - 0.5;
                float h2 = hash21(cell2 + 5.1);
                float2 off2 = float2(hash21(cell2 + 3.3), hash21(cell2 + 8.8)) - 0.5;
                float speck2 = smoothstep(0.04, 0.008, length(f2 - off2 * 0.5)) * step(0.88, h2);
                c += fixed3(0.55, 0.72, 0.66) * ((speck + speck2) * 0.16 * _Specks * (1.0 - fog));

                // 暗角（水下的压迫感）
                float2 v = origUv - 0.5;
                float vig = saturate(dot(v * float2(1.0, 0.75), v * float2(1.0, 0.75)) * 2.4);
                c *= 1.0 - vig * 0.22;

                c = lerp(col.rgb, c, saturate(_Intensity));
                return fixed4(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
