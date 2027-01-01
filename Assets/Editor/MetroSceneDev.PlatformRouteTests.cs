using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MetroSceneDev
{
    /// <summary>
    /// 从 Metro 单独 Play，验收 03 供电牌前净空、线槽绕行、两段钢梯和转折平台。
    /// 同步走完往返，途中不传送。只查询轨排规则，无需触发扣电或改动复电状态。
    /// </summary>
    public static string PT_PlatformRoute()
    {
        const string test = nameof(PT_PlatformRoute);
        if (!Application.isPlaying || SceneManager.GetActiveScene().name != "Metro" || SaveSystem.IsBound)
            return test + " 需要从 Metro 直接进入未绑定存档的 Play 会话。";
        var player = PlayerRef.Root;
        var cc = PlayerRef.Controller;
        var root = GameObject.Find("MetroGameplay");
        var hz = root ? root.GetComponentInChildren<MetroTrackHazard>() : null;
        if (!player || !cc || !cc.enabled || !hz || hz.IsPushing)
            return test + " 玩家、轨道规则尚未就绪或正在击退。";

        if (hz.ActiveGroundCount > 0)
            return test + " 请在临时接地结束后重试。";

        var original = player.position;
        var facing = player.rotation;
        var report = new StringBuilder();
        int passed = 0, failed = 0, samples = 0;
        void Check(bool ok, string detail)
        {
            if (ok) passed++; else failed++;
            report.AppendLine((ok ? "  ✓ " : "  ✗ ") + detail);
        }

        // 仅检查终点会漏掉角色侧滑绕过的障碍，以及单独恢复的旧墙渲染。
        bool Active(string path)
        {
            // 使用完整路径时，Unity 可能返回已停用的子物件。
            var obj = GameObject.Find(path);
            return obj && obj.activeInHierarchy;
        }
        Check(!Active("PAEA01_GroundDecor_Wall_Exodus_broken_01a_PRE (21)"), "03 供电柜前的旧坍塌墙未启用");
        foreach (int z in new[] { 64, 108 })
            Check(!Active("MetroGameplay/MC_导视/MC_箭头牌_z" + z)
               && !Active("MetroGameplay/MC_导视/MC_箭头牌柱碰撞_z" + z),
                "旧箭头与牌柱碰撞未启用 z=" + z);
        foreach (string title in new[] { "配电纸条", "末班残页" })
        {
            var paper = root.transform.Find("残档/残档_" + title);
            var box = paper ? paper.GetComponent<BoxCollider>() : null;
            Check(box && box.isTrigger, title + " 不垫高落脚面");
        }
        var platform = root.transform.Find("配电室/MC_检修平台模型");
        foreach (string section in new[] { "西", "东", "梯口西", "梯口东", "柜后西", "柜后东" })
        {
            var t = platform ? platform.Find("平台护栏_" + section) : null;
            var rail = t ? t.GetComponent<BoxCollider>() : null;
            Check(rail && rail.enabled && !rail.isTrigger && rail.gameObject.activeInHierarchy
                && Mathf.Abs(rail.bounds.max.y - 97.02f) < .015f, "主柜平台护栏 " + section);
        }

        var bridge = new Vector3(-52.55f, 94.55f, SouthBridgeZ);
        var bare = new Vector3(-52.55f, FloorY, 60f);
        var edge = new Vector3(-44.43f, 95.98f, 31.9f);
        Check(hz.OnTrack(bridge) && hz.OnPad(bridge) && !hz.InDanger(bridge), "西走道南段过轨板绝缘");
        Check(hz.OnTrack(bare) && !hz.OnPad(bare) && hz.InDanger(bare), "过轨板以北裸轨对照点有危险");
        Check(hz.OnTrack(edge) && hz.OnPad(edge) && !hz.InDanger(edge), "配电室平台东沿绝缘");

        // y 是落脚面高度，只用于校验。垂直位移由控制器与场景碰撞决定。
        var route = new[]
        {
            new Vector3(-46.49f, FloorY, 68f),
            new Vector3(-46.49f, FloorY, 59.2f),
            new Vector3(-46.35f, FloorY, 54.1f),
            new Vector3(-46.35f, FloorY, 46.15f),
            new Vector3(-47f, FloorY, 41f),
            new Vector3(-47f, 94.92f, 37.4f),
            new Vector3(-46.1f, 94.92f, 35.54f),
            new Vector3(-46.1f, 95.98f, 32.02f)
        };
        bool Walk(Vector3 target)
        {
            var goal = new Vector2(target.x, target.z);
            // 限制步数，碰到未清理的旧墙或遗留的牌柱碰撞时报告卡点。
            for (int i = 0; i < 400; i++)
            {
                var p = player.position;
                if (hz.InDanger(p) || (hz.OnTrack(p) && !hz.OnPad(p))) return false;
                if (p.z > 59.2f && p.z < 68f && Mathf.Abs(p.x + 46.49f) > .05f) return false;
                if (p.z > 34.7f && p.z < 38.25f && Mathf.Abs(p.y - cc.skinWidth - 94.92f) > .10f)
                    return false;
                var delta = goal - new Vector2(p.x, p.z);
                if (delta.magnitude < .017f)
                    return Mathf.Abs(p.y - cc.skinWidth - target.y) < .10f;
                var step = Vector2.ClampMagnitude(delta, .045f);
                cc.Move(new Vector3(step.x, -.04f, step.y));
                samples++;
            }
            return false;
        }

        try
        {
            PlayerRef.Teleport(new Vector3(-46.49f, 94.12f, 68f), Quaternion.Euler(0, 180, 0));
            Physics.SyncTransforms();
            cc.Move(Vector3.down * .08f);
            for (int leg = 1; leg <= (route.Length - 1) * 2; leg++)
            {
                bool outward = leg < route.Length;
                int index = outward ? leg : (route.Length - 1) * 2 - leg;
                bool ok = Walk(route[index]);
                Check(ok, (outward ? "往主配电室" : "返回站厅") + " 目标面 " + route[index].ToString("F2")
                    + " 实际位置 " + player.position.ToString("F3"));
                if (!ok) break;
            }
        }
        finally
        {
            PlayerRef.Teleport(original, facing);
            Physics.SyncTransforms();
        }
        return $"{test}: {passed} passed, {failed} failed, {samples} moves\n" + report;
    }
}
