#if KINECT_UNITY_PLUGIN
using UnityEngine;
using System.Collections;
using Windows.Kinect;

public class ColorSourceView : MonoBehaviour
{
    [Header("Source")]
    public GameObject ColorSourceManager;

    [Header("Display")]
    public bool flipHorizontal = true;
    public bool flipVertical = false;

    private ColorSourceManager _ColorManager;
    private Renderer _renderer;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
    }

    void Start()
    {
        ApplyTextureFlip();
    }

    void OnValidate()
    {
        ApplyTextureFlip();
    }

    void ApplyTextureFlip()
    {
        if (_renderer == null)
            _renderer = GetComponent<Renderer>();

        if (_renderer == null)
            return;

        Vector2 scale = new Vector2(flipHorizontal ? -1f : 1f, flipVertical ? -1f : 1f);
        Vector2 offset = new Vector2(flipHorizontal ? 1f : 0f, flipVertical ? 1f : 0f);
        _renderer.material.SetTextureScale("_MainTex", scale);
        _renderer.material.SetTextureOffset("_MainTex", offset);
    }
    
    void Update()
    {
        if (ColorSourceManager == null)
        {
            return;
        }
        
        _ColorManager = ColorSourceManager.GetComponent<ColorSourceManager>();
        if (_ColorManager == null)
        {
            return;
        }

        ApplyTextureFlip();
        _renderer.material.mainTexture = _ColorManager.GetColorTexture();
    }
}
#else
using UnityEngine;

public class ColorSourceView : MonoBehaviour
{
}
#endif
