using System.Collections;
using UnityEngine;

/// <summary>表世界检修工位。各级模块在原滑轨上装卸，出勤和检测通过事件交给地铁工位。</summary>
public sealed class MetroServiceRobot : MonoBehaviour
{
    public MetroConcourse hall;
    public MetroRobotPart core;
    public MetroRobotPart[] modules;
    public MetroRobotPart optics;
    // World 不依赖 Metro。旧场景没有工位组件时，胸口仍直接给出巡检提示。
    public event System.Action ConsoleRequested;
    public event System.Action<MetroRobotPart> ModuleMounted;
    public bool Travelling { get; set; }
    bool busy;
    float yaw;

    public bool Ready
    {
        get
        {
            foreach (var part in modules) if (!part.attached) return false;
            return true;
        }
    }

    void Start() { RefreshLabels(); }

    void OnDisable()
    {
        StopAllCoroutines();
        if (!busy) return;
        busy = false;
        foreach (var part in modules)
            if (part) part.transform.localPosition = part.attached ? part.socket : part.parked;
        if (core) RefreshLabels();
    }

    void Update()
    {
        if (GamePause.Paused || busy || Travelling || !Ready || !hall.station.PlayerInZone || !PlayerRef.Root) return;
        var p = transform.InverseTransformPoint(PlayerRef.Root.position);
        float wanted = p.z > 0 && p.sqrMagnitude < 36 ? Mathf.Clamp(Mathf.Atan2(p.x,p.z)*Mathf.Rad2Deg,-31,31) : 0;
        if (Mathf.Approximately(yaw,wanted)) return;
        yaw = Mathf.MoveTowards(yaw, wanted, Time.deltaTime*86f);
        optics.transform.localRotation = Quaternion.Euler(0,yaw,0);
    }

    void RefreshLabels()
    {
        int count = 0;
        foreach (var p in modules)
        {
            if (p.attached) count++;
            p.GetComponent<InteractionLabel>().Text = (p.attached ? "拆下 · " : "装上 · ") + p.partName;
        }
        core.GetComponent<InteractionLabel>().Text = busy ? "机械臂运行中" :
            Ready ? (ConsoleRequested != null ? "检修终端 · 异常物与巡检" : "读取站内巡检报告") : "自动组装 · " + count + "/" + modules.Length;
    }

    public void Operate(MetroRobotPart part)
    {
        if (busy || Travelling || GamePause.Paused || !PlayerInputGate.CanAct ||
            !hall.station.PlayerInZone || part.robot != this) return;
        if (part == core && Ready)
        {
            if (ConsoleRequested != null) ConsoleRequested();
            else Report();
            return;
        }
        StartCoroutine(Assemble(part));
    }

    IEnumerator Assemble(MetroRobotPart selected)
    {
        busy = true;
        RefreshLabels();
        yaw = 0;
        optics.transform.localRotation = Quaternion.identity;
        foreach (var p in modules)
        {
            if (selected == core ? p.attached : p != selected) continue;
            bool connecting = !p.attached;
            var from = p.transform.localPosition;
            var to = connecting ? p.socket : p.parked;
            for (float t = 0; t < 1;)
            {
                yield return null;
                if (GamePause.Paused) continue;
                t = Mathf.Min(1,t + Time.deltaTime / .62f);
                float ease = Mathf.SmoothStep(0,1,t);
                p.transform.localPosition = Vector3.Lerp(from,to,ease);
            }
            p.transform.localPosition = to;
            p.attached = connecting;
            RefreshLabels();
        }
        busy = false;
        RefreshLabels();
        if (!hall.station.PlayerInZone || !PlayerRef.Root ||
            (PlayerRef.Root.position - transform.position).sqrMagnitude > 25f) yield break;
        if (Ready) Report();
        else if (selected != core && selected.attached && ModuleMounted != null) ModuleMounted(selected);
        else HintToast.Show(selected.partName + (selected.attached ? "已接通" : "已拆下") + " · 对准胸口可自动组装");
    }

    void Report()
    {
        // No reward or quest mutations. Each check observes current, local scene state.
        string hint;
        if (hall.telephone && hall.telephone.activeSelf) hint = "调度室的电话还在响。可这条线已经剪断了。";
        else if (!hall.upstream.IsClosed) hint = "先到上层远厅取万用表，合上副闸，B 梯才能通行。";
        else if (hall.ticket && hall.ticket.activeSelf) hint = "站钟下的托盘里，有张零点发车的票。";
        else if (hall.meter && hall.meter.activeSelf) hint = "西侧泵房，两只红色阀轮之间，电表正在倒走。";
        else if (!hall.station.IsRestored) hint = "副闸已合。到南端主配电室测线，再合主闸。";
        else hint = "供电已恢复。带上异常物，按过轨板的黄线回归途门。";
        HintToast.Show("巡检记录 · " + hint, 5f);
    }
}
