#ifndef FYP_METRO_PLATE_INK_INCLUDED
#define FYP_METRO_PLATE_INK_INCLUDED

float4 _MainTex_TexelSize;

// Integrate a small box around close lettering. The minimum footprint
// damps single-texel strokes during a pan. Farther away, four trilinear
// samples cover the projected pixel without bleeding into the next tile.
half3 PlateInk(float2 uv, float2 low, float2 cell, float2 gx, float2 gy, float minWidth)
{
    float2 size = _MainTex_TexelSize.zw;
    float2 x = gx * size, y = gy * size;
    float2 span = abs(x)+abs(y), w = clamp(span*1.17,minWidth,2.);
    float2 p = uv*size, q = floor(p)+.5;
    float2 left  = q - 2.*saturate((.5*w-.5 + q-p)/w);
    float2 right = q + 2.*saturate((.5*w-.5 + p-q)/w);
    float2 center = .5*(left+right);
    float2 radius = .5*(right-left);
    float t = smoothstep(1.75,3.,max(span.x,span.y));
    float2 a = lerp(float2(radius.x,0),x*.25,t);
    float2 b = lerp(float2(0,radius.y),y*.25,t);
    p = lerp(center,p,t);
    float d = .5*log2(max(4.,max(dot(x,x),dot(y,y))))-1.;
    float mip = min(t*(d+.25),max(0.,log2(min(size.x*cell.x,size.y*cell.y))-1.));
    // Allow for the larger of the two bilinear footprints at a fractional mip.
    float pad = exp2(mip);
    float2 lo = low*size+pad, hi = (low+cell)*size-pad;
    float2 unit = _MainTex_TexelSize.xy;
    half3 ink = tex2Dlod(_MainTex,float4(clamp(p-a-b,lo,hi)*unit,0,mip)).rgb;
    ink += tex2Dlod(_MainTex,float4(clamp(p-a+b,lo,hi)*unit,0,mip)).rgb;
    ink += tex2Dlod(_MainTex,float4(clamp(p+a-b,lo,hi)*unit,0,mip)).rgb;
    ink += tex2Dlod(_MainTex,float4(clamp(p+a+b,lo,hi)*unit,0,mip)).rgb;
    return ink*.25;
}

half3 PlateInk(float2 uv, float2 low, float2 cell, float2 gx, float2 gy)
{
    return PlateInk(uv, low, cell, gx, gy, 1.32);
}

// The distant print remains on _MainTex. A bound close-up sheet takes over
// once a screen pixel covers less than one texel of the original 256x128 tile.
sampler2D _SignPrint;
float4 _SignPrint_TexelSize;

float SignWeight(float2 dx, float2 dy)
{
    float2 size = float2(256,128);
    float span = max(length(dx*size),length(dy*size));
    return _SignPrint_TexelSize.z > 256 ? 1.-smoothstep(.58,1.06,span) : 0.;
}

// Work in the local printed rectangle. Size the guard band for the projected
// pixel so even near the edge the trilinear taps cannot pick up the next sign.
half3 SignPrint(float2 local, float2 dx, float2 dy, float2 low, float2 size)
{
    float2 pad = max(_SignPrint_TexelSize.xy/size, 2.*(abs(dx)+abs(dy)));
    float2 uv = low+clamp(local,pad,1.-pad)*size;
    float2 x = dx*size, y = dy*size;
    // A subpixel step between samples is too narrow on moving, high-contrast
    // strokes. Match the bridge plate's two-pixel footprint when very close.
    float2 a = (x+y)*.84, b = (x-y)*.84;
    x *= 1.76;
    y *= 1.76;
    half3 col = tex2Dgrad(_SignPrint,uv-a,x,y).rgb;
    col += tex2Dgrad(_SignPrint,uv+a,x,y).rgb;
    col += tex2Dgrad(_SignPrint,uv-b,x,y).rgb;
    col += tex2Dgrad(_SignPrint,uv+b,x,y).rgb;
    return col*.25;
}

// ServiceSigns.png matches WORDS and MARKS in MetroReverse/plates.py.
// The first 13 cells carry full text. The final three each carry 16 badges.
half3 ServicePrint(float id, float2 local, float2 dx, float2 dy)
{
    bool badge = (id>=8 && id<40) || id==43 || id>=47;
    float mark = id<40 ? id-8 : id==43 ? 44 : id<49 ? id-2 : id-17;
    float slot = badge ? 13+floor(mark/16) :
                 id<5 ? id : id<8 ? id-1 : id<43 ? id-33 : id-34;
    float2 low = float2(fmod(slot,4),3-floor(slot/4))*.25;
    float2 size = float2(.25,.25);
    if (badge)
    {
        size *= .25;
        low += float2(fmod(mark,4),3-fmod(floor(mark/4),4))*size;
    }
    return SignPrint(local,dx,dy,low,size);
}

#endif
