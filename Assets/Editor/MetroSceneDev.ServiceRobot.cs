using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static partial class MetroSceneDev
{
    public static string BuildServiceRobot()
    {
        var root = SurfaceRoot();
        var hall = root.GetComponentInChildren<MetroConcourse>();
        if (!hall) throw new System.InvalidOperationException("请先搭建换乘厅");
        const string key = "检修机器人_自装工位";
        var material = AssetDatabase.LoadAssetAtPath<Material>(SurfaceArt + "HallObjects.mat");
        if (!material) throw new System.InvalidOperationException("换乘厅材质缺失");
        var prior = root.Find(key);
        if (prior) Object.DestroyImmediate(prior.gameObject);
        var dock = SurfaceChild(root,key);
        dock.position = new Vector3(-12.53f,108.82f,112.48f);
        var robot = dock.gameObject.AddComponent<MetroServiceRobot>();
        robot.hall = hall;

        Transform Model(string id)
        {
            var t = SurfaceChild(dock,id);
            var m = ReadSurfaceMesh("Dock_" + id);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            AssetDatabase.SaveAssetIfDirty(m);
            return t;
        }
        var bench = Model("Bench");
        var box = bench.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0,.87f,0);
        box.size = new Vector3(2.93f,1.74f,.96f);
        MetroRobotPart Module(string id,string display,Vector3 socket,Vector3 gap)
        {
            var t = Model(id);
            t.localPosition = socket + gap;
            var label = t.gameObject.AddComponent<InteractionLabel>();
            label.Text = id == "Core" ? "自动组装 · 0/4" : "装上 · " + display;
            var part = t.gameObject.AddComponent<MetroRobotPart>();
            part.robot = robot;
            part.partName = display;
            part.attached = id == "Core";
            part.socket = socket;
            part.parked = socket + gap;
            return part;
        }
        robot.core = Module("Core","检修机器人",new Vector3(0,1.38f,0),Vector3.zero);
        var drive = Module("Drive","履带底盘",new Vector3(0,1.003f,0),Vector3.down*.245f);
        var clamp = Module("Clamp","夹爪臂",new Vector3(-.432f,1.323f,.025f),Vector3.left*.53f);
        var probe = Module("Probe","探针臂",new Vector3(.432f,1.323f,.025f),Vector3.right*.53f);
        robot.optics = Module("Optics","光学头",new Vector3(0,1.847f,0),Vector3.up*.31f);
        robot.modules = new[]{drive,clamp,probe,robot.optics};
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        return dock.position+" / "+robot.modules.Length+" independent modules";
    }
}
