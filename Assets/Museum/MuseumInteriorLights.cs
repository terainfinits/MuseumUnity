using UnityEngine;

/// <summary>
/// The museum's interior lamps as permanent scene lights (instead of a pool of the 8 nearest).
/// They are Mixed lights: direct light stays realtime (cheap for unshadowed lights in URP Forward+),
/// indirect/bounced light is baked into Adaptive Probe Volumes for both lighting scenarios.
/// Shadow maps are the expensive part, so only the <see cref="shadowedLights"/> lamps nearest to the
/// camera cast soft shadows; the selection is refreshed a few times per second.
/// </summary>
public sealed class MuseumInteriorLights : MonoBehaviour
{
    public Light[] lights;
    public int shadowedLights = 2;
    [Range(0, 1)] public float shadowStrength = 0.85f;
    public float refreshInterval = 0.2f;
    [Tooltip("Interior lights farther than this from the camera are disabled (APV still holds their indirect bounce)")]
    public float cullDistance = 20f;

    Transform viewer;
    float timer;
    readonly int[] nearest = new int[8];

    void Start()
    {
        var cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
        viewer = cam ? cam.transform : transform;
        foreach (var l in lights) if (l) { l.shadows = LightShadows.None; l.shadowStrength = shadowStrength; }
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f || lights == null) return;
        timer = refreshInterval;

        int k = Mathf.Clamp(shadowedLights, 0, nearest.Length);
        var p = viewer.position;
        for (int j = 0; j < k; j++) nearest[j] = -1;
        for (int i = 0; i < lights.Length; i++)
        {
            if (!lights[i]) continue;
            float d = (lights[i].transform.position - p).sqrMagnitude;
            for (int j = 0; j < k; j++)
            {
                if (nearest[j] < 0 || d < (lights[nearest[j]].transform.position - p).sqrMagnitude)
                {
                    for (int s = k - 1; s > j; s--) nearest[s] = nearest[s - 1];
                    nearest[j] = i;
                    break;
                }
            }
        }
        float cullSq = cullDistance > 0f ? cullDistance * cullDistance : float.MaxValue;
        for (int i = 0; i < lights.Length; i++)
        {
            if (!lights[i]) continue;
            float d = (lights[i].transform.position - p).sqrMagnitude;
            bool inRange = d <= cullSq;
            if (lights[i].enabled != inRange) lights[i].enabled = inRange;
            if (!inRange) { lights[i].shadows = LightShadows.None; continue; }
            bool shadowed = false;
            for (int j = 0; j < k; j++) if (nearest[j] == i) { shadowed = true; break; }
            lights[i].shadows = shadowed ? LightShadows.Soft : LightShadows.None;
        }
    }
}
