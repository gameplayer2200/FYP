using UnityEngine;

public sealed partial class NightTrainArt
{
    void PassengerSaloon()
    {
        // The return switch and the notice live on the flat centre panel.
        Box(0,1.34f,-.067f,3.39f,2.68f,.134f,blue);
        Box(0,2.49f,.051f,1.97f,.301f,.081f,rubber);
        Plate(new Vector3(0,2.49f,.104f),-X,.754f,.23f,42);
        foreach(int s in Sides) {
            Box(s*1.244f,1.15f,.044f,.674f,2.30f,.081f,jade);
            Box(s*1.23f,1.39f,.087f,.517f,1.341f,.053f,graphite);
            Box(s*.738f,2.49f,.104f,.469f,.04f,.022f,cyan);
            for(int i=0;i<9;i++) Box(s*1.235f,.145f+i*.047f,.093f,.547f,.024f,.028f,iron);
            Pipe(new Vector3(s*.867f,2.216f,.42f),new Vector3(s*.867f,2.216f,11.58f),.025f,steel);

            foreach(float row in new[]{3.425f,8.575f}) {
                Solid(s*1.369f,.457f,row,.609f,.914f,2.63f);
                foreach(int end in Sides) {
                    float z=row+end*1.297f;
                    var foot=new Vector3(s*1.036f,.011f,z);
                    var waist=new Vector3(s*1.036f,1.38f,z);
                    var hook=new Vector3(s*.867f,1.82f,z);
                    var anchor=new Vector3(s*.867f,2.523f,z);
                    Pipe(foot,waist,.023f,steel);
                    Pipe(waist,hook,.023f,steel);
                    Pipe(hook,anchor,.023f,steel);
                    Pipe(foot,foot+Y*.076f,.057f,iron);
                    Pipe(waist-Y*.355f,waist,.026f,jade);
                    Pipe(anchor-Y*.078f,anchor,.05f,iron);
                    Pipe(hook+Y*.337f,hook+Y*.447f,.041f,brass);
                    Solid(s*1.036f,1.01f,z,.058f,2.02f,.057f);
                }
                // Cover the station bench's repeated 01–04 seat punches on the
                // second row. The puzzle reads 02, 04 and 06 in the west aisle.
                if (row>6) {
                    for (int i=0;i<4;i++) {
                        float z=row+(i-1.5f)*.65f;
                        Box(1.49f*s,.783f,z,.034f,.106f,.291f,graphite);
                        Plate(new Vector3(1.469f*s,.783f,z),-Z*s,.166f,.087f,12+i);
                        Box(1.096f*s,.44f,z,.014f,.04f,.119f,brass);
                        Plate(new Vector3(1.086f*s,.44f,z),-Z*s,.064f,.033f,12+i);
                    }
                }
                RouteStrip(s,row);
            }

            // Dark canvas straps, brass buckles and moulded triangular grips.
            for(int i=0;i<14;i++) {
                float z=.914f+i*.782f;
                if (i==5 || i==8) continue;
                float x=s*.866f;
                var hub=new Vector3(x,1.98f,z);
                Box(x,2.101f,z,.022f,.239f,.059f,rubber);
                Pipe(new Vector3(x,2.216f,z-.04f),new Vector3(x,2.216f,z+.04f),.038f,jade);
                Box(x,2.039f,z,.033f,.051f,.068f,brass);
                var grip=hub-Y*.153f;
                Pipe(hub,grip-Z*.082f,.015f,ivory);
                Pipe(hub,grip+Z*.082f,.015f,ivory);
                Pipe(grip-Z*.091f,grip+Z*.091f,.022f,ivory);
                Pipe(grip-Z*.073f,grip+Z*.073f,.024f,jade);
            }
        }
    }

    void RouteStrip(int s,float z)
    {
        Box(1.551f*s,2.269f,z,.086f,.265f,2.412f,iron);
        Box(1.505f*s,2.269f,z,.021f,.217f,2.357f,rubber);
        var p=new Vector3(s*1.487f,2.27f,z);
        Face(p,Z*.769f,Y*.009f,jade);
        for(int i=-3;i<=3;i++) {
            var q=p+Z*(i*.252f);
            Pipe(q,q-X*(s*.014f),.042f, i==-1 ? cyan : steel,12);
            Pipe(q-X*(s*.014f),q-X*(s*.02f),.018f,graphite);
        }
        Plate(p+Z*(s*.982f),-Z*s,.252f,.134f,2);
        Plate(p-Z*(s*.982f),-Z*s,.252f,.134f,43);
    }

    void Baggage()
    {
        foreach(int s in Sides) {
            // Three shelves at toe, belt and eye height. Only the three west
            // suitcases on the uninterrupted 0.72 m shelf are interactive.
            Solid(s*1.305f,1.083f,18,.759f,2.166f,9.35f);
            for(int i=0;i<=3;i++) {
                float z=13.5f+i*3;
                foreach(float x in new[]{.979f,1.567f}) {
                    Box(s*x,1.249f,z,.067f,2.492f,.096f,iron);
                    Box(s*x,.151f,z,.115f,.302f,.153f,graphite);
                    Box(s*x,1.7f,z,.077f,.318f,.103f,orange);
                    for(int j=1;j<=3;j++)
                        Box(s*x,1.575f+j*.062f,z,.084f,.032f,.114f,graphite);
                }
                for(int j=0;j<3;j++) {
                    var foot=new Vector3(.965f*s,j*.735f+.157f,z);
                    Bar(foot,foot+new Vector3(.603f*s,.469f,0),.038f,.048f,steel);
                }
            }
            foreach(float top in new[]{.117f,.72f,1.461f,2.193f}) {
                Box(1.282f*s,top-.052f,18,.658f,.093f,9.20f,graphite);
                Box(1.281f*s,top-.009f,18,.67f,.018f,9.196f,iron);
                Box(.953f*s,top-.043f,18,.059f,.075f,9.226f,steel);
                Box(.919f*s,top-.048f,18,.016f,.039f,9.019f,jade);
            }
            for(int bay=0;bay<3;bay++) {
                float z=15+bay*3;
                Box(1.172f*s,2.298f,z,.508f,.148f,2.861f,blue);
                Box(.906f*s,2.298f,z,.026f,.181f,.561f,rubber);
                Plate(new Vector3(.887f*s,2.299f,z),-Z*s,.344f,.155f,9+bay*2);
                foreach(int end in Sides) Box(.908f*s,2.29f,z+.816f*end,.024f,.043f,.85f,warm);
                Box(s*1.094f,1.389f,z,.101f,.03f,1.247f,s<0 ? warm : iron);
                // The right rack is lashed shut and carries no interaction markers.
                if (s>0) {
                    for(int j=-1;j<=1;j++)
                        Parcel(s,.72f,z+j*.826f,.742f,.452f+.063f*((bay+j+1)%3),j+bay+1);
                    foreach(int end in Sides) {
                        var start=new Vector3(.903f,.74f,z+1.393f*end);
                        Bar(start,start+new Vector3(0,.60f,-2.786f*end),.043f,.018f,orange);
                    }
                }
                // Scuffed crates beneath the playable shelf and strapped luggage overhead.
                for (int j=0;j<3;j++) {
                    float u=z-.89f+.889f*j;
                    int seed=bay*3+j+(s>0 ? 1 : 0);
                    if (seed%4!=2) Parcel(s,.117f,u,.835f,.347f+.052f*(seed%3),seed);
                    if (seed%3!=1 || s>0) Parcel(s,1.461f,u,.761f,.424f+.079f*(seed%2),seed+1);
                }
                Pipe(new Vector3(s*.94f,1.654f,z-1.5f),new Vector3(s*.94f,1.654f,z+1.5f),.023f,steel);
            }
        }
    }

    void Parcel(int side,float floor,float z,float width,float height,int id)
    {
        var shell=id%4==0 ? Paint(0x765040) : id%4==1 ? Paint(0x847054) :
            id%4==2 ? Paint(0x4E5C55) : Paint(0x6B4035);
        float x=side*1.285f, y=floor+height*.5f;
        Box(x,y,z,.503f,height,width,shell);
        Box(x,y+.244f*height,z,.519f,.021f,width+.013f,graphite);
        foreach(int s in Sides) {
            float u=z+s*width*.294f;
            Box(x,y,u,.528f,height+.012f,.048f,rubber);
            Box(side*1.017f,y+.069f,u,.023f,.062f,.071f,brass);
            Box(x,floor+height+.025f,z+s*.107f,.045f,.054f,.026f,brass);
        }
        Box(x,floor+height+.056f,z,.049f,.025f,.256f,graphite);
        if (id%3!=0) return;
        var p=new Vector3(1.024f*side,y-.029f,z);
        Face(p,Z*.083f,Y*.052f,ivory);
        for(int i=-2;i<=2;i++) Face(p-X*(.003f*side)+Y*(i*.014f),Z*.056f,Y*.003f,iron);
    }

    void Cab()
    {
        // Raised motor cabinets, overhead looms, then a clear apron facing the windscreen.
        foreach(int s in Sides) {
            Solid(1.356f*s,1.079f,27.73f,.58f,2.158f,5.87f);
            for(int i=0;i<4;i++) {
                float z=25.644f+i*1.393f;
                Box(1.334f*s,1.11f,z,.512f,2.192f,1.37f,iron);
                Box(1.063f*s,1.127f,z,.044f,2.086f,1.273f,blue);
                Box(1.028f*s,1.482f,z,.031f,.967f,1.118f,graphite);
                for(int j=0;j<9;j++)
                    Box(1.027f*s,.26f+j*.065f,z,.052f,.029f,1.032f,iron);
                if ((i+s+1)%3==0) {
                    Plate(new Vector3(s*1.004f,1.712f,z),-Z*s,.82f,.36f,i==0 ? 5 : 41);
                    for(int j=0;j<5;j++)
                        Box(1.006f*s,1.147f+j*.039f,z,.018f,.021f,.797f,iron);
                } else {
                    foreach(int end in Sides)
                        Dial(s,1.61f,z+.258f*end,(end+i)*.69f);
                    for(int j=0;j<6;j++) {
                        float key=z-.418f+j*.167f;
                        Box(1.003f*s,1.239f,key,.029f,.159f,.107f,steel);
                        Box(.981f*s,1.234f,key,.03f,.104f,.077f,rubber);
                        Box(.962f*s,1.247f,key,.017f,.025f,.059f,j==i ? red : jade);
                    }
                }
                Pipe(new Vector3(1.048f*s,.9f,z+.471f),new Vector3(.943f*s,.9f,z+.471f),.027f,brass);
                Pipe(new Vector3(.95f*s,.72f,z+.471f),new Vector3(.95f*s,.938f,z+.471f),.025f,steel);
            }
            for(int i=0;i<4;i++) {
                float y=2.268f+i*.068f;
                float x=s*(1.279f-.073f*i);
                Pipe(new Vector3(x,y,24.26f),new Vector3(x,y,35.83f),.037f,i==1 ? orange : iron);
                for(int j=0;j<6;j++)
                    Pipe(new Vector3(x,y,25.48f+j*1.98f),new Vector3(x,y,25.545f+j*1.98f),.049f,steel);
            }
            Box(s*1.417f,1.448f,33.04f,.206f,.309f,.611f,graphite);
            Box(s*1.305f,1.45f,33.04f,.046f,.223f,.488f,jade);
            Plate(new Vector3(1.278f*s,1.45f,33.04f),-Z*s,.374f,.192f,43);
        }
        // Cab bridge. Leave the central 1.70 m at y > 0.98 clear for the three controls.
        Solid(0,.49f,35.369f,3.17f,.98f,1.139f);
        Box(0,.458f,35.49f,3.142f,.916f,1.013f,blue);
        Box(0,.92f,35.393f,3.192f,.12f,1.192f,iron);
        Box(0,.903f,34.779f,3.201f,.089f,.047f,rubber);
        Box(0,.817f,34.982f,3.043f,.027f,.055f,cyan);
        Box(0,1.31f,36.069f,3.341f,2.643f,.138f,graphite);
        Box(0,1.786f,35.991f,3.128f,1.42f,.021f,iron);
        Face(new Vector3(0,1.776f,35.977f),X*1.502f,Y*.657f,tunnel);
        Box(0,2.505f,35.912f,3.01f,.157f,.145f,rubber);
        Box(0,1.061f,35.926f,3.06f,.105f,.103f,blue);
        foreach(int s in Sides) {
            Box(1.211f*s,.634f,34.922f,.642f,.406f,.129f,jade);
            for(int j=0;j<5;j++)
                Box(1.21f*s,.509f+.058f*j,34.854f,.506f,.024f,.025f,graphite);
            Box(s*.972f,1.775f,35.937f,.067f,1.361f,.076f,steel);
            var wiper=new Vector3(s*1.349f,1.13f,35.887f);
            var tip=new Vector3(s*1.048f,1.399f,35.869f);
            Bar(wiper,tip,.021f,.025f,iron);
            Bar(tip-Y*.219f,tip+Y*.589f-X*(.106f*s),.034f,.022f,rubber);
            // Two banks of indicator keys flank the interactive controls.
            Box(1.228f*s,1.031f,35.312f,.598f,.12f,.756f,graphite);
            for(int i=0;i<5;i++)
            for(int j=0;j<3;j++) {
                float x=s*(1.004f+.112f*i),z=35.074f+.162f*j;
                Box(x,1.119f,z,.088f,.07f,.109f,iron);
                Box(x,1.156f,z,.067f,.011f,.071f,(j+i)%4==0 ? (j==1 ? red : cyan) : rubber);
            }
        }
    }

    void Dial(int s,float y,float z,float angle)
    {
        var a=new Vector3(1.023f*s,y,z);
        var n=-s*X;
        Pipe(a,a+.024f*n,.205f,brass,24);
        Pipe(a+.024f*n,a+.047f*n,.179f,rubber,24);
        var p=a+.049f*n;
        for(int i=-6;i<=6;i++) {
            var dir=Y*Mathf.Cos(i*.312f)+Z*Mathf.Sin(i*.312f);
            Bar(p+dir*.122f,p+dir*.157f,.01f,.009f,i>3 ? red : ivory);
        }
        var needle=p+.015f*n;
        Bar(needle,needle+.134f*(Y*Mathf.Cos(angle)+Z*Mathf.Sin(angle)),.013f,.013f,cyan);
        Pipe(p-.01f*n,p+.028f*n,.046f,iron);
    }
}
