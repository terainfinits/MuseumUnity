using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Camera))]
public sealed partial class MuseumGame : MonoBehaviour
{
    public TextAsset manifest;
    public Transform world;
    public Texture2D quizMap, secretImage;
    public AudioClip[] music, sounds;
    [Header("Audio Mix (Default Balance)")]
    [Tooltip("Volume musik latar relatif terhadap Master Volume (Menu Jeda)")]
    [Range(0f, 1f)] public float musicMix = 0.28f;
    [Tooltip("Volume langkah kaki (batu, kayu, rumput)")]
    [Range(0f, 2f)] public float footstepMix = 1.25f;
    [Tooltip("Volume efek antarmuka & interaksi (dialog, tiket, kuis, selesai)")]
    [Range(0f, 2f)] public float sfxMix = 0.90f;
    public Font uiFont;
    [Tooltip("When the scene has permanent interior lights (MuseumInteriorLights), skip the runtime pool of the 8 nearest lamps")]
    public bool useSceneInteriorLights;

    /// <summary>Raised with (exhibit id, focus point) when an exhibit is recorded or a painting is found.</summary>
    public event Action<string, Vector3> ItemInspected;

    enum Mode { Walk, Cutscene, Dialog, Pause, EnterInspect, Inspect, ExitInspect, Complete, Secret }
    Mode mode;

    // Read-only state for presentation components (depth of field, VFX)
    public bool IsInspecting => mode == Mode.EnterInspect || mode == Mode.Inspect;
    public bool IsMenuOpen => mode == Mode.Pause || mode == Mode.Complete || mode == Mode.Secret;
    public Vector3 InspectFocus => focus;
    public Vector3 PlayerPosition => player;
    MuseumData data;
    Camera eyes;
    Transform lampPool, clerk;
    Transform[] hinges;
    Quaternion[] hingeRest;
    Light inspectLight;
    readonly HashSet<string> rooms = new();
    readonly HashSet<string> inspected = new();
    readonly HashSet<string> paintings = new();
    readonly Dictionary<string, int> scores = new();
    readonly Dictionary<string, MuseumData.Exhibit> exhibitById = new();
    MuseumData.Room currentRoom, candidateRoom;
    MuseumData.Exhibit item;
    MuseumTarget hover;
    Renderer[] highlighted = Array.Empty<Renderer>();
    MaterialPropertyBlock glow;
    Vector3 player, savedPosition, transitionStart, focus;
    Quaternion savedRotation, transitionRotation;
    float yaw, pitch, velocity, dwell, doorAngle, animation, orbitYaw, orbitPolar, orbitDistance, observed;
    float finishDelay, secretHint, paintingHint;
    float started, finished = -1;
    bool doorOpen, ticket, announced, secretUnlocked, secretSeen, quizOpen, quizAnswered;
    Vector2 pointer;
    readonly List<Action> dialogActions = new();
    MuseumAvatar avatar;
    bool thirdPerson;
    float currentCamDistance = 2.9f;
    const float ThirdPersonDistance = 2.9f;
    const float ThirdPersonMinDistance = 0.55f;

    // FPS camera controls, settings, and subtle head bob
    const float BaseMouseSensitivity = 0.16f;
    float mouseSensitivity = 1f;
    bool invertY;
    bool headBobEnabled = true;
    int lookSkipFrames;
    float bobPhase, bobBlend, landingDip, landingVel;
    Vector3 headBobOffset;
    float headBobRoll;
    bool wasGrounded = true;

    void Start()
    {
        data = JsonUtility.FromJson<MuseumData>(manifest.text);
        data.colliders = data.colliders.Where(b =>
            !(b.minX >= -5.85f && b.maxX <= -3.15f && b.minZ >= 7.15f && b.maxZ <= 8.35f)).ToArray();
        foreach (var exhibit in data.items) exhibitById.Add(exhibit.id, exhibit);
        eyes = GetComponent<Camera>();
        var camData = eyes.GetUniversalAdditionalCameraData();
        if (camData)
        {
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
        }
        player = transform.position;
        lampPool = new GameObject("Lampu terdekat").transform;
        lampPool.SetParent(world);
        var boothObj = Find("booth");
        if (boothObj) boothObj.gameObject.SetActive(false);
        clerk = null;
        hinges = new[] { Find("museum-hinge-0"), Find("museum-hinge-1") };
        hingeRest = hinges.Select(hinge => hinge ? hinge.localRotation : Quaternion.identity).ToArray();
        ticket = true;
        doorOpen = true;
        doorAngle = 85.5f;
        for (int index = 0; index < hinges.Length; index++)
            if (hinges[index]) hinges[index].localRotation = hingeRest[index] * Quaternion.Euler(0, index == 0 ? -doorAngle : doorAngle, 0);
        inspectLight = NewLight(world, "Lampu inspeksi");
        inspectLight.color = new Color32(255,240,221,255);
        inspectLight.range = 5;
        inspectLight.enabled = false;
        glow = new MaterialPropertyBlock();
        LoadControlSettings();
        BuildUI();
        var lighting = FindAnyObjectByType<MuseumLightingModes>();
        if (lighting) lighting.Changed += night => { if (mode != Mode.Cutscene) Notice(night ? "Suasana malam" : "Suasana sore", 2f); };
        SetupAudioAndEffects();
        avatar = FindAnyObjectByType<MuseumAvatar>();
        if (avatar) avatar.Initialize(player, yaw);
        else avatar = MuseumAvatar.Create(world, player, yaw);
        if (!GameObject.Find("Museum Visitors"))
            MuseumVisitorNPC.CreateVisitorsGroup(world);
        ApplyWalkCamera(0);
        if (!useSceneInteriorLights) UpdateLights(lampPool, data, player);
        started = Time.realtimeSinceStartup;
        UpdateCrosshair(false, 0f);
        if (playIntroCutscene) StartIntroCutscene();
        else
        {
            StartMusic();
            ShowMode(Mode.Walk);
            Notice("Quest: Masuki museum", 4);
        }
    }

    void LoadControlSettings()
    {
        mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Museum.MouseSensitivity", 1f), 0.25f, 2.5f);
        invertY = PlayerPrefs.GetInt("Museum.InvertY", 0) != 0;
        headBobEnabled = PlayerPrefs.GetInt("Museum.HeadBob", 1) != 0;
    }

    void OnDisable()
    {
        SetCursorLocked(false);
        PlayerPrefs.Save();
    }

    void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        if (locked) lookSkipFrames = 2;
    }

    Transform Find(string objectName) =>
        world.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == objectName);

    void Update()
    {
        if (data == null) return;
        var dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (mouse != null) pointer = mouse.position.ReadValue();
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Escape();
        else if (mode == Mode.Cutscene) UpdateCutscene(dt);
        else if (mode == Mode.Dialog && keyboard != null &&
                 (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            AdvanceDialog();
        else if (mode == Mode.Walk) UpdateWalk(dt, keyboard, mouse);
        else if (mode == Mode.EnterInspect || mode == Mode.Inspect || mode == Mode.ExitInspect) UpdateInspect(dt, mouse);

        if (mode != Mode.Cutscene && mode != Mode.EnterInspect && mode != Mode.Inspect && mode != Mode.ExitInspect) UpdateRoom(dt);
        UpdatePostCutsceneFade(dt);
        UpdateWorld(dt);
        UpdateProgress(dt);
        UpdateAudio(dt);
        UpdateOverlay();
    }

    void UpdateWalk(float dt, Keyboard keyboard, Mouse mouse)
    {
        var grounded = player.y <= 1.60001f;
        var before = player;
        var lastVertical = velocity;
        bool running = false;
        if (keyboard != null)
        {
            if (keyboard.vKey.wasPressedThisFrame)
            {
                thirdPerson = !thirdPerson;
                pitch = thirdPerson ? Mathf.Clamp(pitch, -50f, 65f) : Mathf.Clamp(pitch, -75f, 75f);
                if (thirdPerson) { bobBlend = 0f; headBobOffset = Vector3.zero; headBobRoll = 0f; }
                Notice(thirdPerson ? "Kamera: Orang Ketiga (V)" : "Kamera: Orang Pertama (V)", 2);
            }
            float side = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                              keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
            float forward = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                                 keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
            running = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            float speed = running ? 5.4f : 3;
            var input = Vector2.ClampMagnitude(new Vector2(side,forward), 1);
            var step = Quaternion.Euler(0,yaw,0) * new Vector3(input.x,0,input.y) * (dt * speed);
            MoveHorizontal(step);
            if (grounded && keyboard.spaceKey.wasPressedThisFrame) velocity = 4.5f;
        }
        velocity -= 14 * dt;
        player.y += velocity * dt;
        if (player.y < 1.6f) { player.y = 1.6f; velocity = 0; }
        player.x = Mathf.Clamp(player.x,data.yard.minX+.5f,data.yard.maxX-.5f);
        player.z = Mathf.Clamp(player.z,-data.yard.maxZ+.5f,-data.yard.minZ-.5f);
        bool nowGrounded = player.y <= 1.60001f;
        Footstep(before, grounded, lastVertical, dt);
        avatar?.UpdatePose(player, player - before, nowGrounded, running, yaw, dt);
        UpdateHeadBob(before, nowGrounded, lastVertical, running, dt);

        bool locked = Cursor.lockState == CursorLockMode.Locked;
        bool consumedClick = false;
        if (mouse != null)
        {
            if (!locked)
            {
                if (mouse.leftButton.wasPressedThisFrame && !OverUI())
                {
                    SetCursorLocked(true);
                    locked = true;
                    consumedClick = true;
                }
            }
            else if (lookSkipFrames > 0)
            {
                lookSkipFrames--;
            }
            else
            {
                var rawDelta = Vector2.ClampMagnitude(mouse.delta.ReadValue(), 120f);
                float scale = BaseMouseSensitivity * mouseSensitivity;
                yaw += rawDelta.x * scale;
                float ySign = invertY ? 1f : -1f;
                float minPitch = thirdPerson ? -50f : -75f;
                float maxPitch = thirdPerson ? 65f : 75f;
                pitch = Mathf.Clamp(pitch + rawDelta.y * scale * ySign, minPitch, maxPitch);
            }
        }

        ApplyWalkCamera(dt);
        var target = (locked || !OverUI()) ? AimTarget(locked) : null;
        SetHover(target);
        bool nearSecret = secretUnlocked && Near(new Vector3(4.2f,0,10.4f), 1.6f);
        var usable = !nearSecret && !hover ? MuseumInteractable.Nearest(player, transform.forward) : null;
        bool canInteract = nearSecret || hover != null || usable != null;
        UpdateCrosshair(canInteract, dt);

        Prompt(!locked ? "Klik layar untuk mengunci kamera · Esc untuk menu" :
            nearSecret ? "E  Periksa prasasti yang bercahaya" :
            hover ? "E / Klik  " + (exhibitById[hover.id].kuis && !scores.ContainsKey(hover.id) ? "Kuis: tebak asal " : "Periksa ") + exhibitById[hover.id].nama :
            usable ? usable.PromptText : "");
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            if (nearSecret) OpenSecret();
            else if (hover) BeginInspect(hover);
            else if (usable) usable.Interact();
        }
        if (mouse != null && locked && !consumedClick && mouse.leftButton.wasPressedThisFrame && mode == Mode.Walk && hover)
            BeginInspect(hover);
    }

    void UpdateHeadBob(Vector3 before, bool nowGrounded, float lastVertical, bool running, float dt)
    {
        if (!wasGrounded && nowGrounded && lastVertical < -1.5f)
            landingVel = Mathf.Clamp(lastVertical * 0.085f, -0.52f, -0.1f);
        wasGrounded = nowGrounded;

        landingVel += (-landingDip * 85f - landingVel * 14f) * dt;
        landingDip = Mathf.Clamp(landingDip + landingVel * dt, -0.07f, 0.015f);
        if (Mathf.Abs(landingDip) < 0.0005f && Mathf.Abs(landingVel) < 0.001f) { landingDip = 0f; landingVel = 0f; }

        float horizDist = Vector2.Distance(new Vector2(before.x, before.z), new Vector2(player.x, player.z));
        float horizSpeed = dt > 0.0001f ? horizDist / dt : 0f;
        bool shouldBob = headBobEnabled && !thirdPerson && nowGrounded && horizSpeed > 0.15f;
        bobBlend = Mathf.Lerp(bobBlend, shouldBob ? 1f : 0f, Mathf.Min(1f, dt * 10f));
        if (shouldBob)
        {
            float stride = running ? 1.95f : 1.45f;
            bobPhase += (horizDist / stride) * Mathf.PI;
        }
        else if (bobBlend < 0.01f)
        {
            bobPhase = 0f;
        }

        if (!headBobEnabled || thirdPerson)
        {
            headBobOffset = Vector3.zero;
            headBobRoll = 0f;
            return;
        }

        float ampY = running ? 0.030f : 0.017f;
        float ampX = running ? 0.014f : 0.008f;
        float ampRoll = running ? 0.38f : 0.20f;
        float bobY = -Mathf.Cos(bobPhase * 2f) * ampY * bobBlend + landingDip;
        float bobX = Mathf.Sin(bobPhase) * ampX * bobBlend;
        headBobOffset = new Vector3(bobX, bobY, 0f);
        headBobRoll = Mathf.Sin(bobPhase) * ampRoll * bobBlend;
    }

    static float Axis(bool plus, bool minus) => (plus ? 1 : 0) - (minus ? 1 : 0);
    void MoveHorizontal(Vector3 step)
    {
        var next = player + new Vector3(step.x,0,0);
        if (!Blocked(next)) player.x = next.x;
        next = player + new Vector3(0,0,step.z);
        if (!Blocked(next)) player.z = next.z;
    }

    bool Blocked(Vector3 point) => data.colliders.Any(box =>
        (box.mode == 0 || box.mode == (doorOpen ? 2 : 1)) && box.Contains(point,.3f))
        || HitsObstacle(point);

    // Environment props (benches, lamps, fence, trees, bushes) use real Unity colliders on the
    // "Obstacle" layer. The player body is a capsule from 0.4 m above the ground (so kerbs can be
    // stepped over and low props jumped) up to just below eye height. point = eye position.
    static readonly int ObstacleMask = 1 << 8;
    const float BodyRadius = 0.28f;
    static bool HitsObstacle(Vector3 point) => Physics.CheckCapsule(
        new Vector3(point.x, point.y - 1.6f + 0.4f + BodyRadius, point.z),
        new Vector3(point.x, point.y - 0.3f, point.z),
        BodyRadius, ObstacleMask, QueryTriggerInteraction.Ignore);
    bool Near(Vector3 point, float radius) =>
        (new Vector2(point.x-player.x,point.z-player.z)).sqrMagnitude < radius * radius;
    bool OverUI() => EventSystem.current && EventSystem.current.IsPointerOverGameObject();

    MuseumTarget AimTarget(bool useCenter)
    {
        var ray = useCenter ? eyes.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) : eyes.ScreenPointToRay(pointer);
        float maxRange = thirdPerson ? 3.5f + currentCamDistance : 3.5f;
        if (!Physics.Raycast(ray, out var hit, maxRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            return null;
        var target = hit.collider.GetComponent<MuseumTarget>();
        if (!target) return null;
        return Vector3.Distance(player, hit.point) <= 3.8f ? target : null;
    }

    void ApplyWalkCamera(float dt)
    {
        if (!thirdPerson)
        {
            currentCamDistance = 0f;
            var fpRot = Quaternion.Euler(pitch, yaw, headBobRoll);
            var fpPos = player + Quaternion.Euler(0f, yaw, 0f) * headBobOffset;
            transform.SetPositionAndRotation(fpPos, fpRot);
            avatar?.SetVisible(false);
            return;
        }
        var camRot = Quaternion.Euler(pitch, yaw, 0);

        var pivot = player + camRot * new Vector3(0.32f, 0.14f, 0f);
        var backDir = camRot * Vector3.back;
        float targetDist = ThirdPersonDistance;

        if (Physics.SphereCast(pivot, 0.22f, backDir, out var hit, ThirdPersonDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            targetDist = Mathf.Min(targetDist, Mathf.Max(ThirdPersonMinDistance, hit.distance - 0.15f));

        for (float d = 0.4f; d <= targetDist; d += 0.15f)
        {
            var sample = pivot + backDir * d;
            if (Blocked(sample))
            {
                targetDist = Mathf.Max(ThirdPersonMinDistance, d - 0.2f);
                break;
            }
        }

        currentCamDistance = dt > 0f ? Mathf.Lerp(currentCamDistance, targetDist, Mathf.Min(1f, dt * 14f)) : targetDist;
        var camPos = pivot + backDir * currentCamDistance;
        if (camPos.y < 0.45f) camPos.y = 0.45f;
        transform.SetPositionAndRotation(camPos, camRot);
        avatar?.SetVisible(currentCamDistance > 0.6f);
    }

    void SetHover(MuseumTarget target)
    {
        if (hover == target) return;
        foreach (var renderer in highlighted)
            if (renderer)
                for (int index = 0; index < renderer.sharedMaterials.Length; index++)
                    renderer.SetPropertyBlock(null,index);
        hover = target;
        highlighted = target ? target.model.GetComponentsInChildren<Renderer>() : Array.Empty<Renderer>();
        foreach (var renderer in highlighted)
        {
            var materials = renderer.sharedMaterials;
            for (var index = 0; index < materials.Length; index++)
            {
                var material = materials[index];
                if (!material || !material.HasProperty("emissiveFactor")) continue;
                renderer.GetPropertyBlock(glow,index);
                glow.SetColor("emissiveFactor",new Color(1,.53f,.18f)*.35f);
                renderer.SetPropertyBlock(glow,index);
            }
        }
    }

    void ShowMode(Mode next)
    {
        Prompt("");
        SetHover(null);
        if (next != Mode.Walk)
        {
            bobBlend = 0f;
            headBobOffset = Vector3.zero;
            headBobRoll = 0f;
            landingDip = 0f;
            landingVel = 0f;
        }
        mode = next;
        SetCursorLocked(next == Mode.Walk);
        UpdateCrosshairVisibility();
    }

    void UpdateRoom(float dt)
    {
        var room = data.rooms.FirstOrDefault(entry => entry.Contains(player));
        if (room == currentRoom) { candidateRoom = null; dwell = 0; return; }
        if (candidateRoom != room) { candidateRoom = room; dwell = 0; }
        dwell += dt;
        if (dwell < .5f) return;
        currentRoom = room;
        candidateRoom = null;
        dwell = 0;
        if (room == null) return;
        if (rooms.Add(room.info.id))
        {
            RoomBanner(room.info);
            Notice(room.info.achievement + " · Ruang ditemukan " + rooms.Count + "/" + data.rooms.Length, 4);
            CheckQuest();
        }
        else Notice(room.info.title, 1.6f);
    }

    void UpdateProgress(float dt)
    {
        int total = data.items.Count(entry => !entry.sekunder);
        if (finished < 0 && rooms.Count == data.rooms.Length && inspected.Count == total)
            finished = Time.realtimeSinceStartup;
        if (!secretUnlocked && finished >= 0 && paintings.Count == data.items.Length-total &&
            scores.Count == data.items.Count(entry => entry.kuis))
        {
            secretUnlocked = true;
            secretHint = Time.unscaledTime + 9;
        }
        if (secretHint > 0 && Time.unscaledTime >= secretHint)
        {
            Notice("Ada sesuatu yang mulai bercahaya di taman…", 6);
            secretHint = 0;
        }
        if (paintingHint > 0 && Time.unscaledTime >= paintingHint)
        {
            Notice("Kurator Sejati · Semua lukisan sudah kamu temukan",4);
            paintingHint = 0;
        }
        if (finished >= 0 && !announced && mode == Mode.Walk)
        {
            finishDelay += dt;
            if (finishDelay >= 1.5f)
            {
                announced = true;
                Complete();
            }
        }
    }

    void UpdateWorld(float dt)
    {
        if (doorOpen)
        {
            doorAngle = Mathf.Lerp(doorAngle,85.5f,Mathf.Min(1,dt*2));
            for (int index = 0; index < hinges.Length; index++)
                if (hinges[index]) hinges[index].localRotation = hingeRest[index] * Quaternion.Euler(0, index == 0 ? -doorAngle : doorAngle,0);
        }
        if (clerk)
        {
            Vector3 direction = player - clerk.position;
            direction.y = 0;
            if (direction.sqrMagnitude > .01f) clerk.rotation = Quaternion.LookRotation(-direction);
        }
        if (!useSceneInteriorLights) UpdateLights(lampPool,data,transform.position);
        UpdateEffects(dt);
    }

    static Light NewLight(Transform parent,string objectName)
    {
        var light = new GameObject(objectName).AddComponent<Light>();
        light.transform.SetParent(parent,false);
        light.type = LightType.Point;
        return light;
    }

    public static void UpdateLights(Transform pool, MuseumData data, Vector3 eye)
    {
        while (pool.childCount < 8) NewLight(pool,"Cahaya ruangan");
        var nearest = data.pointLights.OrderBy(light => (MuseumData.Position(light.position)-eye).sqrMagnitude).Take(8);
        var index = 0;
        foreach (var source in nearest)
        {
            var light = pool.GetChild(index++).GetComponent<Light>();
            light.transform.position = MuseumData.Position(source.position);
            light.color = source.Tint;
            light.intensity = source.intensity * 1.15f;
            light.range = source.range;
            // Grafika: only the two lamps nearest the viewer cast soft shadows (cost vs. realism)
            light.shadows = index <= 2 ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.85f;
        }
    }

    void BeginInspect(MuseumTarget target)
    {
        item = exhibitById[target.id];
        savedPosition = transform.position;
        savedRotation = transform.rotation;
        transitionStart = savedPosition;
        transitionRotation = savedRotation;
        animation = observed = 0;
        focus = MuseumData.Position(item.focus);
        var direction = MuseumData.Position(item.direction);
        orbitYaw = Mathf.Atan2(direction.x,direction.z) * Mathf.Rad2Deg;
        orbitPolar = 90 - item.inspect.elevation;
        orbitDistance = item.radius / Mathf.Sin(eyes.fieldOfView * Mathf.Deg2Rad / 2) * item.inspect.distance;
        inspectLight.transform.position = focus + direction + Vector3.up;
        inspectLight.intensity = 4.6f;
        inspectLight.enabled = true;
        ShowMode(Mode.EnterInspect);
        avatar?.SetVisible(false);
        if (item.kuis && !scores.ContainsKey(item.id)) ShowQuiz();
        else ShowInspection();
        if (item.sekunder && paintings.Add(item.id))
        {
            Notice("Lukisan ditemukan · " + item.nama + " · " + paintings.Count + "/18",4);
            ItemInspected?.Invoke(item.id, focus);
            if (paintings.Count == 18) paintingHint = Time.unscaledTime + 4.2f;
            CheckQuest();
        }
    }

    Vector3 OrbitPosition()
    {
        var polar = orbitPolar * Mathf.Deg2Rad;
        var yawRadians = orbitYaw * Mathf.Deg2Rad;
        return focus + orbitDistance * new Vector3(Mathf.Sin(polar)*Mathf.Sin(yawRadians),Mathf.Cos(polar),Mathf.Sin(polar)*Mathf.Cos(yawRadians));
    }

    void UpdateInspect(float dt,Mouse mouse)
    {
        if (mode == Mode.EnterInspect || mode == Mode.ExitInspect)
        {
            bool leaving = mode == Mode.ExitInspect;
            animation = Mathf.Min(1,animation + dt/.8f);
            float t = Mathf.SmoothStep(0,1,animation);
            var position = Vector3.Lerp(transitionStart,leaving?savedPosition:OrbitPosition(),t);
            var rotation = Quaternion.Slerp(transitionRotation,leaving?savedRotation:Quaternion.LookRotation(focus-position),t);
            transform.SetPositionAndRotation(position,rotation);
            ShiftView(leaving?1-t:t);
            if (animation >= 1)
            {
                if (!leaving) mode = Mode.Inspect;
                else
                {
                    eyes.ResetProjectionMatrix();
                    inspectLight.enabled = false;
                    item = null;
                    ShowMode(Mode.Walk);
                    avatar?.SetVisible(thirdPerson);
                }
            }
            return;
        }

        if (mouse != null && !OverUI())
        {
            var delta = mouse.delta.ReadValue();
            if (mouse.leftButton.isPressed)
            {
                orbitYaw -= delta.x*.45f;
                orbitPolar = Mathf.Clamp(orbitPolar + delta.y*.45f,10,100);
            }
            var wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0) orbitDistance = Mathf.Clamp(orbitDistance * Mathf.Exp(-wheel*.001f),item.radius*1.1f,item.radius*3.5f);
        }
        var next = OrbitPosition();
        transform.SetPositionAndRotation(next,Quaternion.LookRotation(focus-next));
        ShiftView(1);
        if (!quizOpen && !item.sekunder && !inspected.Contains(item.id))
        {
            observed += dt;
            inspectionProgress.text = "Mengamati · " + Mathf.Clamp01(observed/3).ToString("P0");
            if (observed >= 3 && inspected.Add(item.id))
            {
                inspectionProgress.text = "Koleksi tercatat";
                Notice("Koleksi diperiksa · " + item.nama + " · " + inspected.Count + "/17",4);
                ItemInspected?.Invoke(item.id, focus);
                CheckQuest();
            }
        }
    }

    void ShiftView(float factor)
    {
        eyes.ResetProjectionMatrix();
        var projection = eyes.projectionMatrix;
        projection.m02 += factor * .36f;
        eyes.projectionMatrix = projection;
    }

    void ExitInspect()
    {
        if (mode == Mode.ExitInspect) return;
        quizOpen = false;
        ClearPanel();
        transitionStart = transform.position;
        transitionRotation = transform.rotation;
        animation = 0;
        mode = Mode.ExitInspect;
    }

    void Escape()
    {
        switch (mode)
        {
            case Mode.Cutscene: SkipIntroCutscene(); break;
            case Mode.Dialog: CloseDialog(); break;
            case Mode.EnterInspect:
            case Mode.Inspect: ExitInspect(); break;
            case Mode.Pause:
            case Mode.Complete:
            case Mode.Secret: ReturnToWalk(); break;
            case Mode.Walk: ShowPause(); break;
        }
    }

    static int Score(float latitude,float longitude,float[] truth,out double km)
    {
        const double toRadians = Math.PI/180;
        double dlat = (truth[0]-latitude)*toRadians;
        double dlon = (truth[1]-longitude)*toRadians;
        double a = Math.Pow(Math.Sin(dlat/2),2) + Math.Cos(latitude*toRadians)*Math.Cos(truth[0]*toRadians)*Math.Pow(Math.Sin(dlon/2),2);
        km = 6371*2*Math.Asin(Math.Min(1,Math.Sqrt(a)));
        return (int)Math.Floor(5000*Math.Exp(-km/500)+.5);
    }
}

