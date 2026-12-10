using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 静态状态审计（2026-11，配合 AGENTS.md §7 第 14 条）。
///
/// 背景：`Crosshair.holdRatio` 是 Core 里的静态桥，`HeldItem.Update()` 里「未携带」
/// 的分支却无条件调 `ClearHoldCharge()`。场景里有 6 个道具实例，5 个没拿在手上的
/// 每帧都把持有者刚写的蓄力进度清成 -1——表现为「道具能丢，但蓄力白圈永远不出现」。
///
/// 根因不是漏写一行清理，而是**把 MonoBehaviour 的静态字段当成了私有变量**：
/// 场景里同类组件往往有多个实例，任何一个逐帧写静态字段都会覆盖别人的写入。
///
/// 本工具做的事：列出所有「MonoBehaviour + 非 readonly/const 静态可变字段」的类型，
/// 供人工复核。**不自动判错**——静态分析无法可靠判断某个写操作是否只在特定分支执行
/// （本轮的 bug 恰恰是「在 early-return 里无条件写」），误报会淹没真问题。
///
/// 用法：菜单 FYP/静态状态审计。
/// </summary>
public static class StaticStateAudit
{
    private const string ScriptRoot = "Assets/Scripts";

    private class Hit
    {
        public Type Type;
        public string Assembly;
        public bool IsMonoBehaviour;
        public List<string> Fields = new List<string>();
    }

    [MenuItem("FYP/静态状态审计")]
    public static void Run()
    {
        var hits = Collect();
        var sb = new StringBuilder();
        int mono = 0, plain = 0;

        sb.AppendLine("=== 静态可变字段审计 ===");
        sb.AppendLine("扫描范围：" + ScriptRoot + "（已编译进各程序集的类型）");
        sb.AppendLine();

        foreach (var h in hits)
        {
            if (h.IsMonoBehaviour) mono++; else plain++;
            string tag = h.IsMonoBehaviour ? "[MonoBehaviour·多实例风险]" : "[静态类/普通类·通常安全]";
            sb.AppendLine(tag + " " + h.Type.FullName + "   (" + h.Assembly + ", " + h.Fields.Count + " 个)");
            foreach (var f in h.Fields) sb.AppendLine("    · " + f);
            sb.AppendLine();
        }

        sb.AppendLine("---");
        sb.AppendLine("合计：" + hits.Count + " 个类型（MonoBehaviour " + mono + " 个，其他 " + plain + " 个）");
        sb.AppendLine();
        sb.AppendLine("复核要点：MonoBehaviour 类里的静态可变字段，若在 Update/OnGUI 等逐帧路径");
        sb.AppendLine("被任何一个实例无条件写入，就会覆盖其他实例的写入（AGENTS.md §7 第 14 条）。");
        sb.AppendLine("新增这类字段前先问：这个类在场景里有几个实例？");

        Debug.Log(sb.ToString());
        // 不用 EditorUtility.DisplayDialog：模态框会阻塞 Editor 主线程，
        // 远程调用（MCP / execute_code）时会一直挂到超时。结果只在 Console 里给出。
        Debug.Log("[静态状态审计] 共 " + hits.Count + " 个类型含静态可变字段（MonoBehaviour " + mono + " 个，其他 " + plain + " 个）。详单见上一条。");
    }

    /// <summary>扫全部已加载程序集里、源码位于 Assets/Scripts 下的类型。</summary>
    private static List<Hit> Collect()
    {
        var result = new List<Hit>();
        var seen = new HashSet<Type>();

        // 只查项目自己的程序集：以 FYP. 开头的（ADR-0004 的分层）
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            string an = asm.GetName().Name;
            if (!an.StartsWith("FYP.", StringComparison.Ordinal)) continue;

            Type[] types;
            try { types = asm.GetTypes(); }
            catch (ReflectionTypeLoadException e)
            {
                types = Array.FindAll(e.Types, t => t != null);
            }
            catch (Exception) { continue; }

            foreach (var t in types)
            {
                if (t == null || seen.Contains(t)) continue;
                seen.Add(t);
                if (!IsProjectType(t)) continue;

                var fields = CollectFields(t);
                if (fields.Count == 0) continue;

                result.Add(new Hit
                {
                    Type = t,
                    Assembly = an,
                    IsMonoBehaviour = typeof(MonoBehaviour).IsAssignableFrom(t),
                    Fields = fields
                });
            }
        }

        result.Sort((a, b) =>
        {
            if (a.IsMonoBehaviour != b.IsMonoBehaviour) return a.IsMonoBehaviour ? -1 : 1;
            return string.Compare(a.Type.FullName, b.Type.FullName, StringComparison.Ordinal);
        });
        return result;
    }

    /// <summary>该类型的脚本文件是否在 Assets/Scripts 下（排除第三方与 Editor 脚本）。</summary>
    private static bool IsProjectType(Type t)
    {
        // 编译器生成的闭包/迭代器类跳过
        if (t.Name.IndexOf('<') >= 0) return false;
        if (t.Namespace != null && t.Namespace.StartsWith("Unity", StringComparison.Ordinal)) return false;

        // 用脚本路径做二次确认（MonoScript 是 Editor 侧的权威来源）
        string[] guids = AssetDatabase.FindAssets("t:MonoScript " + t.Name, new[] { ScriptRoot });
        foreach (var g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (string.IsNullOrEmpty(p)) continue;
            if (!p.StartsWith(ScriptRoot, StringComparison.OrdinalIgnoreCase)) continue;
            if (Path.GetFileNameWithoutExtension(p) == t.Name) return true;
        }
        return false;
    }

    /// <summary>非 readonly、非 const、非编译器生成的静态字段。</summary>
    private static List<string> CollectFields(Type t)
    {
        var list = new List<string>();
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        for (var cur = t; cur != null && cur != typeof(object); cur = cur.BaseType)
        {
            FieldInfo[] fs;
            try { fs = cur.GetFields(flags); }
            catch (Exception) { break; }

            foreach (var f in fs)
            {
                if (!f.IsStatic) continue;
                if (f.IsLiteral) continue;                 // const
                if (f.IsInitOnly) continue;                // readonly
                if (f.Name.IndexOf('<') >= 0) continue;    // 编译器生成的 backing field
                if (f.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)) continue;

                string mods = f.IsPublic ? "public" : (f.IsFamily ? "protected" : "private");
                list.Add(mods + " static " + ShortTypeName(f.FieldType) + " " + f.Name);
            }
            flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        }

        list.Sort(StringComparer.Ordinal);
        return list;
    }

    private static string ShortTypeName(Type t)
    {
        if (t == typeof(int)) return "int";
        if (t == typeof(float)) return "float";
        if (t == typeof(bool)) return "bool";
        if (t == typeof(string)) return "string";
        if (t == typeof(double)) return "double";
        if (t == typeof(long)) return "long";
        return t.Name;
    }
}
