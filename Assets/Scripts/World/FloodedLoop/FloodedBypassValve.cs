using System.Collections;
using UnityEngine;

/// <summary>
/// 排水泵的旁通阀（二层南侧房间墙边）：不关掉它，主手轮就泄压咬不住。
/// E 交互后把阀轮从「开」拧到「关」，并登记 <see cref="FloodedPumpState.BypassClosed"/>。
/// 一次性动作，重复按只提示已经关死。
/// </summary>
public class FloodedBypassValve : MonoBehaviour, IInteractable
{
    [Header("部件（都可选）")]
    [Tooltip("阀轮：关阀时绕它自己的本地 Z 轴转过 wheelTurnAngle 度")]
    [SerializeField] private Transform wheel;

    [Tooltip("阀轮拧到「关」要转过的角度（本地 Z 轴，度）")]
    [SerializeField] private float wheelTurnAngle = 90f;

    [Tooltip("拧动用时（秒）")]
    [SerializeField] private float wheelTurnTime = 0.5f;

    [Header("文案")]
    [Tooltip("关阀成功时")]
    [SerializeField] private string closeHint = "旁通阀拧到了「关」位——泄压管安静下来了";

    [Tooltip("已经关过再按 E")]
    [SerializeField] private string alreadyHint = "旁通阀已经关死了";

    private bool turning;

    public float InteractionRange { get { return 2.2f; } }

    public Transform GetInteractionPoint() { return transform; }

    private void OnEnable() { InteractionRegistry.Register(this); }
    private void OnDisable() { InteractionRegistry.Unregister(this); }

    public void Interact(GameObject player)
    {
        if (FloodedPumpState.BypassClosed)
        {
            HintToast.Show(alreadyHint);
            return;
        }

        if (turning) return;
        if (!FloodedPumpState.CloseBypass()) return;

        HintToast.Show(closeHint, 3.5f);
        if (wheel != null) StartCoroutine(TurnWheel());
    }

    private IEnumerator TurnWheel()
    {
        turning = true;
        Quaternion from = wheel.localRotation;
        Quaternion to = from * Quaternion.Euler(0f, 0f, wheelTurnAngle);
        float k = 0f;
        float dur = Mathf.Max(0.05f, wheelTurnTime);
        while (k < 1f)
        {
            k += Time.deltaTime / dur;
            wheel.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, k));
            yield return null;
        }
        wheel.localRotation = to;
        turning = false;
    }
}
