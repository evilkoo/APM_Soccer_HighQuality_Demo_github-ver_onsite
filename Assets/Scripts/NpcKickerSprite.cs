using System.Collections;
using UnityEngine;

/// <summary>
/// 2D Sprite-sheet NPC Kicker
///
/// Setup:
///   1. Attach to any GameObject (will auto-add SpriteRenderer).
///   2. Drag 30 cut sprites from the sheet into kickFrames[].
///   3. Set impactFrame (default 15) to the frame where foot hits ball.
///
/// 位置 / 縮放 / active 完全由 VisualStateManager 管控，
/// 本腳本只負責動畫播放 + Billboard 旋轉。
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
    [Tooltip("Always face the main camera (billboard).")]
    [SerializeField] bool billboard = true;

    [Header("Decorative Ball (Method A)")]
    [Tooltip("Show or hide the decorative ball at NPC feet. Uncheck to disable it completely.")]
    [SerializeField] bool showDecorativeBall = true;
    [Tooltip("Prefab for the decorative static football sitting at NPC feet. " +
             "Leave null to use a plain white sphere fallback.")]
    [SerializeField] GameObject decorativeBallPrefab;
    [Tooltip("Position offset relative to this transform where the deco ball sits.")]
    [SerializeField] Vector3 decoBallOffset = new Vector3(0f, 0.15f, 0.3f);
    [Tooltip("Scale of the decorative ball.")]
    [SerializeField] float decoBallScale = 0.15f;

    Camera _cam;
    Coroutine _animCoroutine;
    GameObject _decoBall;

    // ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        // Auto-grab SpriteRenderer
        if (npcRenderer == null)
            npcRenderer = GetComponent<SpriteRenderer>();

        // Show Idle frame
        ShowFrame(0);
    }

    void Start()
    {
        _cam = Camera.main;
        SpawnDecoBall();
    }

    void OnEnable()
    {
        // Re-show deco ball whenever NPC becomes visible again (only if enabled)
        if (showDecorativeBall && _decoBall != null)
            _decoBall.SetActive(true);
    }

    // ── Decorative ball helpers ────────────────────────────────────────
    void SpawnDecoBall()
    {
        if (!showDecorativeBall) return; // disabled by Inspector toggle
        if (_decoBall != null) return;   // already exists

        if (decorativeBallPrefab != null)
        {
            _decoBall = Instantiate(decorativeBallPrefab); // NO parent → not affected by NPC scale/rotation
        }
        else
        {
            // Fallback: white sphere
            _decoBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            // intentionally NOT parented to NPC
        }

        // ── Strip all physics & game logic so it stays purely visual ──
        // Rigidbody: disable gravity & make kinematic so it won't fall
        foreach (var rb in _decoBall.GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = true;
            rb.useGravity  = false;
        }
        // Colliders: destroy so it can't block gloves or real balls
        foreach (var col in _decoBall.GetComponentsInChildren<Collider>())
            Destroy(col);
        // Game components that would move / destroy the object
        foreach (var c in _decoBall.GetComponentsInChildren<Ball>())       Destroy(c);
        foreach (var c in _decoBall.GetComponentsInChildren<SpinCurver>()) Destroy(c);
        foreach (var c in _decoBall.GetComponentsInChildren<BallShadow>()) Destroy(c);

        _decoBall.transform.localScale = Vector3.one * decoBallScale;
        // position tracked every frame in LateUpdate (world space)
        _decoBall.name = "_DecorativeBall";
    }

    void HideDecoBall()
    {
        if (_decoBall != null)
            _decoBall.SetActive(false);
    }

    void ShowDecoBall()
    {
        if (_decoBall != null)
            _decoBall.SetActive(true);
    }

    void LateUpdate()
    {
        // Billboard: face camera only
        if (billboard && _cam != null)
        {
            Vector3 dir = transform.position - _cam.transform.position;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        // Keep deco ball at world position (decoBallOffset is in world units, unaffected by NPC scale/rotation)
        if (_decoBall != null && _decoBall.activeSelf)
            _decoBall.transform.position = transform.position + decoBallOffset;
    }

    void OnDestroy()
    {
        if (_decoBall != null)
            Destroy(_decoBall);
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
                HideDecoBall();   // ball "leaves" NPC foot at kick moment
                onImpact?.Invoke();
            }

            yield return new WaitForSeconds(frameDuration);
        }

        // Safety: fire callback if impactFrame was beyond frame count
        if (!impactFired)
            onImpact?.Invoke();

        // Return to Idle (frame 0) and restore decorative ball
        ShowFrame(0);
        ShowDecoBall();
        _animCoroutine = null;
    }

    void ShowFrame(int index)
    {
        if (npcRenderer == null) return;
        if (kickFrames == null || kickFrames.Length == 0) return;
        int safeIdx = Mathf.Clamp(index, 0, kickFrames.Length - 1);
        npcRenderer.sprite = kickFrames[safeIdx];
    }
}
