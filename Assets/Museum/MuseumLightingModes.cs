using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Two lighting conditions for the same scene — "Sore" (golden-hour day) and "Malam" (night) —
/// switchable at runtime with the L key, with a smooth transition.
///
/// Which technique each part uses, and why it can change at runtime:
/// - Sun/moon, ambient (trilight), fog, sky tint: realtime values, interpolated every frame.
/// - Post-processing: a second global Volume (night profile) whose weight goes 0 → 1, so URP
///   blends the two profiles itself; no profile asset is modified at runtime.
/// - Street, bollard and gate lamps: realtime lights that only exist at night. They are realtime,
///   not baked, because lightmaps cannot be switched on/off — a baked lamp would stay "on"
///   in the lightmap even during the day (see the assignment note on lightmaps).
/// - Reflection probes: reflections are pre-baked data, so each probe has one cubemap baked
///   in day lighting and one baked in night lighting; the probe swaps cubemaps mid-transition.
/// - Emissive lamp/window materials: runtime clones, so the material assets are never changed.
/// - Indirect (bounced) light: baked into Adaptive Probe Volumes twice, once per lighting scenario
///   ("Sore" and "Malam"); URP blends the two scenarios with the same factor at runtime.
/// </summary>
[DisallowMultipleComponent]
public sealed class MuseumLightingModes : MonoBehaviour
{
    [Serializable]
    public class Preset
    {
        public string label = "Sore";
        public Vector3 sunEuler = new Vector3(19f, 36.87f, 0f);
        [Range(1500, 20000)] public float sunTemperature = 3900f;
        public float sunIntensity = 2.6f;
        [Range(0, 1)] public float sunShadowStrength = 1f;
        public Color ambientSky = new Color(0.66f, 0.62f, 0.57f);
        public Color ambientEquator = new Color(0.50f, 0.45f, 0.40f);
        public Color ambientGround = new Color(0.30f, 0.25f, 0.20f);
        public Color fogColor = new Color32(226, 186, 150, 255);
        public float fogDensity = 0.0065f;
        public Color skyTint = new Color(0.5f, 0.5f, 0.5f);
        public float skyExposure = 1f;
        [Tooltip("Multiplier on the lamp material's base emission")] public float lampEmission = 1f;
        [Tooltip("Multiplier on the lit-window material's base emission")] public float windowEmission = 1f;
        [Tooltip("0 = night lamps off, 1 = full intensity")] public float nightLights = 0f;
        public float reflectionIntensity = 1f;
    }

    [Header("Scene references")]
    public Light sun;
    public Volume nightVolume;
    public Renderer[] lampRenderers;
    public Renderer[] windowRenderers;
    public Light[] nightLights;
    public ReflectionProbe[] probes;
    public Texture[] dayProbeTextures;
    public Texture[] nightProbeTextures;

    [Header("HDRI Skyboxes")]
    public Material daySkybox;
    public Material nightSkybox;

    [Header("Presets")]
    public Preset day = new Preset();
    public Preset night = new Preset
    {
        label = "Malam",
        sunEuler = new Vector3(52f, -148f, 0f),
        sunTemperature = 9000f,
        sunIntensity = 0.32f,
        sunShadowStrength = 0.75f,
        ambientSky = new Color(0.13f, 0.15f, 0.25f),
        ambientEquator = new Color(0.085f, 0.095f, 0.14f),
        ambientGround = new Color(0.04f, 0.04f, 0.05f),
        fogColor = new Color(0.07f, 0.085f, 0.14f),
        fogDensity = 0.01f,
        skyTint = new Color(0.36f, 0.42f, 0.72f),
        skyExposure = 0.3f,
        lampEmission = 1.3f,
        windowEmission = 0.75f,
        nightLights = 1f,
        reflectionIntensity = 0.7f
    };

    [Header("Adaptive Probe Volume lighting scenarios (baked GI)")]
    public string dayScenario = "Sore";
    public string nightScenario = "Malam";

    [Header("Behaviour")]
    public float transitionSeconds = 2.5f;
    public bool startAtNight;
    public Key toggleKey = Key.L;
    [Tooltip("Night lamps farther than this from the camera are switched off (optimisation)")]
    public float nightLightCullDistance = 45f;

    /// <summary>0 = day, 1 = night.</summary>
    public float Blend { get; private set; }
    public bool IsNight => target > 0.5f;
    public event Action<bool> Changed;

    float target;
    float[] nightLightBase;
    Material[] lampMats, windowMats;
    Color[] lampBase, windowBase;
    Material skyMat, daySkyMat, nightSkyMat;
    bool probesShowNight;
    float cullTimer;
    Transform viewer;

    void Start()
    {
        lampMats = CloneMaterials(lampRenderers, out lampBase);
        windowMats = CloneMaterials(windowRenderers, out windowBase);
        if (daySkybox) daySkyMat = new Material(daySkybox) { name = daySkybox.name + " (runtime)" };
        if (nightSkybox) nightSkyMat = new Material(nightSkybox) { name = nightSkybox.name + " (runtime)" };
        if (!daySkyMat && RenderSettings.skybox)
        {
            skyMat = new Material(RenderSettings.skybox) { name = RenderSettings.skybox.name + " (runtime)" };
            RenderSettings.skybox = skyMat;
        }
        nightLightBase = new float[nightLights.Length];
        for (int i = 0; i < nightLights.Length; i++) nightLightBase[i] = nightLights[i] ? nightLights[i].intensity : 0f;
        RenderSettings.ambientMode = AmbientMode.Trilight;

        var cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
        viewer = cam ? cam.transform : transform;

        target = Blend = startAtNight ? 1f : 0f;
        probesShowNight = !startAtNight; // force the first swap
        Apply(Blend, true);
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame) Toggle();

        if (!Mathf.Approximately(Blend, target))
        {
            Blend = Mathf.MoveTowards(Blend, target, Time.deltaTime / Mathf.Max(0.01f, transitionSeconds));
            Apply(Blend, false);
        }

        cullTimer -= Time.deltaTime;
        if (cullTimer <= 0f) { cullTimer = 0.25f; CullNightLights(); }
    }

    public void Toggle() => SetNight(!IsNight);

    public void SetNight(bool value)
    {
        target = value ? 1f : 0f;
        Changed?.Invoke(value);
    }

    void Apply(float t, bool force)
    {
        // smoothstep so the change eases in and out
        float s = t * t * (3f - 2f * t);
        var a = day; var b = night;

        if (sun)
        {
            sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(a.sunEuler), Quaternion.Euler(b.sunEuler), s);
            sun.useColorTemperature = true;
            sun.colorTemperature = Mathf.Lerp(a.sunTemperature, b.sunTemperature, s);
            sun.intensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, s);
            sun.shadowStrength = Mathf.Lerp(a.sunShadowStrength, b.sunShadowStrength, s);
        }

        RenderSettings.ambientSkyColor = Color.Lerp(a.ambientSky, b.ambientSky, s);
        RenderSettings.ambientEquatorColor = Color.Lerp(a.ambientEquator, b.ambientEquator, s);
        RenderSettings.ambientGroundColor = Color.Lerp(a.ambientGround, b.ambientGround, s);
        RenderSettings.fogColor = Color.Lerp(a.fogColor, b.fogColor, s);
        RenderSettings.fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, s);
        RenderSettings.reflectionIntensity = Mathf.Lerp(a.reflectionIntensity, b.reflectionIntensity, s);
        if (daySkyMat && nightSkyMat)
        {
            bool useNightSky = s >= 0.5f;
            var activeSky = useNightSky ? nightSkyMat : daySkyMat;
            if (RenderSettings.skybox != activeSky) RenderSettings.skybox = activeSky;
            // Ease exposure down cleanly through dusk midpoint (s=0.5) for a seamless HDRI swap
            float halfFade = useNightSky ? (s - 0.5f) * 2f : (0.5f - s) * 2f;
            float targetExp = useNightSky ? b.skyExposure : a.skyExposure;
            float exp = Mathf.Lerp(Mathf.Min(0.18f, targetExp), targetExp, halfFade);
            Color targetTint = useNightSky ? b.skyTint : a.skyTint;
            Color duskTint = new Color(0.28f, 0.25f, 0.36f);
            if (activeSky.HasProperty("_Tint")) activeSky.SetColor("_Tint", Color.Lerp(duskTint, targetTint, halfFade));
            if (activeSky.HasProperty("_Exposure")) activeSky.SetFloat("_Exposure", exp);
        }
        else if (skyMat)
        {
            if (skyMat.HasProperty("_Tint")) skyMat.SetColor("_Tint", Color.Lerp(a.skyTint, b.skyTint, s));
            if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", Mathf.Lerp(a.skyExposure, b.skyExposure, s));
        }

        if (nightVolume) nightVolume.weight = s;
        BlendProbeScenarios(s);

        SetEmission(lampMats, lampBase, Mathf.Lerp(a.lampEmission, b.lampEmission, s));
        SetEmission(windowMats, windowBase, Mathf.Lerp(a.windowEmission, b.windowEmission, s));

        float lampLevel = Mathf.Lerp(a.nightLights, b.nightLights, s);
        for (int i = 0; i < nightLights.Length; i++)
            if (nightLights[i]) nightLights[i].intensity = nightLightBase[i] * lampLevel * SwitchLevel(i);
        CullNightLights();

        bool wantNight = t >= 0.5f;
        if (force || wantNight != probesShowNight)
        {
            probesShowNight = wantNight;
            var set = wantNight ? nightProbeTextures : dayProbeTextures;
            for (int i = 0; i < probes.Length; i++)
                if (probes[i] && set != null && i < set.Length && set[i]) probes[i].customBakedTexture = set[i];
        }

        DynamicGI.UpdateEnvironment();
    }

    void BlendProbeScenarios(float s)
    {
        var apv = ProbeReferenceVolume.instance;
        if (!apv.isInitialized || string.IsNullOrEmpty(dayScenario) || string.IsNullOrEmpty(nightScenario)) return;
        if (apv.currentBakingSet == null || !System.Linq.Enumerable.Contains(apv.currentBakingSet.lightingScenarios, nightScenario)) return;
        if (apv.lightingScenario != dayScenario) apv.lightingScenario = dayScenario;
        apv.BlendLightingScenario(s > 0.001f ? nightScenario : null, s);
    }

    void CullNightLights()
    {
        if (nightLights == null) return;
        bool anyOn = Blend > 0.001f || target > 0.5f;
        var p = viewer ? viewer.position : transform.position;
        float max = nightLightCullDistance * nightLightCullDistance;
        foreach (var l in nightLights)
            if (l) l.enabled = anyOn && (l.transform.position - p).sqrMagnitude < max;
        for (int i = 0; i < nightLights.Length; i++)
            if (nightLights[i] && SwitchLevel(i) <= 0.001f) nightLights[i].enabled = false;
    }

    // Lamps the player switched off (MuseumLampSwitch) stay off in the night scenario.
    MuseumLampSwitch[] switches;
    float SwitchLevel(int i)
    {
        if (switches == null || switches.Length != nightLights.Length)
        {
            switches = new MuseumLampSwitch[nightLights.Length];
            foreach (var s in FindObjectsByType<MuseumLampSwitch>(FindObjectsInactive.Include))
                for (int j = 0; j < nightLights.Length; j++) if (s.lampLight == nightLights[j]) switches[j] = s;
        }
        return switches[i] ? switches[i].Level : 1f;
    }

    /// <summary>Called by a lamp switch while it flickers so the night light follows it.</summary>
    public void RefreshLamp(Light l)
    {
        for (int i = 0; i < nightLights.Length; i++)
        {
            if (nightLights[i] != l) continue;
            float lampLevel = Mathf.Lerp(day.nightLights, night.nightLights, Blend * Blend * (3f - 2f * Blend));
            l.intensity = nightLightBase[i] * lampLevel * SwitchLevel(i);
        }
        CullNightLights();
    }

    static Material[] CloneMaterials(Renderer[] renderers, out Color[] baseEmission)
    {
        var originals = new System.Collections.Generic.List<Material>();
        foreach (var r in renderers)
            if (r && r.sharedMaterial && !originals.Contains(r.sharedMaterial)) originals.Add(r.sharedMaterial);
        var clones = new Material[originals.Count];
        baseEmission = new Color[originals.Count];
        for (int i = 0; i < originals.Count; i++)
        {
            clones[i] = new Material(originals[i]) { name = originals[i].name + " (runtime)" };
            clones[i].EnableKeyword("_EMISSION");
            baseEmission[i] = originals[i].HasProperty("_EmissionColor") ? originals[i].GetColor("_EmissionColor") : Color.black;
        }
        foreach (var r in renderers)
            if (r && r.sharedMaterial) r.sharedMaterial = clones[originals.IndexOf(r.sharedMaterial)];
        return clones;
    }

    static void SetEmission(Material[] mats, Color[] baseEmission, float multiplier)
    {
        if (mats == null) return;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i]) mats[i].SetColor("_EmissionColor", baseEmission[i] * multiplier);
    }

    void OnDestroy()
    {
        if (skyMat) Destroy(skyMat);
        if (daySkyMat) Destroy(daySkyMat);
        if (nightSkyMat) Destroy(nightSkyMat);
        if (lampMats != null) foreach (var m in lampMats) if (m) Destroy(m);
        if (windowMats != null) foreach (var m in windowMats) if (m) Destroy(m);
    }
}
