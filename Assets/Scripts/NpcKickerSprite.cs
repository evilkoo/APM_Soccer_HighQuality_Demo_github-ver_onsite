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

    Camera _cam;
    Coroutine _animCoroutine;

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
}
