Shader "FYP/Metro/Platform"
{
    Properties
    {
        _Wear ("Old enamel and grain", 2D) = "gray" {}
        _Contact ("Static supports", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        struct app { float4 vertex:POSITION; float3 normal:NORMAL; float4 paint:COLOR; };
        sampler2D _Wear;
        sampler2D _Contact;
        ENDCG

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct v2f
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 n:TEXCOORD1;
                float4 paint:COLOR;
            };
            v2f vert(app a)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(a.vertex);
                o.world=mul(unity_ObjectToWorld,a.vertex).xyz;
                o.n=UnityObjectToWorldNormal(a.normal);
                o.paint=a.paint;
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float3 eye=_WorldSpaceCameraPos-i.world;
                float3 v=normalize(eye);
                float3 n=normalize(i.n);
                n*=dot(n,v)<0?-1:1;
                float3 r=reflect(-v,n);
                int tag=(int)round(255*i.paint.a);
                float3 base=GammaToLinearSpace(i.paint.rgb);
                float metal=(tag==2 || tag==7)?1:0;
                float glass=tag==4?1:0;
                float matte=tag==3?1:0;

                // World metres keep the enamel chips the same size on scaled FBX sockets and walls.
                float3 an=abs(n);
                float2 uv=an.y>.69?i.world.xz:an.x>an.z?i.world.zy:i.world.xy;
                float3 grain=tex2D(_Wear,uv*1.65).rgb;
                float3 stain=tex2D(_Wear,uv*float2(.18,.34)).rgb;
                float soot=saturate(.66*grain.g+.34*stain.r);
                float3 finish=base*(.73+.49*soot+.16*(grain.b-.5));
                float up=saturate(.5+.5*n.y);
                float key=saturate(dot(n,normalize(float3(.56,.81,-.42))));
                float3 ambient=lerp(float3(.20,.165,.166),float3(.50,.55,.65),up);
                float3 light=ambient+float3(.17,.135,.09)*key;
                // A low wash from the overhead fixtures breaks the long strips of paving.
                float pulse=.5+.5*cos((i.world.z-133)*.7854);
                light*=.84+.16*pulse;
                light*=lerp(float3(1.06,.98,.94),float3(.83,.92,1.03),smoothstep(96,109,i.world.y));
                float3 rgb=finish*light;
                float polish=saturate(.13+.47*metal+.71*glass-.125*matte);
                float strip=1-smoothstep(.018,.12+.19*(1-polish),abs(r.y-.66+.12*r.x+.04*(grain.b-.5)));
                float rim=pow(1-saturate(dot(n,v)),4);
                float3 soft=float3(.61,.68,.83)*(.026+strip*.52+.27*rim);
                soft+=float3(.76,.47,.30)*smoothstep(.86,.995,-r.x)*.25;
                rgb+=soft*polish*(.10+.32*metal+.13*glass+base*.36);
                if(tag==6) rgb=finish*(.62+.11*up);
                // Static supports only. Height fade keeps the map off pickups and upper storeys.
                float2 px=(i.world.xz-float2(-50.75,26))*float2(20,12);
                float ground=94.033;
                float2 lo=float2(1,1), hi=float2(127,2047);
                if(i.world.x > -30) {
                    px=(i.world.xz-float2(-24,140))*14+float2(132,4);
                    ground=108.806;
                    lo=float2(133,5); hi=float2(507,855);
                } else if(i.world.x > -44) {
                    px=(i.world.xz-float2(-43.5,169))*76+float2(158,932);
                    ground=94.35;
                    lo=float2(159,933); hi=float2(461,1879);
                }
                float shade=tex2D(_Contact,clamp(px,lo,hi)/float2(512,2048)).r;
                float mask=1-smoothstep(.035,.36,abs(i.world.y-ground));
                rgb*=lerp(1,shade,mask*(.52+.48*up));
                if(tag==1 || tag==5) rgb=base*(tag==1?1.24:1.06);
                float haze=smoothstep(8,58,length(eye));
                rgb=lerp(rgb,float3(.007,.005,.01),haze*.87);
                #ifdef UNITY_COLORSPACE_GAMMA
                rgb=LinearToGammaSpace(rgb);
                #endif
                return float4(rgb,1);
            }
            ENDCG
        }

        // Respond to the player's torch, relay flashes and the restored carriage light.
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vertLight
            #pragma fragment fragLight
            #pragma multi_compile_fwdadd
            #include "AutoLight.cginc"
            struct LightVaryings
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 n:TEXCOORD1;
                float4 paint:COLOR;
                LIGHTING_COORDS(2,3)
            };
            LightVaryings vertLight(app v)
            {
                LightVaryings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.paint=v.paint;
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                return o;
            }
            float4 fragLight(LightVaryings i):SV_Target
            {
                UNITY_LIGHT_ATTENUATION(atten,i,i.world);
                float3 n=normalize(i.n);
                n*=dot(n,_WorldSpaceCameraPos-i.world)<0?-1:1;
                float d=saturate(dot(n,normalize(UnityWorldSpaceLightDir(i.world))));
                float3 base=GammaToLinearSpace(i.paint.rgb);
                float3 extra=base*d*min(.9,atten*_LightColor0.rgb*.38);
                #ifdef UNITY_COLORSPACE_GAMMA
                extra=LinearToGammaSpace(extra)*.34;
                #endif
                return float4(extra,0);
            }
            ENDCG
        }
    }
}
