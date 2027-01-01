Shader "FYP/Metro/Station tiles"
{
    Properties
    {
        _MainTex("Tile atlas", 2D) = "white" {}
        [NoScaleOffset] _SignPrint("Close-up hall lettering", 2D) = "white" {}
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
        #include "MetroPlateInk.cginc"

        void surf(Input IN, inout SurfaceOutput o)
        {
            float2 uv = IN.uv_MainTex;
            float2 gx = ddx(uv), gy = ddy(uv);
            half3 tile, glow;
            UNITY_BRANCH
            if (uv.y > .375 && uv.y < .625)
            {
                float2 cell = float2(.25,.125);
                float2 index = floor(uv/cell);
                float2 dx = gx/cell, dy = gy/cell;
                float detail = SignWeight(dx,dy);
                tile = 0;
                UNITY_BRANCH
                if (detail < 1.) tile = PlateInk(uv,index*cell,cell,gx,gy);
                UNITY_BRANCH
                if (detail > 0.)
                {
                    // HallTiles has 4 columns, HallSigns has 2. UV0 already
                    // includes the frame inset. UV1 still samples irradiance.
                    float id = index.x + (4.-index.y)*4.;
                    float2 size = float2(.5,.25);
                    float2 low = float2(fmod(id,2),3.-floor(id/2))*size;
                    tile = lerp(tile,SignPrint(uv/cell-index,dx,dy,low,size),detail);
                }
                glow = tile;
            }
            else
            {
                // Keep all non-sign tile artwork on the original point grid.
                float2 q = (floor(uv*_MainTex_TexelSize.zw)+.5)*_MainTex_TexelSize.xy;
                tile = tex2Dlod(_MainTex,float4(q,0,0)).rgb;
                glow = tex2Dlod(_EmissionMap,float4(uv,0,0)).rgb;
            }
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
