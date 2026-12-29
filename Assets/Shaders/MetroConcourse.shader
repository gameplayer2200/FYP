Shader "FYP/Metro/Station tiles"
{
    Properties
    {
        _MainTex("Tile atlas", 2D) = "white" {}
        _EmissionMap("Lamps", 2D) = "black" {}
        _EmissionColor("Circuit power", Color) = (0.9,0.9,0.9,1)
        _Irradiance("Blender direct light", 2D) = "gray" {}
        _Architectural("Static", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Concourse noambient novertexlights nolightmap nodynlightmap exclude_path:deferred
        sampler2D _MainTex, _EmissionMap, _Irradiance;
        half4 _EmissionColor;
        half _Architectural;
        struct Input { float2 uv_MainTex; float2 uv2_Irradiance; };
        // Keep white hand lights and the nearby station fill. Strongly saturated
        // spotlights from the train tunnel otherwise shine through solid walls.
        half4 LightingConcourse(SurfaceOutput s, half3 direction, half atten)
        {
            half3 rgb = _LightColor0.rgb;
            half lo = min(min(rgb.r,rgb.g),rgb.b);
            half hi = max(max(rgb.r,rgb.g),rgb.b);
            half white = smoothstep(0.75h,0.81h,lo/max(hi,0.001h));
            half power = lerp(0.012h,0.45h,white);
            return half4(s.Albedo * rgb * power * saturate(dot(s.Normal,direction)) * atten,1);
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            half3 tile=tex2D(_MainTex,IN.uv_MainTex).rgb;
            half3 glow=tex2D(_EmissionMap,IN.uv_MainTex).rgb;
            half3 baked=tex2D(_Irradiance,IN.uv2_Irradiance).rgb;
            baked=lerp(half3(.51h,.57h,.58h),baked*1.74h,_Architectural);
            half3 light=glow * smoothstep(.13h,.64h,max(max(glow.r,glow.g),glow.b));
            #ifndef UNITY_COLORSPACE_GAMMA
            baked=baked*baked;
            #endif
            o.Albedo=tile;
            o.Emission=(tile*baked+light*.82h)*_EmissionColor.rgb+tile*.014h;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
