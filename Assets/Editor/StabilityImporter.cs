using UnityEngine;
using UnityEditor;
using System.IO;
using System;
using System.Linq;

public static class StabilityImporter
{
    [Serializable] sealed class Part { public string key=""; public float x=0,y=0,z=0; }
    [Serializable] sealed class Parts { public Part[] parts=null; }
    const string Out="Assets/Resources/StabilityInstrument.asset";
    const string Dir="Library/MetroPhase3/";

    [MenuItem("FYP/地铁/导入随身稳定仪")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            throw new InvalidOperationException("需在编辑模式下导入");
        var parts=JsonUtility.FromJson<Parts>(File.ReadAllText(Dir+"manifest.json")).parts.ToDictionary(m=>m.key);
        string[] keys={"StabilityCase","StabilityNeedle","StabilityLed1","StabilityLed2",
            "StabilityLed3","StabilityLed4","StabilityLed5","StabilityClip"};
        var a=AssetDatabase.LoadAssetAtPath<StabilityInstrument>(Out);
        if(!a) a=ScriptableObject.CreateInstance<StabilityInstrument>();
        a.meshes=keys.Select(k=>MetroHardwareImporter.LoadMesh(Dir+k+".bin","SG05_"+k)).ToArray();
        a.pivots=keys.Select(k=>new Vector3(parts[k].x,parts[k].y,parts[k].z)).ToArray();
        foreach(var m in a.meshes) AssetDatabase.SaveAssetIfDirty(m);
        a.finish=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Props/MetroHardware/Instrument.mat");
        if(!a.finish) throw new FileNotFoundException("Instrument.mat");
        AudioClip Load(string id)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Metro/"+id+".wav");
            return clip?clip:throw new FileNotFoundException(id);
        }
        a.ring=Load("Field/Ring");
        a.voice=Load("Field/Call");
        a.steps=Load("Field/Track2");
        a.echo=Load("Stability/Overprint");
        a.rain=Load("Stability/LineRain");
        a.click=Load("Stability/Contact");
        a.snap=Load("Stability/Trip");
        a.alarm=Load("Stability/Warning");
        a.surge=Load("Stability/Surge");
        a.stamp=Load("Stability/Seal");
        if(!AssetDatabase.Contains(a)) AssetDatabase.CreateAsset(a,Out);
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssetIfDirty(a);
        Debug.Log("[SG-05] 8 meshes / 10 sound clips, instrument ready.");
    }
}
