using System.Collections;
using UnityEngine;

/// <summary>
/// 机器电源开关（工厂谜题件，挂场景现成的 PowerBox 配电箱上）：E 启动机器——
/// 只有本世界在班时才有反应（歇班 = 机器沉睡，推不上去）；
/// 排班顺序对 → 机器运转（转子旋转 + 嗡鸣），错 → 火花 + 抖动 + 全厂已启动机器复位。
/// 启动状态跨班次保留：歇班只是停转，进度不回滚（像 Metro 渐熄不回滚一样），
/// 只有错序才复位——排班表是唯一的线索。
/// </summary>
public class MachinePowerSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] private FactoryShiftController controller;

    [Tooltip("机器编号：0/1=昼侧主厅，2=夜侧深区（与排班表 machineNames 下标对应）")]
    [SerializeField] private int machineId;
    [SerializeField] private string displayName = "机器";

    [Header("运转演出")]
    [Tooltip("运转时旋转的部位（风机叶片 / 联轴节；可空）")]
    [SerializeField] private Transform rotor;
    [SerializeField] private Vector3 rotorAxis = Vector3.forward;
    [SerializeField] private float rotorSpeed = 300f;
    [Tooltip("运转嗡鸣（循环 Audio；可空）")]
    [SerializeField] private AudioSource hum;
    [Tooltip("错序火花（可空）")]
    [SerializeField] private ParticleSystem sparks;

    [Header("拉杆演出")]
    [Tooltip("拉杆把手（下拉演出用，留空则不转）")]
    [SerializeField] private Transform lever;
    [Tooltip("未拉下时的欧拉角（默认朝上）")]
    [SerializeField] private Vector3 leverUpEuler = new Vector3(0f, 0f, 0f);
    [Tooltip("拉下后的欧拉角（默认绕 X 前倾）")]
    [SerializeField] private Vector3 leverDownEuler = new Vector3(45f, 0f, 0f);

    [SerializeField] private float interactionRange = 2.5f;

    public bool Started { get; private set; }
    public string DisplayName { get { return displayName; } }

    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }

    public void Interact(GameObject player)
    {
        if (Started)
        {
            HintToast.Show(displayName + " 在转了——排班表上没有第二遍");
            return;
        }
        if (controller == null || !controller.WorldAwake)
        {
            HintToast.Show("推不上去——" + SideName + "还没开始，机器沉睡着");
            return;
        }
        // 跨班继电器：每台机器要"另一班先送电"才推得动（ShiftRelay 按 machineId 对接）
        if (ShiftRelay.HasRelay(machineId) && !ShiftRelay.IsPowered(machineId))
        {
            string other = controller.World == FactoryShift.Phase.Day ? "夜班" : "白班";
            HintToast.Show(displayName + " 没电——先去" + other + "合上它的继电器", 3f);
            return;
        }
        if (FactoryShift.TryStart(machineId))
        {
            Started = true;
            SetLever(true);
            bool solved = FactoryShift.PuzzleSolved;
            HintToast.Show(solved
                ? displayName + " 启动——三台全转起来了。回排班表前做决定吧"
                : displayName + " 启动（" + FactoryShift.StartedMachines + "/" + FactoryShift.MachineCount + "）");
        }
        else
        {
            WrongOrder();
        }
    }

    /// <summary>错序：火花 + 抖动 + 全厂复位（各开关听 OnProgressReset 一致停机）。</summary>
    private void WrongOrder()
    {
        if (sparks != null) sparks.Play();
        FactoryShift.ResetProgress();
        HintToast.Show("顺序不对——" + displayName + " 炸出火花，已启动的机器全停了");
        StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        var t = transform;
        Vector3 basePos = t.localPosition;
        float e = 0f;
        while (e < 0.5f)
        {
            e += Time.deltaTime;
            float k = 1f - e / 0.5f; // 抖动幅度随时间衰减（BreakerSwitch 火花同款）
            t.localPosition = basePos + new Vector3(Mathf.Sin(e * 60f) * 0.012f * k, 0f, 0f);
            yield return null;
        }
        t.localPosition = basePos;
    }

    private void Update()
    {
        // 运转 = 已启动 且 本世界醒着（歇班停转、复班续转）
        bool running = Started && controller != null && controller.WorldAwake;
        if (running && rotor != null) rotor.Rotate(rotorAxis, rotorSpeed * Time.deltaTime, Space.Self);
        if (hum != null)
        {
            // 2026-12-16：与氛围底噪一起调低（0.8 → 0.3）——这一路的 clip 现在是 CC0 氛围曲，太响会抢戏
            float target = running ? 0.3f : 0f;
            if (target > 0f && !hum.isPlaying) hum.Play();
            hum.volume = Mathf.MoveTowards(hum.volume, target, Time.deltaTime * 1.5f);
            if (target == 0f && hum.volume <= 0.001f && hum.isPlaying) hum.Stop();
        }
    }

    private string SideName
    {
        get { return controller != null && controller.World == FactoryShift.Phase.Night ? "夜班" : "白班"; }
    }

    private void HandleProgressReset()
    {
        Started = false;
        SetLever(false);
    }

    /// <summary>拉杆下拉/弹回（对齐 BreakerSwitch 的旋转演出；无拉杆则空转）。</summary>
    private void SetLever(bool down)
    {
        if (lever != null) lever.localRotation = Quaternion.Euler(down ? leverDownEuler : leverUpEuler);
    }

    private void OnEnable()
    {
        InteractionRegistry.Register(this);
        FactoryShift.OnProgressReset += HandleProgressReset;
        SetLever(Started);   // 进场按当前状态摆好拉杆（新档恒为未拉）
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
        FactoryShift.OnProgressReset -= HandleProgressReset;
    }
}
