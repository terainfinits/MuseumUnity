using UnityEngine;

/// <summary>
/// Museum display spotlights: a realtime accent Spot Light above each main exhibit plus a visible
/// light cone rendered with the "Museum/MuseumLightCone" Shader Graph (fake volumetric light:
/// additive, length + edge falloff, drifting dust noise, soft depth intersection).
/// Cones read stronger at night, when there is less ambient light competing with the beam.
/// Per-cone values go through a MaterialPropertyBlock so all cones share one material.
/// </summary>
public sealed class MuseumExhibitSpotlights : MonoBehaviour
{
    public Renderer[] cones;
    public Light[] spots;
    public float dayConeIntensity = 0.22f;
    public float nightConeIntensity = 0.45f;
    public float daySpotMultiplier = 1f;
    public float nightSpotMultiplier = 1.25f;
    [Tooltip("Disable exhibit spotlights & cones farther than this from the camera")]
    public float cullDistance = 18f;

    static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    MuseumLightingModes lighting;
    MaterialPropertyBlock block;
    float[] baseSpot;
    float lastBlend = -1f;
    Transform viewer;
    float cullTimer;

    void Start()
    {
        lighting = FindAnyObjectByType<MuseumLightingModes>();
        block = new MaterialPropertyBlock();
        baseSpot = new float[spots.Length];
        for (int i = 0; i < spots.Length; i++) baseSpot[i] = spots[i] ? spots[i].intensity : 0f;
        var cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
        viewer = cam ? cam.transform : transform;
    }

    void Update()
    {
        cullTimer -= Time.deltaTime;
        if (cullTimer <= 0f && viewer && cullDistance > 0f)
        {
            cullTimer = 0.2f;
            float cullSq = cullDistance * cullDistance;
            var p = viewer.position;
            for (int i = 0; i < spots.Length; i++)
                if (spots[i]) spots[i].enabled = (spots[i].transform.position - p).sqrMagnitude <= cullSq;
            for (int i = 0; i < cones.Length; i++)
                if (cones[i]) cones[i].enabled = (cones[i].transform.position - p).sqrMagnitude <= cullSq;
        }

        float b = lighting ? lighting.Blend : 0f;
        if (Mathf.Abs(b - lastBlend) < 0.002f) return;
        lastBlend = b;
        float cone = Mathf.Lerp(dayConeIntensity, nightConeIntensity, b);
        foreach (var r in cones)
        {
            if (!r) continue;
            r.GetPropertyBlock(block);
            block.SetFloat(IntensityId, cone);
            r.SetPropertyBlock(block);
        }
        float k = Mathf.Lerp(daySpotMultiplier, nightSpotMultiplier, b);
        for (int i = 0; i < spots.Length; i++) if (spots[i]) spots[i].intensity = baseSpot[i] * k;
    }
}
