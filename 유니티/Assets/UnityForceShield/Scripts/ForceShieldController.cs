using System.Collections;
using UnityEngine;

/// <summary>
/// ForceShieldController — Unity port of the Three.js flow-shield-effect.
///
/// Setup:
///   1. Add a Sphere GameObject (radius 1.8 or adjust _ShieldRadius).
///   2. Assign the ForceShield material (using Custom/ForceShield shader).
///   3. Attach this script to the same GameObject.
///   4. Call Activate() / Deactivate() from your game logic.
///   5. Call RegisterHit(worldPosition) when a projectile hits the shield.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class ForceShieldController : MonoBehaviour
{
    // ── Inspector settings ────────────────────────────────────────────────────
    [Header("Shield State")]
    [Range(0f, 1f)]
    public float life          = 1f;
    public float revealSpeed   = 3f;
    public float hitDamage     = 10f;   // % of life removed per hit

    [Header("Presets")]
    public ShieldPreset preset = ShieldPreset.Default;

    // ── Hit ring buffer ───────────────────────────────────────────────────────
    private const int MAX_HITS = 6;
    private Vector4[] hitPositions = new Vector4[MAX_HITS];
    private float[]   hitTimes     = new float[MAX_HITS];
    private int       hitIndex     = 0;

    // ── Internal state ────────────────────────────────────────────────────────
    private Material  mat;
    private float     revealProgress = 1f;   // 1 = hidden, 0 = fully revealed
    private bool      isVisible      = false;

    // ── Shader property IDs (cached for performance) ──────────────────────────
    private static readonly int ID_Time               = Shader.PropertyToID("_Time");
    private static readonly int ID_Life               = Shader.PropertyToID("_Life");
    private static readonly int ID_Reveal             = Shader.PropertyToID("_Reveal");
    private static readonly int ID_HitPos             = Shader.PropertyToID("_HitPos");
    private static readonly int ID_HitTime            = Shader.PropertyToID("_HitTime");

    // ── Preset definitions (mirror of SHIELD_PRESETS in consts/index.ts) ─────
    public enum ShieldPreset { Default, Droideka }

    // ────────────────────────────────────────────────────────────────────────
    void Awake()
    {
        mat = GetComponent<MeshRenderer>().material;

        // Initialise hit buffer (times far in the past → inactive)
        for (int i = 0; i < MAX_HITS; i++)
        {
            hitPositions[i] = new Vector4(0, 1.8f, 0, 0);
            hitTimes[i]     = -999f;
        }

        ApplyPreset(preset);
        ApplyHitBuffer();
    }

    void Update()
    {
        // ── Reveal lerp ───────────────────────────────────────────────────────
        float target = isVisible ? 0f : 1f;
        revealProgress = Mathf.Lerp(revealProgress, target,
                            1f - Mathf.Exp(-revealSpeed * Time.deltaTime));

        if (isVisible  && revealProgress < 0.005f) revealProgress = 0f;
        if (!isVisible && revealProgress > 0.995f) revealProgress = 1f;

        mat.SetFloat(ID_Life,   life);
        mat.SetFloat(ID_Reveal, revealProgress);

        GetComponent<MeshRenderer>().enabled = revealProgress < 1f;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Activate (reveal) the shield.</summary>
    public void Activate()   => isVisible = true;

    /// <summary>Deactivate (dissolve) the shield.</summary>
    public void Deactivate() => isVisible = false;

    /// <summary>
    /// Register a hit at a world-space position.
    /// Spawns an expanding ring + hex highlight on the shield surface.
    /// </summary>
    public void RegisterHit(Vector3 worldPosition)
    {
        // Convert to object-space so it matches vObjPos in the shader
        Vector3 localPos = transform.InverseTransformPoint(worldPosition);

        int idx = hitIndex % MAX_HITS;
        hitIndex++;

        hitPositions[idx] = new Vector4(localPos.x, localPos.y, localPos.z, 0f);
        hitTimes[idx]     = Time.timeSinceLevelLoad;

        ApplyHitBuffer();

        // Reduce life
        life = Mathf.Max(0f, life - hitDamage / 100f);
    }

    /// <summary>Restore full life.</summary>
    public void ResetLife() => life = 1f;

    // ── Preset loader ─────────────────────────────────────────────────────────
    public void ApplyPreset(ShieldPreset p)
    {
        switch (p)
        {
            case ShieldPreset.Default:
                mat.SetColor("_Color",               new Color(0.149f, 0.682f, 1.0f));
                mat.SetFloat("_Opacity",             0.76f);
                mat.SetFloat("_ShowHex",             1.0f);
                mat.SetFloat("_HexScale",            3.0f);
                mat.SetFloat("_HexOpacity",          0.13f);
                mat.SetFloat("_EdgeWidth",           0.06f);
                mat.SetFloat("_FresnelPower",        1.8f);
                mat.SetFloat("_FresnelStrength",     1.75f);
                mat.SetFloat("_FlashSpeed",          0.6f);
                mat.SetFloat("_FlashIntensity",      0.11f);
                mat.SetFloat("_NoiseScale",          1.3f);
                mat.SetColor("_NoiseEdgeColor",      new Color(0.149f, 0.682f, 1.0f));
                mat.SetFloat("_NoiseEdgeWidth",      0.02f);
                mat.SetFloat("_NoiseEdgeIntensity",  10.0f);
                mat.SetFloat("_NoiseEdgeSmoothness", 0.5f);
                mat.SetFloat("_FlowScale",           2.4f);
                mat.SetFloat("_FlowSpeed",           1.13f);
                mat.SetFloat("_FlowIntensity",       4.0f);
                mat.SetFloat("_HitRingSpeed",        1.75f);
                mat.SetFloat("_HitRingWidth",        0.12f);
                mat.SetFloat("_HitMaxRadius",        0.85f);
                mat.SetFloat("_FadeStart",           -1.0f);
                break;

            case ShieldPreset.Droideka:
                mat.SetColor("_Color",               new Color(0.349f, 0.573f, 0.969f));
                mat.SetFloat("_Opacity",             0.29f);
                mat.SetFloat("_ShowHex",             0.0f);
                mat.SetFloat("_HexScale",            3.0f);
                mat.SetFloat("_HexOpacity",          0.27f);
                mat.SetFloat("_EdgeWidth",           0.2f);
                mat.SetFloat("_FresnelPower",        1.8f);
                mat.SetFloat("_FresnelStrength",     1.75f);
                mat.SetFloat("_FlashSpeed",          0.6f);
                mat.SetFloat("_FlashIntensity",      0.11f);
                mat.SetFloat("_NoiseScale",          1.0f);
                mat.SetColor("_NoiseEdgeColor",      new Color(0.498f, 0.667f, 0.961f));
                mat.SetFloat("_NoiseEdgeWidth",      0.1f);
                mat.SetFloat("_NoiseEdgeIntensity",  0.6f);
                mat.SetFloat("_NoiseEdgeSmoothness", 0.5f);
                mat.SetFloat("_FlowScale",           6.2f);
                mat.SetFloat("_FlowSpeed",           1.08f);
                mat.SetFloat("_FlowIntensity",       4.0f);
                mat.SetFloat("_HitRingSpeed",        0.8f);
                mat.SetFloat("_HitRingWidth",        0.12f);
                mat.SetFloat("_HitMaxRadius",        2.1f);
                mat.SetFloat("_FadeStart",           1.0f);
                break;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private void ApplyHitBuffer()
    {
        mat.SetVectorArray(ID_HitPos,  hitPositions);
        mat.SetFloatArray (ID_HitTime, hitTimes);
    }

    // ── Example: auto-activate on Space, hit on left-click ───────────────────
#if UNITY_EDITOR
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 260, 120));
        GUILayout.Label($"[ForceShield] Life: {life:P0}  Reveal: {revealProgress:F2}");
        if (GUILayout.Button(isVisible ? "Deactivate Shield" : "Activate Shield"))
        {
            if (isVisible) Deactivate(); else Activate();
        }
        if (GUILayout.Button("Simulate Hit (centre)"))
            RegisterHit(transform.position + transform.up * 1.8f);
        if (GUILayout.Button("Reset Life"))
            ResetLife();
        GUILayout.EndArea();
    }
#endif
}
