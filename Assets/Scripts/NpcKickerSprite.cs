using System.Collections;
using UnityEngine;

/// <summary>
/// 2D Sprite-sheet NPC Kicker
///
/// Setup:
///   1. Attach to any GameObject (will auto-add SpriteRenderer).
///   2. Drag 30 cut sprites from the sheet into kickFrames[].
///   3. Set impactFrame (default 15) to the frame where foot hits ball.
///   4. Assign anchor = SpawnPoint so NPC stays at the right world position.
///
/// BallShooter calls:
///   spriteKicker.PlayKick(() => { /* spawn ball here */ });
///   The callback fires exactly when frame == impactFrame.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class NpcKickerSprite : MonoBehaviour
{
    [Header("NPC Animation")]
    [SerializeField] SpriteRenderer npcRenderer;
    [SerializeField] public Sprite[] kickFrames;            // drag 30 sprites here
    [SerializeField, Range(10f, 100f)] float animFps = 30f;

    [Header("Impact sync")]
    [Tooltip("Index (0-based) of the frame where foot touches ball. onImpact fires at this frame.")]
    [SerializeField] public int impactFrame = 15;

    [Header("Visual")]
    [Tooltip("World-space scale of the NPC sprite quad.")]
    [SerializeField] public float npcScale = 1f;
    [Tooltip("Always face the main camera (billboard).")]
    [SerializeField] bool billboard = true;
    [Tooltip("Keep NPC position anchored to this Transform (e.g. SpawnPoint). Leave null to stay in place.")]
    [SerializeField] Transform anchor;

    Camera _cam;
    Coroutine _animCoroutine;

    // ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        // Auto-grab or add SpriteRenderer
        if (npcRenderer == null)
            npcRenderer = GetComponent<SpriteRenderer>();

        // Apply scale
        transform.localScale = Vector3.one * npcScale;

        // Snap to anchor if assigned
        if (anchor != null)
            transform.position = anchor.position;

        // Show Idle frame
        ShowFrame(0);
    }

    void Start()
    {
        _cam = Camera.main;
    }

    void LateUpdate()
    {
        // Keep position locked to anchor (SpawnPoint may move)
        if (anchor != null)
            transform.position = anchor.position;

        // Billboard: face camera
        if (billboard && _cam != null)
        {
            Vector3 dir = transform.position - _cam.transform.position;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }
    }

    // ──────────────────────────────────────────────────────────────────
    /// <summary>
    /// Trigger kick animation.
    /// onImpact fires exactly when frame index reaches impactFrame.
    /// </summary>
    public void PlayKick(System.Action onImpact = null)
    {
        // inactive GameObject 唔能 StartCoroutine — 直接 fire callback（球照出，只係冇動畫）
        if (!gameObject.activeInHierarchy)
        {
            onImpact?.Invoke();
            return;
        }
        if (_animCoroutine != null)
            StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(PlayKickAnim(onImpact));
    }

    IEnumerator PlayKickAnim(System.Action onImpact)
    {
        if (kickFrames == null || kickFrames.Length == 0)
        {
            Debug.LogWarning("[NpcKickerSprite] kickFrames is empty — assign sprites in Inspector.");
            onImpact?.Invoke();
            yield break;
        }

        float frameDuration = 1f / Mathf.Max(1f, animFps);
        int frameCount = kickFrames.Length;
        bool impactFired = false;

        for (int i = 0; i < frameCount; i++)
        {
            ShowFrame(i);

            // Fire impact callback exactly at impactFrame (once only)
            if (!impactFired && i >= impactFrame)
            {
                impactFired = true;
                onImpact?.Invoke();
            }

            yield return new WaitForSeconds(frameDuration);
        }

        // Safety: fire callback if impactFrame was beyond frame count
        if (!impactFired)
            onImpact?.Invoke();

        // Return to Idle (frame 0)
        ShowFrame(0);
        _animCoroutine = null;
    }

    void ShowFrame(int index)
    {
        if (npcRenderer == null) return;
        if (kickFrames == null || kickFrames.Length == 0) return;
        int safeIdx = Mathf.Clamp(index, 0, kickFrames.Length - 1);
        npcRenderer.sprite = kickFrames[safeIdx];
    }

    // ──────────────────────────────────────────────────────────────────
    // Editor: preview scale changes live in Scene view
#if UNITY_EDITOR
    void OnValidate()
    {
        transform.localScale = Vector3.one * Mathf.Max(0.01f, npcScale);
    }
#endif
}
