using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoopDancer : MonoBehaviour
{
    [Header("Animation Frames")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Sprite[] frames;
    [SerializeField, Range(1f, 100f)] float animFps = 12f;

    [Header("Loop Settings")]
    [SerializeField] bool loopAnimation = true;
    [SerializeField] float maxStartDelay = 1f;

    [Header("Visual")]
    [SerializeField] bool billboard = true;

    Camera _cam;
    Coroutine _loop;

    void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        ShowFrame(0);
    }

    void Start()
    {
        _cam = Camera.main;
    }

    void OnEnable()
    {
        if (_cam == null) _cam = Camera.main;
        if (loopAnimation && _loop == null)
            _loop = StartCoroutine(LoopAnimationCoroutine());
    }

    void OnDisable()
    {
        if (_loop != null) StopCoroutine(_loop);
        _loop = null;
    }

    void LateUpdate()
    {
        if (billboard && _cam != null)
        {
            Vector3 dir = transform.position - _cam.transform.position;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }
    }

    IEnumerator LoopAnimationCoroutine()
    {
        if (frames == null || frames.Length == 0) yield break;
        yield return new WaitForSeconds(Random.Range(0f, maxStartDelay));
        float frameDuration = 1f / Mathf.Max(1f, animFps);
        while (true)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                ShowFrame(i);
                yield return new WaitForSeconds(frameDuration);
            }
        }
    }

    void ShowFrame(int index)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0) return;
        spriteRenderer.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
    }
}
