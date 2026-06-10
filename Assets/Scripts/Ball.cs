using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Ball : MonoBehaviour
{
    public BallKind kind = BallKind.Normal;
    public GameObject saveFxPrefab;

    bool _counted = false;
    bool _saved = false;
    float _spawnTime;
    Vector3 _spawnPosition;

    [Header("2D Visual Hit Detection")]
    [Tooltip("If true, uses 2D screen-space overlap instead of pure 3D physics. Solves the 'looks like I hit it but Z was wrong' problem.")]
    public bool use2DVisualHit = true;
    [Tooltip("How close the ball must be to the goal plane (Z) before 2D hit detection becomes active.")]
    public float hitZoneZDepth = 2.5f;
    [Tooltip("Screen-space radius (in normalized 0..1 coordinates) for the glove hit area. 0.15 = 15% of screen width.")]
    public float visualHitRadius01 = 0.15f;

    [Header("Save arming")]
    [Tooltip("Ignore save detection for a short time after spawn so the ball cannot score instantly.")]
    public float minTimeBeforeSave = 0.15f;
    [Tooltip("Ignore save detection until the ball has travelled at least this far from spawn.")]
    public float minTravelDistanceBeforeSave = 1.0f;

    void Awake()
    {
        _spawnTime = Time.time;
        _spawnPosition = transform.position;
    }

    void OnCollisionEnter(Collision col)  { TryHand(col.collider, col.contacts.Length > 0 ? col.contacts[0].point : transform.position); }
    void OnTriggerEnter(Collider other)   { TryHand(other, transform.position); }

    void Update()
    {
        if (_counted || !use2DVisualHit) return;
        if (!IsSaveArmed()) return;

        // 1. Check if ball is deep enough to be "catchable"
        // We use the GOAL_HERE's Z position as the reference for the goal plane.
        var goal = GameObject.Find("GOAL_HERE") ?? GameObject.Find("GOAL_CENTER");
        if (goal == null) return;

        float distToGoalZ = Mathf.Abs(transform.position.z - goal.transform.position.z);
        if (distToGoalZ > hitZoneZDepth) return;

        // 2. Convert ball to screen space
        if (Camera.main == null) return;
        Vector3 ballScreen = Camera.main.WorldToScreenPoint(transform.position);
        if (ballScreen.z < 0) return; // behind camera

        Vector2 ballNorm = new Vector2(ballScreen.x / Screen.width, ballScreen.y / Screen.height);

        // 3. Check distance to the ACTUAL rendered glove positions on screen
        var hands = FindObjectsOfType<HandFollow>();
        if (hands == null || hands.Length == 0) return;

        float aspect = (float)Screen.width / Screen.height;
        Vector2 ballAspect = new Vector2(ballNorm.x * aspect, ballNorm.y);

        foreach (var hand in hands)
        {
            if (hand == null || !hand.isActiveAndEnabled) continue;

            Vector3 handScreen = Camera.main.WorldToScreenPoint(hand.transform.position);
            if (handScreen.z < 0f) continue;

            Vector2 handNorm = new Vector2(handScreen.x / Screen.width, handScreen.y / Screen.height);
            Vector2 handAspect = new Vector2(handNorm.x * aspect, handNorm.y);
            if (Vector2.Distance(ballAspect, handAspect) <= visualHitRadius01)
            {
                ExecuteSave(transform.position, Vector3.back);
                break;
            }
        }
    }

    void TryHand(Collider other, Vector3 contactPt)
    {
        if (_counted) return;
        if (!IsSaveArmed()) return;
        if (!other.CompareTag("Hand")) return;

        // If 2D visual hit is on, we still allow 3D physics to trigger a save
        // (whichever happens first wins).
        Vector3 awayFromHand = (transform.position - other.bounds.center).normalized;
        ExecuteSave(contactPt, awayFromHand);
    }

    void ExecuteSave(Vector3 contactPt, Vector3 bounceDir)
    {
        _counted = true;
        _saved = true;
        var gm = GameManager.Instance;
        if (gm != null)
            gm.RegisterSave(kind, contactPt);
        if (saveFxPrefab)
            Object.Instantiate(saveFxPrefab, contactPt, Quaternion.identity);

        // ── 漂浮得分 popup ───────────────────────────────────────
        var scoreUI = FindObjectOfType<ScoreUI>();
        if (scoreUI != null && gm != null)
        {
            int basePts = kind == BallKind.Gold  ? gm.pointsGold  :
                          kind == BallKind.Spin  ? gm.pointsSpin  : gm.pointsNormal;
            Color popColor = kind == BallKind.Gold  ? new Color(1f, 0.84f, 0f) :
                             kind == BallKind.Spin  ? new Color(0.4f, 0.8f, 1f) : Color.white;
            scoreUI.TriggerScorePopup(contactPt, basePts, popColor);
            scoreUI.TriggerComboPopup(contactPt, gm.combo);
        }

        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (bounceDir.sqrMagnitude < 0.01f) bounceDir = -rb.velocity.normalized;
            float speed = Mathf.Max(rb.velocity.magnitude * 0.55f, 4f);
            rb.velocity = bounceDir * speed + Vector3.up * 2.5f;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
        }

        Destroy(gameObject, 0.6f);
    }

    bool IsSaveArmed()
    {
        if (Time.time - _spawnTime < Mathf.Max(0f, minTimeBeforeSave))
            return false;

        float minTravel = Mathf.Max(0f, minTravelDistanceBeforeSave);
        if (minTravel > 0f && Vector3.Distance(transform.position, _spawnPosition) < minTravel)
            return false;

        return true;
    }

    public bool TryRegisterMiss()
    {
        if (_counted || _saved)
            return false;

        _counted = true;
        if (GameManager.Instance != null)
            GameManager.Instance.RegisterMiss();
        return true;
    }
}
