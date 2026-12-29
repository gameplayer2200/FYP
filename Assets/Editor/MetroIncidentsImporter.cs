using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

/// <summary>Run after exporting BlenderSource/MetroSurface/phase2.py. Reimport is idempotent.</summary>
public static class MetroIncidentsImporter
{
    const string Cache = "Library/MetroPhase2/";
    const string Art = "Assets/Art/Props/MetroHardware/";
    [Serializable] class Manifest { public Part[] parts = null; }
    [Serializable] class Part { public string key = ""; public float x = 0, y = 0, z = 0; }
    static T Asset<T>(string path) where T : UnityEngine.Object
    {
        var value = AssetDatabase.LoadAssetAtPath<T>(path);
        return value ? value : throw new FileNotFoundException(path);
    }
    [MenuItem("FYP/地铁/安装站务异常与检修台")]
    public static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/Metro.unity" ||
            scene.isDirty || SceneManager.sceneCount != 1) throw new InvalidOperationException("需要已保存的表站");
        var hall = UnityEngine.Object.FindObjectOfType<MetroConcourse>();
        var bot = UnityEngine.Object.FindObjectOfType<MetroServiceRobot>();
        var parts=JsonUtility.FromJson<Manifest>(File.ReadAllText(Cache+"manifest.json")).parts.ToDictionary(x=>x.key);
        var mat=Asset<Material>(Art+"Instrument.mat");
        var meshes=parts.ToDictionary(k=>k.Key,k=>MetroHardwareImporter.LoadMesh(Cache+k.Key+".bin","Incident_"+k.Key));
        foreach(var m in meshes.Values) AssetDatabase.SaveAssetIfDirty(m);
        AudioClip Sound(string key) => Asset<AudioClip>("Assets/Audio/Metro/"+key+".wav");
        var clips=Directory.GetFiles("Assets/Audio/Metro/Incidents","*.wav").Select(p=>Asset<AudioClip>(p.Replace('\\','/')))
            .Concat(new[]{Sound("Field/Latch"),Sound("Field/Echo"),Sound("door_knock")}).ToArray();
        T Add<T>(GameObject obj) where T:Component => obj.TryGetComponent<T>(out var c) ? c : obj.AddComponent<T>();
        Vector3 Pivot(string key) {
            var a=parts[key];
            return new Vector3(a.x,a.y,a.z);
        }
        Transform Part(Transform parent,string key,string label=null)
        {
            var t=parent.Find(label??key);
            if (!t) {
                t=new GameObject(label??key).transform;
                t.SetParent(parent,false);
            }
            t.localPosition=Pivot(key);
            t.localRotation=Quaternion.identity;
            t.localScale=Vector3.one;
            t.gameObject.layer=hall.ticket.layer;
            Add<MeshFilter>(t.gameObject).sharedMesh=meshes[key];
            var r=Add<MeshRenderer>(t.gameObject);
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            return t;
        }
        var events=Add<MetroIncidents>(hall.gameObject);
        events.hall=hall;
        events.echoTemplate=Asset<GameObject>("Assets/Prefab/player.prefab");
        events.metal=mat;
        events.sign=meshes["LoopSign"];
        events.arrow=meshes["LoopArrow"];
        events.arrowPivot=Pivot("LoopArrow");
        events.stationOffice=hall.transform.Find("StationOffice")?.GetComponent<MeshFilter>();
        events.stationChalk=UnityEngine.Object.FindObjectOfType<ChalkTrail>();
        events.passenger=meshes["Passenger"];
        events.head=meshes["PassengerHead"];
        events.neck=Pivot("PassengerHead");
        events.clips=clips;
        events.bench=Part(hall.transform,"PassengerBench");
        events.bench.SetPositionAndRotation(new Vector3(-49.59f,94.03f,122.26f),Quaternion.Euler(0,-90,0));
        var seat=Add<BoxCollider>(events.bench.gameObject);
        seat.size=new Vector3(2.54f,.91f,.57f);
        seat.center=new Vector3(0,.46f,.02f);
        var screen=Part(events.bench,"PassengerScreen");
        screen.localPosition=new Vector3(0,0,.55f);
        var back=Add<BoxCollider>(screen.gameObject);
        back.center=new Vector3(.875f,1.35f,-.055f);
        back.size=new Vector3(4.78f,2.70f,.215f);
        Transform Post(int index,float x,float y,float z,float yaw)
        {
            var post=Part(hall.transform,"SignalPost","PA_0"+index);
            post.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0));
            foreach (var key in new[]{"SignalCamera","SignalLow","SignalMid","SignalHigh"}) Part(post,key);
            var box=Add<BoxCollider>(post.gameObject);
            box.center=new Vector3(0,1.035f,0);
            box.size=new Vector3(.386f,2.07f,.38f);
            var receiver=post.Find("Receiver");
            if(!receiver) {
                receiver=new GameObject("Receiver").transform;
                receiver.SetParent(post,false);
            }
            receiver.localPosition=new Vector3(0,1.44f,-.205f);
            var keypoint=Add<MetroSignalControl>(receiver.gameObject);
            keypoint.owner=events;
            keypoint.index=index;
            return post;
        }
        events.posts=new [] {
            Post(0,-49.52f,94.03f,124.50f,-90),
            Post(1,-45.53f,94.03f,113.28f,90),
            Post(2,-25.18f,99.03f,119.45f,-90)
        };
        var work=Add<MetroWorkshop>(bot.gameObject);
        work.tray=Part(bot.transform,"ServiceTray");
        work.tray.localPosition=new Vector3(.94f,.61f,.45f);
        work.tray.localRotation=Quaternion.Euler(0,180,0);
        work.arm=Part(work.tray,"ServiceScan");
        EditorUtility.SetDirty(work);
        EditorUtility.SetDirty(events);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Metro save failed");
        Debug.Log("[MetroIncidents] installed "+meshes.Count+" meshes, "+clips.Length+" audio clips, office="+
            (bool)events.stationOffice+", chalk="+(bool)events.stationChalk);
    }
}
