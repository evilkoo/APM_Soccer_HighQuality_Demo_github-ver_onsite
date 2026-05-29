using UnityEngine;
using System.Collections;

/// <summary>
/// Procedural penalty kick footballer NPC.
/// Auto-built at runtime — no prefab or model needed.
/// AutoBootstrap creates and positions this.
/// </summary>
public class NpcFootballer : MonoBehaviour
{
    [Header("Colors")]
    public Color jerseyColor  = new Color(0.15f, 0.35f, 0.85f);
    public Color shortsColor  = new Color(0.08f, 0.08f, 0.45f);
    public Color skinColor    = new Color(1.0f,  0.80f, 0.65f);
    public Color socksColor   = Color.white;
    public Color bootsColor   = Color.black;

    // Pivot transforms (rotated for animation)
    Transform _hipRPivot, _hipLPivot;

    // Exposed so BallShooter can read ball-launch position
    public Vector3 FootWorldPos => _hipRPivot != null
        ? _hipRPivot.TransformPoint(new Vector3(0, -0.8f, 0.15f))
        : transform.position + new Vector3(0, 0.1f, -0.3f);

    void Awake()
    {
        BuildBody();
    }

    // ─────────────────────────────────────────────
    //  Body construction
    // ─────────────────────────────────────────────
    void BuildBody()
    {
        // === Torso ===
        Part("Torso", PrimitiveType.Capsule,
            new Vector3(0, 1.05f, 0), new Vector3(0.52f, 0.52f, 0.52f), jerseyColor);

        // === Head ===
        Part("Head", PrimitiveType.Sphere,
            new Vector3(0, 1.95f, 0), Vector3.one * 0.42f, skinColor);

        // === Arms ===
        var armR = Part("ArmR", PrimitiveType.Capsule,
            new Vector3(0, 0, 0), new Vector3(0.18f, 0.38f, 0.18f), jerseyColor);
        armR.SetParent(transform, false);
        armR.localPosition = new Vector3(0.52f, 1.1f, 0);
        armR.localEulerAngles = new Vector3(0, 0, -35);

        var armL = Part("ArmL", PrimitiveType.Capsule,
            new Vector3(0, 0, 0), new Vector3(0.18f, 0.38f, 0.18f), jerseyColor);
        armL.SetParent(transform, false);
        armL.localPosition = new Vector3(-0.52f, 1.1f, 0);
        armL.localEulerAngles = new Vector3(0, 0, 35);

        // === Right leg (kicking) — pivot at hip ===
        _hipRPivot = new GameObject("HipR_Pivot").transform;
        _hipRPivot.SetParent(transform, false);
        _hipRPivot.localPosition = new Vector3(0.16f, 0.62f, 0);

        var thighR = Part("ThighR", PrimitiveType.Capsule,
            new Vector3(0, -0.25f, 0), new Vector3(0.24f, 0.32f, 0.24f), shortsColor);
        thighR.SetParent(_hipRPivot, false);

        var shinR = Part("ShinR", PrimitiveType.Capsule,
            new Vector3(0, -0.58f, 0), new Vector3(0.18f, 0.28f, 0.18f), socksColor);
        shinR.SetParent(_hipRPivot, false);

        var bootR = Part("BootR", PrimitiveType.Cube,
            new Vector3(0, -0.80f, 0.12f), new Vector3(0.20f, 0.12f, 0.32f), bootsColor);
        bootR.SetParent(_hipRPivot, false);

        // === Left leg (standing) — pivot at hip ===
        _hipLPivot = new GameObject("HipL_Pivot").transform;
        _hipLPivot.SetParent(transform, false);
        _hipLPivot.localPosition = new Vector3(-0.16f, 0.62f, 0);

        Part("ThighL", PrimitiveType.Capsule,
            new Vector3(0, -0.25f, 0), new Vector3(0.24f, 0.32f, 0.24f), shortsColor)
            .SetParent(_hipLPivot, false);
        Part("ShinL", PrimitiveType.Capsule,
            new Vector3(0, -0.58f, 0), new Vector3(0.18f, 0.28f, 0.18f), socksColor)
            .SetParent(_hipLPivot, false);
        Part("BootL", PrimitiveType.Cube,
            new Vector3(0, -0.80f, 0.12f), new Vector3(0.20f, 0.12f, 0.32f), bootsColor)
            .SetParent(_hipLPivot, false);
    }

    Transform Part(string n, PrimitiveType t, Vector3 pos, Vector3 scale, Color col)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = n;
        Destroy(go.GetComponent<Collider>()); // no physics on body parts
        go.transform.SetParent(transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        SetColor(go, col);
        return go.transform;
    }

    static void SetColor(GameObject go, Color col)
    {
        var mr = go.GetComponent<MeshRenderer>();
        if (mr == null) return;
        mr.material = new Material(Shader.Find("Standard"));
        mr.material.color = col;
    }

    // ─────────────────────────────────────────────
    //  Kick animation  (called by BallShooter)
    // ─────────────────────────────────────────────
    public void TriggerKick(float duration = 0.5f)
    {
        StartCoroutine(KickCoroutine(duration));
    }

    IEnumerator KickCoroutine(float dur)
    {
        if (_hipRPivot == null) yield break;

        // Phase 1: Wind-up (0.25 of dur) — leg swings BACK
        float t = 0, phase = dur * 0.30f;
        while (t < phase)
        {
            t += Time.deltaTime;
            float p = t / phase;
            _hipRPivot.localEulerAngles = new Vector3(Mathf.Lerp(0, -55f, p), 0, 0);
            yield return null;
        }

        // Phase 2: Strike (0.45 of dur) — leg swings FORWARD hard
        t = 0; phase = dur * 0.45f;
        while (t < phase)
        {
            t += Time.deltaTime;
            float p = t / phase;
            _hipRPivot.localEulerAngles = new Vector3(Mathf.Lerp(-55f, 80f, p), 0, 0);
            yield return null;
        }

        // Phase 3: Follow-through & return (0.25 of dur)
        t = 0; phase = dur * 0.25f;
        while (t < phase)
        {
            t += Time.deltaTime;
            float p = t / phase;
            _hipRPivot.localEulerAngles = new Vector3(Mathf.Lerp(80f, 0f, p), 0, 0);
            yield return null;
        }

        _hipRPivot.localEulerAngles = Vector3.zero;
    }
}
