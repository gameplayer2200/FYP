using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Metro 上层检修副闸（World，IInteractable）：
/// 位于上层大厅 L2，负责向南死端主配电室送入上游测试电流。
/// 玩家需先上楼合上此闸，再去配电室用万用表测线并合主闸，给上层空间赋予必经的玩法价值。
/// </summary>
public class MetroSubBreaker : MonoBehaviour, IInteractable
{
    public event Action OnClosed;

    [Header("演出与交互")]
    [SerializeField] private Transform lever;
    [SerializeField] private Vector3 openEuler = new Vector3(-42f, 0f, 0f);
    [SerializeField] private Vector3 closedEuler = new Vector3(28f, 0f, 0f);
    [SerializeField] private float moveDuration = 0.35f;
    [SerializeField] private float interactionRange = 2.5f;

    [Header("指示灯与音效")]
    [SerializeField] private Renderer statusLed;
    [SerializeField] private Color openColor = new Color(1.1f, 0.14f, 0.08f);
    [SerializeField] private Color closedColor = new Color(0.18f, 1.25f, 0.6f);
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip switchClip;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private bool closed;
    private MaterialPropertyBlock block;
    private InteractionLabel label;

    public bool IsClosed { get { return closed; } }
    public float InteractionRange { get { return interactionRange; } }
    public Transform GetInteractionPoint() { return transform; }

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        label = GetComponent<InteractionLabel>();
        ApplyStateVisual(false);
    }

    private void OnEnable()
    {
        if (!closed) InteractionRegistry.Register(this);
        ApplyStateVisual(closed);
    }

    private void OnDisable()
    {
        InteractionRegistry.Unregister(this);
    }

    public void Interact(GameObject player)
    {
        if (closed) return;
        CloseBreaker();
    }

    /// <summary>合上副闸（玩家按 E 或测试驱动调用）。</summary>
    public void CloseBreaker()
    {
        if (closed) return;
        closed = true;
        InteractionRegistry.Unregister(this);
        if (label != null) label.Text = "上层副闸（已合闸）";
        ApplyLed(true);
        if (sfxSource != null && switchClip != null) sfxSource.PlayOneShot(switchClip);
        NoiseBus.Emit(transform.position, 0.7f);
        CameraShake.Impulse(0.03f, 0.25f, 16f);
        StartCoroutine(RotateLeverRoutine());
        HintToast.Show("上层副闸已合上——南端主配电室测试回路已通电", 3.8f);
        if (OnClosed != null) OnClosed();
    }

    private IEnumerator RotateLeverRoutine()
    {
        if (lever == null) yield break;
        Quaternion start = lever.localRotation;
        Quaternion end = Quaternion.Euler(closedEuler);
        float e = 0f;
        while (e < moveDuration)
        {
            e += Time.deltaTime;
            lever.localRotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0f, 1f, e / moveDuration));
            yield return null;
        }
        lever.localRotation = end;
    }

    private void ApplyStateVisual(bool isClosed)
    {
        if (lever != null) lever.localRotation = Quaternion.Euler(isClosed ? closedEuler : openEuler);
        if (label != null) label.Text = isClosed ? "上层副闸（已合闸）" : "合上上层副闸";
        ApplyLed(isClosed);
    }

    private void ApplyLed(bool isClosed)
    {
        if (statusLed == null) return;
        block = block ?? new MaterialPropertyBlock();
        statusLed.GetPropertyBlock(block);
        block.SetColor(EmissionColor, isClosed ? closedColor : openColor);
        statusLed.SetPropertyBlock(block);
    }
}
