using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using K=MetroControl.Kind;

public static class ClaimsImporter
{
    const string Cache="Library/MetroReverse/";
    const string Art="Assets/Art/Props/MetroReverse/";
    const string PathName="Assets/Scenes/MetroReverse.unity";
    const string Endpoint="回程票_00";
    [Serializable] class Data { public Part[] parts=null, boxes=null; }
    [Serializable] class Part
    {
        public string key="";
        public float x=0,y=0,z=0,w=0,h=0,d=0,a=0,r=0;
        public Vector3 pos=>new Vector3(x,y,z);
    }
    static Material Mat(string label,bool glass=false,bool surface=false)
    {
        string path=Art+label+".mat";
        var shader=Shader.Find("FYP/Metro/Last service");
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Reverse shader");
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;
        m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Plates.png");
        m.SetTexture("_Wear",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Wear.png"));
        if(!glass)
        {
            var signs=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"ServiceSigns.png");
            if(!signs) throw new InvalidOperationException("Missing MetroReverse/ServiceSigns.png");
            m.SetTexture("_SignPrint",signs);
        }
        if(label=="NightShift") m.SetTexture("_RelayPlate",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"RelayPlate.png"));
        m.SetFloat("_Depth",glass?0:1);
        m.SetFloat("_Surface",surface?1:0);
        m.SetFloat("_Pane",glass?1:0);
        m.renderQueue=glass?3000:2000;
        if(!m.mainTexture || !m.GetTexture("_Wear"))throw new Exception("missing plates");
        EditorUtility.SetDirty(m);
        return m;
    }
    static Mesh MeshFor(string name)
    {
        string path=Art+name+".asset";
        var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!m){m=new Mesh();m.name=name;AssetDatabase.CreateAsset(m,path);}
        m.Clear();
        using(var f=new BinaryReader(File.OpenRead(Cache+name+".bin"))){
            int count=f.ReadInt32();
            var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];
            var c=new Color32[count];var index=new int[count];
            for(int j=0;j<count;j++){
                v[j]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                n[j]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                c[j]=new Color32(f.ReadByte(),f.ReadByte(),f.ReadByte(),f.ReadByte());
                uv[j]=new Vector2(f.ReadByte(),f.ReadByte());
                index[j]=j;
            }
            m.indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
            m.vertices=v;m.normals=n;m.uv=uv;m.colors32=c;m.triangles=index;m.RecalculateBounds();
        }
        EditorUtility.SetDirty(m);
        return m;
    }
    static GameObject Child(Transform t,string key,Vector3 pos)
    {
        var o=new GameObject(key);
        o.transform.SetParent(t,false);o.transform.localPosition=pos;return o;
    }
    static GameObject Model(Transform t,Mesh m,Material mat,Vector3 pos,float yaw=0)
    {
        var g=Child(t,m.name,pos);
        g.transform.localRotation=Quaternion.Euler(0,yaw,0);
        g.AddComponent<MeshFilter>().sharedMesh=m;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        return g;
    }
    // Include protruding handles and the shutter lip, even after a rebuild.
    static void FitBody(GameObject panel)
    {
        var bounds=panel.GetComponent<MeshFilter>().sharedMesh.bounds;
        var body=panel.AddComponent<BoxCollider>();
        body.center=bounds.center;
        body.size=bounds.size;
    }
    static void Key(Transform t,K kind,string label,float x,float y,float z)
    {
        var g=Child(t,kind.ToString(),new Vector3(x,y,z));
        g.AddComponent<InteractionLabel>().Text=label;
        g.AddComponent<MetroControl>().action=kind;
    }
    static void Sound(GameObject o,string clip,bool loop,float level)
    {
        var a=o.AddComponent<AudioSource>();
        a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/"+clip+".wav");
        a.playOnAwake=false;a.loop=loop;a.volume=level;
        a.spatialBlend=loop?1:0;a.minDistance=3;a.maxDistance=18;a.dopplerLevel=0;
        a.rolloffMode=AudioRolloffMode.Linear;
    }
    [MenuItem("FYP/地铁/导入失物厅和检修桥")]
    public static void Run()=>Debug.Log(Assemble());
    public static string Assemble()
    {
        var surface=SceneManager.GetActiveScene();
        if(Application.isPlaying || surface.path!="Assets/Scenes/Metro.unity" || surface.isDirty ||
            SceneManager.sceneCount!=1)throw new InvalidOperationException("Start from clean Metro only.");
        var spec=JsonUtility.FromJson<Data>(File.ReadAllText(Cache+"manifest.json"));
        var plates=(TextureImporter)AssetImporter.GetAtPath(Art+"Plates.png");
        if(!plates.mipmapEnabled || plates.filterMode!=FilterMode.Trilinear)
        {
            plates.mipmapEnabled=true;
            plates.filterMode=FilterMode.Trilinear;
            plates.SaveAndReimport();
        }
        var noise=(TextureImporter)AssetImporter.GetAtPath(Art+"Wear.png");
        if(noise.sRGBTexture){noise.sRGBTexture=false;noise.SaveAndReimport();}
        var paint=Mat("NightShift");var glass=Mat("OfficeWindow",true);var exterior=Mat("DayShift",false,true);
        var meshes=spec.parts.ToDictionary(p=>p.key,p=>MeshFor(p.key));
        AssetDatabase.SaveAssets();
        bool exists=File.Exists(PathName);
        var sc=exists?EditorSceneManager.OpenScene(PathName,OpenSceneMode.Additive):
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try {
            SceneManager.SetActiveScene(sc);
            if(exists){
                var previous=sc.GetRootGameObjects().Single(o=>o.name=="MetroReverse_03" && o.GetComponent<MetroReverse>());
                UnityEngine.Object.DestroyImmediate(previous);
            }
            Transform root=new GameObject("MetroReverse_03").transform;
            root.position=new Vector3(-25000,0,0);
            var m=root.gameObject.AddComponent<MetroReverse>();
            Sound(root.gameObject,"last_train_alarm",false,.42f);
            var map=new Dictionary<string,GameObject>();
            foreach(var p in spec.parts){
                if(p.key=="Selector")continue;
                map[p.key]=Model(root,meshes[p.key],(p.key=="WiredGlass"||p.key=="FrontGlass")?glass:paint,p.pos,p.key=="Portal00"?180:0);
            }
            var bodies=Child(root,"Structure",Vector3.zero).transform;
            foreach(var b in spec.boxes){
                var c=Child(bodies,"Hull",b.pos);
                c.transform.localRotation=Quaternion.Euler(b.r,b.a,0);
                c.AddComponent<BoxCollider>().size=new Vector3(b.w,b.h,b.d);
            }
            FitBody(map["Portal00"]);
            m.shutter=map["RollingGate"].transform;
            FitBody(m.shutter.gameObject);
            m.latch=map["Latch17"].transform;
            m.pane=map["FrontGlass"].transform;
            m.ripple=map["Droplet"].transform;
            m.trolley=map["Surveyor"].AddComponent<RailInspector>();
            m.trolley.transform.localPosition=new Vector3(3.23f,0,4.43f);
            m.trolley.transform.localRotation=Quaternion.Euler(0,-90,0);
            Sound(m.trolley.gameObject,"arrival_pressure",true,.49f);
            m.umbrella=map["Rain"];
            m.pickup=m.umbrella.AddComponent<SpecimenPickup>();m.pickup.enabled=false;
            m.umbrella.AddComponent<InteractionLabel>().Text="取回逆雨红伞";
            var item=new SerializedObject(m.pickup);
            item.FindProperty("specimenName").stringValue=MetroReverse.Rain;
            item.FindProperty("flavor").stringValue="车票打孔后，伞下落的雨才会回到伞里。认领人一栏写着明天的日期。";
            item.FindProperty("reach").floatValue=2.46f;
            item.ApplyModifiedPropertiesWithoutUndo();
            Key(root,K.Outbound,"00 号门 · 返回表站",0,1.23f,.48f);
            Key(root,K.Receipt,"读取取号纸",-1.06f,1.21f,6.085f);
            Key(root,K.Record,"查看换线记录",-8.15f,4.98f,36.728f);
            Key(root,K.Locker,"打开 17 号柜",3.64f,1.74f,9.49f);
            Key(root,K.Decoy,"检查 09 号柜",2.52f,.78f,9.49f);
            Key(root,K.Decoy,"检查 20 号柜",5.32f,1.71f,9.49f);
            Key(root,K.Shortcut,"检修卷帘",-7.5f,1.6f,21.19f);
            Key(root,K.Shelter,"避难柜 · 躲避或离开",5,1.37f,2.827f);
            Key(root,K.Shelter,"避难柜 · 躲避或离开",-6,1.37f,12.397f);
            Key(root,K.Shelter,"避难柜 · 躲避或离开",4.46f,1.37f,19.16f);
            EditorSceneManager.MarkSceneDirty(sc);
            if(!EditorSceneManager.SaveScene(sc,PathName))throw new IOException("Reverse not saved");
        } finally {
            SceneManager.SetActiveScene(surface);
            EditorSceneManager.CloseScene(sc,true);
        }
        var old=surface.GetRootGameObjects().SingleOrDefault(o=>o.name==Endpoint);
        if(old)UnityEngine.Object.DestroyImmediate(old);
        var gate=new GameObject(Endpoint).transform;
        gate.position=new Vector3(-19.33f,99.03f,124.2f);
        var door=Model(gate,meshes["Portal00"],exterior,Vector3.zero,90);
        FitBody(door);
        FitBody(Model(gate,meshes["Selector"],exterior,new Vector3(-.335f,1.426f,3.8f),90));
        Key(gate,K.Inbound,"00 号门 · 零点回程票",-.32f,1.242f,0);
        Key(gate,K.SwitchA,"站钟调度 · A 线",-.592f,1.344f,3.958f);
        Key(gate,K.SwitchB,"站钟调度 · B 线",-.592f,1.344f,3.642f);
        EditorSceneManager.MarkSceneDirty(surface);
        if(!EditorSceneManager.SaveScene(surface))throw new IOException("Surface not saved");
        var settings=EditorBuildSettings.scenes.ToList();
        if(!settings.Any(s=>s.path==PathName)){
            settings.Add(new EditorBuildSettingsScene(PathName,true));
            EditorBuildSettings.scenes=settings.ToArray();
        }
        return "Metro + MetroReverse saved, triangles "+meshes.Sum(x=>x.Value.vertexCount)/3+", boxes "+spec.boxes.Length;
    }
}
