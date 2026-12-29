using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class MetroField
{
    // 工作台导线只在表盖打开时伸出，不改变拾取物本身的碰撞范围。
    LineRenderer ground, live;
    float wireReach, reveal, redial;
    Vector3 boardHome;
    GameObject missed;

    LineRenderer Lead(Color color)
    {
        var cable = new GameObject("M217 · 表线").AddComponent<LineRenderer>();
        cable.transform.SetParent(board,false);
        cable.gameObject.layer = board.gameObject.layer;
        cable.positionCount = 15;
        cable.useWorldSpace = false;
        cable.startWidth = cable.endWidth = .009f;
        cable.numCapVertices = 3;
        cable.numCornerVertices = 2;
        cable.startColor = cable.endColor = color;
        cable.shadowCastingMode = ShadowCastingMode.Off;
        cable.sharedMaterial = InkMaterial();
        return cable;
    }
    Material InkMaterial()
    {
        if (!dropsMaterial) dropsMaterial = new Material(Shader.Find("Sprites/Default"));
        return dropsMaterial;
    }
    void Curve(LineRenderer cable,float side)
    {
        for (int j=0;j<cable.positionCount;j++) {
            float t = (float)j/(cable.positionCount-1);
            float bow = Mathf.Sin(t*Mathf.PI);
            cable.SetPosition(j, new Vector3(side*(.089f+.06f*t+.053f*bow),
                -.33f*t-.02f*bow, -.04f-.22f*t-.043f*bow-.075f*(1-wireReach)*(1-t)));
        }
    }
    void HardwareFeedback()
    {
        if (board.gameObject.activeSelf) {
            if (!ground) {
                ground=Lead(new Color(.055f,.065f,.07f));
                live=Lead(new Color(.69f,.082f,.048f));
            }
            wireReach = Mathf.MoveTowards(wireReach,panel==Page.Wire ? 0 : 1,5*Time.deltaTime);
            reveal = Mathf.MoveTowards(reveal,1,3.1f*Time.deltaTime);
            board.localPosition=boardHome+Vector3.forward*((1-reveal)*.083f);
            board.localRotation=Quaternion.Euler(-51*(1-reveal),0,0);
            Curve(ground,-1);
            Curve(live,1);
        } else reveal = wireReach = 0;
        if (redial>0) {
            redial=Mathf.Max(0,redial-Time.deltaTime);
            hall.telephone.GetComponent<HardwareMotion>().DialImpulse=redial;
        }
        // 退票时，一瞬间的错帧把原窗口值班员叠进闸机后方。
        if (missed) missed.SetActive(panel>=Page.Clock && panel<=Page.Owner && Time.time < errorEnd-1.12f);
    }
    void MissedTrain()
    {
        if (!missed) {
            missed = Instantiate(hall.attendant,transform,false);
            missed.name = "00 · 退票残影";
            var renderer = missed.GetComponentInChildren<Renderer>(true);
            missed.SetActive(true);
            if (renderer) {
                Vector3 at = punch.parent.TransformPoint(new Vector3(-.35f,1.24f,.51f));
                missed.transform.position += at-renderer.bounds.center;
            }
        }
        missed.SetActive(true);
    }
}
