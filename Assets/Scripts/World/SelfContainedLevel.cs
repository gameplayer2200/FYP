using UnityEngine;

/// <summary>
/// 旧版独立关卡标记（保留兼容；官方测试入口是主工具栏「单世界测试」按钮）。
/// 普通 Play 不会自动进入测试模式；只有按钮写入一次性请求后 WorldTestMode 才为 true。
/// 若正式会话下场景仍带此旧标记，则跳过世界装载目标，但仍播放正常开机动画。
/// </summary>
public class SelfContainedLevel : MonoBehaviour
{
}
