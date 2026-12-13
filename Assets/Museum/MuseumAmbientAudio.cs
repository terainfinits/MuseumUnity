using UnityEngine;

public sealed class MuseumAmbientAudio : MonoBehaviour
{
    [Header("Ambient Soundscape (Sore & Malam)")]
    public AudioClip dayAmbience;
    public AudioClip nightAmbience;
    [Range(0f, 1.5f)] public float dayOutdoorVolume = 0.85f;
    [Range(0f, 1.5f)] public float nightOutdoorVolume = 0.45f;
    [Range(0f, 1f)] public float courtyardMultiplier = 0.72f;
    [Range(0f, 1f)] public float indoorMultiplier = 0.16f;
    public float fadeSpeed = 2.5f;

    AudioSource daySource, nightSource;
    AudioLowPassFilter dayLowPass, nightLowPass;
    MuseumLightingModes lighting;
    Transform viewer;
    float currentIndoorBlend; // 0 = outdoor, 1 = indoor

    void Start()
    {
        CreateParkLeaves("Daun sore barat", new Vector3(-14f, 4.2f, -22f), new Vector3(16f, 2.5f, 18f));
        CreateParkLeaves("Daun sore timur", new Vector3(14f, 4.2f, -22f), new Vector3(16f, 2.5f, 18f));

        lighting = FindAnyObjectByType<MuseumLightingModes>();
        var cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
        viewer = cam ? cam.transform : transform;

        if (dayAmbience) (daySource, dayLowPass) = CreateLoopSource("Ambient_Day", dayAmbience);
        if (nightAmbience) (nightSource, nightLowPass) = CreateLoopSource("Ambient_Night", nightAmbience);

        currentIndoorBlend = IsIndoor(viewer.position) ? 1f : 0f;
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
        float targetZone = ZoneFactor(p); // 1 = outdoor park, 0.72 = courtyard, 0.16 = indoor
        float targetIndoor = IsIndoor(p) ? 1f : 0f;
        currentIndoorBlend = Mathf.Lerp(currentIndoorBlend, targetIndoor, lerpFactor);

        bool muted = PlayerPrefs.GetInt("Museum.SfxMuted", 0) != 0;
        float masterVol = muted ? 0f : Mathf.Clamp(PlayerPrefs.GetFloat("Museum.Volume", 0.75f) / 0.75f, 0f, 1.4f);

        float nightBlend = lighting ? lighting.Blend : 0f;
        float zoneGain = Mathf.Lerp(targetZone, indoorMultiplier, currentIndoorBlend * 0.5f);
        float cutoff = Mathf.Lerp(22000f, 950f, currentIndoorBlend);

        if (daySource)
        {
            float targetDay = Mathf.Clamp01(dayOutdoorVolume * masterVol * zoneGain * (1f - nightBlend));
            daySource.volume = Mathf.Lerp(daySource.volume, targetDay, lerpFactor);
            if (dayLowPass) dayLowPass.cutoffFrequency = cutoff;
        }
        if (nightSource)
        {
            float targetNight = Mathf.Clamp01(nightOutdoorVolume * masterVol * zoneGain * nightBlend);
            nightSource.volume = Mathf.Lerp(nightSource.volume, targetNight, lerpFactor);
            if (nightLowPass) nightLowPass.cutoffFrequency = cutoff;
        }
    }

    static bool IsIndoor(Vector3 p)
    {
        // Outdoor front yard (z < -7.1), open courtyard Taman Tengah (|x| < 6.9, 0.1 < z < 11.9), or outside perimeter walls
        if (p.z < -7.1f || p.z > 30.1f || Mathf.Abs(p.x) > 20.1f) return false;
        if (Mathf.Abs(p.x) < 6.9f && p.z > 0.1f && p.z < 11.9f) return false;
        return true;
    }

    float ZoneFactor(Vector3 p)
    {
        if (IsIndoor(p)) return indoorMultiplier;
        if (Mathf.Abs(p.x) < 6.9f && p.z > 0.1f && p.z < 11.9f) return courtyardMultiplier;
        return 1f;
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
