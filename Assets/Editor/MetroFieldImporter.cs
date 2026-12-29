using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

/// <summary>Run after exporting BlenderSource/MetroSurface/phase1.py. Reimport is idempotent.</summary>
public static class MetroFieldImporter
{
    const string Cache = "Library/MetroPhase1/";
    const string Art = "Assets/Art/Props/MetroHardware/";
    [Serializable] class Manifest { public Part[] parts = null; }
    [Serializable] class Part { public string key = ""; public float x = 0, y = 0, z = 0; }
    static T Asset<T>(string path) where T : UnityEngine.Object
    {
        var value = AssetDatabase.LoadAssetAtPath<T>(path);
        return value ? value : throw new FileNotFoundException(path);
    }
    [MenuItem("FYP/地铁/安装地铁异常物交互")]
    public static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/Metro.unity" ||
            scene.isDirty || SceneManager.sceneCount != 1) throw new InvalidOperationException("需要已保存的表站");
        var hall = UnityEngine.Object.FindObjectOfType<MetroConcourse>();
        var tape = UnityEngine.Object.FindObjectsOfType<SpecimenPickup>(true).Single(p=>p.SpecimenName=="复读磁带");
        var parts = JsonUtility.FromJson<Manifest>(File.ReadAllText(Cache+"manifest.json")).parts.ToDictionary(x=>x.key);
        var mat = Asset<Material>(Art+"Instrument.mat");
        var meshes = parts.ToDictionary(k=>k.Key,k=>MetroHardwareImporter.LoadMesh(Cache+k.Key+".bin","Field_"+k.Key));
        foreach (var m in meshes.Values) AssetDatabase.SaveAssetIfDirty(m);
        AudioClip Clip(string id) => Asset<AudioClip>("Assets/Audio/Metro/Field/"+id+".wav");
        var clips = new [] {"Ring","Latch","Empty","Call","Echo","Track1","Track2","Track3"}.ToDictionary(k=>k,k=>Clip(k));
        var knock = Asset<AudioClip>("Assets/Audio/Metro/door_knock.wav");
        T Add<T>(GameObject obj) where T : Component => obj.TryGetComponent<T>(out var c) ? c : obj.AddComponent<T>();
        var field = Add<MetroField>(hall.gameObject);
        Transform Part(Transform parent,string key)
        {
            var t = parent.Find(key);
            if (!t) {
                t = new GameObject(key).transform;
                t.SetParent(parent,false);
            }
            t.gameObject.layer = hall.ticket.layer;
            var p = parts[key];
            t.localPosition = new Vector3(p.x,p.y,p.z);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            Add<MeshFilter>(t.gameObject).sharedMesh = meshes[key];
            var r = Add<MeshRenderer>(t.gameObject);
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return t;
        }
        field.hall=hall;
        field.cassette=tape;
        field.canopy=meshes["RainShield"];
        field.metal=mat;
        field.empty=clips["Empty"];
        field.call=clips["Call"];
        field.echo=clips["Echo"];
        field.ring=clips["Ring"];
        field.latch=clips["Latch"];
        field.knock=knock;
        field.recordings=new [] {clips["Track1"],clips["Track2"],clips["Track3"]};

        var gate=Part(hall.transform,"PunchGate");
        gate.SetPositionAndRotation(new Vector3(-19.9f,99.11f,122.70f),Quaternion.Euler(0,90,0));
        field.punch=Part(gate,"PunchHead");
        var slot=gate.Find("Validate");
        if (!slot) {
            slot=new GameObject("Validate").transform;
            slot.SetParent(gate,false);
        }
        slot.localPosition=new Vector3(0,1.07f,-.25f);
        Add<MetroControl>(slot.gameObject).action=MetroControl.Kind.Inbound;
        Add<InteractionLabel>(slot.gameObject).Text="00 检票机 · 核验回程票";
        var body=Add<BoxCollider>(gate.gameObject);
        body.center=new Vector3(0,.69f,0);
        body.size=new Vector3(.44f,1.38f,.43f);

        var deck=Part(hall.transform,"TapeDeck");
        deck.SetPositionAndRotation(new Vector3(-45.60f,94.79f,141.64f),Quaternion.Euler(0,-10,0));
        field.reelL=Part(deck,"ReelL");
        field.reelR=Part(deck,"ReelR");
        Add<MetroDeck>(deck.gameObject).tape=tape;
        Add<InteractionLabel>(deck.gameObject).Text="装带试听 · 复读磁带";
        tape.transform.position=new Vector3(-45.90f,94.9565f,141.37f);

        field.board=Part(hall.meter.transform,"MeterBoard");
        field.board.localPosition=new Vector3(0,.097f,-.158f);
        field.board.gameObject.SetActive(false);
        EditorUtility.SetDirty(field);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Metro save failed");
        Debug.Log("[MetroField] 7 parts installed · "+meshes.Values.Sum(m=>m.vertexCount)+" vertices");
    }
}
