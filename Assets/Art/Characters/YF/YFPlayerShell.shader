Shader "FYP/Player/YF Shell"
{
    Properties
    {
        _Color ("Shell tint", Color) = (1, 1, 1, 1)
        _Pigment ("Paint value", Range(0.4, 1.3)) = 1.09
        _Reflectance ("Metal response", Range(0.2, 1.5)) = 1.12
        _Satin ("Satin finish", Range(0, 1)) = 0.5
        _Grain ("Machined grain", Range(0, 1.5)) = 0.85
        _Cavity ("Joint occlusion", Range(0, 1)) = 0.53
        _BindDetail ("Bind-space finish and AO", Range(0, 1)) = 1
        _ShadowDetail ("Shadow visibility", Range(0, 1)) = 1
        [HDR] _EmissionColor ("Emitter tint", Color) = (1, 1, 1, 1)
        _EmissionScale ("Emitter exposure", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull Back

        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular vertex:ReadFinish finalcolor:FinishLight fullforwardshadows addshadow
        #include "UnityCG.cginc"

        half4 _Color, _EmissionColor;
        half _Pigment, _Reflectance, _Satin, _Grain;
        half _Cavity, _BindDetail, _ShadowDetail, _EmissionScale;

        struct Input
        {
            float4 albedoMetal;
            float4 emitterGloss;
            float4 restVisibility;
            float3 worldNormal;
        };

        void ReadFinish(inout appdata_full v, out Input data)
        {
            UNITY_INITIALIZE_OUTPUT(Input, data);
            // All colour streams are linear. Keep the full third UV component
            // of the emitters and the original, unanimated position in metres.
            data.albedoMetal = float4(saturate(v.color.rgb * _Color.rgb), saturate(v.texcoord.x));
            data.emitterGloss = float4(max(v.texcoord1.xyz, 0.0), saturate(v.texcoord.y));
            data.restVisibility = v.texcoord2;
        }

        inline float4 CornerValues(float4 corner)
        {
            float4 a = frac(corner);
            a *= (17.17 + a);
            return frac(a * a * (a + 0.37));
        }

        // Smooth scalar field sampled in 3D. Adjacent face corners share a
        // finish even on parts whose vertex normals split along hard edges.
        inline float FinishField(float3 p)
        {
            float3 cell = floor(p);
            float3 u = frac(p);
            u = u*u*(3.0-2.0*u);
            const float3 stepCell = float3(0.103137, 0.371987, 0.647761);
            float4 row = dot(cell,stepCell) + float4(0.0,stepCell.x,stepCell.y,stepCell.x+stepCell.y);
            float4 corners = lerp(CornerValues(row), CornerValues(row+stepCell.z), u.z);
            float2 plane = lerp(corners.xz, corners.yw, u.x);
            return lerp(plane.x,plane.y,u.y) - 0.5;
        }

        inline half2 MetalTexture(float3 p)
        {
            // Fade wavelengths before they get smaller than a screen pixel.
            // No world-space projection, time-dependent dither or normal map.
            float3 px = ddx(p);
            float3 py = ddy(p);
            float width2 = max(dot(px,px),dot(py,py));
            float2 coverage = 1.0 - smoothstep(float2(0.000012,0.00000015),
                                                float2(0.000180,0.0000025),width2.xx);
            half2 grains = 0;
            if (coverage.x > 0.0)
                grains.x = FinishField(p*81.0);
            if (coverage.y > 0.0)
            {
                // Short, slightly oblique milling marks on alloy and steel.
                float3 mill = float3(0.80*p.x-0.60*p.z, p.y, 0.60*p.x+0.80*p.z);
                grains.y = FinishField(mill*float3(760.0,195.0,975.0)+12.7);
            }
            return grains * coverage * (_Grain * _BindDetail);
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            half3 rgb = IN.albedoMetal.rgb;
            half metal = IN.albedoMetal.a;
            half gloss = IN.emitterGloss.a;
            half3 source = IN.emitterGloss.rgb;
            half led = saturate(2.0h * max(source.r, max(source.g,source.b)));

            half visibility = lerp(1.0h, saturate(IN.restVisibility.w), _BindDetail * _Cavity);
            half cavity = lerp(0.34h, 1.0h, visibility);
            half2 grain = MetalTexture(IN.restVisibility.xyz);
            // Patina on the two paint colours is authored as a layered
            // finish. .77 is the exact metal channel of those bevel strips.
            // Start at the underlying coat, then reveal brushed steel.
            half paintedEdge = (1.0h - smoothstep(0.002h,0.007h,abs(metal-0.77h)))
                             * step(0.025h,min(rgb.g,rgb.b)-rgb.r);
            half ocean = 1.0h - smoothstep(0.08h,0.14h,rgb.g);
            half3 paint = lerp(half3(.013,.256,.268),half3(.019,.091,.112),ocean);
            half wear = saturate(.073h-.035h*ocean + grain.x*.092h + grain.y*.061h);
            rgb = lerp(rgb,lerp(paint,half3(.302,.310,.304),wear),paintedEdge);
            metal = lerp(metal,.43h+.04h*ocean,paintedEdge);
            gloss = lerp(gloss,.63h-.04h*ocean,paintedEdge);
            half fine = grain.y * (0.55h + 0.45h*metal);
            half tooth = grain.x*0.09h + fine*0.14h;

            // The blue-green coating and the warm service marks keep their
            // own hue. Separate diffuse pigment from the substrate reflection
            // so bright lamps do not turn a painted plate into white plastic.
            half low = min(rgb.r,min(rgb.g,rgb.b));
            half teal = smoothstep(0.025h,0.105h,min(rgb.g,rgb.b)-rgb.r)
                      * (1.0h-smoothstep(0.12h,0.30h,rgb.r));
            half bright = smoothstep(0.16h,0.53h,low);
            half3 pigment = rgb * lerp(half3(1,1,1),half3(1.23,0.86,0.94),teal);
            half diffuse = (0.78h - 0.11h*teal - 0.14h*bright) * (1.0h-0.91h*metal);
            // Brushed tooling spreads a broad, low reflection across the
            // neutral alloys. Keep rubber seals and the optical glass dark.
            half steel = smoothstep(.65h,.76h,metal)*smoothstep(.055h,.165h,low);
            diffuse += steel*(.116h - .041h*bright);
            half3 reflectance = lerp(half3(0.020,0.021,0.022),
                                     pigment*(0.701h-0.281h*teal-0.252h*bright),metal);
            half3 base = pigment * (diffuse * _Pigment * cavity * (1.0h+tooth));
            half3 f0 = reflectance * (_Reflectance * cavity * (1.0h+tooth));
            o.Albedo = saturate(base*(1.0h-0.95h*led));
            o.Specular = saturate(f0*(1.0h-0.96h*led));

            // Wide, soft reflections on the wrist bearing, hard edges on
            // polished retainers. The darkest recesses have little sheen.
            half polished = smoothstep(0.70h,0.91h,gloss);
            half satin = 0.175h + 0.397h*gloss + 0.085h*polished;
            half finish = lerp(gloss,satin,_Satin) + grain.x*0.052h + fine*0.078h;
            half3 grad = fwidth(IN.worldNormal);
            half aa = saturate(dot(grad,grad)*0.16h);
            o.Smoothness = saturate(finish - (1.0h-visibility)*0.14h - aa*0.12h - led*0.18h);
            o.Occlusion = visibility;
            o.Alpha = 1;

            #if defined(UNITY_PASS_FORWARDADD) || defined(UNITY_PASS_SHADOWCASTER)
                o.Emission = 0;
            #else
                half3 emit = source * max(0.0h,_EmissionColor.rgb) * _EmissionScale;
                half peak = max(emit.r,max(emit.g,emit.b));
                // The indicator's hue survives without a white HDR halo.
                o.Emission = emit * rcp(1.0h + 1.15h*max(0.0h,peak-0.40h));
            #endif
        }

        void FinishLight(Input IN, SurfaceOutputStandardSpecular s, inout fixed4 col)
        {
            #if defined(UNITY_PASS_FORWARDBASE) || defined(UNITY_PASS_FORWARDADD)
                // This is per-light, before Unity applies scene fog. Preserve
                // hue in the specular shoulder without clamping RGB separately.
                half3 lit = max(0.0h, col.rgb-s.Emission);
                half peak = max(lit.r,max(lit.g,lit.b));
                lit *= rcp(1.0h+1.55h*max(0.0h,peak-0.205h));
                #if defined(UNITY_PASS_FORWARDBASE)
                    // A very low, directional floor, applied once, only in
                    // deep shadow. Not an additive rim or a second light.
                    half sky = saturate(0.5h + 0.5h*IN.worldNormal.y);
                    half3 floorLight = IN.albedoMetal.rgb * (0.006h+0.014h*sky)
                                     + half3(0.00065,0.00081,0.00092);
                    lit = max(lit, floorLight * (s.Occlusion*_ShadowDetail));
                #endif
                col.rgb = lit + s.Emission;
            #endif
        }
        ENDCG
    }
    FallBack Off
}
