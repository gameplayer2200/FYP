using UnityEngine;

/// <summary>
/// 光控实体墙：不靠美术装饰，直接用「光暗 / 灯色」切换碰撞与显隐。
/// 打开时墙消失且可穿过；关闭时墙实体化并挡住玩家——让光成为真正的通路开关。
/// </summary>
public class VerificationLightGate : MonoBehaviour
{
    public enum Mode
    {
        OpenWhenDark,        // 全暗期才消失（折叠缝）
        OpenWhenLit,         // 亮期才消失（真门）
        OpenWhenSignalGreen, // 绿灯才消失（信号走廊）
        OpenWhenCyanLeft,    // 回环偶数次时左支廊冷青，右支廊封堵
        OpenWhenCyanRight
    }

    public Mode mode;
    public bool IsOpen { get; private set; }

    private Collider col;
    private Renderer rend;

    private void Awake()
    {
        col = GetComponent<Collider>();
        rend = GetComponent<Renderer>();
    }

    public void Apply(bool lit, bool signalGreen, int loopCount)
    {
        bool cyanLeft = (loopCount % 2 == 0);
        switch (mode)
        {
            case Mode.OpenWhenDark: IsOpen = !lit; break;
            case Mode.OpenWhenLit: IsOpen = lit; break;
            case Mode.OpenWhenSignalGreen: IsOpen = signalGreen; break;
            case Mode.OpenWhenCyanLeft: IsOpen = lit && cyanLeft; break;
            case Mode.OpenWhenCyanRight: IsOpen = lit && !cyanLeft; break;
        }
        // 通路打开时整块隐身，关闭时实体化为一堵普通墙
        if (col != null) col.enabled = !IsOpen;
        if (rend != null) rend.enabled = !IsOpen;
    }
}
