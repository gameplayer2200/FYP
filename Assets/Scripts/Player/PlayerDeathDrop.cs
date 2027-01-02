using UnityEngine;

/// <summary>
/// 瘫倒死亡时的「全掉落」处理器（Player，运行时常驻）。
/// 订阅 Core 的 CollapsePenalty：把玩家身上所有探索道具（含手电筒/万用表/探测器/缓冲电容/怀表/提灯）
/// 在倒地位置生成可拾取掉落物，然后清空持有状态并摘下所有道具组件与手持提灯。
/// 废料 / 异常物的物理掉落仍由 Content 的 Inventory.DropAllOnCollapse 负责。
/// </summary>
[DefaultExecutionOrder(-50)]
public class PlayerDeathDrop : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<PlayerDeathDrop>() != null) return;
        GameObject go = new GameObject("__PlayerDeathDrop");
        DontDestroyOnLoad(go);
        go.AddComponent<PlayerDeathDrop>();
    }

    private void OnEnable() { CollapsePenalty.OnCollapseRestart += HandleCollapse; }
    private void OnDisable() { CollapsePenalty.OnCollapseRestart -= HandleCollapse; }

    private void HandleCollapse(bool returnedHome, Vector3 dropPoint)
    {
        GameObject lanternPrefab = null;
        if (PlayerRef.Root != null)
        {
            PlayerCarriedLantern carrier = PlayerRef.Root.GetComponent<PlayerCarriedLantern>();
            if (carrier != null) lanternPrefab = carrier.DefaultLanternPrefab;
        }

        int dropped = 0;
        var defs = PlayerGear.GearDefinitions;
        for (int i = 0; i < defs.Count; i++)
        {
            if (!PlayerGear.IsGearHeld(defs[i].key)) continue;
            float a = dropped * 137.5f * Mathf.Deg2Rad;
            float r = 0.5f + 0.2f * (dropped % 3);
            Vector3 pos = dropPoint + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r) + Vector3.up * 0.35f;
            float va = dropped * 1.7f;
            Vector3 vel = new Vector3(Mathf.Cos(va) * 1.4f, 0.9f, Mathf.Sin(va) * 1.4f);
            DroppedGearPickup.Spawn(defs[i], pos, vel, lanternPrefab, dropped);
            dropped++;
        }

        if (dropped <= 0) return;

        // 只卸随身道具；机体改装是永久项目，不随瘫倒丢失。
        PlayerGear.ResetHeldGear();
        GearComponents.StripAll();
        HintToast.Show("瘫倒——随身 " + dropped + " 件道具全部掉在了原地", 3.5f);
    }
}
