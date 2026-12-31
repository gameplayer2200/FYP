using UnityEngine;

public sealed partial class NightTrainArt
{
    // One 12 m bay. Both the roof and the running gear stay inside the end
    // stops and the narrow gap between the platform and the east columns.
    void Shell(int car)
    {
        float mid=car*12+6;
        var line=car==0 ? jade : car==1 ? orange : blue;
        var light=car==0 ? cyan : car==1 ? warm : violet;
        Box(0,-.12f,mid,3.39f,.24f,11.99f,deck);
        Box(0,2.74f,mid,3.15f,.12f,11.99f,porcelain);
        Box(0,2.815f,mid,2.31f,.085f,11.88f,blue);
        Box(0,2.656f,mid,.54f,.06f,11.83f,iron);
        Box(0,-.315f,mid,2.72f,.15f,11.78f,graphite);
        foreach (int s in Sides) {
            // Faceted roof shoulder, rain gutter, traction sill and floor guide.
            Block(new Vector3(s*1.51f,2.584f,mid),new Vector3(s*.195f,-.151f,0),
                new Vector3(.038f,s*.05f,0),Z*5.99f,iron);
            Box(1.681f*s,2.475f,mid,.105f,.115f,11.87f,graphite);
            Box(1.665f*s,-.113f,mid,.146f,.232f,11.91f,iron);
            Box(1.734f*s,-.081f,mid,.018f,.043f,11.78f,steel);
            Face(new Vector3(.835f*s,.003f,mid),X*.022f,Z*5.78f,line);
            Face(new Vector3(.787f*s,.003f,mid),X*.005f,Z*5.78f,ivory);
            // Interior luminous rails have service gaps at every structural rib.
            Box(s*1.118f,2.645f,mid,.18f,.086f,11.88f,blue);
            Box(s*1.023f,2.594f,mid,.035f,.043f,11.85f,steel);
            for(int i=0;i<4;i++) {
                float z=mid-4.5f+i*3;
                Box(s*.75f,2.62f,z,.337f,.119f,2.80f,iron);
                Box(s*.75f,2.547f,z,.293f,.041f,2.71f,rubber);
                Box(s*.75f,2.52f,z,.204f,.028f,2.574f,light);
                Box(s*.75f,2.502f,z,.013f,.014f,2.61f,steel);
                foreach (int end in Sides)
                    Box(s*.75f,2.519f,z+1.295f*end,.277f,.067f,.064f,blue);
                Box(s*.431f,2.633f,z,.21f,.104f,2.866f,graphite);
                for(int v=0;v<3;v++)
                    Box(s*(.356f+.073f*v),2.577f,z,.017f,.025f,2.83f,iron);
            }
            if (car==0) {
                SideDoor(s,mid-4.65f,true);
                SideDoor(s,mid,false);
                SideDoor(s,mid+4.65f,false);
                foreach (int half in Sides) Bay(s,mid+half*2.49f,2.68f,1.014f,line);
                foreach (int end in Sides) Pillar(s,mid+end*5.745f,.45f,line);
                // Wider central stiles on the centre door.
                foreach (int end in Sides) Pillar(s,mid+end*1.01f,.28f,line);
            }
            else {
                foreach(int end in Sides) Pillar(s,mid+end*5.243f,1.19f,line);
                for(int i=-1;i<=1;i++) Bay(s,mid+i*3.1f,3.1f,
                    car==1 || i<0 ? 1.59f : 1.03f,line);
            }
            for(int i=0;i<2;i++) {
                float z=mid+(2*i-1)*3.84f;
                // Cast bolsters and wheel flanges. The wheels rest on the existing rails.
                Box(s*1.2f,-.419f,z,.325f,.27f,2.14f,blue);
                foreach(int axle in Sides) {
                    // A 0.85-wide car transform maps each tread to the 0.782 m half-gauge.
                    // Twenty sides give a vertex at the rail height (-0.771 m).
                    var hub=new Vector3(s*.92f,-.487f,z+.723f*axle);
                    Pipe(hub-X*.113f,hub+X*.113f,.284f,rubber,20);
                    Pipe(hub,hub+X*(.224f*s),.216f,iron,14);
                    Pipe(hub,hub+X*(.446f*s),.091f,steel,10);
                }
            }
            foreach(int end in Sides) {
                float z=mid+end*5.84f;
                Box(s*1.63f,1.32f,z,.14f,2.63f,.32f,jade);
                for(int b=-1;b<=1;b++)
                    Box(s*1.704f,1.32f,z+b*.093f,.053f,2.64f,.055f,rubber);
            }
        }
        for(int i=-5;i<=5;i++) {
            Box(0,2.614f,mid+i,.53f,.035f,.035f,steel);
            Box(0,2.628f,mid+i+.49f,.404f,.033f,.866f,blue);
            if (i%3!=0) continue;
            for(int k=-4;k<=4;k++) Box(0,2.605f,mid+i+.49f+k*.079f,.325f,.02f,.041f,rubber);
        }
        if (car<2) Vestibule(mid+6,car);
    }

    // A continuous coloured waist and three stainless ribs tie together
    // solid stiles, cab panels and the bottom of each window.
    void Sill(int s,float z,float w,Color32 line)
    {
        // Stop the applied strips short of the sill so its cut ends have one finish.
        float trim=w-.028f;
        Box(s*1.691f,.446f,z,.071f,.86f,w-.012f,jade);
        Box(s*1.719f,.725f,z,.033f,.171f,trim,ivory);
        Box(s*1.719f,.575f,z,.034f,.09f,trim,line);
        for(int i=0;i<3;i++) Box(s*1.721f,.129f+i*.076f,z,.033f,.021f,trim,steel);
        Box(s*1.597f,.108f,z,.09f,.204f,w-.012f,graphite);
        Box(s*1.56f,.218f,z,.036f,.033f,trim,steel);
    }

    void Pillar(int s,float z,float w,Color32 line)
    {
        Box(1.654f*s,1.27f,z,.099f,2.54f,w,porcelain);
        Sill(s,z,w,line);
        if (w<1) return;
        Plate(new Vector3(s*1.71f,1.42f,z),Z*s,.734f,.37f,8+(int)(z/12));
        for(int i=0;i<6;i++) Box(1.71f*s,1.87f+i*.059f,z,.036f,.028f,.81f,iron);
    }

    void Bay(int s,float z,float width,float bottom,Color32 line)
    {
        const float top=2.055f;
        float h=top-bottom, y=bottom+h*.5f, w=width-.345f;
        Sill(s,z,width,line);
        Box(s*1.635f,bottom*.5f,z,.1f,bottom,width,porcelain);
        Box(s*1.637f,2.31f,z,.131f,.511f,width,porcelain);
        foreach(int end in Sides) {
            Box(s*1.651f,y,z+end*(width-.17f)*.5f,.14f,h,.175f,porcelain);
            Box(s*1.633f,y,z+end*w*.5f,.158f,h+.11f,.08f,rubber);
            Box(s*1.633f,y+end*h*.5f,z,.159f,.077f,w+.058f,rubber);
            Box(s*1.56f,y,z+end*(w*.5f+.042f),.046f,h+.106f,.026f,steel);
            Box(s*1.56f,y+end*(h*.5f+.044f),z,.046f,.022f,w+.12f,steel);
            foreach(int side in Sides) {
                var corner=new Vector3(s*1.634f,y+side*h*.5f,z+end*w*.5f);
                Bar(corner-Y*(side*.096f),corner-Z*(end*.096f),.156f,.075f,rubber);
            }
        }
        Box(s*1.513f,bottom-.074f,z,.113f,.04f,w+.133f,steel);
        Box(s*1.711f,2.246f,z,.051f,.12f,width-.015f,line);
        Box(s*1.709f,2.151f,z,.05f,.022f,width-.015f,iron);
        Face(new Vector3(s*1.641f,y,z),Z*(w*.5f),Y*(h*.5f),pane);
        // Opening transom, with paired latches.
        Box(s*1.637f,top-.222f,z,.102f,.043f,w,iron);
        foreach (int end in Sides) Box(s*1.566f,top-.224f,z+end*w*.36f,.062f,.046f,.189f,brass);
    }

    void SideDoor(int s,float z,bool first)
    {
        bool boarding=first && s<0;
        float half=Mathf.Abs(z-6)<.1f ? .87f : .82f;
        Box(s*1.654f,.5815f,z,.143f,1.163f,half*2,blue);
        Box(s*1.654f,2.254f,z,.143f,.452f,half*2,blue);
        Box(s*1.654f,1.59f,z,.143f,.88f,half*.388f,blue);
        foreach(int j in Sides)
            Box(s*1.654f,1.59f,z+j*half*.883f,.143f,.88f,half*.234f,blue);
        Box(s*1.633f,2.38f,z,.177f,.284f,half*2-.024f,graphite);
        foreach(int face in Sides) {
            float x=s*(face>0 ? 1.73f : 1.54f);
            var alert=boarding ? cyan : red;
            Box(x,2.346f,z,.019f,.04f,half*1.74f,alert);
            foreach(int j in Sides) {
                float p=z+j*half*.48f;
                Box(x,.581f,p,.013f,1.09f,half*.89f,jade);
                Box(x,2.136f,p,.013f,.165f,half*.89f,jade);
                foreach(int k in Sides) {
                    Box(x,1.59f,p+half*k*.386f,.013f,.93f,half*.137f,jade);
                    Box(x,1.59f,p+half*k*.298f,.02f,.937f,half*.064f,rubber);
                    Box(x,1.59f+.448f*k,p,.02f,.045f,half*.58f,rubber);
                }
                if (face<0) Face(new Vector3(s*1.66f,1.59f,p),Z*(s*half*.29f),Y*.44f,pane);
                for(int k=0;k<5;k++)
                    Face(new Vector3(x+face*s*.012f,.204f+.055f*k,p),Z*(half*.315f),Y*.011f,graphite);
                Box(x,.673f,p,.018f,.121f,half*.86f,ivory);
                Box(x,1.192f,z+j*(half-.044f),.02f,2.075f,.037f,steel);
            }
            Box(x,1.137f,z,.019f,2.22f,.042f,rubber);
        }
        // Station-facing destination panel and carriage number.
        Plate(new Vector3(s*1.742f,2.437f,z),Z*s,.32f,.117f,first ? 2 : 43);
        if (boarding) {
            foreach (int j in Sides) {
                Box(-1.738f,1.32f,z+.771f*j,.018f,1.806f,.041f,cyan);
                Box(-1.74f,.018f,z+.515f*j,.025f,.038f,.365f,cyan);
            }
        }
        else Plate(new Vector3(s*1.747f,.91f,z),Z*s,.441f,.21f,7);
    }

    void Vestibule(float z,int previous)
    {
        // Keep the 1.50 × 2.35 m opening entirely clear. Puzzle owns the door leaves.
        foreach (int s in Sides) {
            Solid(s*1.21f,1.175f,z,.92f,2.35f,.263f);
            Box(s*1.25f,1.175f,z,.838f,2.35f,.253f,blue);
            Box(s*.799f,1.175f,z,.098f,2.35f,.316f,steel);
        }
        Solid(0,2.517f,z,3.39f,.334f,.266f);
        Box(0,2.517f,z,3.32f,.334f,.31f,blue);
        Box(0,.004f,z,1.50f,.008f,.338f,iron);
        for(int i=-2;i<=2;i++) Box(0,.01f,z+.059f*i,1.477f,.006f,.014f,rubber);
        foreach(int face in Sides) {
            float edge=z+face*.172f;
            int number=previous+(face<0 ? 2 : 1);
            Box(0,2.483f,edge,1.54f,.21f,.041f,rubber);
            Plate(new Vector3(0,2.484f,edge+.026f*face),-X*face,.336f,.169f,number+7);
            foreach(int s in Sides) {
                Box(s*.47f,2.489f,edge,.47f,.036f,.047f,number==2 ? warm : cyan);
                Box(s*1.27f,1.19f,edge,.675f,2.25f,.04f,jade);
                Box(s*1.27f,.224f,edge,.658f,.386f,.058f,iron);
                for(int k=0;k<7;k++)
                    Box(s*1.27f,1.863f+k*.046f,edge,.532f,.023f,.061f,graphite);
                Box(s*.829f,1.18f,edge,.076f,2.338f,.054f,graphite);
                for(int k=0;k<12;k++) {
                    var a=new Vector3(s*.8f,.128f+k*.186f,edge+face*.03f);
                    Bar(a,a+new Vector3(s*.061f,.046f,0),.062f,.007f,orange);
                }
            }
        }
    }
}
