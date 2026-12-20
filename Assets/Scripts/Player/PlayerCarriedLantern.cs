using UnityEngine;

/// <summary>
/// 玩家拿到发条提灯后的第一人称表现：把提灯挂到左手 hand_l，
/// 每帧在 LateUpdate 用两骨 IK 把左臂伸到视野左下方举着提灯（永久发光、不耗电）。
/// 挂在 player 上；Mannequin 与提灯都走 layer 6，只由 FPCamera 叠加显示。
/// </summary>
public class PlayerCarriedLantern : MonoBehaviour
{
    [SerializeField] private float extendForward = 0.50f;
    [SerializeField] private float extendLeft = 0.23f;
    [SerializeField] private float extendDown = -0.02f;

    [Header("读档补挂（player.prefab 预置引用）")]
    [SerializeField] private GameObject defaultLanternPrefab;
    [SerializeField] private float defaultLightIntensity = 2.2f;
    [SerializeField] private float defaultLightRange = 9f;

    private Transform upperArm;
    private Transform lowerArm;
    private Transform hand;
    private Transform lantern;
    private Transform view;

    private const int FirstPersonLayer = 6;

    public static void Equip(GameObject player, GameObject lanternPrefab, float lightIntensity, float lightRange)
    {
        if (player == null || lanternPrefab == null) return;
        PlayerCarriedLantern carrier = player.GetComponent<PlayerCarriedLantern>();
        if (carrier == null) carrier = player.AddComponent<PlayerCarriedLantern>();
        carrier.Setup(player, lanternPrefab, lightIntensity, lightRange);
    }

    /// <summary>读档后按 player.prefab 上预置的提灯引用补挂（不依赖场景里的更夫预制体）。</summary>
    public void EquipFromDefaults()
    {
        if (lantern != null || defaultLanternPrefab == null) return;
        Setup(gameObject, defaultLanternPrefab, defaultLightIntensity, defaultLightRange);
    }

    /// <summary>此刻是否已经举着提灯（读档对账用）。</summary>
    public bool HasLantern { get { return lantern != null; } }

    /// <summary>预置的提灯预制件引用（死亡掉落时拿它生成掉在地上的提灯）。</summary>
    public GameObject DefaultLanternPrefab { get { return defaultLanternPrefab; } }

    /// <summary>放下 / 掉落 / 死亡清空：销毁手上的提灯并断开引用。</summary>
    public void Unequip()
    {
        if (lantern != null) Destroy(lantern.gameObject);
        lantern = null;
        upperArm = null;
        lowerArm = null;
        hand = null;
        view = null;
    }

    private void Setup(GameObject player, GameObject lanternPrefab, float lightIntensity, float lightRange)
    {
        if (lantern != null) return;

        foreach (Transform t in player.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "upperarm_l") upperArm = t;
            else if (t.name == "lowerarm_l") lowerArm = t;
            else if (t.name == "hand_l") hand = t;
        }
        view = PlayerRef.Camera != null ? PlayerRef.Camera.transform : player.transform;

        GameObject go = Instantiate(lanternPrefab, transform);
        go.name = "CarriedLantern";
        if (hand != null) go.transform.SetParent(hand, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.78f;
        lantern = go.transform;

        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = FirstPersonLayer;
        foreach (Light l in go.GetComponentsInChildren<Light>(true))
        {
            l.enabled = true;
            l.intensity = lightIntensity;
            l.range = lightRange;
            l.cullingMask = ~0;
        }
    }

    private void LateUpdate()
    {
        if (lantern == null) return;

        if (upperArm == null || lowerArm == null || hand == null || view == null)
        {
            // 找不到左手骨骼时退化为贴在镜头左下方
            lantern.position = view.position + view.forward * extendForward
                - view.right * extendLeft - view.up * extendDown;
            lantern.rotation = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
            return;
        }

        // 目标点：视野左下方、向前伸出；肘部朝左下外侧弯曲。
        // extendDown 为负表示手略高于视线，让提灯本体落在画面左下可见范围内。
        Vector3 target = view.position + view.forward * extendForward
            - view.right * extendLeft - view.up * extendDown;
        Vector3 pole = view.position - view.right * 0.85f - view.forward * 0.35f - view.up * 0.55f;

        SolveArm(target, pole);

        // 提灯保持竖直悬在伸出的左手上
        lantern.position = hand.position - view.up * 0.02f + view.forward * 0.02f;
        lantern.rotation = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
    }

    private void SolveArm(Vector3 target, Vector3 pole)
    {
        Vector3 shoulder = upperArm.position;
        Vector3 elbow = lowerArm.position;
        Vector3 wrist = hand.position;

        float l1 = Vector3.Distance(shoulder, elbow);
        float l2 = Vector3.Distance(elbow, wrist);
        if (l1 < 0.01f || l2 < 0.01f) return;

        Vector3 toTarget = target - shoulder;
        float dist = Mathf.Clamp(toTarget.magnitude, 0.08f, l1 + l2 - 0.01f);
        Vector3 dir = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : view.forward;

        Vector3 bend = pole - shoulder;
        bend -= dir * Vector3.Dot(bend, dir);
        if (bend.sqrMagnitude < 1e-5f) bend = -view.right;
        bend.Normalize();

        float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
        float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

        Vector3 elbowTarget = shoulder + dir * (l1 * cosA) + bend * (l1 * sinA);
        Vector3 handTarget = shoulder + dir * dist;

        Vector3 curUpper = (elbow - shoulder).normalized;
        upperArm.rotation = Quaternion.FromToRotation(curUpper, (elbowTarget - shoulder).normalized) * upperArm.rotation;

        elbow = lowerArm.position;
        wrist = hand.position;
        Vector3 curFore = (wrist - elbow).normalized;
        lowerArm.rotation = Quaternion.FromToRotation(curFore, (handTarget - elbow).normalized) * lowerArm.rotation;
    }
}
