Shader "The Beyond/Laboratory/Alloy"
{
    Properties
    {
        [NoScaleOffset] _Field ("Baked floor visibility", 2D) = "white" {}
        [NoScaleOffset] _Interior ("Interior reflection", Cube) = "black" {}
        [NoScaleOffset] _RoomLight ("Diffuse irradiance", 3D) = "black" {}
        [NoScaleOffset] _LightDir ("Dominant light direction", 3D) = "gray" {}
        _Volume ("Indirect lighting", Range(0,1.5)) = 1
        _Probe ("Capture centre", Vector) = (2,1.7,1,0)
        _Lo ("Reflection box min", Vector) = (-12,0,-12,0)
        _Hi ("Reflection box max", Vector) = (16,5.5,12,0)
        _Bounce ("Reflection gain", Range(0,2)) = 0
        _Exposure ("Illumination", Range(0,2)) = 1
        _Rim ("Machined edge", Range(0,2)) = 1
        _Grain ("Microfinish", Range(0,1)) = .32
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="False" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        sampler2D _Field;
        samplerCUBE _Interior;
        float4 _Probe, _Lo, _Hi;
        sampler3D _RoomLight, _LightDir;
        half _Volume;
        half _Bounce, _Exposure, _Rim, _Grain;
        struct InputPoint
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Wire
        {
            float4 pos : SV_POSITION;
            float3 ws : TEXCOORD0;
            float3 n : TEXCOORD1;
            half4 coat : TEXCOORD2;
            half3 material : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Wire labVert(InputPoint v)
        {
            Wire o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_OUTPUT(Wire,o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.pos=UnityObjectToClipPos(v.vertex);
            o.ws=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.n=UnityObjectToWorldNormal(v.normal);
            o.coat=half4(v.color.rgb*v.color.rgb,v.color.a);
            // A single instanced surface retains the Blender finish of each face.
            o.material=half3(floor(v.uv.x*.5)/128.,frac(v.uv.x),v.uv.y);
            return o;
        }
        float hash31(float3 p)
        {
            p = frac(p*.1031);
            p += dot(p,p.yzx+33.33);
            return frac((p.x+p.y)*p.z);
        }
        float noise3(float3 p)
        {
            float3 f=frac(p); f=f*f*(3.-2.*f);
            float3 a=floor(p);
            return lerp(lerp(lerp(hash31(a),hash31(a+float3(1,0,0)),f.x),
                             lerp(hash31(a+float3(0,1,0)),hash31(a+float3(1,1,0)),f.x),f.y),
                        lerp(lerp(hash31(a+float3(0,0,1)),hash31(a+float3(1,0,1)),f.x),
                             lerp(hash31(a+float3(0,1,1)),hash31(a+1.),f.x),f.y),f.z);
        }
        float3 parallaxProbe(float3 origin,float3 r)
        {
            float3 d=lerp(_Lo.xyz,_Hi.xyz,step(0,r))-origin;
            d=d*sign(r)/max(abs(r),.001);
            return origin+r*max(.2,min(d.x,min(d.y,d.z)))-_Probe.xyz;
        }
        float softRect(float2 p, float2 span, float softness)
        {
            float2 d=abs(p)-span;
            return 1.-smoothstep(-softness,softness,length(max(d,0.))+min(max(d.x,d.y),0.));
        }
        float3 studio(float3 p, float3 r, float rough, float metal)
        {
            // Soft reflections from the two long roof wells and vertical window banks.
            float scale=(5.44-p.y)/max(.025,r.y);
            float2 top=p.xz+r.xz*scale-float2(1.567,0);
            float2 dome=float2(abs(top.x)-6.757,top.y);
            float wash=softRect(dome,float2(5.46,9.22),.27+3.3*rough);
            float ribs=.68+.32*smoothstep(.03,rough+.09,abs(frac(top.y/3.05)-.5));
            float3 col=lerp(float3(.075,.095,.121),float3(.145,.235,.327),smoothstep(-.15,.44,r.y));
            float band=exp2(-abs(r.y-.133)*13.);
            col+=band*float3(.15,.183,.203);
            float fade=smoothstep(0.,.31,r.y);
            col+=float3(.7,.878,1.04)*wash*fade*ribs;
            col+=float3(.37,.59,.79)*pow(saturate(dot(r,float3(-.957,.174,.23))),10.);
            float blade=abs(r.z+.07);
            col+=float3(.8,.557,.337)*exp2(-blade*19.)*saturate(r.x*1.35)*smoothstep(-.45,.3,r.y);
            col+=float3(.65,.89,1.1)*exp2(-abs(r.y-.621)*42.)*saturate(.55-r.x);
            float3 q=parallaxProbe(p,r);
            float3 b=texCUBElod(_Interior,float4(q,.21+rough*7.6)).rgb;
            float strip=exp2(-abs(r.y-.34)*17.)*smoothstep(.38,.94,abs(r.z));
            float profile=exp2(-abs(abs(r.x)-.57)*34.)*smoothstep(.14,.77,r.y);
            float3 sheen=strip*float3(.92,1.37,1.91)+profile*float3(1.3,1.39,1.53);
            return lerp(col,col*.31+b*(1.99-.58*rough),_Bounce)+sheen*(1.-rough);
        }
        float3 source(float3 n,float3 v,float3 l,float rough)
        {
            float3 h=normalize(v+l);
            float s=lerp(170.,12.,rough);
            float f=pow(saturate(dot(n,h)),s)*max(.0,dot(n,l));
            return f*(1.22-rough*.72);
        }
        ENDCG
        Pass
        {
            Name "LabSurface"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex labVert
            #pragma fragment finish
            #pragma multi_compile_instancing
            half4 finish(Wire i): SV_Target
            {
                float3 p=i.ws+float3(0,1024.,0);
                float3 n=normalize(i.n);
                float3 v=normalize(_WorldSpaceCameraPos-i.ws);
                n*=dot(n,v)<0.?-1.:1.;
                float ground=(1.-smoothstep(.015,.045,abs(p.y)))*saturate(n.y);
                float2 uv=(p.xz+float2(18.,33.))/float2(48.,66.);
                float3 field=tex2D(_Field,uv).rgb;
                float occlusion=lerp(.083,1.,i.coat.a*i.coat.a);
                float ambient=lerp(1.,.061+.939*field.r,ground);
                // 22 cm cells in the same metre grid as this laboratory. Each voxel
                // stores irradiance from its 160 area lights and its average light vector.
                float3 pos=saturate((p+n*.153+float3(17.,.35,33.))/float3(44.,6.6,66.));
                float4 lightGrid=tex3D(_RoomLight,pos);
                float4 flow=tex3D(_LightDir,pos);
                float3 vectorL=flow.rgb*2.-1.;
                float3 strongest=normalize(vectorL+float3(.0,.041,.0));
                float3 lightMap=lightGrid.rgb*lightGrid.rgb*12.25;
                float accessibility=lightGrid.w;
                float area=saturate(dot(n,strongest)*.72+.28);
                float3 spectral=lightMap/(1.+.34*lightMap);
                float m=i.material.x;
                float detail=1.-smoothstep(.002,.041,length(fwidth(p)));
                float grain=(noise3(p*float3(47.,102.,47.))-.5)*detail;
                float streak=(noise3(p*float3(18.,392.,109.))-.5)*detail;
                float wear=noise3(p*float3(1.28,3.,1.87))-.5;
                float3 paint=i.coat.rgb;
                float rough=clamp(i.material.y+_Grain*(grain*.46+wear*.187+streak*.142)-ground*.126,.107,.73);
                float glow=max(0.,i.material.z);
                float emit=saturate(glow*2.3);
                paint*=1.+_Grain*((grain*.213+streak*.216+wear*.175)*(1.-emit));
                float nv=saturate(dot(n,v));
                float3 r=reflect(-v,n);
                r+=float3(grain,.0,streak)*(.008+.049*ground);
                float3 env=studio(p,r,rough,m);
                float3 f0=lerp(.043,paint,m);
                float3 fres=f0+(max(1.-rough,f0)-f0)*pow(1.-nv,5.);
                float shaft=(1.-smoothstep(.15,.98,abs(sin(p.z*1.047))));
                float reveal=smoothstep(9.5,12.1,abs(p.z))*(1.-smoothstep(12.,15.,abs(p.z)));
                float pool=exp2(-dot(p.xz-float2(.12,-.15),p.xz-float2(.12,-.15))*.127);
                float east=exp2(-dot(p.xz-float2(7.,1.),p.xz-float2(7.,1.))*.29);
                float south=exp2(-dot(p.xz-float2(.35,-5.4),p.xz-float2(.35,-5.4))*.24);
                float west=smoothstep(6.,12.2,-p.x);
                float3 key=normalize(float3(.49,.77,-.45));
                float3 fill=normalize(float3(-.646,.33,.345));
                float3 direct=float3(.68,.814,.994)*(.195+.263*saturate(n.y*.67+.36)+.29*saturate(dot(n,key))+.246*saturate(dot(n,fill)));
                direct+=float3(.314,.202,.131)*saturate(-n.z*.63+n.x*.14+.44)*(pool+east+south+.35*reveal);
                direct+=float3(.032,.102,.175)*saturate(.5-.5*n.x)*(west+shaft*.5);
                direct*=.79+.21*saturate(p.y*.65)+.104*shaft+.22*pool;
                float3 keyLight=spectral*lerp(.68,.22+.87*area,flow.w)*float3(.85,.976,1.11);
                float3 indirect=direct*(.337+.207*accessibility)+float3(.008,.019,.03);
                float clerestory=exp2(-abs(5.29-p.y)*2.63)*smoothstep(.5,.91,1.-abs(n.y));
                float upperGallery=smoothstep(8.7,13.,-p.x)*smoothstep(2.83,3.96,p.y);
                float mezzanine=1.-smoothstep(.0,.69,abs(p.y-2.84));
                float3 perimeter=float3(.17,.476,.835)*(clerestory+upperGallery*.41);
                perimeter+=float3(.479,.253,.099)*mezzanine*saturate((abs(p.z)-7.)/4.)*.61;
                direct=lerp(direct,indirect+keyLight*.89+perimeter,_Volume);
                float3 diffuse=paint*direct*(1.-.51*m);
                float specLevel=saturate(.54*spectral.g+.31*accessibility);
                float3 refl=env*fres*(.98-.41*rough)*(.32+.89*specLevel);
                float ceiling=exp2(-abs(r.y-.61)*6.7)*ground;
                refl+=ceiling*float3(.058,.107,.161)*(.46+.5*shaft);
                float metallicFloor=ground*saturate(dot(float3(.43,.27,.30),paint)*12.);
                float2 rad=(p.xz-float2(.039,.061));
                float foot=length(rad);
                float plinth=exp2(-abs(foot-1.83)*6.);
                refl+=float3(.008,.053,.083)*plinth*metallicFloor;
                float3 secondary=source(n,v,strongest,rough)*fres*spectral*(.53+.46*flow.w);
                float3 softbox=fres*(source(n,v,key,rough)*float3(.98,.94,.87)+source(n,v,fill,rough)*float3(.604,.831,1.187));
                softbox+=fres*source(n,v,normalize(float3(.88,.271,.36)),rough)*float3(.72,.486,.277)*.6;
                // Softbox highlights break at the occluded side of each panel.
                float3 b=(diffuse+refl+(softbox*(.48+.94*specLevel)+secondary)*_Rim)*occlusion*ambient;
                b+=float3(.95,.972,1.)*pow(1.-nv,4.3)*(.015+.045*m)*_Rim*occlusion*ambient;
                float upperGlow=1.+upperGallery*.94+clerestory*.12;
                b+=paint*glow*(.976+.154*max(n.y,0.))*upperGlow;
                float thinGlaze=exp2(-abs(p.x+15.31)*2.35)*smoothstep(2.9,4.03,p.y);
                b+=float3(.004,.063,.151)*thinGlaze;
                float dist=distance(_WorldSpaceCameraPos.xyz,i.ws);
                b=lerp(b,float3(.092,.205,.302),.136*smoothstep(8.,30.,dist));
                b*=_Exposure;
                // Gentle highlight compression retains the dome and enamel detail.
                b=b*(.947+b*.127)/(1.+b*.694);
                return half4(max(.0001,b),1.);
            }
            ENDCG
        }
        Pass
        {
            Name "Local lights"
            Tags {"LightMode"="ForwardAdd"}
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex labVert
            #pragma fragment localLight
            #pragma multi_compile_fwdadd
            #include "AutoLight.cginc"
            half4 localLight(Wire i):SV_Target
            {
                float3 p=i.ws;
                float3 v=normalize(_WorldSpaceCameraPos-p);
                float3 n=normalize(i.n);
                n*=dot(n,v)<0?-1.:1.;
                float3 d=normalize(UnityWorldSpaceLightDir(p));
                UNITY_LIGHT_ATTENUATION(atten,i,p);
                float3 f=lerp(.045,i.coat.rgb,i.material.x);
                float3 c=(i.coat.rgb*(1.-.5*i.material.x)*saturate(dot(n,d))+.48*f*source(n,v,d,i.material.y));
                // Keep the original lamp range and toggle. Soften the shoulder of its cone on enamel.
                #if defined(SPOT)
                  float4 proj=mul(unity_WorldToLight,float4(p,1.));
                  float radius=length(proj.xy)*2./max(.0001,abs(proj.w));
                  float core=exp2(-radius*radius*5.9);
                  float rim=exp2(-abs(radius-.53)*29.);
                  float3 beam=lerp(float3(.78,.76,.73),float3(1.28,1.34,1.46),core)+rim*.05;
                  c*=beam;
                #else
                  c*=.67;
                #endif
                return half4(c*_LightColor0.rgb*(atten*.73*i.coat.a)*(1.-saturate(i.material.z)),0.);
            }
            ENDCG
        }
    }
    Fallback Off
}
