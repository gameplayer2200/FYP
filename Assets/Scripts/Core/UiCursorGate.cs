using UnityEngine;

/// <summary>
/// 鼠标接管标记（Core）：有模态 UI（回收商店）打开时置位。
///
/// 为什么要这个闸：PlayerMovement 在鼠标解锁时「点左键就重新锁定」，
/// 商店面板需要鼠标点击购买，若不加闸，第一次点击就会被判成"回到游戏"，
/// 指针立刻锁死、点不到第二下。打开面板期间由 UI 独占鼠标，关闭后按原状态还原。
/// </summary>
public static class UiCursorGate
{
    /// <summary>是否有 UI 正在接管鼠标（此时 PlayerMovement 不旋转视角、不重锁指针）。</summary>
    public static bool Active { get; private set; }

    /// <summary>滚轮是否被世界交互（如转阀门）占用——占用时物品栏不再切换选中格。</summary>
    public static bool ScrollCaptured { get; set; }

    public static void Acquire() { Active = true; }
    public static void Release() { Active = false; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Boot() { Active = false; ScrollCaptured = false; }
}
