using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class MissZone : MonoBehaviour
{
    BoxCollider _box;

    void Awake()
    {
        _box = GetComponent<BoxCollider>();
        _box.isTrigger = true;
    }

    void Start()
    {
        // Anti-Tunneling: Ensure Rigidbody is Continuous Dynamic if it exists
        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }

    public void Configure(float zPosition, Vector2 size, float depth)
    {
        if (_box == null)
            _box = GetComponent<BoxCollider>();

        _box.isTrigger = true;
        _box.size = new Vector3(size.x, size.y, Mathf.Max(0.01f, depth));
        _box.center = Vector3.zero;

        transform.position = new Vector3(0f, size.y * 0.5f, zPosition);
        transform.rotation = Quaternion.identity;
    }

    void OnTriggerEnter(Collider other)
    {
        var ball = other.GetComponentInParent<Ball>();
        if (ball == null)
            return;

        if (ball.TryRegisterMiss())
            Destroy(ball.gameObject);
    }
}
