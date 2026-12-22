using UnityEngine;

/// <summary>
/// 电子幽灵 AFTERIMAGE-07 的资源配置（World）。
///
/// 为什么需要它：成品 prefab 按项目规范放在 Assets/Prefab/Enemy/ 下，不在 Resources 里；
/// 而 Afterimage07Director 是运行时自动常驻创建的，没有场景里的 Inspector 可以手挂引用。
/// 所以由本配置资产（放在 Resources 下）持有一条对 prefab 的直接引用，
/// Director 启动时读它即可拿到 prefab——既保留「Resources 只放加载入口」的分工，
/// 又让 prefab 归位到敌人预制件目录，且移动/改名 prefab 不会悄悄断掉加载。
/// </summary>
[CreateAssetMenu(fileName = "Afterimage07Config", menuName = "门阈行动/电子幽灵配置")]
public class Afterimage07Config : ScriptableObject
{
    [Tooltip("电子幽灵成品 prefab（Assets/Prefab/Enemy/AFTERIMAGE07_GHOST.prefab）")]
    [SerializeField] private GameObject ghostPrefab;

    public GameObject GhostPrefab { get { return ghostPrefab; } }

#if UNITY_EDITOR
    /// <summary>仅供 Editor 导入脚本回写 prefab 引用。</summary>
    public void EditorAssignPrefab(GameObject prefab) { ghostPrefab = prefab; }
#endif
}
