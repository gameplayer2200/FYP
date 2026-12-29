using UnityEngine;

public sealed partial class MetroWorkshop
{
    // 路径全部在检修台局部坐标内，先向左避开托盘，降到二层地面后，经通道口分岔。
    // 返程沿原车辙倒车回坞。桌面、底座和扫描臂留在原位。
    static readonly Vector3 Rail = new Vector3(-.66f,0,0), Edge = new Vector3(-1.06f,0,1.07f),
        Landing = new Vector3(-1.06f,-.862f,1.17f), Aisle = new Vector3(-1.06f,-.862f,4.03f);
    const float Outward = 5.1f, Observe = 1.6f, RoundTrip = Outward*2 + Observe;
    float elapsed;
    string finding;
    string Destination => route == 0 ? "调度室" : "上层回廊";

    void Dispatch()
    {
        elapsed = 0;
        finding = null;
        LastReport = null;
        SetTravelling(true);
        HintToast.Show("履带启动 · 前往" + Destination + "，预计 12 秒后返回。");
    }

    void SetTravelling(bool moving)
    {
        robot.Travelling = moving;
        if (robot.core) robot.core.enabled = !moving;
        foreach (var module in robot.modules) if (module) module.enabled = !moving;
    }

    void ReturnToDock()
    {
        Pose(Vector3.zero,0,0);
        SetTravelling(false);
    }

    static void Place(MetroRobotPart part, Vector3 offset, Quaternion rotation, float lift)
    {
        if (!part) return;
        Vector3 socket = part.socket;
        if (Mathf.Abs(socket.x)>.3f) socket.y += .115f * lift;
        part.transform.SetLocalPositionAndRotation(offset + rotation*socket,rotation);
    }

    void Pose(Vector3 offset, float turn, float lift)
    {
        var rotation = Quaternion.Euler(0,turn,0);
        Place(robot.core,offset,rotation,0);
        foreach (var module in robot.modules) Place(module,offset,rotation,lift);
    }

    static Vector3 Glide(Vector3 a, Vector3 b, float t) => Vector3.Lerp(a,b,Mathf.SmoothStep(0,1,t));

    void TickPatrol()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= RoundTrip) {
            ReturnToDock();
            LastReport = finding;
            if (WorldPresence.Current == "Metro") {
                Click();
                HintToast.Show("检修机归位 · " + LastReport, 5f);
            }
            return;
        }
        float t = Mathf.Min(elapsed,RoundTrip-elapsed);
        float turn = route == 0 ? -90 : 90;
        if (t < .58f) Pose(Glide(Vector3.zero,Rail,t/.58f),0,t/.58f);
        else if (t < 1.18f) Pose(Glide(Rail,Edge,(t-.58f)/.6f),0,1);
        else if (t < 1.67f) Pose(Glide(Edge,Landing,(t-1.18f)/.49f),0,1);
        else if (t < 2.99f) Pose(Glide(Landing,Aisle,(t-1.67f)/1.32f),0,1);
        else if (t < 3.43f) Pose(Aisle,turn*Mathf.SmoothStep(0,1,(t-2.99f)/.44f),1);
        else {
            var target = Aisle;
            target.x = route == 0 ? -4.37f : 3.52f;
            Pose(Glide(Aisle,target,(t-3.43f)/(Outward-3.43f)),turn,1);
            if (t >= Outward) {
                float phase = (elapsed-Outward) * Mathf.PI * 2 / Observe;
                robot.optics.transform.localRotation = Quaternion.Euler(0,turn + 34*Mathf.Sin(phase),0);
                if (finding == null) finding = Survey();
            }
        }
    }

    string Survey()
    {
        var hall = robot.hall;
        string line;
        if (route == 0) {
            line = hall.telephone && hall.telephone.activeSelf
                ? "断线听筒仍有信号。先听完，再回拨。" : "座机无回应。" + MetroPacing.Forecast;
        } else {
            line = hall.upstream && !hall.upstream.IsClosed
                ? "副闸未合。先到远厅取万用表。" :
                hall.station.IsRestored ? "主副闸均已接通，00 号门可验票。" : "副闸已合，去南端主配电室测线。";
        }
        // 仅回报玩家已读过的凭条或站务记录，绝不提前揭示锁柜答案。
        var reverse = MetroReverse.Active;
        if (reverse && reverse.ReadReceipt) line += " 凭条 " + reverse.LockerNumber.ToString("00") + " 号。";
        else if (reverse && reverse.ReadRecord) line += " 线路 " + reverse.Line + "。";
        if (Random.value < .25f) line += " 同一编号有两次回程记录。";
        return Destination + " · " + line;
    }
}
