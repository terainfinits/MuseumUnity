using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Camera depth of field driven by the game state:
/// - Inspecting an exhibit: Bokeh DoF focused exactly on the exhibit (focus distance = camera → exhibit
///   focus point, updated every frame while the camera orbits), so the room behind melts into soft bokeh.
/// - Pause / completion menus: a Gaussian blur of the whole view behind the UI panel.
/// Uses its own global Volume (higher priority) with a runtime copy of the profile, so no asset is
/// modified at runtime. The volume weight fades in/out; the DoF mode is only switched while invisible.
/// </summary>
[RequireComponent(typeof(Volume))]
public sealed class MuseumCameraFocus : MonoBehaviour
{
    [Header("Inspect (Bokeh)")]
    public float focalLength = 85f;
    [Range(1f, 32f)] public float aperture = 2.2f;
    [Range(3, 9)] public int bladeCount = 6;

    [Header("Menu (Gaussian)")]
    public float menuBlurStart = 0.2f;
    public float menuBlurEnd = 2.5f;
    [Range(0.5f, 1.5f)] public float menuBlurRadius = 1.5f;

    public float fadeSpeed = 4f;

    enum State { None, Inspect, Menu }
    Volume volume;
    DepthOfField dof;
    MuseumGame game;
    Camera cam;
    State shown = State.None;

    void Start()
    {
        volume = GetComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 5;
        volume.weight = 0f;
        var profile = volume.profile; // runtime instance (does not touch the asset)
        if (!profile.TryGet(out dof)) dof = profile.Add<DepthOfField>(true);
        dof.active = true;
        game = FindAnyObjectByType<MuseumGame>();
        cam = Camera.main ? Camera.main : (game ? game.GetComponent<Camera>() : null);
    }

    void Update()
    {
        if (!game || !cam) return;
        var wanted = game.IsInspecting ? State.Inspect : game.IsMenuOpen ? State.Menu : State.None;

        // switch the DoF mode only when the effect is fully faded out, to avoid popping
        if (wanted != shown && volume.weight <= 0.001f) { shown = wanted; Configure(shown); }
        float target = (wanted == shown && shown != State.None) ? 1f : 0f;
        volume.weight = Mathf.MoveTowards(volume.weight, target, Time.unscaledDeltaTime * fadeSpeed);

        if (shown == State.Inspect)
            dof.focusDistance.Override(Mathf.Max(0.1f, Vector3.Distance(cam.transform.position, game.InspectFocus)));
    }

    void Configure(State s)
    {
        if (s == State.Inspect)
        {
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focalLength.Override(focalLength);
            dof.aperture.Override(aperture);
            dof.bladeCount.Override(bladeCount);
            dof.bladeCurvature.Override(0.9f);
        }
        else if (s == State.Menu)
        {
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(menuBlurStart);
            dof.gaussianEnd.Override(menuBlurEnd);
            dof.gaussianMaxRadius.Override(menuBlurRadius);
            dof.highQualitySampling.Override(true);
        }
        else dof.mode.Override(DepthOfFieldMode.Off);
    }
}
