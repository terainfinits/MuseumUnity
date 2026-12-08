using UnityEngine;

/// <summary>
/// Ambient (continuous) particle effects:
/// - Night fireflies in the gardens: HDR-bright so Bloom picks them up, a few of them carry a tiny
///   real point light (Particle System "Lights" module). Their emission follows the day/night blend.
/// - Dust motes floating in the halls: always on, very subtle, slow drift with noise.
/// The particle systems themselves are regular scene objects (editable in the Inspector); this
/// component only couples them to the lighting mode.
/// </summary>
public sealed class MuseumAmbientVFX : MonoBehaviour
{
    public MuseumLightingModes lighting;
    public ParticleSystem[] nightFireflies;
    [Tooltip("Particles per second at full night")] public float fireflyRate = 18f;
    [Range(0, 1)] public float dayFireflyFraction = 0f;

    void Start()
    {
        if (!lighting) lighting = FindAnyObjectByType<MuseumLightingModes>();
        Apply(lighting ? lighting.Blend : 0f);
        foreach (var ps in nightFireflies) if (ps) ps.Play();
    }

    void Update() => Apply(lighting ? lighting.Blend : 0f);

    void Apply(float night)
    {
        float k = Mathf.Lerp(dayFireflyFraction, 1f, night);
        foreach (var ps in nightFireflies)
        {
            if (!ps) continue;
            var em = ps.emission;
            em.rateOverTime = fireflyRate * k;
        }
    }
}
