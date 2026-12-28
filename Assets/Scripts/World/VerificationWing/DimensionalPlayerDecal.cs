using UnityEngine;

/// <summary>玩家二维化的实体表现：原玩家模型暂时隐去，在脚底地面显示一张跟随位置与朝向的玩家贴图；普通透视场景不压平。相位跟拍相机在最后阶段覆盖第一人称相机，解除时还原本地姿态与玩家本体。</summary>
[DefaultExecutionOrder(32000)]
public sealed class DimensionalPlayerDecal : MonoBehaviour
{
    public const float DecalSizeMeters = 1.38f;
    public const float CameraBackMeters = 3.35f;
    public const float CameraHeightMeters = 2.65f;
    private static DimensionalPlayerDecal live;
    private Transform sticker; private Material decalMaterial; private Renderer[] bodyRenderers; private bool[] bodyWasEnabled;
    private Camera cam; private bool camHadOrtho; private float camOrthoSize; private Vector3 camLocalPos; private Quaternion camLocalRot;
    private CharacterController controller; private float groundY; private float age; private bool active; private bool restored;
    public static bool IsShowing { get { return live != null && live.active; } }
    public float Age { get { return age; } }
    public float GroundY { get { return groundY; } }
    public Vector3 DecalWorldPosition { get { return sticker != null ? sticker.position : Vector3.zero; } }
    public Vector3 CameraWorldPosition { get { return cam != null ? cam.transform.position : Vector3.zero; } }

    public static void Show()
    {
        if (live != null && live.active) return; if (PlayerRef.Root == null) return;
        var go = new GameObject("PLAYER-02_二维化地面玩家贴图"); go.AddComponent<DimensionalPlayerDecal>();
    }
    public static void Hide() { if (live == null) return; var inst = live; live = null; inst.Restore(); Destroy(inst.gameObject); }

    private void Awake()
    {
        live = this; Transform root = PlayerRef.Root; if (root == null) return;
        cam = PlayerRef.Camera; if (cam != null) { camHadOrtho = cam.orthographic; camOrthoSize = cam.orthographicSize; camLocalPos = cam.transform.localPosition; camLocalRot = cam.transform.localRotation; }
        controller = root.GetComponent<CharacterController>(); groundY = controller != null ? controller.bounds.min.y + 0.026f : root.position.y + 0.026f;
        // 玩家本体暂时从三维世界抹去，地面贴图接管它的可见存在。
        bodyRenderers = root.GetComponentsInChildren<Renderer>(true); bodyWasEnabled = new bool[bodyRenderers.Length];
        for (int i = 0; i < bodyRenderers.Length; i++) { bodyWasEnabled[i] = bodyRenderers[i].enabled; bodyRenderers[i].enabled = false; }
        Texture2D tex = Resources.Load<Texture2D>("UI/player_2d_decal"); Shader sh = Shader.Find("Sprites/Default"); if (sh == null) sh = Shader.Find("Unlit/Transparent");
        decalMaterial = new Material(sh); if (tex != null) decalMaterial.mainTexture = tex; decalMaterial.color = new Color(1f, 1f, 1f, 0.96f);
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "PlayerPaperSticker"; var col = q.GetComponent<Collider>(); if (col != null) Destroy(col);
        sticker = q.transform; sticker.SetParent(transform, false); var rend = q.GetComponent<MeshRenderer>(); rend.sharedMaterial = decalMaterial; rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rend.receiveShadows = false;
        active = true; ApplyPose();
    }

    private void LateUpdate() { if (active && !restored) ApplyPose(); }

    private void ApplyPose()
    {
        Transform root = PlayerRef.Root; if (root == null || sticker == null) return; age += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (controller != null && controller.enabled)
        {
            float bottom = controller.bounds.min.y + 0.026f;
            if (controller.isGrounded || bottom < groundY) groundY = bottom; // 跳起时贴图留在地上；落地/下台阶再贴回脚底
        }
        Vector3 ground = new Vector3(root.position.x, groundY, root.position.z); float yaw = root.eulerAngles.y;
        sticker.position = ground; sticker.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f); sticker.localScale = Vector3.one * (DecalSizeMeters * (1f + 0.022f * Mathf.Sin(age * 4.6f)));
        if (decalMaterial != null) decalMaterial.color = new Color(1f, 1f, 1f, 0.90f + 0.09f * Mathf.Sin(age * 3.4f));
        if (cam == null) return;
        Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; Vector3 back = -fwd; Vector3 lookAt = ground + Vector3.up * 0.24f + fwd * 0.06f;
        Vector3 desired = ground + Vector3.up * CameraHeightMeters + back * CameraBackMeters;
        Vector3 dir = desired - lookAt; float length = dir.magnitude; if (length > 0.01f)
        {
            dir /= length; float nearest = length; var hits = Physics.RaycastAll(lookAt, dir, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++) { Collider hc = hits[i].collider; if (hc == null || hc.transform.root == root) continue; if (hc.name.StartsWith("Glass_") || hc.transform.root.name.Contains("透明活动舱")) continue; nearest = Mathf.Min(nearest, hits[i].distance); } // 透明舱玻璃可透视，不作为相机实体遮挡
            if (nearest < length) desired = lookAt + dir * Mathf.Max(1.25f, nearest - 0.22f);
            cam.transform.position = desired; cam.transform.rotation = Quaternion.LookRotation(lookAt - desired, Vector3.up);
        }
    }

    private void Restore()
    {
        if (restored) return; restored = true; active = false;
        if (sticker != null) sticker.gameObject.SetActive(false);
        if (bodyRenderers != null && bodyWasEnabled != null) for (int i = 0; i < bodyRenderers.Length; i++) if (bodyRenderers[i] != null) bodyRenderers[i].enabled = bodyWasEnabled[i];
        if (cam != null) { cam.orthographic = camHadOrtho; cam.orthographicSize = camOrthoSize; cam.transform.localPosition = camLocalPos; cam.transform.localRotation = camLocalRot; }
        if (decalMaterial != null) Destroy(decalMaterial);
    }
    private void OnDestroy() { if (live == this) live = null; Restore(); }
}
