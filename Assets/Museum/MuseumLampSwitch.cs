using UnityEngine;

/// <summary>
/// A garden / street lamp the player can switch on and off with E.
/// Switching on plays a short fluorescent-style start-up flicker; switching off dims with one stutter.
/// The lamp head's emission (MaterialPropertyBlock, on top of the day/night emission the lighting
/// system sets on the shared material) and its night light both follow <see cref="Level"/>.
/// </summary>
public sealed class MuseumLampSwitch : MuseumInteractable
{
    public Renderer[] glowRenderers;
    public Light lampLight;
    public AudioClip clickSound;
    public bool startOn = true;
    [Tooltip("Seconds of start-up flicker when switched on")] public float flickerTime = 0.9f;

    /// <summary>0 = off … 1 = on (MuseumLightingModes multiplies the night light by this).</summary>
    public float Level { get; private set; } = 1f;
    public bool IsOn { get; private set; }

    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock block;
    float timer = -1f;
    float seed;

    public override Vector3 InteractionPoint
    {
        get { var p = transform.position; return new Vector3(p.x, 1.6f, p.z); }
    }
    public override string PromptText => IsOn ? "E  Matikan lampu" : "E  Nyalakan lampu";

    void Awake()
    {
        block = new MaterialPropertyBlock();
        seed = Random.value * 100f;
        IsOn = startOn; Level = startOn ? 1f : 0f;
    }

    public override void Interact()
    {
        IsOn = !IsOn;
        timer = 0f;
        if (clickSound) AudioSource.PlayClipAtPoint(clickSound, InteractionPoint, 0.6f);
    }

    void Update()
    {
        if (timer >= 0f)
        {
            timer += Time.deltaTime;
            if (IsOn)
            {
                // irregular start-up: quick on/off pulses that settle into full brightness
                float t = timer / flickerTime;
                float n = Mathf.PerlinNoise(seed, timer * 22f);
                Level = t >= 1f ? 1f : (n > 0.45f + 0.4f * (1f - t) ? 1f : 0.08f) * Mathf.Lerp(0.6f, 1f, t);
                if (t >= 1f) timer = -1f;
            }
            else
            {
                float t = timer / 0.35f;
                Level = t >= 1f ? 0f : (t > 0.3f && t < 0.45f ? 0.7f : 1f - t);
                if (t >= 1f) timer = -1f;
            }
        }
        Apply();
    }

    MuseumLightingModes lighting;
    float lastLevel = -1f;

    void Apply()
    {
        foreach (var r in glowRenderers)
        {
            if (!r) continue;
            var mats = r.sharedMaterials;
            if (mats.Length <= 1)
            {
                var baseEmission = mats.Length == 1 && mats[0] && mats[0].HasProperty(EmissionId)
                    ? mats[0].GetColor(EmissionId) : Color.black;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, baseEmission * Level);
                r.SetPropertyBlock(block);
            }
            else
            {
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || !mats[i].HasProperty(EmissionId)) continue;
                    var baseEmission = mats[i].GetColor(EmissionId);
                    if (baseEmission.maxColorComponent <= 0.001f) continue;
                    r.GetPropertyBlock(block, i);
                    block.SetColor(EmissionId, baseEmission * Level);
                    r.SetPropertyBlock(block, i);
                }
            }
        }
        if (lampLight && !Mathf.Approximately(Level, lastLevel))
        {
            lastLevel = Level;
            if (!lighting) lighting = FindAnyObjectByType<MuseumLightingModes>();
            if (lighting) lighting.RefreshLamp(lampLight);
        }
    }
}
