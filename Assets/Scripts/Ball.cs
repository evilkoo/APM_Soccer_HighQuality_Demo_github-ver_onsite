using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Ball : MonoBehaviour
{
    public BallKind kind = BallKind.Normal;
    public GameObject saveFxPrefab;

    bool _counted = false;
    bool _saved = false;

    void OnCollisionEnter(Collision col)  { TryHand(col.collider, col.contacts.Length > 0 ? col.contacts[0].point : transform.position); }
    void OnTriggerEnter(Collider other)   { TryHand(other, transform.position); }

    void TryHand(Collider other, Vector3 contactPt)
    {
        if (_counted) return;
        if (!other.CompareTag("Hand")) return;

        _counted = true;
        _saved = true;
        if (GameManager.Instance != null)
            GameManager.Instance.RegisterSave(kind, contactPt);
        if (saveFxPrefab)
            Object.Instantiate(saveFxPrefab, contactPt, Quaternion.identity);

        // Bounce-off feedback: reflect velocity back toward shooter so the ball
        // visibly flies away from the glove instead of vanishing instantly.
        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            Vector3 awayFromHand = (transform.position - other.bounds.center).normalized;
            if (awayFromHand.sqrMagnitude < 0.01f) awayFromHand = -rb.velocity.normalized;
            float speed = Mathf.Max(rb.velocity.magnitude * 0.55f, 4f);
            rb.velocity = awayFromHand * speed + Vector3.up * 2.5f;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
        }

        Destroy(gameObject, 0.6f);  // let the bounce play out before despawn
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
