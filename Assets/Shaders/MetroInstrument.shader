Shader "FYP/Metro/Instrument"
{
    Properties
    {
        _Wear ("Tool marks", 2D) = "gray" {}
        _InstrumentPower ("Power", Float) = 0.88
        _InstrumentSearch ("Alarm", Float) = 0
        _ScanZ ("Scanner Z", Float) = -10
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _Wear;
            float _InstrumentPower, _InstrumentSearch, _ScanZ;
            struct app { float4 pos:POSITION; float3 normal:NORMAL; float4 rgba:COLOR; };
            struct v2f {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 view:TEXCOORD2;
                float3 localN:TEXCOORD3;
                float4 rgba:COLOR;
            };
            v2f vert(app a)
            {
                v2f o;
                // Preserve sub-mm dial relief at the 03 platform (world X = -25000).
                // Subtract the eye before adding small vertex offsets to the object origin.
                float3 origin=unity_ObjectToWorld._m03_m13_m23-_WorldSpaceCameraPos;
                float3 rel=origin+mul((float3x3)unity_ObjectToWorld,a.pos.xyz);
                float3 eye=mul((float3x3)UNITY_MATRIX_V,rel);
                o.pos=mul(UNITY_MATRIX_P,float4(eye,1));
                o.p=a.pos.xyz;
                o.n=UnityObjectToWorldNormal(a.normal);
                o.localN=a.normal;
                o.view=-rel;
                o.rgba=a.rgba;
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float3 n=normalize(i.n), v=normalize(i.view);
                n*=dot(n,v)<0?-1:1;
                float3 r=reflect(-v,n);
                float rim=pow(1-saturate(dot(n,v)),3);
                // The fourth byte is an integer finish ID, independent of albedo.
                int tag=(int)round(255*i.rgba.a);
                float3 base=GammaToLinearSpace(i.rgba.rgb);
                float metal=(tag==2 || tag==7)?1:0;
                float rubber=tag==3?1:0;
                float glass=tag==4?1:0;
                float3 l=abs(i.localN);
                float2 uv=l.y>.69?i.p.xz:l.x>l.z?i.p.zy:i.p.xy;
                float3 grain=tex2D(_Wear,uv*3.6).rgb;
                float tool=tex2D(_Wear,uv*float2(1.25,15)).b-.5;
                float polish=saturate(.23+metal*.55+glass*.71-rubber*.23+tool*.11);
                // Soft strip reflections in the station's blue and warm-white light.
                float top=saturate(.52+.48*n.y);
                float3 hemi=lerp(float3(.20,.16,.15),float3(.72,.88,.94),top);
                float key=saturate(dot(n,normalize(float3(-.6,.86,-.43))));
                float3 lighting=hemi*(.53+.28*key)+float3(.19,.16,.12)*key;
                float band=abs(r.y-.63+.087*r.x+.043*tool);
                float rect=1-smoothstep(.027,.08+.23*(1-polish),band);
                float bevel=pow(saturate(dot(r,normalize(float3(.48,.23,.82)))),26);
                float3 env=float3(.57,.84,1)*(.064+rect*.97+.77*bevel);
                env+=float3(1,.8,.54)*(.62*smoothstep(.75,.96,-r.x)+.32*(1-smoothstep(.02,.12,abs(r.y+.34))));
                float3 reflectance=lerp(float3(.10,.115,.13),.16+base*.77,metal);
                float3 rgb=base*lighting*(.91+.19*grain.g+tool*.19);
                rgb+=env*(reflectance*polish+rim*(.10+.34*polish))*(1+tool*.31);
                rgb+=rim*float3(.043,.083,.09)*(1-rubber*.81);
                if(tag==6) rgb=base*.89;
                if(tag==1 || tag==5)
                {
                    float3 hot=lerp(base,float3(1,.058,.011),_InstrumentSearch*(tag==5?.85:.23));
                    rgb=hot*(.14+_InstrumentPower*1.82)+.12*_InstrumentPower*hot.g;
                }
                // Spill follows the moving bar on the ticket. No camera-space overlay.
                float dz=abs(i.p.z-_ScanZ);
                rgb+=float3(.038,.75,1)*(.56*exp2(-dz*136)+.66*(1-smoothstep(.00055,.002,dz)))*
                     (1-smoothstep(.071,.086,abs(i.p.x-.009)))*smoothstep(.055,.078,i.p.y);
                rgb+=float3(.18,.018,.005)*_InstrumentSearch*(rim+.12);
                return float4(rgb,1);
            }
            ENDCG
        }
    }
}
