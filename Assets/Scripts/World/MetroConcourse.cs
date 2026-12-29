using UnityEngine;

/// <summary>Metro 表世界换乘厅。副闸是唯一的门锁状态源，断电表演不影响通行。</summary>
[DisallowMultipleComponent]
public sealed class MetroConcourse : MonoBehaviour
{
    public MetroSubBreaker upstream;
    public MetroBlackout station;
    public Transform shutter, grating, hands;
    public GameObject attendant, ticket, telephone, meter;
    public Light windowLight, boothLight, benchLight;
    Vector3 shutterHome, gratingHome;
    float lift, reverse, windowRest, boothRest, benchRest, response;
    bool wasTicket, wasPhone, wasMeter, seen;
    float silhouetteSeconds;

    void Awake()
    {
        shutterHome = shutter.localPosition;
        gratingHome = grating.localPosition;
        windowRest = windowLight.intensity;
        boothRest = boothLight.intensity;
        benchRest = benchLight.intensity;
        wasTicket = ticket.activeSelf;
        wasPhone = telephone.activeSelf;
        wasMeter = meter.activeSelf;
        lift = upstream.IsClosed ? 1f : 0f;
        ApplyLift();
    }

    void OnEnable()
    {
        upstream.OnClosed += OnSupplied;
    }

    void OnDisable()
    {
        if (upstream) upstream.OnClosed -= OnSupplied;
        if (attendant) attendant.SetActive(false);
        if (windowLight) windowLight.intensity = windowRest;
        if (boothLight) boothLight.intensity = boothRest;
        if (benchLight) benchLight.intensity = benchRest;
    }

    void OnSupplied()
    {
        response = 4f;
    }

    void ApplyLift()
    {
        float h = Mathf.SmoothStep(0f, 1f, lift);
        shutter.localPosition = shutterHome + Vector3.up * (3.46f * h);
        grating.localPosition = gratingHome + Vector3.up * (3.14f * h);
    }

    static bool CheckPickup(GameObject item, ref bool previous)
    {
        bool current = item && item.activeSelf;
        bool taken = previous && !current;
        previous = current;
        return taken;
    }

    void Update()
    {
        if (GamePause.Paused || !station.PlayerInZone || !PlayerRef.Root) return;
        var p = PlayerRef.Root.position;
        // 读档重置副闸。若保存点在两扇门之间，从内部允许原路退回。
        bool inside = p.z > 106.3f && p.z < 116.04f && p.x > -27.6f && p.x < .9f &&
                      (p.y < 108.4f || (p.x > -21.93f && p.x < -6.83f && p.z < 111.7f));
        float target = upstream.IsClosed || inside ? 1f : 0f;
        if (lift != target)
        {
            lift = Mathf.MoveTowards(lift, target, Time.deltaTime * .62f);
            ApplyLift();
        }
        bool tookTicket = CheckPickup(ticket, ref wasTicket);
        bool tookPhone = CheckPickup(telephone, ref wasPhone);
        bool tookMeter = CheckPickup(meter, ref wasMeter);
        if (tookTicket || tookPhone || tookMeter)
        {
            response = 3.4f;
            if (tookTicket) reverse += 30f;
            if (tookPhone) seen = false;
        }
        response = Mathf.Max(0, response - Time.deltaTime);
        if (response > 0 || upstream.IsClosed)
        {
            reverse = Mathf.Repeat(reverse + Time.deltaTime * (response > 0 ? 95f : 2f), 360);
            hands.localRotation = Quaternion.Euler(reverse, 0, 0);
        }
        // 只调亮度，不夺取 LightGroup 的开关权。
        float pulse = Mathf.Clamp01(response) * (.5f - .5f * Mathf.Cos(6f * response));
        windowLight.intensity = windowRest * (1 - .62f * pulse);
        boothLight.intensity = boothRest * (1 + .48f * pulse);
        benchLight.intensity = benchRest * (1 - .74f * pulse);
        // 从 B 梯返回站钟旁时，窗口出现一次无声的值班员剪影，靠近则消失。
        if (!seen && upstream.IsClosed && p.y < 101.6f && p.x > -26 && p.x < -19.68f &&
            p.z > 116.7f && p.z < 129.7f)
        {
            seen = true;
            silhouetteSeconds = 7f;
            response = 2f;
        }
        if (silhouetteSeconds > 0f)
        {
            silhouetteSeconds -= Time.deltaTime;
            if ((p - attendant.transform.position).sqrMagnitude < 6.25f) silhouetteSeconds = 0;
        }
        bool visible = silhouetteSeconds > 0;
        if (attendant.activeSelf != visible) attendant.SetActive(visible);
    }
}
