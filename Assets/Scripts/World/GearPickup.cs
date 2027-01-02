using UnityEngine;

/// <summary>
/// 通用探索道具拾取物（手电筒 / 万用表 / 扫描器 / 档案面板）：E 拾取 → 登记持有并挂上对应能力组件。
/// 场景或工具箱里只需摆一个 GearPickup 并填 gearKey（对应 PlayerGear.ItemKey*）。
/// </summary>
public class GearPickup : MonoBehaviour, IInteractable
{
    [SerializeField] private int gearKey = PlayerGear.ItemKeyFlashlight;
    [Tooltip("留空则用默认提示")]
    [SerializeField] private string acquireHint = "";
    [Tooltip("缓慢自转（已按需求默认关闭：所有拾取物都不做旋转提示）")]
    [SerializeField] private bool spin = false;

    // 拾取范围刻意收紧到"贴近才提示"（2026-10-18 定的 1.5m）。
    public float InteractionRange { get { return 1.5f; } }

    public Transform GetInteractionPoint() { return transform; }
    public int GearKey { get { return gearKey; } }

    public string DisplayName
    {
        get { return PlayerGear.TryGetGearDef(gearKey, out var def) ? def.displayName : "道具"; }
    }

    public void SetKey(int key) { gearKey = key; }

    private void Update()
    {
        if (spin) transform.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
    }

    public void Interact(GameObject player)
    {
        string hint = string.IsNullOrEmpty(acquireHint) ? DefaultHint() : acquireHint;
        switch (gearKey)
        {
            case PlayerGear.ItemKeyFlashlight:
                PlayerGear.AcquireFlashlight();
                PlayerGear.AddHeld(gearKey);
                if (player != null && player.GetComponentInChildren<Flashlight>(true) == null)
                    player.AddComponent<Flashlight>();
                break;
            case PlayerGear.ItemKeyEmfDetector:
                PlayerGear.AcquireEmfDetector();
                PlayerGear.AddHeld(gearKey);
                if (player != null && player.GetComponentInChildren<EmfDetector>(true) == null)
                    player.AddComponent<EmfDetector>();
                break;
            case PlayerGear.ItemKeyRecordPanel:
                PlayerGear.AcquireRecordPanel();
                PlayerGear.AddHeld(gearKey);
                break;
            case PlayerGear.ItemKeyMultimeter:
                PlayerGear.AcquireMultimeter();
                PlayerGear.AddHeld(gearKey);
                break;
        }
        HintToast.Show(hint);
        Destroy(gameObject);
    }

    private string DefaultHint()
    {
        switch (gearKey)
        {
            case PlayerGear.ItemKeyFlashlight: return "获得手电筒——F 开关。黑暗里它救命，也费电";
            case PlayerGear.ItemKeyEmfDetector: return "获得扫描器——选中后按 F 开机，靠近异常源读数升高、蜂鸣变急。它也吃电";
            case PlayerGear.ItemKeyRecordPanel: return "获得档案面板——选中后按 F 翻阅已归档记录";
            case PlayerGear.ItemKeyMultimeter: return "获得万用表——可检测配电箱里哪根线带电";
            default: return "获得道具";
        }
    }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }
}
