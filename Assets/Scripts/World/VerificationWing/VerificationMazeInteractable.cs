using UnityEngine;

/// <summary>复核翼内所有可交互物。走项目统一的 IInteractable + InteractionRegistry 单点分发。</summary>
public class VerificationMazeInteractable : MonoBehaviour, IInteractable
{
    public enum Kind
    {
        RuleTrue, RuleFake, Clue,
        Seal1, Seal2, Seal3,
        Intercom, FalseDoor, Decoy, Calibration
    }

    public Kind kind;
    public float range = 2.6f;

    public float InteractionRange { get { return range; } }
    public Transform GetInteractionPoint() { return transform; }

    private void OnEnable()
    {
        InteractionRegistry.Register(this);
    }

    private void Update()
    {
        if (kind == Kind.Seal1 || kind == Kind.Seal2 || kind == Kind.Seal3)
            transform.Rotate(0f, 48f * Time.deltaTime, 0f, Space.World);
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
    }

    public void Interact(GameObject player)
    {
        if (VerificationRuleReader.IsOpen) return;
        var dir = VerificationMazeDirector.Instance;
        if (dir == null) return;

        switch (kind)
        {
            case Kind.RuleTrue:
                VerificationRuleReader.Open(dir.GetRuleEntry(false));
                break;
            case Kind.RuleFake:
                VerificationRuleReader.Open(dir.GetRuleEntry(true));
                break;
            case Kind.Clue:
                VerificationRuleReader.Open(dir.GetClueEntry());
                break;
            case Kind.Seal1:
                Collect(dir, 0);
                break;
            case Kind.Seal2:
                Collect(dir, 1);
                break;
            case Kind.Seal3:
                Collect(dir, 2);
                break;
            case Kind.Intercom:
                dir.OnRespondIntercom();
                break;
            case Kind.FalseDoor:
                dir.Violate("尝试穿过粉笔画出的复制门");
                break;
            case Kind.Decoy:
                dir.Violate("带走了未编号的物件");
                break;
            case Kind.Calibration:
                if (dir.ExitUnlocked)
                    HintToast.Show("复核完成：入口门位已校准。把新门放到 DoorSlot_Entry 即可返回实验室。", 5f);
                else
                    HintToast.Show("校准面板：尚缺 " + (3 - Seals(dir)) + " 枚复核章", 2.6f);
                break;
        }
    }

    private static int Seals(VerificationMazeDirector dir)
    {
        return (dir.IsSealCollected(0) ? 1 : 0) + (dir.IsSealCollected(1) ? 1 : 0) + (dir.IsSealCollected(2) ? 1 : 0);
    }

    private void Collect(VerificationMazeDirector dir, int index)
    {
        dir.OnCollectSeal(index);
        InteractionRegistry.Unregister(this);
        gameObject.SetActive(false);
    }
}
