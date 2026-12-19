using UnityEngine;

/// <summary>
/// 水淹区的瘫倒重生点：玩家在本世界电量归零（瘫倒）后，直接在这个点醒来，
/// 而不是留在原地——高位水时留在一层原地重开，不等起身就会被淹死第二次。
///
/// 为什么不用 BatterySystem.restartAnchor：
/// 那里的 restartAnchor 非空时会把「瘫倒重启」当成「传回实验室」——
/// CollapsePenalty.Notify(true) → WorldStreamer.HandleCollapseBackHome 把当前世界改回 homeWorld。
/// 而这里要的是在水淹区就地醒来、世界登记仍然是水淹区，所以只监听 CollapsePenalty 回落事件里
/// returnedHome = false 的那一路（本世界 restartAnchor 为空，走的就是这一路）。
/// 其它世界瘫倒时（Metro / 工厂）也走 returnedHome = false，所以必须用 WorldPresence 门控。
/// </summary>
public class FloodedRespawnPoint : MonoBehaviour
{
    /// <summary>当前场景里的重生点（后续其它脚本/调试可读）。</summary>
    public static FloodedRespawnPoint Instance { get; private set; }

    [Tooltip("重生落点（留空则用自身的 Transform）")]
    [SerializeField] private Transform respawnPoint;

    [Tooltip("所属世界名（留空则用所在场景名）")]
    [SerializeField] private string worldName = "";

    [Tooltip("重生时的提示文案（留空则不提示）")]
    [SerializeField] private string respawnHint = "你在水边醒来——电量恢复了一些";

    [SerializeField] private float hintDuration = 3f;

    public string WorldName
    {
        get { return string.IsNullOrEmpty(worldName) ? gameObject.scene.name : worldName; }
    }

    /// <summary>重生落点世界坐标。</summary>
    public Vector3 Point
    {
        get { return respawnPoint != null ? respawnPoint.position : transform.position; }
    }

    /// <summary>玩家现在是不是就在本世界（链式世界常驻，必须用 WorldPresence 判）。</summary>
    private bool PlayerHere
    {
        get
        {
            string current = WorldPresence.Current;
            return string.IsNullOrEmpty(current) || current == WorldName;
        }
    }

    private void Awake()
    {
        Instance = this;
        if (respawnPoint == null) respawnPoint = transform;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        CollapsePenalty.OnCollapseRestart += HandleCollapseRestart;
    }

    private void OnDisable()
    {
        CollapsePenalty.OnCollapseRestart -= HandleCollapseRestart;
    }

    private void HandleCollapseRestart(bool returnedHome, Vector3 collapsePoint)
    {
        if (returnedHome) return;    // 真的传回实验室了，不归这里管
        if (!PlayerHere) return;     // 玩家是在别的世界瘫倒的

        Transform anchor = respawnPoint != null ? respawnPoint : transform;
        if (anchor == null) return;

        PlayerRef.Teleport(anchor.position, anchor.rotation);

        // 重生点落地的下一次更新里会让水位/伤害重新判深度，这里只负责把位置搬对
        if (!string.IsNullOrEmpty(respawnHint))
            HintToast.Show(respawnHint, hintDuration);
    }
}
