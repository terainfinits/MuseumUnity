using UnityEngine;

/// <summary>
/// Event/burst particle effect tied to interaction: when an exhibit is recorded (or a painting is
/// found) MuseumGame raises ItemInspected, and this plays a one-shot burst at the exhibit's focus
/// point — golden sparks with trails plus an expanding light ring, and a short flash of light.
/// </summary>
public sealed class MuseumInspectBurst : MonoBehaviour
{
    public ParticleSystem sparks;
    public ParticleSystem ring;
    public Light flash;
    public int sparkCount = 70;
    public float flashIntensity = 6f;
    public float flashDuration = 0.6f;

    float flashTime = -1f;

    void Start()
    {
        var game = FindAnyObjectByType<MuseumGame>();
        if (game) game.ItemInspected += (_, focus) => Play(focus);
        if (flash) flash.enabled = false;
    }

    public void Play(Vector3 position)
    {
        transform.position = position;
        if (sparks) sparks.Emit(sparkCount);
        if (ring) { ring.Clear(); ring.Play(); }
        if (flash) { flash.enabled = true; flashTime = 0f; }
    }

    void Update()
    {
        if (!flash || flashTime < 0f) return;
        flashTime += Time.deltaTime;
        float k = 1f - Mathf.Clamp01(flashTime / flashDuration);
        flash.intensity = flashIntensity * k * k;
        if (k <= 0f) { flash.enabled = false; flashTime = -1f; }
    }
}
