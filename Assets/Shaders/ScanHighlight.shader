// 扫描高亮描边着色器（Built-in RP，无管线依赖）
//
// 与 FYP/ScanMatrix 的分工（别混用）：
//   ScanMatrix    = "显形"——平时全透明，扫到才看得见。给藏起来的异常物用，
//                   它是把目标的主材质整个换掉，所以物体原来的样子会消失。
//   ScanHighlight = "醒目"——物体正常显示，额外叠一圈外扩轮廓 + 内部辉光。
//                   本材质**追加到材质槽末尾**，不动槽 0，轮廓与贴图都在。
//
// 为什么不用单纯菲涅尔边光：第一版就是那样，实测在黑暗厂房里只亮一圈细线，
// 完全不够醒目。改成三招合用：
//   ① Cull Front + 顶点沿法线外扩 → 物体背后长出一圈实心轮廓（最醒目）
//   ② 内部加一层随视角变化的辉光填充，不是只有边缘
//   ③ 亮度脉动 + 预乘加法混合，黑暗中会「呼吸」且发亮
//
// 波前与 ScanMatrix / ScanWaveOverlay 共用球心，但进度量是独立的
// _Global_Highlight_Value（待机恒 0）：_Global_Transition_value 在 OnDisable
// 会被有意压成 1，不能让描边跟着它走，否则会永久常亮。
Shader "FYP/ScanHighlight"
{
    Properties
    {
        _Highlight_Color ("描边颜色", Color) = (0.3, 1, 0.77, 1)
        _Highlight_Alpha ("整体强度", Range(0, 4)) = 2.2
        _OutlineWidth ("轮廓外扩（米）", Range(0, 0.3)) = 0.045
        _FillAmount ("内部填充强度", Range(0, 1)) = 0.35
        _Power ("边缘锐度", Range(0.5, 12)) = 2.2
        _PulseSpeed ("呼吸速度（0=不呼吸）", Float) = 2.4
        _Highlight_Radius ("半径系数（半径 = 进度 x 本值）", Float) = 30
        _Highlight_Softness ("软边宽度（米）", Float) = 0.8
        _WaveCutoff ("波前裁切旁路（1=恒显示）", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent+10" "IgnoreProjector"="True" "RenderType"="Transparent" }

        // 预乘加法：允许 >1 的亮度，叠在原材质之上会发亮而不是压暗。
        // 两遍 Pass 共用同一套状态，Pass 里不再重复声明。
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual

        // ── Pass 1：外扩轮廓（只画背面 → 物体周围长出一圈实心亮边）──
        Pass
        {
            Cull Front

            CGPROGRAM
            #pragma vertex   vertOut
            #pragma fragment fragOut
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f
            {
                float4 vertex   : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            fixed4 _Highlight_Color;
            float  _Highlight_Alpha;
            float  _OutlineWidth;
            float  _PulseSpeed;
            float  _Highlight_Radius;
            float  _Highlight_Softness;
            float  _WaveCutoff;

            float  _Global_Highlight_Value;
            float3 _Global_Effect_center;

            v2f vertOut (appdata v)
            {
                v2f o;
                // 沿法线把顶点往外推，背面轮廓就比物体本身大一圈
                float3 pos = v.vertex.xyz + normalize(v.normal) * _OutlineWidth;
                o.vertex   = UnityObjectToClipPos(float4(pos, 1));
                o.worldPos = mul(unity_ObjectToWorld, float4(pos, 1)).xyz;
                return o;
            }

            fixed4 fragOut (v2f i) : SV_Target
            {
                float dist   = distance(i.worldPos, _Global_Effect_center);
                float radius = saturate(_Global_Highlight_Value) * _Highlight_Radius;
                float front  = saturate((radius - dist) / max(_Highlight_Softness, 0.0001));
                front = lerp(front, 1.0, _WaveCutoff);

                // 呼吸闪烁（2026-12-16）：由原来的轻微脉动（0.75~1.0）改成 0.35~1.0 慢呼吸，
                // 让扫描标记一眼能认出来，而不是像物体自带的光。
                float pulse = _PulseSpeed > 0.001
                            ? 0.35 + 0.65 * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed))
                            : 1.0;

                float a = front * pulse;
                clip(a - 0.002);
                return fixed4(_Highlight_Color.rgb * _Highlight_Alpha * pulse, a);
            }
            ENDCG
        }

        // ── Pass 2：正面辉光填充（让整个物体亮起来，不只是边缘）──
        Pass
        {
            Cull Off

            CGPROGRAM
            #pragma vertex   vertFill
            #pragma fragment fragFill
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f
            {
                float4 vertex   : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNrm : TEXCOORD1;
                float3 viewDir  : TEXCOORD2;
            };

            fixed4 _Highlight_Color;
            float  _Highlight_Alpha;
            float  _FillAmount;
            float  _Power;
            float  _PulseSpeed;
            float  _Highlight_Radius;
            float  _Highlight_Softness;
            float  _WaveCutoff;

            float  _Global_Highlight_Value;
            float3 _Global_Effect_center;

            v2f vertFill (appdata v)
            {
                v2f o;
                o.vertex   = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNrm = UnityObjectToWorldNormal(v.normal);
                o.viewDir  = _WorldSpaceCameraPos - o.worldPos;
                return o;
            }

            fixed4 fragFill (v2f i) : SV_Target
            {
                float3 n   = normalize(i.worldNrm);
                float3 vd  = normalize(i.viewDir);
                // 边缘强、中心弱，但中心也不是 0（靠 _FillAmount 兜底）
                float  fres = pow(1.0 - saturate(dot(n, vd)), _Power);
                float  lit  = saturate(fres + _FillAmount);

                float dist   = distance(i.worldPos, _Global_Effect_center);
                float radius = saturate(_Global_Highlight_Value) * _Highlight_Radius;
                float front  = saturate((radius - dist) / max(_Highlight_Softness, 0.0001));
                front = lerp(front, 1.0, _WaveCutoff);

                float pulse = _PulseSpeed > 0.001
                            ? 0.35 + 0.65 * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed))
                            : 1.0;

                float a = lit * front * _Highlight_Alpha * pulse * 0.55;
                clip(a - 0.002);
                return fixed4(_Highlight_Color.rgb * _Highlight_Alpha * pulse, a);
            }
            ENDCG
        }
    }

    Fallback Off
}
