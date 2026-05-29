using UnityEngine;

/// <summary>
/// Projects a circular shadow on the ground directly below the ball.
/// Shows where the ball will land — key visual cue for the goalkeeper.
/// Attach this to each ball instance (done by BallShooter).
/// </summary>
public class BallShadow : MonoBehaviour
{
    [Tooltip("Ground layer mask for raycast")]
    public LayerMask groundMask = ~0;   // all layers by default

    [Tooltip("How far to raycast downward looking for ground")]
    public float rayDistance = 20f;

    [Tooltip("Max height before shadow disappears (ball too high)")]
    public float maxHeight = 8f;

    [Tooltip("Min/max scale of the shadow circle")]
    public float shadowMinScale = 0.3f;
    public float shadowMaxScale = 1.2f;

    GameObject _shadow;
    MeshRenderer _mr;
    static Material _mat;

    void Start()
    {
        _shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _shadow.name = "BallShadow";
        Destroy(_shadow.GetComponent<Collider>());
        _shadow.transform.localScale = new Vector3(0.8f, 0.02f, 0.8f);

        if (_mat == null)
        {
            _mat = new Material(Shader.Find("Standard"));
            _mat.color = new Color(0, 0, 0, 0.45f);
            _mat.SetFloat("_Mode", 2);                          // transparent
            _mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _mat.SetInt("_ZWrite", 0);
            _mat.DisableKeyword("_ALPHATEST_ON");
            _mat.EnableKeyword("_ALPHABLEND_ON");
            _mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            _mat.renderQueue = 3000;
        }

        _mr = _shadow.GetComponent<MeshRenderer>();
        _mr.material = _mat;
        _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _mr.receiveShadows = false;
    }

    void Update()
    {
        if (_shadow == null) return;

        // Raycast downward from ball
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, rayDistance, groundMask))
        {
            float height = transform.position.y - hit.point.y;
            float t = Mathf.Clamp01(height / maxHeight);

            // Closer to ground = bigger, more opaque; higher = smaller, fades
            float scale = Mathf.Lerp(shadowMaxScale, shadowMinScale, t);
            float alpha = Mathf.Lerp(0.5f, 0.05f, t);

            _shadow.transform.position = hit.point + Vector3.up * 0.02f;
            _shadow.transform.localScale = new Vector3(scale, 0.02f, scale);

            var c = _mr.material.color;
            c.a = alpha;
            _mr.material.color = c;
            _shadow.SetActive(true);
        }
        else
        {
            _shadow.SetActive(false);
        }
    }

    void OnDestroy()
    {
        if (_shadow != null) Destroy(_shadow);
    }
}
