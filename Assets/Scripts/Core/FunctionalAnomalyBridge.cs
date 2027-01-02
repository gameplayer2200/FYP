using UnityEngine;

/// <summary>
/// 世界层（World）把有功能的异常物交给背包的桥（换班怀表 / 发条提灯 / 掌心魔方）。
/// World 不能引用 Content（ADR-0004 单向依赖），按类型名找到玩家身上的 Inventory 组件，
/// 调用同名无参方法（AddShiftWatch / AddLantern / AddPalmCube）；失败返回 false（通常是五格已满）。
/// </summary>
public static class FunctionalAnomalyBridge
{
    public static bool TryAdd(string methodName)
    {
        Transform root = PlayerRef.Root;
        if (root == null) return false;
        var components = root.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
        {
            var mb = components[i];
            if (mb == null || mb.GetType().Name != "Inventory") continue;
            var method = mb.GetType().GetMethod(methodName);
            return method != null && (bool)method.Invoke(mb, null);
        }
        return false;
    }
}
