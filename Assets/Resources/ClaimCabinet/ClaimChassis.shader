Shader "FYP/Metro/Claim cabinet"
{
    Properties
    {
        _MainTex ("Chassis paint", 2D) = "black" {}
        _EmissionMap ("Optical parts", 2D) = "black" {}
        _MetallicGlossMap ("Metallic / smoothness", 2D) = "black" {}
        _Restored ("Restored", Float) = 0
        _RepairedAt ("Contact time", Float) = 0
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

            sampler2D _MainTex, _EmissionMap, _MetallicGlossMap;
            float _Restored, _RepairedAt, _R03Lamp, _R03Alert;

            struct inputVertex
            {
                float4 p : POSITION;
                float3 n : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct surface
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 local : TEXCOORD3;
            };

            surface vert(inputVertex i)
            {
                surface o;
                o.local = i.p.xyz;
                // Bend only the neck. Detached hand vertices are in wrist space.
                float rise = _Restored * smoothstep(.09, .79, _Time.y - _RepairedAt);
                float pitch = -.47 * (1 - rise) * smoothstep(1.765, 1.85, i.p.y);
                float s, c;
                sincos(pitch, s, c);
                float2x2 swivel = float2x2(c, -s, s, c);
                float2 joint = float2(1.773, .04);
                i.p.yz = joint + mul(swivel, i.p.yz - joint);
                i.n.yz = mul(swivel, i.n.yz);
                o.normal = UnityObjectToWorldNormal(i.n);
                // The 03 platform is 25 km from the origin. Keep local detail in view space.
                float3 eye = unity_ObjectToWorld._m03_m13_m23 - _WorldSpaceCameraPos;
                eye += mul((float3x3)unity_ObjectToWorld, i.p.xyz);
                o.pos = mul(UNITY_MATRIX_P, float4(mul((float3x3)UNITY_MATRIX_V, eye), 1));
                o.view = -eye;
                o.uv = i.uv;
                return o;
            }

            float4 frag(surface i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(i.view);
                n *= dot(n, v) < 0 ? -1 : 1;
                float3 base = tex2D(_MainTex, i.uv).rgb;
                float4 finish = tex2D(_MetallicGlossMap, i.uv);
                float3 mask = tex2D(_EmissionMap, i.uv).rgb;
                float optic = max(mask.r, max(mask.g, mask.b));
                float3 reflection = reflect(-v, n);
                float rim = pow(1 - saturate(dot(n,v)), 3);
                float key = saturate(dot(n, normalize(float3(-.54, .83, .23))));
                float strip = 1 - smoothstep(.02, .28, abs(reflection.y - .64));
                float metal = .27 + .55 * finish.r;
                float3 light = float3(.15,.23,.26) + float3(.55,.69,.63)*key;
                float3 rgb = base * light + float3(.22, .35, .37) *
                    (rim * .39 + (strip * finish.a + key * .12) * metal);
                rgb += float3(.41,.18,.093)*pow(saturate(-n.z), 5)*finish.a;
                float torch = smoothstep(.897,.979,dot(v, UNITY_MATRIX_V[2].xyz));
                rgb += _R03Lamp * base * torch * saturate(dot(n,v)) * 2 / (1 + dot(i.view,i.view)*.174);
                rgb *= 1 - _R03Alert*.25;
                // Dull optics before the repair. The cylinder and its housing share the original UVs.
                rgb *= 1 - saturate(optic*2) * (1 - _Restored)*.85;
                float power = _Restored * (.94 + .06*sin(_Time.y*3.9));
                rgb += float3(.17, 1.49, 1.57)*power*optic;
                float lens = distance(i.local.xy, float2(.063, 1.903));
                rgb += float3(.056,.76,.84)*power*(1-smoothstep(.017,.115,lens))*
                    (1-smoothstep(-.104,-.045,i.local.z));
                return float4(rgb,1);
            }
            ENDCG
        }
    }
}
