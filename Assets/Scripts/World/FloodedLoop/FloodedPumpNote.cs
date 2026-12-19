using UnityEngine;

/// <summary>
/// 配电箱旁边的排水泵检修单：把多步解密的顺序写在墙上，给玩家一条明确线索。
/// 只是可读的交互物，不改变任何状态。
/// </summary>
public class FloodedPumpNote : MonoBehaviour, IInteractable
{
    [Tooltip("检修单正文（按 E 时弹出）")]
    [SerializeField] private string noteText = "《排水泵检修单》：1. 配电箱缺一枚保险丝  2. 装好保险丝后合闸  3. 关掉旁通阀泄压  4. 最后才转得动手轮";

    [Tooltip("提示停留多少秒")]
    [SerializeField] private float noteDuration = 5f;

    public float InteractionRange { get { return 2.0f; } }

    public Transform GetInteractionPoint() { return transform; }

    public void Interact(GameObject player)
    {
        HintToast.Show(noteText, noteDuration);
    }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }
}
