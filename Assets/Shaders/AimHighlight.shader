// 瞄准高亮（Built-in RP，无管线依赖）
//
// 专门给「准心瞄准可拾取物」用的柔和微光。与 FYP/ScanHighlight 的区别：
//   ScanHighlight 为了在黑暗里醒目，会 Cull Front + 顶点沿法线外扩，长出**一圈独立的轮廓外壳**
//   （对不写深度的模型还会糊成实心色块）——那圈外壳正是瞄准时多出来的「黄色外圈」。
//   AimHighlight 只做**单 Pass、Cull Back、不外扩**：只在前向可见表面上叠一层菲涅尔边缘微光，
//   物体本身的轮廓与贴图都在，也不会在旁边多出任何环状物。
Shader "FYP/AimHighlight"
{
    Properties
    {
        _Color ("微光颜色", Color) = (1, 0.78, 0.32, 1)
        _Intensity ("整体亮度", Range(0, 1.5)) = 1.0
        _Power ("边缘锐度", Range(0.5, 8)) = 2.5
        _Fill ("内部底色", Range(0, 0.5)) = 0.12
    }

    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }

        Pass
        {
            Blend SrcAlpha One      // 加法混合：在物体表面叠光，不遮挡原材质
            ZWrite Off
            ZTest LEqual
            Cull Back               // 只画正面，杜绝背面外壳

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f
            {
                float4 pos    : SV_POSITION;
                float3 wpos   : TEXCOORD0;
                float3 wnrm   : TEXCOORD1;
            };

            fixed4 _Color;
            float  _Intensity;
            float  _Power;
            float  _Fill;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos  = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wnrm = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n  = normalize(i.wnrm);
                float3 vd = normalize(_WorldSpaceCameraPos - i.wpos);
                // 边缘强、中心弱：读作「微光描边」而不是整块发亮
                float fres = pow(1.0 - saturate(dot(n, vd)), _Power);
                float lit  = saturate(fres + _Fill);
                float a    = lit * _Intensity;
                clip(a - 0.003);
                return fixed4(_Color.rgb, a);
            }
            ENDCG
        }
    }

    Fallback Off
}
