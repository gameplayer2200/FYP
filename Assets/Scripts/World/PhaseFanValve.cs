using UnityEngine;

/// <summary>
/// 二楼风机总阀：夜班专属，按一次 E 关掉白班走廊的风机阵列。
///
/// 这是跨相位的「因—果」：玩家在夜班爬上二楼关阀，切回白班后走廊才安全。
/// 没有连按/滚轮，按键本身很简单；兴趣点在「先切过去、再切回来」的路线决策。
/// </summary>
public class PhaseFanValve : MonoBehaviour, IInteractable
{
    [SerializeField] private float interactionRange = 2.4f;
    [SerializeField] private Light indicator;
    [SerializeField] private Color usedColor = new Color(0.35f, 1f, 0.55f);

    private bool opened;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }

    public void Interact(GameObject player)
    {
        if (opened)
        {
            HintToast.Show("总阀已经关死了");
            return;
        }

        opened = true;
        PhaseFanHazard.StopAll();
        if (indicator != null) indicator.color = usedColor;
        HintToast.Show("总阀关死——白班风机阵列停了", 3.5f);
    }
}
