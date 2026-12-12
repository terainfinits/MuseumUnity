using UnityEngine;

/// <summary>
/// Gentle, realistic foliage sway for garden bushes:
/// - Subtle continuous wind breeze
/// - Soft physical lean away when the player brushes past (replaces the old "gamey" dissolve effect).
/// </summary>
public sealed class MuseumBushSway : MonoBehaviour
{
    public float windAmplitude = 1.6f;
    public float windSpeed = 1.4f;
    public float touchRadius = 1.15f;
    public float touchLeanAngle = 9f;

    Quaternion baseRot;
    Vector2 currentLean;
    float phase;
    MuseumGame game;

    void Start()
    {
        baseRot = transform.localRotation;
        var p = transform.position;
        phase = (p.x * 0.73f + p.z * 1.19f) * 2.1f;
        game = FindAnyObjectByType<MuseumGame>();
    }

    void Update()
    {
        float t = Time.time * windSpeed + phase;
        float windX = Mathf.Sin(t) * windAmplitude + Mathf.Sin(t * 2.3f) * (windAmplitude * 0.35f);
        float windZ = Mathf.Cos(t * 0.87f) * (windAmplitude * 0.7f);

        Vector2 targetLean = Vector2.zero;
        if (game)
        {
            var delta = transform.position - game.PlayerPosition;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist < touchRadius && dist > 0.01f)
            {
                float strength = 1f - (dist / touchRadius);
                strength = strength * strength;
                var dir = delta / dist;
                // Lean away from player: +Z push tilts around +X, +X push tilts around -Z
                targetLean = new Vector2(dir.z * touchLeanAngle * strength, -dir.x * touchLeanAngle * strength);
            }
        }

        currentLean = Vector2.Lerp(currentLean, targetLean, Mathf.Min(1f, Time.deltaTime * 7f));
        transform.localRotation = baseRot * Quaternion.Euler(windX + currentLean.x, 0f, windZ + currentLean.y);
    }
}
