using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class AgencyArtLayerFX : MonoBehaviour
{
    public enum Preset
    {
        StartTitlePop,
        LogoBreathing,
        CountdownBadgePulse,
        GoalFrameShimmer,
        SideCharactersFloat,
        MidgroundFloat,
        ResultTrophyBounce,
        WinnerBadgePulse,
        ConfettiDrift
    }

    [Header("Preset")]
    public Preset preset;

    [Header("Shared")]
    public bool playOnEnable = true;
    public float appearDuration = 0.35f;
    public float positionAmplitude = 12f;
    public float scaleAmplitude = 0.06f;
    public float rotationAmplitude = 2f;
    public float speed = 1f;
    public float alphaMin = 0.72f;
    public float alphaMax = 1f;

    RectTransform _rectTransform;
    RawImage _rawImage;
    Vector2 _baseAnchoredPosition;
    Vector3 _baseScale;
    Quaternion _baseRotation;
    float _enableTime;
    float _seed;

    void Awake()
    {
        CacheRefs();
    }

    void OnEnable()
    {
        CacheRefs();
        _enableTime = Time.unscaledTime;
        _seed = Mathf.Abs(gameObject.GetInstanceID() * 0.137f);

        if (_rectTransform != null)
        {
            _baseAnchoredPosition = _rectTransform.anchoredPosition;
            _baseScale = _rectTransform.localScale;
            _baseRotation = _rectTransform.localRotation;
        }

        if (playOnEnable)
            ApplyImmediate(0f);
    }

    void Update()
    {
        float elapsed = Mathf.Max(0f, Time.unscaledTime - _enableTime);
        ApplyImmediate(elapsed);
    }

    void CacheRefs()
    {
        if (_rectTransform == null)
            _rectTransform = transform as RectTransform;

        if (_rawImage == null)
            _rawImage = GetComponent<RawImage>();
    }

    void ApplyImmediate(float elapsed)
    {
        if (_rectTransform == null)
            return;

        float appear01 = appearDuration > 0f ? Mathf.Clamp01(elapsed / appearDuration) : 1f;
        float easedAppear = EaseOutBack(appear01);
        float loop = (Time.unscaledTime + _seed) * Mathf.Max(0.01f, speed);

        Vector2 anchoredPosition = _baseAnchoredPosition;
        Vector3 scale = _baseScale;
        float rotationZ = 0f;
        float alpha = 1f;

        switch (preset)
        {
            case Preset.StartTitlePop:
                scale *= Mathf.Lerp(0.78f, 1f, easedAppear) * (1f + Mathf.Sin(loop * 1.2f) * scaleAmplitude * 0.35f);
                alpha = Mathf.Lerp(0f, 1f, appear01);
                break;

            case Preset.LogoBreathing:
                scale *= 1f + Mathf.Sin(loop) * scaleAmplitude * 0.35f;
                alpha = Mathf.Lerp(0f, 1f, Mathf.Clamp01(elapsed / 0.5f));
                break;

            case Preset.CountdownBadgePulse:
                scale *= Mathf.Lerp(0.84f, 1f, easedAppear) * (1f + Mathf.Sin(loop * 4f) * scaleAmplitude);
                break;

            case Preset.GoalFrameShimmer:
                alpha = Mathf.Lerp(alphaMin, alphaMax, 0.5f + Mathf.Sin(loop * 2.25f) * 0.5f);
                scale *= 1f + Mathf.Sin(loop * 1.8f) * scaleAmplitude * 0.15f;
                break;

            case Preset.SideCharactersFloat:
                anchoredPosition += new Vector2(Mathf.Sin(loop * 0.8f) * positionAmplitude, Mathf.Cos(loop * 1.1f) * positionAmplitude * 0.55f);
                rotationZ = Mathf.Sin(loop * 0.9f) * rotationAmplitude;
                break;

            case Preset.MidgroundFloat:
                anchoredPosition += new Vector2(Mathf.Sin(loop * 0.55f) * positionAmplitude * 0.8f, Mathf.Sin(loop * 0.85f) * positionAmplitude * 0.35f);
                alpha = Mathf.Lerp(alphaMin, alphaMax, 0.5f + Mathf.Sin(loop) * 0.5f);
                break;

            case Preset.ResultTrophyBounce:
                scale *= Mathf.Lerp(0.72f, 1f, easedAppear) * (1f + Mathf.Abs(Mathf.Sin(loop * 2.4f)) * scaleAmplitude * 0.35f);
                anchoredPosition += Vector2.up * Mathf.Abs(Mathf.Sin(loop * 2.1f)) * positionAmplitude * 0.35f;
                alpha = Mathf.Lerp(0f, 1f, appear01);
                break;

            case Preset.WinnerBadgePulse:
                scale *= Mathf.Lerp(0.82f, 1f, easedAppear) * (1f + Mathf.Sin(loop * 2.8f) * scaleAmplitude * 0.8f);
                alpha = Mathf.Lerp(alphaMin, alphaMax, 0.5f + Mathf.Sin(loop * 2.2f) * 0.5f);
                break;

            case Preset.ConfettiDrift:
                anchoredPosition += new Vector2(Mathf.Sin(loop * 0.6f) * positionAmplitude * 0.6f, Mathf.Cos(loop * 0.7f) * positionAmplitude * 0.45f);
                rotationZ = Mathf.Sin(loop * 0.7f) * rotationAmplitude * 2f;
                alpha = Mathf.Lerp(0f, alphaMax, Mathf.Clamp01(elapsed / 0.45f));
                break;
        }

        _rectTransform.anchoredPosition = anchoredPosition;
        _rectTransform.localScale = scale;
        _rectTransform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, rotationZ);

        if (_rawImage != null)
        {
            var color = _rawImage.color;
            color.a = Mathf.Clamp01(alpha);
            _rawImage.color = color;
        }
    }

    static float EaseOutBack(float t)
    {
        const float s = 1.70158f;
        t -= 1f;
        return 1f + t * t * ((s + 1f) * t + s);
    }
}
