using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 值班播报（文字版语音日志）：进入层域时在屏幕左上打字机式播报当班规则提醒
/// （Metro=渐熄/撤离窗口/黑暗加倍；其余层域占位文案）。每世界每次会话只播一次。
/// CRT 终端风格；双世界各挂一份时先到者独占渲染。
/// </summary>
public class DutyBriefing : MonoBehaviour
{
    private static DutyBriefing renderOwner;
    private static readonly HashSet<string> played = new HashSet<string>();

    private string world = "";
    private string[] lines = new string[0];
    private float shownAt = -99f;
    private const float Duration = 7.5f;

    private void Awake()
    {
        if (renderOwner != null && renderOwner != this) return;
        renderOwner = this;
    }

    private void Start()
    {
        WorldPresence.OnChanged += HandleWorldChanged;
        // 从异世界直接进 Play（开发流）时开场即播
        if (!WorldPresence.InHome) HandleWorldChanged();
    }

    private void OnDestroy()
    {
        WorldPresence.OnChanged -= HandleWorldChanged;
        if (renderOwner == this) renderOwner = null;
    }

    private void HandleWorldChanged()
    {
        if (WorldPresence.InHome) return;
        string w = WorldPresence.Current;
        if (string.IsNullOrEmpty(w) || played.Contains(w)) return;
        played.Add(w);
        world = w;
        lines = BriefingOf(w);
        shownAt = Time.unscaledTime;
    }

    private static string[] BriefingOf(string world)
    {
        switch (world)
        {
            case "Metro":
                return new[]
                {
                    "值班日志 · Metro 站",
                    "该站照明每 90 秒熄灭一段；黑暗区段耗电 1.5 倍。",
                    "撤离窗口随进站开启——归途门将按时锁死。",
                    "手电筒（F）省命也费电。祝当班顺利。",
                };
            // 昼夜合并进同一个 Factory 场景：场景名不再区分昼夜，
            // 播报内容跟随 FactoryShift.Current（进厂那一刻在哪个班就给哪一份）。
            case "Factory":
            case "FactoryDay":
            case "FactoryNight":
                return FactoryShift.Current == FactoryShift.Phase.Day
                    ? new[]
                    {
                        "值班日志 · 工厂 · 白班",
                        "怀表按 Q 在白班与夜班之间翻面——两班是同一座厂房的两张底片。",
                        "白班路被塌方堵死，走廊里还有定时喷出的高温蒸汽——看准间隔再过。",
                        "夜班路通，但深区烧成了火海：换白班穿过去，再换回夜班。",
                    }
                    : new[]
                    {
                        "值班日志 · 工厂 · 夜班",
                        "夜班路是通的，但异常会显形：机器自转、巡检的光，偶尔还有挂钟倒着走。",
                        "挂钟倒走时怀表拨不动——等钟停下再换班。",
                        "夜班不掉电。祝交接顺利。",
                    };
            case "Flooded_Grounds":
                return new[]
                {
                    "值班日志 · 水淹区",
                    "积水区域注意短路风险（调查中）。",
                    "沿高处行进，保存电量。",
                };
            case "Shrine":
            case "Shrine_game":
                return new[]
                {
                    "值班日志 · 荒废神社",
                    "该层域无当班记录，回收目标待登记。",
                    "地形开阔、遮蔽少，保持警惕。",
                };
            case "OfficePack":
            case "OfficePack_game":
                return new[]
                {
                    "值班日志 · 废弃办公层",
                    "多层结构，地下室与楼上均可通行。",
                    "该层域尚未建档，异常类型未知。",
                };
            case "Laboratory":
                return new[]
                {
                    "值班日志 · 废弃实验室",
                    "该层域无当班记录，设备已停摆。",
                    "室内隔断多，注意视线死角。",
                };
            default:
                return new[] { "值班日志 · 未知层域", "无当班记录。保持谨慎。" };
        }
    }

    private void OnGUI()
    {
        if (renderOwner != null && renderOwner != this) return;
        float t = Time.unscaledTime - shownAt;
        if (t < 0f || t > Duration) return;

        float a = Mathf.Clamp01((Duration - t) / 0.8f);
        var prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);

        float W = CrtTheme.Px(420f);
        float H = CrtTheme.Px(30f + lines.Length * 20f);
        // 右上角：与订单板同侧但排在它下方——播报是"过场"内容，压在常驻面板上会互相挡字。
        var panel = new Rect(Screen.width - W - CrtTheme.Px(22f), OrderBoard.PanelBottom + CrtTheme.Px(10f), W, H);
        CrtTheme.Panel(panel, "FYP // 值班播报");

        float x = panel.x + CrtTheme.Px(12f);
        float y = panel.y + CrtTheme.Px(28f);
        float w = panel.width - CrtTheme.Px(24f);

        for (int i = 0; i < lines.Length; i++)
        {
            // 打字机：逐行揭示（每行 1.1s，跳过第一行标题的延迟）
            string line = CrtTheme.Reveal(EmfStorm.Scramble(lines[i]), t - i * 1.1f, 28f);
            GUI.Label(new Rect(x, y, w, CrtTheme.Px(18f)), line,
                CrtTheme.Style(i == 0 ? 13 : 12, i == 0 ? CrtTheme.Ink : CrtTheme.InkDim, false));
            y += CrtTheme.Px(20f);
        }

        GUI.color = prev;
    }
}
