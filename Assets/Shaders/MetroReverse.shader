Shader "FYP/Metro/Last service"
{
 Properties {
  _MainTex ("Enamel plates",2D)="white"{}
  [NoScaleOffset] _SignPrint ("Close-up service lettering",2D)="white"{}
  _Wear ("Dust, rust, aggregate",2D)="gray"{}
  [NoScaleOffset] _RelayPlate ("Relay plate detail",2D)="white"{}
  _Surface ("Surface endpoint",Float)=0
  _Pane ("Glass",Float)=0
  [Enum(Off,0,On,1)] _Depth ("Z Write",Float)=1
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Cull Off ZWrite [_Depth] Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Wear,_RelayPlate;
   float4 _RelayPlate_TexelSize;
   float _Pane,_Surface,_R03Alert,_R03Lamp;
   float4 _R03Head, _R03Aim;
   struct input {float4 vertex:POSITION;float3 normal:NORMAL;float4 col:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 col:COLOR;float2 uv:TEXCOORD2;float3 view:TEXCOORD3;};
   v2f vert(input i){
    v2f o;
    // Keep the vertex and the procedural pattern in station coordinates.
    // At world X = -25000, interpolating world space loses millimetre details.
    float3 origin=unity_ObjectToWorld._m03_m13_m23;
    float3 offset=mul((float3x3)unity_ObjectToWorld,i.vertex.xyz);
    float3 station=_Surface>.5?float3(-19,99,124):float3(-25000,0,0);
    o.p=(origin-station)+offset;
    float3 rel=(origin-_WorldSpaceCameraPos)+offset;
    o.view=-rel;
    o.pos=mul(UNITY_MATRIX_P,float4(mul((float3x3)UNITY_MATRIX_V,rel),1));
    o.n=UnityObjectToWorldNormal(i.normal);
    o.col=i.col;o.uv=i.uv;return o;
   }
   float d2(float3 v){return dot(v,v);}
   float rect(float2 v,float2 b){return length(max(abs(v)-b,0));}
   float3 pool(float3 delta,float3 N,float3 V,float3 hue,float rough){
    float d=d2(delta);float3 L=delta*rsqrt(.001+d);
    float3 H=normalize(L+V);
    float spec=pow(saturate(dot(H,N)),lerp(130,32,rough));
    return hue*(.17+saturate(dot(N,L))+spec*.94)/(2+d*.36);
   }
   #include "MetroPlateInk.cginc"
   float4 frag(v2f i):SV_Target{
    float2 dx=ddx(i.uv), dy=ddy(i.uv);
    float3 p=i.p;
    float3 v=i.view;
    float dist=length(v);v/=max(dist,.01);
    float3 n=normalize(i.n);n*=dot(v,n)<0?-1:1;
    float3 a=abs(n);float2 uv=a.y>.69?p.xz:a.x>a.z?p.zy:p.xy;
    if(_Surface>.5)uv=p.zy;
    float tag=round(i.col.a*255);
    float3 col=i.col.rgb;
    float3 m=tex2D(_Wear,uv*.359).rgb;
    float3 f=tex2D(_Wear,uv*.097).rgb;
    float3 g=tex2D(_Wear,uv*float2(.69,.084)).rgb;
    float flr=tag==3?1:0;
    float grain=m.r-.5;
    float alpha=1;
    float3 add=0;
    float3 c1=float3(.38,1.06,.94),c2=float3(.68,.36,.97);
    // Keep the warning local to the lamps. The whole hall stays readable during pursuit.
    float alertWave=sin(_Time.y*4.2);
    float pulse=_R03Alert*(.52+.11*alertWave);
    float hall=p.z<21?1:0;
    float lz=hall>.5?3:23;
    float row=round((p.z-lz)/6);
    float dz=lz+row*6-p.z;
    float3 tint=lerp(c1,c2,(fmod(abs(row),3)==2 && (hall<.5 ||p.x>3)));
    float3 lamp=float3((hall>.5?(p.x<-2?-5.1:p.x>3.2?5.1:1.25):p.x<-4?-7.07:2.26)-p.x,(hall>.5?4.26:p.x<-4?6.27:3.27)-p.y,dz);
    float3 h=float3(-2,2.66,6.36)-p;
    float3 amb=float3(.063,.083,.103)*(.91+.29*n.y);
    float3 lit=amb+pool(lamp,n,v,tint,m.g)*1.57
      +pool(float3(lamp.xy,dz-sign(dz)*6),n,v,c1,m.g)*.95
      +pool(h,n,v,float3(1,.79,.51),m.g)*2.93
      +pool(float3(-8.28-p.x,2.42-p.y,dz+2.66),n,v,c1,m.g)*.98;
    if(_Surface>.5)lit=float3(.61,.71,.73);
    float ao=1;
    if(tag==2||tag==3){
        float2 grid=uv*(tag==2?3.9:1.78);
        float2 edge=.5-abs(frac(grid)-.5);
        float e=min(edge.x,edge.y);
        float aa=max(fwidth(grid.x),fwidth(grid.y));
        float border=smoothstep(.006,.014+min(.02,aa*.25),e);
        float variation=frac(sin(dot(floor(grid),float2(78.233,34.29)))*2352.11);
        col*=lerp(1,(.84+.26*variation)*(.38+.62*border+ .15*(1-smoothstep(.009,.027,e))),saturate(1-aa*3));
    }
    if(tag<10){
        float stain=smoothstep(.573,.786,m.g*.42+g.g*.39+f.g*.21+.14*grain);
        col*=.74+.26*f.g+.19*m.b+grain*.34-.23*stain;
        if(tag==4||tag==0){
            float chip=smoothstep(.675,.748,m.b*.56+g.g*.25+f.g*.19+grain*.18);
            col=lerp(col,float3(.43,.254,.145),chip*.87);
        }
        if(a.y<.6)ao*=.28+.72*smoothstep(-.02,.83,p.y);
    }
    if(flr>.5){
        float occ=min(rect(p.xz-float2(-2,8.12),float2(2.28,2.18)),rect(p.xz-float2(3.92,10),float2(1.7,.44)));
        occ=min(occ,rect(p.xz-float2(3.57,6.42),float2(.73,.49)));
        occ=min(occ,rect(p.xz-float2(-2.17,17.56),float2(3.09,1.79)));
        occ=min(occ,rect(float2(p.x-(hall>.5?sign(p.x)*6.15:3.57),dz),float2(.42,.43)));
        ao*=.31+.69*smoothstep(0,.74,occ);
        float wet=saturate(.35+f.g*.82-m.g*.56+grain*.34);
        float2 refl=lamp.xz - v.xz*lamp.y/max(v.y,.12);
        // Broken reflections in standing water. Select the nearest virtual strip light along the row.
        refl.y=frac(refl.y/6+.5)*6-3;
        refl.x+=.39*(m.b-.5)+.4*grain;
        float shine=exp(-abs(refl.x)*2.3-abs(refl.y)*.56);
        add+=tint*wet*(.012+.55*shine)*(.51+m.r);
        add+=float3(.23,.18,.11)*exp(-abs(p.x+2)*1.06-abs(p.z-4.31)*1.1)*wet;
        col*=.77+.42*m.r;
    }
    UNITY_BRANCH
    if(tag>=10){
        float id=tag-10;
        float2 xy=float2(fmod(id,8),7-floor(id/8));
        float2 cell=float2(.125,.125);
        // The backlit kiosk (0) and the small relay board (4) use high-contrast lettering.
        // The relay board is also read diagonally from across the footbridge.
        float minWidth=(id==0||id==4)?1.76:1.32;
        float gradScale=(.984/8)*(id==4?1.25:1.);
        float detail=(id==4 || id>60) ? 0. : SignWeight(dx*.984,dy*.984);
        float2 local=lerp(.008,.992,i.uv);
        UNITY_BRANCH
        if(detail<1.) col=PlateInk((xy+local)*cell,xy*cell,cell,dx*gradScale,dy*gradScale,minWidth);
        UNITY_BRANCH
        if(detail>0.){
            col=lerp(col,ServicePrint(id,local,dx*.984,dy*.984),detail);
            m.r=lerp(m.r,.5,detail*.72);
        }
        // The bridge's existing single-sheet print has its own oblique filter.
        UNITY_BRANCH
        if(id==4 && _RelayPlate_TexelSize.z>256){
            float2 tilePixels=_MainTex_TexelSize.zw*(.984/8);
            float span=max(length(dx*tilePixels),length(dy*tilePixels));
            detail=1.-smoothstep(.58,1.06,span);
            float2 printUV=lerp(.008,.992,i.uv);
            // Filter the fine print on a screen-space footprint, also at oblique angles.
            float2 du=dx*1.04, dv=dy*1.04;
            float2 gx=dx*1.88, gy=dy*1.88;
            half3 crisp=tex2Dgrad(_RelayPlate,printUV-du-dv,gx,gy).rgb;
            crisp+=tex2Dgrad(_RelayPlate,printUV+du-dv,gx,gy).rgb;
            crisp+=tex2Dgrad(_RelayPlate,printUV-du+dv,gx,gy).rgb;
            crisp+=tex2Dgrad(_RelayPlate,printUV+du+dv,gx,gy).rgb;
            col=lerp(col,crisp*.25,detail);
            m.r=lerp(m.r,.5,detail*.72);
        }
        col=sqrt(max(.0001,col))*(.93+.12*m.r);
        lit+=id==0?float3(.62,.74,.66):.26;
        if(id==0)col*=.98+.028*cos(i.uv.x*310)*(1.-smoothstep(.9,3.14159,(abs(dx.x)+abs(dy.x))*310.));
    }
    float3 rgb=col*col*lit*ao+add*ao;
    if(tag==1)rgb=col*col*(1.16+grain*.21);
    if(tag==5){
        float k=pow(1-saturate(dot(n,v)),3);
        float bands=pow(saturate(sin(dot(uv,float2(8.6,1.57))+v.x*3)),28);
        rgb=float3(.14,.29,.28)+bands*.29;
        alpha=.018+.059*g.g+.29*k+.063*bands;
    }
    if(_Surface<.5){
        float cone=smoothstep(.897,.979,dot(v,UNITY_MATRIX_V[2].xyz));
        rgb+=_R03Lamp*col*col*saturate(dot(n,v))*cone*3.6/(1+.174*dist*dist);
        float mist=1-exp(-max(0,dist-3)*.026);
        float3 fog=lerp(float3(.012,.024,.032),float3(.043,.028,.064),saturate((p.z-21)*.041));
        // Inspection lamp hits only surfaces before the first obstacle.
        if(_R03Head.w>0){
            float3 away=p-_R03Head.xyz;
            float len=length(away);
            float ca=dot(away,_R03Aim.xyz)/max(len,.01);
            float fall=saturate(1-len/(_R03Head.w+.32));
            rgb+=float3(1,.73,.41)*smoothstep(.86,.972,ca)*fall*(.42+col*.62);
            float facing=pow(saturate(dot(v,_R03Aim.xyz)),9);
            rgb+=float3(1,.82,.56)*facing*exp(-d2(away)*1.55)*1.35;
        }
        float attenuation=lerp(.59,.98,saturate(1.65/(1+d2(h)*.15)));
        if(tag!=1 && tag<10)rgb*=attenuation*(.78+.32*f.g);
        if(flr>.5)rgb+=add*.34;
        if(p.y<.15 && p.z>21)rgb*=.68+.31*saturate(abs(p.x+.5)*.57+abs(p.z-30)*.23);
        rgb=lerp(rgb,fog,mist);
        rgb+=tint*.067*exp(-d2(lamp)*.644);
        rgb*=1-pulse*.43;
        rgb.r+=_R03Alert*(.037+.012*alertWave)/(1+abs(dz));
        rgb.r+=_R03Alert*(.027+.024*alertWave)*exp(-d2(lamp)*.644);
    }
    return float4(max(0,rgb),alpha);
   }
   ENDCG
  }
 }
}
