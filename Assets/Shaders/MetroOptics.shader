Shader "FYP/Metro/Optical return"
{
    Properties
    {
        _InstrumentPower ("Power", Float) = 1
        _InstrumentSearch ("Alarm", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            ZTest LEqual ZWrite Off Cull Off Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float _InstrumentPower, _InstrumentSearch;
            struct app {
                float4 pos:POSITION;
                float2 corner:TEXCOORD0;
                float4 shape:TEXCOORD1; // half extent, type, offset
                float4 col:COLOR;
            };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 color:COLOR; float mode:TEXCOORD1; };
            v2f vert(app a)
            {
                v2f o;
                float id=a.shape.w;
                float kind=a.shape.z;
                float fade=1;
                if(kind==2)
                {
                    // The drops ascend independently with long tails and an occasional specular head.
                    float t=frac(id+_Time.y*(.29+.154*frac(id*71)));
                    a.pos.y+=t*1.28;
                    a.pos.xz+=float2(sin(9*t+id*27),cos(8*t+id*27))*.014;
                    fade=smoothstep(0,.16,t)*(1-smoothstep(.80,1,t));
                }
                if(kind==3)
                {
                    // Reverse rain curtain. Fade each wrap over 24 cm at both ends.
                    float t=frac((a.pos.y-.026+_Time.y*id)/3.84);
                    a.pos.y=.026+3.84*t+a.shape.y;
                    fade=smoothstep(0,.0625,t)*(1-smoothstep(.9375,1,t));
                }
                float3 origin=unity_ObjectToWorld._m03_m13_m23-_WorldSpaceCameraPos;
                float3 eye=mul((float3x3)UNITY_MATRIX_V,origin+mul((float3x3)unity_ObjectToWorld,a.pos.xyz));
                if(kind==3)
                {
                    // Keep a narrow, energy-conserving footprint at oblique angles.
                    float pixel=2*abs(eye.z)/max(1,abs(UNITY_MATRIX_P._m11)*_ScreenParams.y);
                    float width=max(a.shape.x,1.34*pixel);
                    fade*=a.shape.x/width;
                    a.shape.x=width;
                }
                if(kind==1)
                {
                    float3 fwd=normalize(mul((float3x3)UNITY_MATRIX_MV,float3(0,0,1)));
                    fade=smoothstep(.03,.94,dot(fwd,normalize(-eye)));
                }
                eye.xy+=a.corner*a.shape.xy;
                o.pos=mul(UNITY_MATRIX_P,float4(eye,1));
                o.uv=a.corner;
                o.mode=kind;
                o.color=lerp(a.col.rgb,float3(1,.06,.008),.68*_InstrumentSearch)*fade*_InstrumentPower*a.col.a;
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float2 p=i.uv;
                float g=exp2(-dot(p,p)*6.8);
                if(i.mode==3)
                    g=exp2(-p.x*p.x*5.8)*(1-p.y*p.y)*(.72+.55*p.y);
                else if(i.mode==2)
                    g*=.46+2.7*exp2(-100*(p.y-.25)*(p.y-.25));
                else if(i.mode==1)
                    g+=exp2(-80*abs(p.y)-p.x*p.x*4)*1.3+.37*exp2(-dot(p,p)*82);
                return float4(i.color*g,0);
            }
            ENDCG
        }
    }
}
