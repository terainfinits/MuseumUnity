using UnityEngine;

public sealed class MuseumAmbientAudio : MonoBehaviour
{
    [Header("Ambient Soundscape (Sore & Malam)")]
    public AudioClip dayAmbience;
    public AudioClip nightAmbience;
    [Range(0f, 1.5f)] public float dayOutdoorVolume = 0.85f;
    [Range(0f, 1.5f)] public float nightOutdoorVolume = 0.45f;
    [Range(0f, 1f)] public float courtyardMultiplier = 0.72f;
    [Range(0f, 1f)] public float indoorMultiplier = 0.12f;
    [Tooltip("Jarak gradasi (meter) dari pintu/taman tengah menuju ruang dalam")]
    [Range(1.5f, 10f)] public float transitionDistance = 5.5f;
    [Tooltip("Frekuensi low-pass (Hz) saat berada jauh di dalam museum")]
    [Range(400f, 3000f)] public float indoorCutoffHz = 850f;
    [Range(0.5f, 6f)] public float fadeSpeed = 1.6f;

    AudioSource daySource, nightSource;
    AudioLowPassFilter dayLowPass, nightLowPass;
    MuseumLightingModes lighting;
    Transform viewer;
    float currentOpenness = 1f; // 1 = outdoor penuh, indoorMultiplier = dalam gedung penuh
    float currentMuffle;        // 0 = terang (22 kHz), 1 = teredam (indoorCutoffHz)

    void Start()
    {
        CreateParkLeaves("Daun sore barat", new Vector3(-14f, 4.2f, -22f), new Vector3(16f, 2.5f, 18f));
        CreateParkLeaves("Daun sore timur", new Vector3(14f, 4.2f, -22f), new Vector3(16f, 2.5f, 18f));

        lighting = FindAnyObjectByType<MuseumLightingModes>();
        var cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
        viewer = cam ? cam.transform : transform;

        if (dayAmbience) (daySource, dayLowPass) = CreateLoopSource("Ambient_Day", dayAmbience);
        if (nightAmbience) (nightSource, nightLowPass) = CreateLoopSource("Ambient_Night", nightAmbience);

        EvaluateAcousticField(viewer.position, out currentOpenness, out currentMuffle);
        ApplyMix(1f);
    }

    (AudioSource, AudioLowPassFilter) CreateLoopSource(string childName, AudioClip clip)
    {
        var go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = 0f;
        src.playOnAwake = false;
        var lp = go.AddComponent<AudioLowPassFilter>();
        lp.cutoffFrequency = 22000f;
        lp.lowpassResonanceQ = 1f;
        src.Play();
        return (src, lp);
    }

    void Update()
    {
        if (!daySource && !nightSource) return;
        if (!viewer)
        {
            var cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
            if (cam) viewer = cam.transform;
        }
        ApplyMix(Mathf.Min(1f, Time.unscaledDeltaTime * fadeSpeed));
    }

    void ApplyMix(float lerpFactor)
    {
        var p = viewer ? viewer.position : Vector3.zero;
        EvaluateAcousticField(p, out float targetOpenness, out float targetMuffle);
        currentOpenness = Mathf.Lerp(currentOpenness, targetOpenness, lerpFactor);
        currentMuffle = Mathf.Lerp(currentMuffle, targetMuffle, lerpFactor);

        bool muted = PlayerPrefs.GetInt("Museum.SfxMuted", 0) != 0;
        float masterVol = muted ? 0f : Mathf.Clamp(PlayerPrefs.GetFloat("Museum.Volume", 0.75f) / 0.75f, 0f, 1.4f);

        float nightBlend = lighting ? lighting.Blend : 0f;
        // Logarithmic frequency sweep so indoor muffling sounds smooth rather than abrupt
        float cutoff = 22000f * Mathf.Pow(Mathf.Clamp(indoorCutoffHz, 350f, 6000f) / 22000f, currentMuffle);

        if (daySource)
        {
            float targetDay = Mathf.Clamp01(dayOutdoorVolume * masterVol * currentOpenness * (1f - nightBlend));
            daySource.volume = Mathf.Lerp(daySource.volume, targetDay, lerpFactor);
            if (dayLowPass) dayLowPass.cutoffFrequency = cutoff;
        }
        if (nightSource)
        {
            float targetNight = Mathf.Clamp01(nightOutdoorVolume * masterVol * currentOpenness * nightBlend);
            nightSource.volume = Mathf.Lerp(nightSource.volume, targetNight, lerpFactor);
            if (nightLowPass) nightLowPass.cutoffFrequency = cutoff;
        }
    }

    // Continuous spatial acoustic field (no hard on/off threshold at doorways)
    void EvaluateAcousticField(Vector3 p, out float openness, out float muffle)
    {
        float dist = Mathf.Max(1.5f, transitionDistance);

        // 1. Exterior open sky / front park / perimeter outside building shell (x in [-20.1, 20.1], z in [-7.1, 30.1])
        float exteriorInfluence = 0f;
        bool outsideShell = p.z < -7.1f || p.z > 30.1f || Mathf.Abs(p.x) > 20.1f;
        if (outsideShell)
        {
            // Subtle roof shelter softening right under the front veranda (z = -9.6 .. -7.1)
            float verandaDrop = (p.z > -9.6f && p.z < -7.1f && Mathf.Abs(p.x) < 11.5f)
                ? Mathf.SmoothStep(0f, 0.28f, Mathf.InverseLerp(-9.6f, -7.1f, p.z))
                : 0f;
            exteriorInfluence = 1f - verandaDrop;
        }
        else
        {
            // Smooth acoustic bleed inward through the main front entrance doorway (x in [-1.8, 1.8], z = -7.1)
            float dDoor = DistanceToSegmentXZ(p.x, p.z, -1.8f, -7.1f, 1.8f, -7.1f);
            float doorBleed = 0.72f * (1f - Smooth01(dDoor / dist));
            exteriorInfluence = doorBleed;
        }

        // 2. Open courtyard Taman Tengah (x in [-6.9, 6.9], z in [0.1, 11.9]) with smooth bleed into Lobi, Selasar, and Aula
        float dCourt = DistanceToRectXZ(p.x, p.z, -6.9f, 6.9f, 0.1f, 11.9f);
        float courtyardInfluence = courtyardMultiplier * (1f - Smooth01(dCourt / dist));

        float combinedAir = Mathf.Clamp01(Mathf.Max(exteriorInfluence, courtyardInfluence));
        openness = Mathf.Lerp(indoorMultiplier, 1f, combinedAir);
        muffle = 1f - combinedAir;
    }

    static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    static float DistanceToRectXZ(float x, float z, float minX, float maxX, float minZ, float maxZ)
    {
        float dx = x < minX ? minX - x : (x > maxX ? x - maxX : 0f);
        float dz = z < minZ ? minZ - z : (z > maxZ ? z - maxZ : 0f);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static float DistanceToSegmentXZ(float x, float z, float ax, float az, float bx, float bz)
    {
        float clampedX = Mathf.Clamp(x, Mathf.Min(ax, bx), Mathf.Max(ax, bx));
        float clampedZ = Mathf.Clamp(z, Mathf.Min(az, bz), Mathf.Max(az, bz));
        float dx = x - clampedX;
        float dz = z - clampedZ;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    void CreateParkLeaves(string effectName, Vector3 center, Vector3 boxSize)
    {
        var obj = new GameObject(effectName);
        obj.transform.SetParent(transform, false);
        obj.transform.position = center;

        var ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.duration = 8f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 8.5f);
        main.startSpeed = 0.1f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color32(142, 168, 78, 210),
            new Color32(218, 174, 86, 210));
        main.maxParticles = 35;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 3.2f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.55f, -0.3f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default"));

        ps.Play();
    }
}
