using UnityEngine;

public sealed class MuseumVisitorNPC : MonoBehaviour
{
    public MuseumCharacterRig.Appearance appearance = MuseumCharacterRig.Appearance.PlayerDefault;
    public Vector3[] waypoints;
    public bool seated;
    public float seatedYaw;
    public float walkSpeed = 1.25f;
    public float pauseDuration = 3.2f;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int AnimSpeedHash = Animator.StringToHash("AnimSpeed");
    static readonly int GroundedHash = Animator.StringToHash("Grounded");
    static readonly int SeatedHash = Animator.StringToHash("Seated");

    MuseumCharacterRig rig;
    Animator humanoidAnimator;
    int waypointIndex;
    float pauseTimer;
    bool initialized;

    void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;
        humanoidAnimator = GetComponentInChildren<Animator>(true);
        if (humanoidAnimator != null)
        {
            humanoidAnimator.applyRootMotion = false;
            humanoidAnimator.SetBool(GroundedHash, true);
            humanoidAnimator.SetBool(SeatedHash, seated);
            humanoidAnimator.SetFloat(SpeedHash, 0f);
            humanoidAnimator.SetFloat(AnimSpeedHash, 1f);
            humanoidAnimator.Play(seated ? "SittingIdle" : "Locomotion", 0, Random.value);
        }
        else
        {
            rig = GetComponentInChildren<MuseumCharacterRig>(true);
            if (rig) rig.BindExistingRig();
            else rig = MuseumCharacterRig.Create(transform, "VisitorRig", appearance);
        }

        if (seated)
        {
            transform.rotation = Quaternion.Euler(0, seatedYaw, 0);
            if (rig) rig.AnimateSeated(0.016f);
        }
        else if (waypoints != null && waypoints.Length > 0)
        {
            transform.position = waypoints[0];
            waypointIndex = waypoints.Length > 1 ? 1 : 0;
            if (waypoints.Length > 1)
            {
                Vector3 dir = waypoints[1] - waypoints[0];
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }

    void AnimateState(float speed, float dt)
    {
        if (humanoidAnimator != null)
        {
            humanoidAnimator.SetBool(GroundedHash, true);
            humanoidAnimator.SetBool(SeatedHash, seated);
            bool moving = !seated && speed >= 0.08f;
            humanoidAnimator.SetFloat(SpeedHash, moving ? 0.5f : 0f, 0.14f, Mathf.Max(dt, 0.001f));
            humanoidAnimator.SetFloat(AnimSpeedHash, moving ? Mathf.Clamp(speed / 1.35f, 0.75f, 1.25f) : 1f, 0.14f, Mathf.Max(dt, 0.001f));
        }
        else if (rig != null)
        {
            if (seated) rig.AnimateSeated(dt);
            else rig.AnimateLocomotion(speed, false, true, dt);
        }
    }

    void Update()
    {
        if (!initialized) Initialize();
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        if (dt <= 0f) return;

        if (seated)
        {
            AnimateState(0f, dt);
            return;
        }

        if (waypoints == null || waypoints.Length < 2)
        {
            AnimateState(0f, dt);
            return;
        }

        if (pauseTimer > 0f)
        {
            pauseTimer -= dt;
            AnimateState(0f, dt);
            return;
        }

        Vector3 target = waypoints[waypointIndex];
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;

        if (dist < 0.15f)
        {
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
            pauseTimer = pauseDuration + Random.Range(-0.8f, 1.4f);
            AnimateState(0f, dt);
            return;
        }

        Vector3 dir = toTarget / dist;
        float step = Mathf.Min(dist, walkSpeed * dt);
        transform.position += dir * step;
        Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Min(1f, dt * 6f));
        AnimateState(walkSpeed, dt);
    }

    public static GameObject CreateVisitorsGroup(Transform parent)
    {
        var root = new GameObject("Museum Visitors");
        if (parent) root.transform.SetParent(parent, false);

        // 1. Front park West patrol
        SpawnPatrol(root.transform, "Pengunjung Taman Barat",
            Style(new Color32(168, 72, 68, 255), new Color32(236, 224, 198, 255), new Color32(48, 56, 72, 255), 0.96f, true),
            new[]
            {
                new Vector3(-9.5f, 0f, -24.5f),
                new Vector3(-16.5f, 0f, -21.0f),
                new Vector3(-16.5f, 0f, -14.5f),
                new Vector3(-9.5f, 0f, -14.5f)
            }, 1.2f, 3.0f);

        // 2. Front park East patrol
        SpawnPatrol(root.transform, "Pengunjung Taman Timur",
            Style(new Color32(62, 118, 96, 255), new Color32(226, 206, 152, 255), new Color32(58, 52, 46, 255), 1.03f, false),
            new[]
            {
                new Vector3(9.5f, 0f, -24.5f),
                new Vector3(16.5f, 0f, -21.0f),
                new Vector3(16.5f, 0f, -14.5f),
                new Vector3(9.5f, 0f, -14.5f)
            }, 1.3f, 2.8f);

        // 3. Front walkway visitor strolling near entrance & sign
        SpawnPatrol(root.transform, "Pengunjung Gerbang Depan",
            Style(new Color32(52, 108, 152, 255), new Color32(240, 212, 128, 255), new Color32(46, 48, 54, 255), 0.99f, true),
            new[]
            {
                new Vector3(1.1f, 0f, -31.5f),
                new Vector3(1.1f, 0f, -22.5f),
                new Vector3(-3.8f, 0f, -16.5f),
                new Vector3(-1.1f, 0f, -26.0f)
            }, 1.15f, 3.6f);

        // 4. Sidewalk pedestrian strolling along the city road outside the fence
        SpawnPatrol(root.transform, "Pejalan Kaki Trotoar",
            Style(new Color32(188, 122, 62, 255), new Color32(242, 238, 228, 255), new Color32(42, 46, 56, 255), 1.02f, true),
            new[]
            {
                new Vector3(-22.0f, 0.1f, -36.8f),
                new Vector3(22.0f, 0.1f, -36.8f)
            }, 1.45f, 1.5f);

        // 5. Seated visitor on West bench (north)
        SpawnSeated(root.transform, "Pengunjung Bangku Barat 1",
            Style(new Color32(204, 148, 66, 255), new Color32(72, 54, 40, 255), new Color32(52, 56, 66, 255), 0.94f, false),
            new Vector3(-6.2f, 0f, -18.0f), 90f);

        // 6. Seated visitor on West bench (south)
        SpawnSeated(root.transform, "Pengunjung Bangku Barat 2",
            Style(new Color32(138, 86, 118, 255), new Color32(236, 226, 210, 255), new Color32(54, 52, 58, 255), 0.97f, false),
            new Vector3(-6.2f, 0f, -24.0f), 90f);

        // 7. Seated visitor on East bench
        SpawnSeated(root.transform, "Pengunjung Bangku Timur",
            Style(new Color32(104, 84, 134, 255), new Color32(230, 214, 178, 255), new Color32(44, 48, 54, 255), 1.0f, false),
            new Vector3(6.2f, 0f, -24.0f), -90f);

        // 8. Two friends chatting near East pergola
        SpawnStanding(root.transform, "Pengunjung Pergola Timur A",
            Style(new Color32(72, 136, 124, 255), new Color32(238, 232, 212, 255), new Color32(50, 52, 58, 255), 0.98f, false),
            new Vector3(17.8f, 0f, -26.4f), 145f);
        SpawnStanding(root.transform, "Pengunjung Pergola Timur B",
            Style(new Color32(184, 92, 76, 255), new Color32(238, 222, 184, 255), new Color32(48, 54, 64, 255), 1.01f, true),
            new Vector3(19.1f, 0f, -27.2f), -35f);

        // 9. Lobby visitor admiring Pinisi ship
        SpawnPatrol(root.transform, "Pengunjung Lobi",
            Style(new Color32(196, 118, 72, 255), new Color32(240, 228, 204, 255), new Color32(46, 50, 58, 255), 0.98f, true),
            new[]
            {
                new Vector3(-4.2f, 0f, -4.6f),
                new Vector3(4.2f, 0f, -4.6f),
                new Vector3(4.2f, 0f, -1.2f),
                new Vector3(-4.2f, 0f, -1.2f)
            }, 1.05f, 4.0f);

        // 10. Inner courtyard garden visitor
        SpawnPatrol(root.transform, "Pengunjung Taman Tengah",
            Style(new Color32(84, 126, 74, 255), new Color32(234, 220, 182, 255), new Color32(56, 52, 48, 255), 0.96f, false),
            new[]
            {
                new Vector3(-2.2f, 0f, 5.2f),
                new Vector3(2.2f, 0f, 5.2f),
                new Vector3(2.2f, 0f, 10.2f),
                new Vector3(-2.2f, 0f, 10.2f)
            }, 0.95f, 4.2f);

        // 11. Main hall (Aula) visitor
        SpawnPatrol(root.transform, "Pengunjung Aula Utama",
            Style(new Color32(66, 102, 136, 255), new Color32(218, 188, 120, 255), new Color32(62, 58, 52, 255), 1.02f, false),
            new[]
            {
                new Vector3(-6.2f, 0f, 14.8f),
                new Vector3(6.2f, 0f, 14.8f),
                new Vector3(6.2f, 0f, 21.2f),
                new Vector3(-6.2f, 0f, 21.2f)
            }, 1.1f, 3.8f);

        return root;
    }

    static MuseumCharacterRig.Appearance Style(Color32 shirt, Color32 accent, Color32 pants, float scale, bool backpack) => new()
    {
        shirtColor = shirt,
        accentColor = accent,
        pantsColor = pants,
        skinColor = new Color32(214, 168, 134, 255),
        hairColor = new Color32(32, 26, 24, 255),
        shoeColor = new Color32(48, 40, 36, 255),
        heightScale = scale,
        hasBackpack = backpack
    };

    static void SpawnPatrol(Transform parent, string npcName, MuseumCharacterRig.Appearance style, Vector3[] points, float speed, float pause)
    {
        var obj = new GameObject(npcName);
        obj.transform.SetParent(parent, false);
        obj.transform.position = points[0];
        var npc = obj.AddComponent<MuseumVisitorNPC>();
        npc.appearance = style;
        npc.waypoints = points;
        npc.walkSpeed = speed;
        npc.pauseDuration = pause;
        npc.Initialize();
    }

    static void SpawnSeated(Transform parent, string npcName, MuseumCharacterRig.Appearance style, Vector3 position, float yaw)
    {
        var obj = new GameObject(npcName);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var npc = obj.AddComponent<MuseumVisitorNPC>();
        npc.appearance = style;
        npc.seated = true;
        npc.seatedYaw = yaw;
        npc.Initialize();
    }

    static void SpawnStanding(Transform parent, string npcName, MuseumCharacterRig.Appearance style, Vector3 position, float yaw)
    {
        var obj = new GameObject(npcName);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var npc = obj.AddComponent<MuseumVisitorNPC>();
        npc.appearance = style;
        npc.waypoints = null;
        npc.Initialize();
    }
}
