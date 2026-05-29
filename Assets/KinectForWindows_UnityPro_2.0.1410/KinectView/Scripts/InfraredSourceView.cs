using UnityEngine;
using System.Collections;

public class InfraredSourceView : MonoBehaviour 
{
    [Header("Source")]
    public GameObject InfraredSourceManager;

    [Header("Display")]
    public bool flipHorizontal = true;
    public bool flipVertical = false;

    private InfraredSourceManager _InfraredManager;
    private Renderer _renderer;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
    }
    
    void Start () 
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
        if (InfraredSourceManager == null)
        {
            return;
        }
        
        _InfraredManager = InfraredSourceManager.GetComponent<InfraredSourceManager>();
        if (_InfraredManager == null)
        {
            return;
        }

        ApplyTextureFlip();
        _renderer.material.mainTexture = _InfraredManager.GetInfraredTexture();
    }
}
