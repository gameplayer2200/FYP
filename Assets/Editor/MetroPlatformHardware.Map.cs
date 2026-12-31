using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MetroPlatformHardware
{
    static Material PlatformFinish()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/MetroPlatform.shader");
        var wear = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Props/MetroReverse/Wear.png");
        if (!shader || ShaderUtil.ShaderHasError(shader) || !wear)
            throw new InvalidDataException("MetroPlatform shader / Wear");
        const string path = Art + "PlatformFinish.mat";
        var finish = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!finish)
        {
            finish = new Material(shader);
            AssetDatabase.CreateAsset(finish, path);
        }
        finish.shader = shader;
        finish.SetTexture("_Wear", wear);
        const string contact = "PlatformContact.png";
        if (File.Exists(Source + contact))
        {
            File.Copy(Source + contact, Art + contact, true);
            AssetDatabase.ImportAsset(Art + contact, ImportAssetOptions.ForceSynchronousImport);
        }
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + contact);
        if (map) finish.SetTexture("_Contact", map);
        EditorUtility.SetDirty(finish);
        AssetDatabase.SaveAssetIfDirty(finish);
        return finish;
    }

    static void Place(Transform t, Vector3 position, Quaternion rotation)
    {
        t.SetPositionAndRotation(position, rotation);
        Record(t);
    }

    static void Block(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var box = Ensure<BoxCollider>(Child(parent, name));
        box.center = center;
        box.size = size;
    }

    static void InstallMap(Scene scene, Transform root, Action<Transform, string, bool> bind)
    {
        // Disabled meshes are retained with the scene's collision, event and animation targets.
        void Reskin(Transform source, string key)
        {
            var target = Child(source, key);
            foreach (var r in source.GetComponentsInChildren<MeshRenderer>(true))
                if (r.transform != target && r.enabled) Hide(r);
            bind(target, key, false);
        }

        var fixtures = Child(root, "表站设施");
        Transform Furniture(string key, float x, float y, float z, float yaw)
        {
            var item = Child(fixtures, key);
            Place(item, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0));
            bind(item, key, false);
            return item;
        }

        var rules = root.Find("轨道规则").GetComponent<MetroTrackHazard>();
        MetroSceneDev.ConfigureCrossings(rules);
        void AlignZ(string path, float z)
        {
            var item = root.Find(path);
            var p = item.position;
            Place(item, new Vector3(p.x, p.y, z), item.rotation);
        }
        // Make room at both ends for the player's capsule, including the edges.
        AlignZ("过轨板/过轨板_站厅", MetroSceneDev.HallBridgeZ);
        AlignZ("过轨板/过轨板_西走道南段", MetroSceneDev.SouthBridgeZ);
        AlignZ("高压警示牌/高压警示牌_站厅过轨口", MetroSceneDev.HallBridgeZ - 2.7f);
        AlignZ("高压警示牌/高压警示牌_西走道南段", MetroSceneDev.SouthBridgeZ + 2.7f);
        AlignZ("表世界_站务导视/检修楼梯", MetroSceneDev.HallBridgeZ);
        AlignZ("表世界_站务导视/检修入口_顶灯", MetroSceneDev.HallBridgeZ);
        var crossings = root.Find("过轨板");
        foreach (string place in new[] { "站厅", "西走道南段", "西走道北段" })
            Reskin(crossings.Find("过轨板_" + place), "CrossingDeck");
        Reskin(crossings.Find("过轨板N"), "CrossingRamp");
        Reskin(crossings.Find("门前地垫"), "CrossingMat");
        Reskin(root.Find("黄线与地胶"), "PlatformEdge");
        foreach (Transform sign in root.Find("高压警示牌"))
            if (sign.name.StartsWith("高压警示牌_", StringComparison.Ordinal)) Reskin(sign, "VoltageSign");
        bind(root.Find("复明显形/轨排带电指示"), "RailLive", false);
        Reskin(root.Find("配电室/MC_检修平台模型"), "ServiceCatwalk");
        SupplyRoute(root, fixtures, bind);
        bind(Child(fixtures, "IslandPaving"), "IslandPaving", false);
        bind(Child(fixtures, "RunningRails"), "RunningRails", false);
        // The old beam is 98 mm higher at the two western crossings. Follow
        // the rubber transition instead of snagging the controller on its lip.
        var sleeves = Child(crossings, "CrossingSleeves");
        bind(sleeves, "CrossingSleeves", false);
        Ensure<MeshCollider>(sleeves).sharedMesh = sleeves.GetComponent<MeshFilter>().sharedMesh;
        var hall = Child(fixtures, "HallServiceSkin");
        bind(hall, "HallServiceSkin", false);
        // Leave the existing west alcove, southern stairs and transfer entrance clear.
        Block(hall, "西南墙", new Vector3(-23.08f, 16.4f, 146.375f), new Vector3(.16f, 3.2f, 9.45f));
        Block(hall, "西北墙", new Vector3(-23.08f, 16.4f, 179.29f), new Vector3(.16f, 3.2f, 35.42f));
        Block(hall, "北墙", new Vector3(-11, 16.4f, 197.08f), new Vector3(24, 3.2f, .16f));
        Block(hall, "东墙", new Vector3(1.08f, 16.4f, 169.24f), new Vector3(.16f, 3.2f, 55.52f));

        var train = root.Find("尾节车厢");
        var oldCar = train.Find("MC_车厢模型");
        var lampMaterial = oldCar.Find("MetroCarriage_Body_MC_LampWarm").GetComponent<Renderer>().sharedMaterial;
        foreach (var old in oldCar.GetComponentsInChildren<MeshRenderer>(true)) Hide(old);
        foreach (var key in new[] { "TailCarShell", "TrainInterior", "TailBogies", "TailStep", "TrainTubes" })
        {
            var part = Child(train, key);
            Place(part, new Vector3(-41.5f, 94.35f, 175), Quaternion.identity);
            bind(part, key, key == "TrainTubes");
        }
        var tubes = train.Find("TrainTubes").GetComponent<MeshRenderer>();
        tubes.sharedMaterial = lampMaterial;
        var controller = new SerializedObject(train.Find("车厢灯").GetComponent<PoweredLight>());
        controller.FindProperty("glowRenderer").objectReferenceValue = tubes;
        controller.ApplyModifiedPropertiesWithoutUndo();
        Reskin(train.Find("端门_铰链/端门_门板"), "TrainEndDoor");

        ClearAisle(scene, rules);
        var east = Quaternion.Euler(0, 90, 0);
        Place(root.Find("引导者/MetroGuide"), new Vector3(-49.15f, 94.034f, 135.9f), Quaternion.Euler(0, 126, 0));
        var desk = Furniture("DutyDesk", -49.24f, 94.034f, 137.35f, 90);
        Block(desk, "桌体", new Vector3(0, .39f, 0), new Vector3(1.06f, .78f, .53f));
        Block(desk, "值班牌", new Vector3(0, .722f, -.294f), new Vector3(1f, 1.444f, .15f));
        void OnDesk(string name, Vector3 point, bool upright)
        {
            var entry = root.Find("残档/残档_" + name);
            Place(entry, desk.TransformPoint(point), Quaternion.Euler(upright ? 0 : 90, 270, 0));
            if (upright) entry.Find("DutyStand").localPosition = Vector3.zero;
            foreach (string key in new[] { "DutyBoard", "DutyBoardFar" })
            {
                var board = entry.Find(key);
                board.localPosition = Vector3.up * (upright ? .146f / entry.lossyScale.y : 0);
                board.localRotation = Quaternion.Euler(upright ? 14 : 0, 0, 0);
            }
            entry.GetComponent<LODGroup>().RecalculateBounds();
        }
        OnDesk("夜班须知", new Vector3(-.10f, .810f, .036f), true);
        OnDesk("值班记录", new Vector3(.292f, .82f, .016f), false);
        var rack = Furniture("BaggageRack", -49.24f, 94.034f, 127.22f, 90);
        Block(rack, "柜体", new Vector3(0, .42f, 0), new Vector3(1.4f, .84f, .55f));
        Block(rack, "背架", new Vector3(0, 1.025f, -.21f), new Vector3(1.37f, .37f, .12f));
        Place(root.Find("Items/Specimen_软盘1"), rack.TransformPoint(-.40f, .855f, .035f), east);

        var arcade = Furniture("ArcadeBay", -49.45f, 94.034f, 147.2f, 90);
        Block(arcade, "候车椅", new Vector3(-1.111f, .328f, .005f), new Vector3(1.32f, .656f, .53f));
        Block(arcade, "背板", new Vector3(-1.111f, .95f, -.32f), new Vector3(1.36f, 1.9f, .21f));
        Place(root.Find("街机/MC_街机模型"), arcade.position, east);
        Place(root.Find("街机/MC_币口"), arcade.TransformPoint(0, .30f, .46f), east);
        var charge = Furniture("ChargerBay", -49.2f, 94.031f, 144.5f, 90);
        Block(charge, "配线箱", new Vector3(.512f, .69f, -.04f), new Vector3(.32f, 1.38f, .48f));

        void Mount(Transform support, string name, Vector3 local, Vector3 angles)
        {
            var pickup = root.Find("废料/废料_" + name);
            Place(pickup, support.TransformPoint(local), support.rotation * Quaternion.Euler(angles));
        }
        var fire = Furniture("WorkFire", -15.32f, 108.817f, 153.94f, 270);
        Block(fire, "底座", new Vector3(0, .045f, 0), new Vector3(.52f, .09f, .36f));
        Block(fire, "背板", new Vector3(0, .585f, -.14f), new Vector3(.52f, 1.17f, .08f));
        Mount(fire, "灭火器_上层西", new Vector3(.05f, .1f, .018f), new Vector3(-90, -90, 0));
        var ppe = Furniture("WorkPPE", -13.78f, 108.806f, 172.06f, 270);
        Block(ppe, "柜体", new Vector3(0, .42f, 0), new Vector3(.96f, .84f, .59f));
        Block(ppe, "背板", new Vector3(0, 1.13f, -.253f), new Vector3(.96f, .58f, .08f));
        Mount(ppe, "防毒面具_隧道B", new Vector3(-.056f, .94f, .203f), Vector3.zero);
        var pa = Furniture("WorkPA", -4.53f, 108.8673f, 175.2f, 270);
        Block(pa, "柜体", new Vector3(0, .48f, 0), new Vector3(.91f, .96f, .63f));
        Block(pa, "背板", new Vector3(0, 1.19f, -.243f), new Vector3(.91f, .46f, .14f));
        Mount(pa, "喇叭_上层东", new Vector3(.04f, 1.087f, .04f), new Vector3(0, -20, 0));
        var cctv = Furniture("WorkCCTV", -21.06f, 108.806f, 195.78f, 180);
        Block(cctv, "护栏", new Vector3(0, .5f, 0), new Vector3(2.58f, 1, .1f));
        Block(cctv, "立柱", new Vector3(-.46f, 1.24f, 0), new Vector3(.16f, 2.48f, .16f));
        Mount(cctv, "探头_上层L2西北", new Vector3(.165f, .001f, .666f), new Vector3(0, 145, 0));
    }

    // The broken-wall prefabs used to support the landing and bury the two
    // wayfinding posts. Keep navigation, floor collision and the art in sync.
    static void SupplyRoute(Transform root, Transform fixtures, Action<Transform, string, bool> bind)
    {
        bind(Child(fixtures, "ServiceWay"), "ServiceWay", false);
        bind(Child(fixtures, "SouthLining"), "SouthLining", false);
        // Leave the load-bearing piers and their colliders intact. Their
        // concrete plinths are wider than the shafts, on both tunnel walls.
        var pierZ = new[] { 85.14f, 105.04469f, 134.39f, 154.2947f };
        for (int i = 0; i < pierZ.Length; ++i)
        foreach (bool west in new[] { false, true })
        {
            var pier = Child(fixtures, (west ? "西侧柱面" : "东侧柱面") + (i + 1));
            Place(pier, new Vector3(west ? -56.87f : -38.52f, 94.031f, pierZ[i]),
                  Quaternion.Euler(0, west ? 90 : 270, 0));
            bind(pier, "TunnelPier", false);
        }
        var table = Child(fixtures, "FuseBay");
        Place(table, new Vector3(-57.06f, 94.031f, 50.3f), Quaternion.Euler(0, 90, 0));
        bind(table, "FuseBay", false);
        Block(table, "工作台", new Vector3(0, .405f, 0), new Vector3(1.74f, .81f, .712f));
        Block(table, "低背板", new Vector3(0, 1.057f, -.292f), new Vector3(1.7f, .494f, .097f));

        var buffer = Child(fixtures, "BufferStop");
        Place(buffer, new Vector3(-52.533f, 94.031f, 188.2f), Quaternion.identity);
        bind(buffer, "BufferStop", false);
        Block(buffer, "缓冲梁", new Vector3(0, 1.17f, -.44f), new Vector3(4.12f, .43f, .31f));
        foreach (int side in new[] { -1, 1 })
            Block(buffer, side < 0 ? "西支架" : "东支架", new Vector3(side * 1.8f, .58f, .05f),
                  new Vector3(.64f, 1.16f, 1.72f));

        var stop = Child(fixtures, "NorthEnd");
        Place(stop, new Vector3(-47.55f, 94.031f, 189.75f), Quaternion.identity);
        bind(stop, "NorthEnd", false);
        Block(stop, "检修库封墙", new Vector3(0, 2.75f, -.025f), new Vector3(19.84f, 5.5f, .33f));
        var wall = Child(fixtures, "SwitchWall");
        Place(wall, new Vector3(-47.55f, 94.031f, 29.58f), Quaternion.identity);
        bind(wall, "SwitchWall", false);
        Block(wall, "主配电室背墙", new Vector3(0, 2.3f, .05f), new Vector3(19.82f, 4.6f, .18f));

        foreach (int mark in new[] { 64, 108 })
        {
            foreach (string prefix in new[] { "MC_箭头牌_z", "MC_箭头牌柱碰撞_z" })
            {
                var old = root.Find("MC_导视/" + prefix + mark);
                if (!old) continue;
                old.gameObject.SetActive(false);
                Record(old.gameObject);
            }
            var cabinet = Child(fixtures, mark == 64 ? "SouthFeeder" : "SupplyRepeater");
            var pos = mark == 64 ? new Vector3(-37.94f, 94.031f, 64) : new Vector3(-38.10f, 94.031f, 109.68f);
            Place(cabinet, pos, Quaternion.Euler(0, 270, 0));
            bind(cabinet, "SouthFeeder", false);
            Block(cabinet, "柜体", new Vector3(0, .68f, 0), new Vector3(2.69f, 1.36f, .59f));
        }

        var trench = Child(fixtures, "SouthTrench");
        Place(trench, new Vector3(-48.87f, 94.034f, 50.245f), Quaternion.identity);
        bind(trench, "SouthTrench", false);
        Block(trench, "开盖线槽", new Vector3(0, .53f, 0), new Vector3(2.07f, 1.06f, 4.87f));

        // InteractionRunner selects these papers by their registered interaction
        // points. The old pickup boxes stood 14–16 cm above the walking surface.
        foreach (string title in new[] { "配电纸条", "末班残页" })
        {
            var paper = root.Find("残档/残档_" + title).GetComponent<BoxCollider>();
            paper.isTrigger = true;
            Record(paper);
        }

        // Match the new posts. Preserve the authored stair slope and step heights.
        var stairs = root.Find("配电室/MC_钢梯碰撞");
        foreach (var side in new[] { "西", "东" })
        {
            float dx = side == "西" ? -.48f : .48f;
            foreach (var flight in new[] { "MC_堆梯", "MC_北梯" })
            {
                var rail = stairs.Find(flight + "_梯侧挡" + side);
                var p = rail.position;
                p.x = (flight == "MC_堆梯" ? -47f : -46.1f) + dx;
                Place(rail, p, rail.rotation);
            }
        }
        var platform = root.Find("配电室/MC_检修平台模型");
        // Leave the stair mouth and the cabinet recess open. The stops end
        // at the visible handrail, low enough to clear with a deliberate jump.
        void Rail(string name, float x, float z, float width, float depth)
        {
            Block(platform, "平台护栏_" + name, new Vector3(x, .52f, z), new Vector3(width, 1.04f, depth));
        }
        Rail("西", -1.68f, 0, .06f, 3.16f);
        Rail("东", 1.68f, 0, .06f, 3.16f);
        Rail("梯口西", -1.24f, 1.58f, .88f, .06f);
        Rail("梯口东", .94f, 1.58f, 1.48f, .06f);
        Rail("柜后西", -1.535f, -1.58f, .29f, .06f);
        Rail("柜后东", .935f, -1.58f, 1.49f, .06f);

        var landing = Child(platform, "ServiceLanding");
        bind(landing, "ServiceLanding", false);
        // Flat landings are joined on a bias. The middle box overlaps the two
        // ends at the mitres to keep the player grounded at both corners.
        void Panel(string name, Vector3 center, Vector3 size, float yaw = 0)
        {
            // Rotate each box about its own centre, not the platform origin.
            Block(landing, name, Vector3.zero, size);
            var section = landing.Find(name);
            section.localPosition = center;
            section.localRotation = Quaternion.Euler(0, yaw, 0);
        }
        Panel("上端", new Vector3(-.30f, -1.14f, 3.47f), new Vector3(1.28f, .16f, 1.14f));
        Panel("中段", new Vector3(-.75f, -1.14f, 4.97f), new Vector3(1.1522f, .16f, 2.624f), -25.821f);
        Panel("下端", new Vector3(-1.2f, -1.14f, 6.47f), new Vector3(1.28f, .16f, 1.14f));
        foreach (int side in new[] { -1, 1 })
        {
            string suffix = side < 0 ? "西" : "东";
            float dx = side * .585f;
            Panel("上端护栏" + suffix, new Vector3(-.30f + dx, -.54f, 3.47f), new Vector3(.06f, 1.04f, 1.16f));
            Panel("中段护栏" + suffix, new Vector3(-.75f + dx, -.54f, 4.97f), new Vector3(.06f, 1.04f, 2.09f), -25.821f);
            Panel("下端护栏" + suffix, new Vector3(-1.2f + dx, -.54f, 6.47f), new Vector3(.06f, 1.04f, 1.16f));
        }
    }

    static bool SupersededScenery(Transform t)
    {
        // Leave the tunnel seals (instances 1–18) and the upper station alone.
        const string broken = "PAEA01_GroundDecor_Wall_Exodus_broken_01a_PRE";
        switch (t.name)
        {
            case broken + " (19)":
            case broken + " (20)":
            case broken + " (21)":
            case broken + " (22)":
            case broken + " (23)":
            case "PAEA01_GroundDecor_Props_Box_T2_01a_PRE (7)":
            case "PAEA01_GroundDecor_Props_BriefCase_01a_PRE":
            case "PAEA01_GroundDecor_Props_SodaBox_01a_PRE (1)":
                return true;
            case broken:
                // These low, detached slabs jut out in front of the piers and
                // the west service walk. The north and south seals are numbered.
                return t.position.y < 95f && t.position.x < -54f && t.position.z > 120f && t.position.z < 192f;
            case "PAEA01_GroundDecor_Wall_broken_Exodus_01c_PRE":
                return Mathf.Abs(t.position.z - 106.91f) < .5f || Mathf.Abs(t.position.z - 188.646f) < .5f
                    || Mathf.Abs(t.position.z - 135.89f) < .5f || Mathf.Abs(t.position.z - 156.06f) < .5f;
            case "PAEA01_GroundDecor_Wall_broken_Exodus_01b_PRE Variant":
                return Mathf.Abs(t.position.z - 131.47f) < .5f;
            // Parcels which used to sit above those blocks.
            case "PAEA01_GroundDecor_Rubbish_Package_01b_PRE (7)":
            case "PAEA01_GroundDecor_Rubbish_Package_01b_PRE (8)":
            case "PAEA01_GroundDecor_Rubbish_Package_01b_PRE (11)":
            case "PAEA01_GroundDecor_Rubbish_Package_01a_PRE (11)":
                return t.position.x < -54f && t.position.y < 97f;
            case "PAEA01_GroundDecor_Rubbish_Trash_Exodus_01d_PRE":
                return Mathf.Abs(t.position.z - 57.91f) < .5f;
            default:
                return false;
        }
    }

    // The store's loose boards originally occupied a single plane, including
    // the threshold and the pallet feet. Keep the three out of the walkway.
    static void TidyStore(Scene scene)
    {
        var art = scene.GetRootGameObjects().Single(o => o.name.StartsWith("__EA_ART__", StringComparison.Ordinal));
        const string board = "PAEA01_TechRoom_Props_plank_01a_PRE (";
        foreach (var t in art.GetComponentsInChildren<Transform>(true))
        {
            Vector3 p = t.position;
            if (t.name == "PAEA01_GroundDecor_Wall_broken_01c_PRE (5)" &&
                (p - new Vector3(-12.24f, 109.948f, 147.7745f)).sqrMagnitude < .00001f)
            {
                // Recess this rubble slab from its two flanking modules.
                Place(t, new Vector3(-12.254f, 109.948f, 147.7535f), t.rotation);
            }
            if (!t.gameObject.activeSelf || p.z < 151.4f || p.z > 161.4f ||
                Mathf.Abs(p.y - 108.8168f) > .01f || !t.name.StartsWith(board, StringComparison.Ordinal) ||
                !t.name.EndsWith(")", StringComparison.Ordinal)) continue;
            if (!int.TryParse(t.name.Substring(board.Length, t.name.Length - board.Length - 1), out int id) ||
                id < 23 || id > 39 || id == 24 || id == 28 || id == 29) continue;
            t.gameObject.SetActive(false);
            Record(t.gameObject);
        }
    }

    static void ClearAisle(Scene scene, MetroTrackHazard rules)
    {
        TidyStore(scene);
        // Retire decoration instances and their colliders together. Restrict
        // the search to the original tunnel, never pickups or playable props.
        foreach (var root in scene.GetRootGameObjects())
        {
            if (!root.name.StartsWith("__EA_ART__", StringComparison.Ordinal)) continue;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.gameObject.activeSelf || !t.name.Contains("_PRE")) continue;
                if (SupersededScenery(t))
                {
                    t.gameObject.SetActive(false);
                    Record(t.gameObject);
                    continue;
                }
                bool litter = t.name.StartsWith("PAEA01_GroundDecor_Rubbish_", StringComparison.Ordinal);
                bool wood = t.name.StartsWith("PAEA01_TechRoom_euroPalet_", StringComparison.Ordinal)
                         || t.name.StartsWith("PAEA01_TechRoom_Props_plank_", StringComparison.Ordinal);
                if (!litter && !wood && t.name != "PAEA01_GroundDecor_Props_Box_T2_01a_PRE (8)") continue;
                var r = t.GetComponentInChildren<MeshRenderer>(true);
                if (!r) continue;
                var b = r.bounds;
                if (b.max.y < 94 || b.min.y > 95.2f || b.min.z > 191 || b.max.z < 40) continue;
                // A rubble prefab can extend almost a metre beyond its pivot.
                bool onBoard = rules.pads.Any(p => b.max.x >= p.xMin - .24f && b.min.x <= p.xMax + .24f
                                                && b.max.z >= p.zMin - .24f && b.min.z <= p.zMax + .24f);
                bool onIsland = b.min.x < -45.05f && b.max.x > -50.05f;
                bool entrance = litter && b.max.x > -41 && b.min.x < -38 && b.max.z > 130 && b.min.z < 135;
                // The loose parcel on the far pallet must go with its support.
                bool onPallet = t.name == "PAEA01_GroundDecor_Rubbish_Package_01b_PRE (10)";
                bool oldDesk = t.name == "PAEA01_GroundDecor_Props_Box_T2_01a_PRE (8)"
                            || t.name == "PAEA01_TechRoom_euroPalet_Expdus_01b_PRE (4)";
                if (!onBoard && !onIsland && !entrance && !onPallet && !oldDesk) continue;
                t.gameObject.SetActive(false);
                Record(t.gameObject);
            }
        }
    }

    // An edit-time snapshot lets Blender open with the same instances and pivots as Unity.
    // The game never reads JSON or the intermediate mesh stream.
    static void ExportLayout(Scene scene, Dictionary<string, Mesh> assets)
    {
        var rows = new List<string>();
        foreach (var go in scene.GetRootGameObjects())
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.enabled) continue;
            var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh :
                r.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
            if (!mesh || (mesh.name != GuideMesh && (!assets.TryGetValue(mesh.name, out var exact) || exact != mesh)))
                continue;
            var m = r.transform.localToWorldMatrix;
            var values = Enumerable.Range(0, 16).Select(i => m[i / 4, i % 4].ToString("R", CultureInfo.InvariantCulture));
            rows.Add("[\"" + mesh.name + "\",[" + string.Join(",", values) + "]]");
        }
        rows.Sort(StringComparer.Ordinal);
        File.WriteAllText("BlenderSource/MetroSurface/placement.json", "[\n" + string.Join(",\n", rows) + "\n]\n");
    }
}
