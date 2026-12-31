// 表世界站厅搭建，独立于运行时代码。只处理现有 Metro，保留原实例与资产。
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class MetroSceneDev
{
    [Serializable] class HallPose
    {
        public string key="", kind="",color="";
        public float x=0,y=0,z=0,w=0,h=0,d=0,a=0,r=0,reach=0,intensity=0;
        public int group=0;
        public Vector3 Pos => new Vector3(x,y,z);
    }
    [Serializable] class HallData
    {
        public HallPose[] parts=null, boxes=null, lamps=null;
    }

    const string InterchangeName = "换乘厅_表世界";
    static readonly string[] HallWestWalls = {
        "PAEA01_Arch_Tunel_Roof_Seam_Exodus_01a (1)", "PAEA01_Arch_Tunel_Roof_Seam_Exodus_01a_PRE (5)"
    };

    static MeshFilter[] HallShells(Transform art)
    {
        var pool = art.GetComponentsInChildren<MeshFilter>(true);
        return HallWestWalls.Select(k=>pool.Single(f=>f.name==k)).ToArray();
    }

    // 原包的隧道一整圈共用一个网格。只导出两个开口所在段的世界坐标、法线和 UV。
    public static void ExportHallWalls()
    {
        var root=SurfaceRoot();
        Directory.CreateDirectory(SurfaceCache);
        var sources=HallShells(root.gameObject.scene.GetRootGameObjects().First(o=>o.name.StartsWith("__EA_ART__")).transform);
        for(int i=0;i<sources.Length;i++)
        {
            var f=sources[i];
            var m=f.sharedMesh;
            var v=m.vertices; var n=m.normals; var uv=m.uv; var tris=m.triangles;
            using(var stream=new BinaryWriter(File.Create(SurfaceCache+"wall"+i+".raw")))
            {
                stream.Write(tris.Length);
                foreach(int j in tris)
                {
                    Vector3 p=f.transform.TransformPoint(v[j]), normal=f.transform.TransformDirection(n[j]);
                    foreach(float a in new[]{p.x,p.y,p.z,normal.x,normal.y,normal.z,uv[j].x,uv[j].y})stream.Write(a);
                }
            }
        }
        // Preserve an untouched local-space ring for the short tunnel sections.
        var stock=AssetDatabase.LoadAssetAtPath<Mesh>(
            "Assets/Art/Worlds/Metro/Meshes/PAEA01_Arch_Tunel_Roof_Seam_01a.fbx");
        if (!stock) throw new InvalidDataException("Metro tunnel profile");
        using (var stream=new BinaryWriter(File.Create(SurfaceCache+"tunnel.raw")))
        {
            var vertices=stock.vertices; var normals=stock.normals; var uvs=stock.uv;
            var indices=stock.triangles;
            stream.Write(indices.Length);
            foreach (int j in indices)
            {
                var p=vertices[j]; var n=normals[j];
                stream.Write(p.x); stream.Write(p.y); stream.Write(p.z);
                stream.Write(n.x); stream.Write(n.y); stream.Write(n.z);
                stream.Write(uvs[j].x); stream.Write(uvs[j].y);
            }
        }
    }

    // Fit only the rendered skin of the authored modules. Preserve the original
    // collision shells, both pump openings, and all shared source prefabs.
    static void BindTunnelReturns(Transform art, Transform hall)
    {
        const string seam="PAEA01_Arch_Tunel_Roof_Seam_Exodus_01a";
        var pool=art.GetComponentsInChildren<MeshFilter>(true);
        void Assign(string key, params MeshFilter[] filters)
        {
            var mesh=ReadSurfaceMesh(key);
            AssetDatabase.SaveAssetIfDirty(mesh);
            foreach (var f in filters)
            {
                f.sharedMesh=mesh;
                if (PrefabUtility.IsPartOfPrefabInstance(f))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(f);
            }
        }
        MeshFilter Run(int index, bool prefab=true)
        {
            string name=seam+(prefab?"_PRE":"")+" ("+index+")";
            return pool.Single(f=>f.name==name && f.gameObject.activeInHierarchy);
        }

        Assign("TunnelRun9599",Run(12),Run(10),Run(1),Run(14));
        Assign("TunnelRun9970",Run(4,false),Run(3,false),Run(5,false));
        Assign("TunnelRun9960",Run(8));
        Assign("TunnelSouthLanding",Run(6));
        Assign("TunnelNorthLanding",Run(2,false));
        for (int i=0;i<2;i++)
            Assign("TunnelPumpReturn"+i,hall.Find("泵房_原隧道开洞"+i).GetComponent<MeshFilter>());
    }

    static Material HallMaterial(bool glass, bool moving=false)
    {
        string path=SurfaceArt+(glass?"HallGlass":moving?"HallObjects":"HallCeramic")+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat)
        {
            mat=new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat,path);
        }
        if(glass)
        {
            mat.SetFloat("_Mode",2);
            mat.SetOverrideTag("RenderType","Transparent");
            mat.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite",0);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue=3000;
            mat.color=new Color(.19f,.47f,.5f,.19f);
            mat.SetFloat("_Glossiness",.55f);
        }
        else
        {
            foreach(string name in new[]{"HallTiles","HallLight"})
            {
                var texPath=SurfaceArt+name+".png";
                var imp=(TextureImporter)AssetImporter.GetAtPath(texPath);
                bool signs=name=="HallTiles";
                FilterMode filter=signs ? FilterMode.Trilinear : FilterMode.Point;
                if(imp.wrapMode!=TextureWrapMode.Clamp || imp.filterMode!=filter || imp.mipmapEnabled!=signs)
                {
                    imp.wrapMode=TextureWrapMode.Clamp;
                    imp.filterMode=filter;
                    imp.mipmapEnabled=signs;
                    imp.textureCompression=TextureImporterCompression.CompressedHQ;
                    imp.SaveAndReimport();
                }
                mat.SetTexture(name=="HallTiles"?"_MainTex":"_EmissionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            }
            mat.shader = Shader.Find("FYP/Metro/Station tiles");
            var signsAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>(SurfaceArt+"HallSigns.png");
            if(!signsAtlas) throw new System.InvalidOperationException("Missing MetroSurface/HallSigns.png");
            mat.SetTexture("_SignPrint",signsAtlas);
            mat.SetFloat("_Architectural",moving?0:1);
            var pathLit=SurfaceArt+"HallIrradiance.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(pathLit);
            if(importer.sRGBTexture || importer.mipmapEnabled)
            {
                importer.sRGBTexture=false;
                importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            mat.SetTexture("_Irradiance",AssetDatabase.LoadAssetAtPath<Texture2D>(pathLit));
            mat.SetColor("_EmissionColor",Color.white*.91f);
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void RetireHallObject(GameObject go)
    {
        if(!go.activeSelf)return;
        go.SetActive(false);
        if(PrefabUtility.IsPartOfPrefabInstance(go))PrefabUtility.RecordPrefabInstancePropertyModifications(go);
    }

    public static string BuildInterchange()
    {
        Transform root=SurfaceRoot();
        var data=JsonUtility.FromJson<HallData>(File.ReadAllText(SurfaceCache+"Hall.json"));
        var sc=root.gameObject.scene;
        // 地铁直接 Play 的开发玩家独立于实验室预制件，进世界时仍由 PlayerMovement 双玩家守卫停用。
        var devPlayer=sc.GetRootGameObjects().SingleOrDefault(o=>o.name=="Player(Metro开发)");
        if(devPlayer)
        {
            SurfaceComponent<Inventory>(devPlayer);
            SurfaceComponent<InventoryUI>(devPlayer);
        }
        var art=sc.GetRootGameObjects().First(o=>o.name.StartsWith("__EA_ART__"));
        var shells=HallShells(art.transform);
        var meshes=data.parts.Select(p=>"Hall_"+p.key).Concat(new[]{"HallShell0","HallShell1"}).ToDictionary(n=>n,ReadSurfaceMesh);
        var mat=HallMaterial(false); var glass=HallMaterial(true);
        var objects=HallMaterial(false,true);
        foreach(var part in data.parts.Where(p=>p.kind=="metal"))
        {
            var key="Hall_"+part.key;
            var mesh=meshes[key];
            var texcoords=new Vector2[mesh.vertexCount];
            using(var r=new BinaryReader(File.OpenRead(SurfaceCache+key+".lit")))
                foreach(int index in mesh.triangles)
                    texcoords[index]=new Vector2(r.ReadSingle(),r.ReadSingle());
            mesh.uv2=texcoords;
            EditorUtility.SetDirty(mesh);
        }
        var lights=root.GetComponentsInChildren<LightGroup>(true);
        var old=root.Find(InterchangeName);
        if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var hall=SurfaceChild(root,InterchangeName);
        var zones=new Dictionary<Renderer,int>();
        var bulbs=new Dictionary<Light,int>();
        var controller=hall.gameObject.AddComponent<MetroConcourse>();
        controller.upstream=root.GetComponentInChildren<MetroSubBreaker>(true);
        controller.station=root.GetComponentInChildren<MetroBlackout>(true);

        var existingRobot = root.GetComponentInChildren<MetroServiceRobot>(true);
        if (existingRobot) existingRobot.hall = controller;
        // 原站台进站坡道保留。只退役第二、三段嵌在单个不可拆楼梯模型内的坡道及装饰。
        foreach(var mf in art.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!mf.sharedMesh||!mf.gameObject.activeInHierarchy)continue;
            var p=mf.transform.TransformPoint(mf.sharedMesh.bounds.center);
            if(p.x > -27.32f && p.x<1.2f && p.z>106 && p.z<139.38f && mf.name.StartsWith("PAEA01_"))
                RetireHallObject(mf.gameObject);
        }
        foreach(string name in new[]{"护栏_楼梯井","Sealing/Seal_Hall_West","Sealing/Seal_Hall_East",
            "表世界_站务导视/楼梯踏灯","表世界_站务导视/检修转角_顶灯"})
        {
            var t=root.Find(name);
            if(t)RetireHallObject(t.gameObject);
        }
        for(int i=0;i<shells.Length;i++)
        {
            var t=SurfaceChild(hall,"泵房_原隧道开洞"+i);
            t.position=Vector3.zero;
            var m=meshes["HallShell"+i];
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=shells[i].GetComponent<MeshRenderer>().sharedMaterials;
            t.gameObject.AddComponent<MeshCollider>().sharedMesh=m;
            RetireHallObject(shells[i].gameObject);
        }
        BindTunnelReturns(art.transform,hall);
        var physics=SurfaceChild(hall,"通行碰撞");
        int count=0;
        foreach(var box in data.boxes)
        {
            var t=SurfaceChild(physics,"体_"+count++);
            t.SetPositionAndRotation(box.Pos,Quaternion.Euler(0,box.a,box.r));
            t.gameObject.AddComponent<BoxCollider>().size=new Vector3(box.w,box.h,box.d);
        }
        foreach(var part in data.parts)
        {
            var t=SurfaceChild(hall,part.key);
            t.position=part.Pos;
            var go=t.gameObject;
            go.AddComponent<MeshFilter>().sharedMesh=meshes["Hall_"+part.key];
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=part.kind=="glass"?glass:part.kind=="metal"?mat:objects;
            r.shadowCastingMode=ShadowCastingMode.Off;
            if(part.kind!="glass" && part.kind!="relic")zones.Add(r,part.group);
            if(part.kind=="door")
            {
                var box=go.AddComponent<BoxCollider>();
                box.size=r.localBounds.size;
                box.center=r.localBounds.center;
                var rb=go.AddComponent<Rigidbody>();
                rb.isKinematic=true;rb.useGravity=false;
                if(part.key=="RollingShutter")controller.shutter=t;
                else controller.grating=t;
            }
            if(part.kind=="hands")controller.hands=t;
            if(part.kind=="figure"){controller.attendant=go;go.SetActive(false);}
            if(part.kind=="relic")
            {
                string label,flavor;
                if(part.key=="Ticket")
                {
                    controller.ticket=go;
                    t.position=new Vector3(-19.58f,100.055f,126.23f);
                    t.rotation=Quaternion.Euler(0,90,0);
                    label="零点回程票";flavor="补票窗口早已停业。每过一站，票面就少一个孔。最后一个孔印在持票人的手上。";
                }
                else if(part.key=="Telephone")
                {
                    controller.telephone=go;
                    t.position=new Vector3(-16.89f,109.86f,118.19f);
                    label="空席来电";flavor="调度线已经剪断。接听后传来的第一句话，是我下一班才会说的交接词。";
                }
                else
                {
                    controller.meter=go;
                    t.position=new Vector3(-65.3f,95.1f,104.24f);
                    t.rotation=Quaternion.Euler(0,-90,0);
                    label="逆走电表";flavor="封条完整。水泵每停转一分钟，指针就倒退一格。值班簿上的名字也少了一个。";
                }
                var col=go.AddComponent<BoxCollider>();
                col.center=r.localBounds.center; col.size=r.localBounds.size;
                var obj=new SerializedObject(go.AddComponent<SpecimenPickup>());
                obj.FindProperty("specimenName").stringValue=label;
                obj.FindProperty("flavor").stringValue=flavor;
                obj.ApplyModifiedPropertiesWithoutUndo();
                go.AddComponent<InteractionLabel>().Text="回收 · "+label;
            }
        }

        var rig=SurfaceChild(hall,"灯光");
        int ix=0;
        foreach(var v in data.lamps)
        {
            // Ambient occlusion and the fixed luminaires are baked in Blender.
            if (!Mathf.Approximately(v.x,-16.4f) && !Mathf.Approximately(v.x,-16.43f) &&
                !Mathf.Approximately(v.x,-64.45f)) continue;
            var t=SurfaceChild(rig,"站灯_"+ix++);
            t.position=v.Pos;
            var light=t.gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.range=4.5f; light.intensity=v.intensity*.75f;
            light.shadows=LightShadows.None;
            ColorUtility.TryParseHtmlString("#"+v.color,out Color c);
            light.color=c;
            bulbs.Add(light,v.group);
            if(Mathf.Approximately(v.x,-16.4f))controller.windowLight=light;
            if(Mathf.Approximately(v.x,-16.43f))controller.boothLight=light;
            if(Mathf.Approximately(v.x,-64.45f))controller.benchLight=light;
        }
        foreach(var g in lights)
        {
            var obj=new SerializedObject(g);
            void Extend(string field,IEnumerable<UnityEngine.Object> targets)
            {
                var list=obj.FindProperty(field);
                var kept=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue)
                    .Where(a=>a!=null).Concat(targets).Distinct().ToList();
                list.arraySize=kept.Count;
                for(int i=0;i<kept.Count;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=kept[i];
            }
            Extend("lights",bulbs.Where(b=>g.name.StartsWith("LG"+b.Value+"_")).Select(b=>b.Key));
            Extend("emissiveRenderers",zones.Where(b=>g.name.StartsWith("LG"+b.Value+"_")).Select(b=>b.Key));
            obj.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach(var m in meshes.Values)AssetDatabase.SaveAssetIfDirty(m);
        AssetDatabase.SaveAssetIfDirty(objects);AssetDatabase.SaveAssetIfDirty(mat);AssetDatabase.SaveAssetIfDirty(glass);
        EditorSceneManager.MarkSceneDirty(sc);
        return $"Metro Hall | {count} colliders, {bulbs.Count} lamps, {meshes.Count} meshes, {controller.upstream} {controller.station}";
    }
}
