using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Visual effects manager — full-screen flashes, score popups, combo banners.
/// Singleton. Driven by GameManager events.
/// </summary>
public class SaveFX : MonoBehaviour
{
    public static SaveFX Instance { get; private set; }

    // Flash state
    float _flashAlpha;
    Color _flashColor;

    // Score popups: (screen pos, text, age, max age)
    class Popup { public Vector3 worldPos; public string text; public float age; public Color col; }
    List<Popup> _popups = new List<Popup>();
    const float POPUP_LIFE = 1.2f;

    // Combo banner
    string _comboText = "";
    float _comboAge;
    const float COMBO_LIFE = 1.0f;

    GUIStyle _popStyle, _comboStyle, _missStyle;
    Texture2D _whiteTex;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnEnable()
    {
        _whiteTex = new Texture2D(1, 1);
        _whiteTex.SetPixel(0, 0, Color.white);
        _whiteTex.Apply();
    }

    void OnDisable()
    {
        if (_whiteTex != null) Destroy(_whiteTex);
    }

    // ─── Public API ──────────────────────────────

    /// <summary>Call on successful save. worldPos = ball contact point.</summary>
    public void OnSave(Vector3 worldPos, int points, int combo)
    {
        _flashColor = new Color(0.2f, 0.9f, 0.3f, 0.35f);
        _flashAlpha = 0.35f;

        string label = combo >= 3 ? $"COMBO ×{combo}!\n+{points}" : $"+{points}";
        Color c = points >= 50 ? new Color(1f, 0.85f, 0.1f) : Color.white;
        _popups.Add(new Popup { worldPos = worldPos, text = label, age = 0, col = c });

        if (combo >= 3)
        {
            _comboText = $"COMBO ×{combo}";
            _comboAge = 0;
        }
    }

    /// <summary>Call when ball passes the goal line (miss).</summary>
    public void OnMiss()
    {
        _flashColor = new Color(0.95f, 0.1f, 0.1f, 0.30f);
        _flashAlpha = 0.30f;
    }

    // ─── Rendering ───────────────────────────────

    void Update()
    {
        if (_flashAlpha > 0) _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0, Time.deltaTime * 4f);
        for (int i = _popups.Count - 1; i >= 0; i--) { _popups[i].age += Time.deltaTime; if (_popups[i].age > POPUP_LIFE) _popups.RemoveAt(i); }
        if (_comboAge >= 0) _comboAge += Time.deltaTime;
    }

    void OnGUI()
    {
        EnsureStyles();

        // Full-screen colour flash
        if (_flashAlpha > 0)
        {
            var c = _flashColor;
            c.a = _flashAlpha;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);
            GUI.color = Color.white;
        }

        // Score popups
        Camera cam = Camera.main;
        foreach (var p in _popups)
        {
            if (cam == null) break;
            Vector3 sp = cam.WorldToScreenPoint(p.worldPos);
            if (sp.z < 0) continue;

            float t = p.age / POPUP_LIFE;
            float alpha = 1f - t;
            float yOff = t * 80f; // float upward

            float sx = sp.x - 80f;
            float sy = Screen.height - sp.y - yOff - 40f;

            var style = p.text.Contains("COMBO") ? _comboStyle : _popStyle;
            var old = GUI.color;
            var col = p.col; col.a = alpha;
            GUI.color = col;
            GUI.Label(new Rect(sx, sy, 160, 80), p.text, style);
            GUI.color = old;
        }

        // Centre combo banner
        if (_comboAge >= 0 && _comboAge < COMBO_LIFE && _comboText.Length > 0)
        {
            float alpha = 1f - (_comboAge / COMBO_LIFE);
            var old = GUI.color;
            GUI.color = new Color(1f, 0.85f, 0.1f, alpha);
            GUI.Label(new Rect(0, Screen.height * 0.30f, Screen.width, 100), _comboText, _comboStyle);
            GUI.color = old;
        }
    }

    void EnsureStyles()
    {
        if (_popStyle != null) return;

        _popStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 36, fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        _popStyle.normal.textColor = Color.white;

        _comboStyle = new GUIStyle(_popStyle) { fontSize = 56 };
        _missStyle  = new GUIStyle(_popStyle) { fontSize = 36 };
        _missStyle.normal.textColor = new Color(1f, 0.3f, 0.3f);
    }
}
