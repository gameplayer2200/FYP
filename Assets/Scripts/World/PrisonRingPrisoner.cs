using UnityEngine;

/// <summary>
/// 被关在监狱牢房里的囚犯（Lizardman_Berserker Variant）。
///
/// <para>任务流程：第一次对话接任务 → 在上一层的抽屉柜找到龙形戒指 → 带着戒指回来对话，
/// 交还戒指后调用 <see cref="PrisonSlender.BanishPermanent"/> 让追人的 Boss 永久消失。</para>
///
/// <para>对话使用轻量的 <see cref="NpcDialogueBox"/>（E / 空格逐行推进），打开期间锁玩家输入；
/// 台词与提示全部可以在 Inspector 里直接改。</para>
/// </summary>
public class PrisonRingPrisoner : MonoBehaviour, IInteractable
{
    [Header("交互")]
    [SerializeField] private float interactionRange = 3.0f;
    [SerializeField] private string speakerName = "囚犯";

    [Header("对白")]
    [SerializeField] private string[] introLines =
    {
        "……你不是看守。",
        "小家伙，你怎么会来到此处，也罢也罢。",
        "我被关在这间牢房里太久了。那家伙一直在追你，对吧？",
        "帮我找回我的戒指——一枚银色的龙形戒指，它在这座监狱里，应该在上一层的抽屉柜上。",
        "把它带回来给我。我有办法让那家伙不再跟着你。"
    };

    [SerializeField] private string[] waitingLines =
    {
        "戒指还没找到？去上一层找找，它应该就放在抽屉柜上。"
    };

    [SerializeField] private string[] giveLines =
    {
        "……就是它。你找到了。",
        "好。那家伙不会再追你了。",
        "离开这里吧，小家伙。"
    };

    [SerializeField] private string[] doneLines =
    {
        "你安全了，小家伙，有缘再见。"
    };

    [Header("提示")]
    [SerializeField] private string acceptedHint = "任务开始：在监狱里找到银色的龙形戒指";
    [SerializeField] private string bossGoneHint = "囚犯收回了戒指——那东西消失了，不会再出现";

    [Header("引用")]
    [Tooltip("留空则在需要时自动找场景里的 PrisonSlender")]
    [SerializeField] private PrisonSlender boss;

    private InteractionLabel label;

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }

    private void Awake()
    {
        label = GetComponent<InteractionLabel>();
        if (boss == null) boss = FindObjectOfType<PrisonSlender>();
    }

    private void OnEnable()
    {
        InteractionRegistry.Register(this);
        PrisonRingQuestState.OnChanged += RefreshLabel;
        RefreshLabel();
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        PrisonRingQuestState.OnChanged -= RefreshLabel;
    }

    private void RefreshLabel()
    {
        if (label == null) label = GetComponent<InteractionLabel>();
        if (label == null) return;

        if (PrisonRingQuestState.IsDelivered) label.Text = "和囚犯说话";
        else if (PrisonRingQuestState.HasRing) label.Text = "把戒指交给囚犯";
        else if (PrisonRingQuestState.Stage == PrisonRingStage.Searching) label.Text = "询问戒指的下落";
        else label.Text = "和囚犯说话";
    }

    public void Interact(GameObject player)
    {
        if (NpcDialogueBox.IsOpen) return;

        if (PrisonRingQuestState.IsDelivered)
        {
            NpcDialogueBox.Show(speakerName, doneLines, RefreshLabel);
            return;
        }

        // 已经拿到戒指：交还 → 消耗戒指 → Boss 永久消失 → 播放道谢对白
        if (PrisonRingQuestState.HasRing)
        {
            if (!PrisonRingQuestState.GiveRing()) return;

            if (boss == null) boss = FindObjectOfType<PrisonSlender>();
            if (boss != null) boss.BanishPermanent();

            RefreshLabel();
            NpcDialogueBox.Show(speakerName, giveLines, () =>
            {
                RefreshLabel();
                HintToast.Show(bossGoneHint, 4f);
            });
            return;
        }

        // 第一次对话：接下任务
        if (PrisonRingQuestState.Stage == PrisonRingStage.NotStarted)
        {
            PrisonRingQuestState.AcceptQuest();
            RefreshLabel();
            NpcDialogueBox.Show(speakerName, introLines, () =>
            {
                RefreshLabel();
                HintToast.Show(acceptedHint, 4f);
            });
            return;
        }

        // 已接任务但还没找到戒指
        NpcDialogueBox.Show(speakerName, waitingLines, RefreshLabel);
    }
}
