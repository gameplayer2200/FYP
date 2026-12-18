using UnityEngine;

/// <summary>
/// 工厂深区到达判定（夜班）：穿过夜班火海（白班走过、门前换回夜班）抵达火场南侧的深区，
/// 上报 ContractWorldFact.FactorySolved，用于委托「17:59 交接」的工厂目标。
/// 判定用坐标盒（玩家是 CharacterController，用位置盒比触发器稳，与 PhaseFanHazard 同法）。
/// </summary>
public class FactoryDeepZone : MonoBehaviour
{
    [SerializeField] private Vector3 halfExtents = new Vector3(6.5f, 3f, 3.5f);
    [SerializeField] private string hint = "深区到了——火海挡不住会换班的人";
    private bool fired;

    private void Update()
    {
        if (fired) return;
        if (FactoryShift.Current != FactoryShift.Phase.Night) return;

        var player = PlayerRef.Root;
        if (player == null) return;

        Vector3 d = player.position - transform.position;
        if (Mathf.Abs(d.x) > halfExtents.x) return;
        if (Mathf.Abs(d.y) > halfExtents.y) return;
        if (Mathf.Abs(d.z) > halfExtents.z) return;

        fired = true;
        ContractSystem.NotifyFact(ContractWorldFact.FactorySolved);
        HintToast.Show(hint, 4f);
    }
}
