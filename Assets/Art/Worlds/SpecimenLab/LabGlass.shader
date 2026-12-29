Shader "The Beyond/Laboratory/Laminate"
{
    Properties
    {
        [NoScaleOffset] _Interior ("Interior reflection", Cube) = "black" {}
        _Bounce ("Reflected room", Range(0,1)) = 0
        _Density ("Transparency curve", Range(.2,2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct raw {float4 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct wire {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 col:TEXCOORD2;};
            samplerCUBE _Interior; half _Density,_Bounce;
            wire vert(raw v)
            {
                wire o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.col=float4(v.color.rgb*v.color.rgb,-v.uv.y);
                return o;
            }
            half4 frag(wire i):SV_Target
            {
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.world);
                float3 n=normalize(i.normal);
                float3 r=reflect(-v,n);
                float mask=pow(1.-saturate(abs(dot(n,v))),3.);
                float3 room=texCUBElod(_Interior,float4(r,1.9)).rgb;
                float rim=exp2(-abs(r.y-.427)*17.)*.52+exp2(-abs(r.y-.53)*95.)*.35;
                float3 light=lerp(float3(.081,.197,.23),room*.98+.018,_Bounce);
                float3 c=i.col.rgb*.56+light*(.62+mask)+float3(.58,.79,1.)*(rim*.46+mask*.16);
                return half4(c,saturate((i.col.a+.044+rim*.151+mask*.465)*_Density));
            }
            ENDCG
        }
    }
    Fallback Off
}

