using UnityEngine;

// Only PlayerMovement installs this shell. Other characters that share an avatar,
// controller, or tag must keep their existing model and animation bindings.
[DisallowMultipleComponent, RequireComponent(typeof(Animator))]
public sealed class YFPlayerBody : MonoBehaviour
{
    // Match the existing camera's 1.68 m standing eye line. Scale the first-person
    // camera offsets by the same factor so the hand gesture keeps its framing.
    public const float PlayerScale = .89f;
    public const string ResourcePath = "Player/YFBody";
    public SkinnedMeshRenderer shell;
    public Transform head;
    public Animator Motor => GetComponent<Animator>();

    public static YFPlayerBody Install(Transform player)
    {
        var body = player.GetComponentInChildren<YFPlayerBody>(true);
        if (!body)
        {
            // Standalone development players need the same rig when their scene
            // is started directly, independently of the launch scene.
            var template = Resources.Load<GameObject>(ResourcePath);
            if (!template)
            {
                Debug.LogError("Missing player model at Resources/" + ResourcePath, player);
                return null;
            }
            body = Instantiate(template, player, false).GetComponent<YFPlayerBody>();
            body.name = "YFBody";
            body.transform.SetAsFirstSibling();
            body.transform.localScale = Vector3.one * PlayerScale;
        }
        var oldBody = player.Find("noname_body_rig");
        if (oldBody)
        {
            // The station echo copies the old pose and mesh. Keep its source
            // skeleton alive, but never render a second player.
            foreach (var r in oldBody.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            if (player.TryGetComponent(out Animator echo)) echo.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        var dummy = player.Find("Mannequin");
        if (dummy && dummy.TryGetComponent(out SkinnedMeshRenderer legacy)) legacy.enabled = false;
        return body;
    }

    // A tumbling camera can enter the torso. Only suppress the main player's
    // view, leaving other cameras, the light and held items untouched.
    public bool EyeObstructed { get; set; }
    bool hidShell;
    Camera hiddenFor;

    void OnEnable()
    {
        Camera.onPreCull += BeforeView;
        Camera.onPostRender += AfterView;
    }

    void OnDisable()
    {
        Camera.onPreCull -= BeforeView;
        Camera.onPostRender -= AfterView;
        RestoreView();
    }

    void BeforeView(Camera cam)
    {
        if (cam != PlayerRef.Camera) return;
        RestoreView();
        if (!EyeObstructed) return;
        hiddenFor = cam;
        hidShell = shell && !shell.forceRenderingOff;
        if (hidShell) shell.forceRenderingOff = true;
    }

    void AfterView(Camera cam)
    {
        if (cam == hiddenFor) RestoreView();
    }

    void RestoreView()
    {
        if (hidShell && shell) shell.forceRenderingOff = false;
        hidShell = false;
        hiddenFor = null;
    }

    void LateUpdate()
    {
        if (!ReferenceEquals(hiddenFor, null)) RestoreView();
    }
}
