Shader "FYP/Metro/Night train"
{
    Properties
    {
        _Wear ("03 wear",2D)="gray"{}
        _MainTex ("03 enamel signs",2D)="white"{}
        [NoScaleOffset] _SignPrint ("Close-up service lettering",2D)="white"{}
        [Enum(Off,0,On,1)] _Depth ("Write depth",Float)=1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source",Float)=1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination",Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off ZWrite [_Depth] Blend [_Src] [_Dst]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _Wear, _MainTex;
            #include "../../Shaders/MetroPlateInk.cginc"
            float _R03Lamp;
            struct app { float4 pos:POSITION; float3 n:NORMAL; float4 rgba:COLOR; float2 uv:TEXCOORD0; };
            struct v2f {
                float4 clip:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 eye:TEXCOORD2;
                float2 uv:TEXCOORD3;
                float4 rgba:COLOR;
            };
            v2f vert(app i)
            {
                v2f o;
                // Eye relative, like MetroInstrument. The east track is 25 km from the origin.
                float3 rel=(unity_ObjectToWorld._m03_m13_m23-_WorldSpaceCameraPos)
                    +mul((float3x3)unity_ObjectToWorld,i.pos.xyz);
                o.clip=mul(UNITY_MATRIX_P,float4(mul((float3x3)UNITY_MATRIX_V,rel),1));
                o.eye=-mul((float3x3)unity_WorldToObject,rel);
                o.p=i.pos.xyz;
                o.n=i.n;
                o.uv=i.uv;
                o.rgba=i.rgba;
                return o;
            }

            float3 bulb(float3 d,float3 n,float3 v,float gloss)
            {
                float q=dot(d,d);
                float3 l=d*rsqrt(q+.001);
                float shine=pow(saturate(dot(normalize(l+v),n)),lerp(20,92,gloss));
                return (.14+saturate(dot(l,n))+shine*.39)/(1.1+q*.39);
            }

            // The physical track ends in a buffer only half a metre ahead. Through
            // this one windscreen a rail tunnel continues behind it, with parallax.
            float3 bore(float3 p,float3 ray)
            {
                float2 start=p.xy-float2(0,1.56);
                float a=max(dot(ray.xy,ray.xy),.00001);
                float b=dot(start,ray.xy);
                float depth=(sqrt(max(0,b*b+a*(8.4-dot(start,start))))-b)/a;
                float floorDist=(p.y+.39)/max(.0001,-ray.y);
                float3 hit=p+ray*min(depth,floorDist);
                float z=max(0,hit.z-35.97);
                float x=abs(hit.x);
                float bay=abs(frac(z*.2-.34)-.5);
                float3 tint=float3(.135,.354,.378);
                float3 wall=tint*(.036+.23*exp2(-bay*9));
                wall*=.44+.56*smoothstep(.014,.046,bay);
                float lit=exp2(-abs(hit.y-2.42)*4.5);
                wall+=tint*lit*(1-smoothstep(.085,.115,bay))*2.5;
                wall+=float3(.55,.17,.069)*exp2(-abs(hit.y-.71)*22);
                float rail=1-smoothstep(.034,.099,abs(x-.905));
                float ties=smoothstep(.29,.43,frac(z*1.42));
                float3 ground=tint*(.046+.029*ties+.53*rail)*(1.24-bay);
                float haze=exp2(-z*.049);
                float3 rgb=lerp(float3(.012,.036,.056),floorDist<depth ? ground : wall,haze);
                float2 lamp=start+ray.xy*18/max(.01,ray.z)-float2(.98,.65);
                float r=length(lamp);
                rgb+=float3(1,.048,.021)*(exp2(-r*2.36)*.47+1-smoothstep(.13,.214,r));
                return rgb;
            }

            float4 frag(v2f i):SV_Target
            {
                float3 p=i.p;
                float2 dx=ddx(i.uv), dy=ddy(i.uv);
                float dist=max(.001,length(i.eye));
                float3 v=i.eye/dist;
                float3 n=normalize(i.n);
                n*=dot(n,v)<0 ? -1 : 1;
                float3 a=abs(n);
                float2 coord=a.y>.69 ? p.xz : a.x>a.z ? p.zy : p.xy;
                float tag=round(i.rgba.a*255);
                float3 grit=tex2D(_Wear,coord*.42).rgb;
                float3 grain=tex2D(_Wear,coord*float2(1.78,.135)).rgb;
                float marks=(grit.r-.5)*.26+(grain.b-.5)*.2;
                float3 light=p.z<12 ? float3(.53,1,.96) :
                    p.z<24 ? float3(1,.65,.412) : float3(.607,.688,1);
                float3 base=i.rgba.rgb*i.rgba.rgb;
                float3 reflected=reflect(-v,n);
                float rim=pow(1-saturate(dot(n,v)),3);
                float highlight=1-smoothstep(.041,.092,abs(reflected.y-.45+.091*reflected.x+marks*.42));

                if (tag==5 || tag==6) {
                    float stripes=1-smoothstep(.014,.054,abs(reflected.y-.29+.033*reflected.z+marks*.14));
                    float2 flow=coord*float2(19,1.23);
                    float id=frac(sin(floor(flow.x)*28.927)*716.29);
                    float run=frac(flow.y-id*43-_Time.y*(.076+.21*id));
                    float trace=1-smoothstep(.046,.116,abs(frac(flow.x)-.5+.048*grain.g));
                    float rain=trace*step(.36,id)*exp2(-run*5.67);
                    float3 sheen=light*(.08+.27*grit.g+.52*rain+.48*stripes);
                    if (tag==6) return float4(bore(p,-v)+sheen*.086,1);
                    return float4(sheen,.054+.28*rim+.102*grain.g+.14*rain+.116*stripes);
                }
                float gloss=tag==2 ? .94 : tag==3 ? .04 : .29;
                float ax=abs(p.x);
                float dz=1.5-3*frac(p.z/3);
                float3 nearest=float3(.75-ax,2.48-p.y,dz);
                nearest.x*=p.x<0 ? -1 : 1;
                float3 opposite=nearest-float3(p.x<0 ? -1.5 : 1.5,0,0);
                float3 lit=float3(.087,.114,.143)*(.85+.28*n.y);
                lit+=light*(bulb(nearest,n,v,gloss)*.88+bulb(opposite,n,v,gloss)*.51);
                lit+=float3(.184,.23,.232)*(.64+.47*abs(n.x));
                float ao=.46+.54*smoothstep(-.14,.61,p.y);
                if (tag==4) {
                    float gap=p.z>24 && p.z<30.63 ? 1.125 : p.z>=30.63 ? 1.53 : .98;
                    ao=.29+.68*smoothstep(-.14,.31,gap-ax);
                    float2 r=p.xz-v.xz*2.46/max(.09,v.y);
                    float reach=abs(abs(r.x)-.75+.31*marks);
                    float span=abs(frac(r.y/3)-.5);
                    float wet=saturate(.41+.94*grit.g-.75*grain.g);
                    float shine=exp2(-reach*8.44)*(1-smoothstep(.378,.52,span));
                    // Integrate the narrow floor joints over the pixel at grazing angles.
                    float2 tile=coord*float2(1.5,.667);
                    float2 edge=.5-abs(frac(tile)-.5);
                    float2 w=max(fwidth(tile),.005);
                    float2 seam=saturate((.0045-edge)/w+.5)-saturate((-.0045-edge)/w+.5);
                    base*=1-.42*max(seam.x,seam.y);
                    base+=light*wet*shine*(.175+marks);
                    base+=wet*.013;
                }
                if (tag==0 || tag==2) {
                    float oxidation=smoothstep(.729,.808,.46*grit.b+.32*grain.g+.22*grit.g+marks*.32);
                    base=lerp(base,float3(.154,.061,.031),oxidation*.92);
                }
                float3 rgb=base*lit*(.813+.24*grit.g+marks);
                rgb+=light*(highlight*.183+.144*rim+.024)*gloss;
                UNITY_BRANCH
                if (tag>=10) {
                    float k=tag-10;
                    float2 tile=float2(fmod(k,8),7-floor(k/8));
                    float2 local=lerp(.009,.991,i.uv);
                    float detail=(k==4 || k>60) ? 0. : SignWeight(dx*.982,dy*.982);
                    half3 ink=0;
                    UNITY_BRANCH
                    if(detail<1.) ink=PlateInk((tile+local)/8,tile/8,float2(.125,.125),
                                               dx*(.982/8),dy*(.982/8));
                    UNITY_BRANCH
                    if(detail>0.) ink=lerp(ink,ServicePrint(k,local,dx*.982,dy*.982),detail);
                    rgb=ink*(lit*.68+.57);
                }
                float3 dir=mul((float3x3)unity_ObjectToWorld,v);
                float cone=smoothstep(.896,.978,dot(normalize(dir),UNITY_MATRIX_V[2].xyz));
                rgb+=base*_R03Lamp*saturate(dot(n,v))*cone*1.85/(1+.26*dist*dist);
                rgb*=ao;
                if (tag==1) rgb=base*(1.29+.26*marks);
                float fog=exp2(-max(dist-3,0)*.059);
                rgb=lerp(float3(.016,.032,.044),rgb,fog);
                return float4(max(rgb,0),1);
            }
            ENDCG
        }
    }
}
