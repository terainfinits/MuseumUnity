using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class MuseumEnvironmentBuilder
{
    const string MaterialFolder = "Assets/MuseumEnvironment/Materials/";
    const string EnvVersionTag = "EnvVersion_v3_Characters";
    const string SceneFixTag = "SceneFix_v4_ZebraAndNoBooth";
    const string BoxEasTag = "SceneFix_v7_BoxEasDedup";

    [InitializeOnLoadMethod]
    static void AutoPopulateMuseumScene()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "Museum") return;
            var roots = scene.GetRootGameObjects();
            var envRoot = roots.FirstOrDefault(r => r.name == "Museum Environment");
            if (envRoot == null)
            {
                RebuildAllInScene(scene);
                Debug.Log("Museum Environment otomatis dibangun di Museum.unity!");
                return;
            }
            if (envRoot.transform.Find(SceneFixTag) == null)
                ApplyNonDestructiveSceneFixes(scene);
            if (envRoot.transform.Find(BoxEasTag) == null)
                PlaceBoxEasInCourtyard(scene);
        };
    }

    [MenuItem("Museum/Place Box-EAS in Taman Tengah")]
    public static void PlaceBoxEasMenu()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
            throw new IOException("Open Museum.unity first.");
        PlaceBoxEasInCourtyard(scene);
    }

    static void PlaceBoxEasInCourtyard(Scene scene)
    {
        const string glbPath = "Assets/Models/box-eas.glb";
        AssetDatabase.ImportAsset(glbPath, ImportAssetOptions.ForceSynchronousImport);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
        if (!prefab)
        {
            Debug.LogWarning("Model box-eas.glb belum ditemukan di " + glbPath);
            return;
        }

        var roots = scene.GetRootGameObjects();
        var envRoot = roots.FirstOrDefault(r => r.name == "Museum Environment");
        Transform parent = envRoot ? envRoot.transform : null;

        var oldCrates = new HashSet<GameObject>();
        foreach (var rootObj in scene.GetRootGameObjects())
        {
            foreach (var t in rootObj.GetComponentsInChildren<Transform>(true))
            {
                if (!t) continue;
                var go = t.gameObject;
                if (go.name == "BoxEAS_Crate" || go.name == "box-eas" ||
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == glbPath)
                {
                    var outermost = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
                    oldCrates.Add(outermost ? outermost : go);
                }
            }
        }
        foreach (var old in oldCrates)
            if (old) Object.DestroyImmediate(old);

        if (envRoot)
        {
            foreach (var staleTag in new[] { "SceneFix_v5_BoxEas", "SceneFix_v6_BoxEasOrange" })
            {
                var stale = envRoot.transform.Find(staleTag);
                if (stale) Object.DestroyImmediate(stale.gameObject);
            }
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "BoxEAS_Crate";
        if (parent) instance.transform.SetParent(parent, false);
        instance.transform.position = new Vector3(-4.8f, 0f, 2.6f);
        instance.transform.rotation = Quaternion.Euler(0f, 22f, 0f);
        instance.transform.localScale = Vector3.one;

        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            // Snap bottom flush to ground Y = 0
            instance.transform.position += new Vector3(0f, -bounds.min.y, 0f);

            var col = instance.AddComponent<BoxCollider>();
            col.center = instance.transform.InverseTransformPoint(bounds.center + new Vector3(0f, -bounds.min.y, 0f));
            col.size = new Vector3(0.86f, Mathf.Max(0.58f, bounds.size.y), 0.66f);
        }

        // Layer 8 = "Obstacle" so MuseumGame.HitsObstacle() blocks the player cleanly
        foreach (var t in instance.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = 8;

        if (envRoot && envRoot.transform.Find(BoxEasTag) == null)
            Group(envRoot.transform, BoxEasTag);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("BoxEAS_Crate (SciFi_Crate_v2) ditempatkan di Taman Tengah (-4.8, 0, 2.6) pada layer Obstacle.");
    }

    [MenuItem("Museum/Apply Scene Fixes (Zebra Cross & Hide Booth)")]
    public static void ApplySceneFixesMenu()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
            throw new IOException("Open Museum.unity first.");
        ApplyNonDestructiveSceneFixes(scene);
    }

    static void ApplyNonDestructiveSceneFixes(Scene scene)
    {
        var roots = scene.GetRootGameObjects();
        var envRoot = roots.FirstOrDefault(r => r.name == "Museum Environment");
        bool changed = false;

        if (envRoot != null)
        {
            var roadGroup = envRoot.transform.Find("City Road & Sidewalks");
            if (roadGroup != null)
            {
                var stripes = new List<Transform>();
                for (int i = 0; i < roadGroup.childCount; i++)
                {
                    var child = roadGroup.GetChild(i);
                    if (child.name == "ZebraStripe") stripes.Add(child);
                }

                if (stripes.Count > 0)
                {
                    var roadMarkMat = stripes[0].GetComponent<Renderer>()?.sharedMaterial;
                    foreach (var s in stripes) Object.DestroyImmediate(s.gameObject);
                    for (int i = 0; i < 8; i++)
                    {
                        float zz = Mathf.Lerp(-39.65f, -47.65f, i / 7f);
                        var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        stripe.name = "ZebraStripe";
                        stripe.transform.SetParent(roadGroup, false);
                        stripe.transform.localPosition = new Vector3(0f, 0.038f, zz);
                        stripe.transform.localScale = new Vector3(4.6f, 0.01f, 0.48f);
                        if (stripe.TryGetComponent<Collider>(out var col)) Object.DestroyImmediate(col);
                        var r = stripe.GetComponent<Renderer>();
                        if (roadMarkMat) r.sharedMaterial = roadMarkMat;
                        r.shadowCastingMode = ShadowCastingMode.On;
                        r.receiveShadows = true;
                    }
                    changed = true;
                }
            }

            if (envRoot.transform.Find(SceneFixTag) == null)
            {
                Group(envRoot.transform, SceneFixTag);
                changed = true;
            }
        }

        var worldRoot = roots.FirstOrDefault(r => r.name == "Museum World");
        if (worldRoot != null)
        {
            var booth = worldRoot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "booth");
            if (booth != null && booth.gameObject.activeSelf)
            {
                booth.gameObject.SetActive(false);
                changed = true;
            }
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Perbaikan non-destruktif diterapkan: Zebra cross sejajar jalan & trotoar, loket tiket disembunyikan.");
        }
    }

    [MenuItem("Museum/Rebuild Surrounding Environment")]
    public static void RebuildInActiveScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
            throw new IOException("Open Museum.unity first.");
        RebuildAllInScene(scene);
        Debug.Log("Museum surrounding environment (Taman Kota Modern), visitors, and player avatar rebuilt.");
    }

    static void RebuildAllInScene(Scene scene)
    {
        BuildEnvironment(scene);

        var oldVisitors = scene.GetRootGameObjects().Where(o => o.name == "Museum Visitors").ToArray();
        foreach (var o in oldVisitors) Object.DestroyImmediate(o);
        var visitors = MuseumVisitorNPC.CreateVisitorsGroup(null);
        SceneManager.MoveGameObjectToScene(visitors, scene);

        var oldAvatars = Object.FindObjectsByType<MuseumAvatar>(FindObjectsSortMode.None);
        foreach (var a in oldAvatars) Object.DestroyImmediate(a.gameObject);
        var playerCam = scene.GetRootGameObjects().FirstOrDefault(o => o.name == "Museum Player");
        Vector3 eyePos = playerCam ? playerCam.transform.position : new Vector3(0f, 1.6f, -20f);
        var avatar = MuseumAvatar.Create(null, eyePos, 0f);
        SceneManager.MoveGameObjectToScene(avatar.gameObject, scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static GameObject BuildEnvironment(Scene scene)
    {
        EnsureMaterialFolder();

        var existing = scene.GetRootGameObjects()
            .Where(obj => obj.name == "Museum Environment")
            .ToArray();
        foreach (var obj in existing)
            Object.DestroyImmediate(obj);

        var root = new GameObject("Museum Environment");
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<MuseumAmbientAudio>();
        Group(root.transform, EnvVersionTag);

        var mats = new Palette();

        BuildExtendedGround(root.transform, mats);
        BuildModernIronFence(root.transform, mats);
        BuildRoadAndSidewalks(root.transform, mats);
        BuildFrontParkFurniture(root.transform, mats);
        BuildParkTreesAndHedges(root.transform, mats);
        BuildCitySkylineBackdrop(root.transform, mats);

        return root;
    }

    static void BuildExtendedGround(Transform parent, Palette m)
    {
        var group = Group(parent, "Ground Extension");
        // Surrounding park grass plane outside the museum yard so horizon never drops to void
        Box(group, "OuterGrassBase", new Vector3(0, -0.06f, 0), new Vector3(240f, 0.08f, 240f), m.outerGrass, false);
        // Perimeter neat paving walkway inside the yard along West, East, North
        Box(group, "SideWalkWest", new Vector3(-23.5f, 0.015f, 1.5f), new Vector3(2.2f, 0.03f, 68f), m.paving, false);
        Box(group, "SideWalkEast", new Vector3(23.5f, 0.015f, 1.5f), new Vector3(2.2f, 0.03f, 68f), m.paving, false);
        Box(group, "SideWalkNorth", new Vector3(0f, 0.015f, 34.4f), new Vector3(49.2f, 0.03f, 2.2f), m.paving, false);
        // Cross park paths connecting main walkway to West & East seating plazas
        Box(group, "CrossPathWest", new Vector3(-12.5f, 0.016f, -21.0f), new Vector3(20.0f, 0.03f, 2.4f), m.paving, false);
        Box(group, "CrossPathEast", new Vector3(12.5f, 0.016f, -21.0f), new Vector3(20.0f, 0.03f, 2.4f), m.paving, false);
    }

    static void BuildModernIronFence(Transform parent, Palette m)
    {
        var group = Group(parent, "Modern Iron Fence");
        const float minX = -28f, maxX = 28f, frontZ = -35f, backZ = 38f;

        // Front fence West of gate (-28 to -3.0) and East of gate (+3.0 to +28)
        BuildFenceRun(group, new Vector3(minX, 0, frontZ), new Vector3(-3.0f, 0, frontZ), m);
        BuildFenceRun(group, new Vector3(3.0f, 0, frontZ), new Vector3(maxX, 0, frontZ), m);
        // Back fence
        BuildFenceRun(group, new Vector3(minX, 0, backZ), new Vector3(maxX, 0, backZ), m);
        // West & East fences
        BuildFenceRun(group, new Vector3(minX, 0, frontZ), new Vector3(minX, 0, backZ), m);
        BuildFenceRun(group, new Vector3(maxX, 0, frontZ), new Vector3(maxX, 0, backZ), m);

        // Main modern gate pillars at X = -3.0 and +3.0, Z = -35
        foreach (float gx in new[] { -3.1f, 3.1f })
        {
            var pillar = Group(group, gx < 0 ? "GatePillarWest" : "GatePillarEast");
            Box(pillar, "Base", new Vector3(gx, 0.25f, frontZ), new Vector3(0.75f, 0.5f, 0.75f), m.concreteDark, true);
            Box(pillar, "Column", new Vector3(gx, 1.45f, frontZ), new Vector3(0.58f, 2.0f, 0.58f), m.concrete, true);
            Box(pillar, "Cap", new Vector3(gx, 2.52f, frontZ), new Vector3(0.68f, 0.14f, 0.68f), m.iron, false);
            Box(pillar, "LampGlass", new Vector3(gx, 2.74f, frontZ), new Vector3(0.32f, 0.3f, 0.32f), m.lampGlow, false);
            Box(pillar, "LampTop", new Vector3(gx, 2.93f, frontZ), new Vector3(0.4f, 0.08f, 0.4f), m.iron, false);
        }

        // Sleek overhead modern steel beam framing the front gate
        Box(group, "GateArchBeam", new Vector3(0f, 3.25f, frontZ), new Vector3(6.8f, 0.22f, 0.35f), m.iron, false);
        Box(group, "GateArchPostW", new Vector3(-3.1f, 3.08f, frontZ), new Vector3(0.16f, 0.35f, 0.16f), m.iron, false);
        Box(group, "GateArchPostE", new Vector3(3.1f, 3.08f, frontZ), new Vector3(0.16f, 0.35f, 0.16f), m.iron, false);
    }

    static void BuildFenceRun(Transform parent, Vector3 start, Vector3 end, Palette m)
    {
        Vector3 delta = end - start;
        float totalLen = delta.magnitude;
        if (totalLen < 0.5f) return;
        Vector3 dir = delta / totalLen;
        Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

        int segments = Mathf.Max(1, Mathf.RoundToInt(totalLen / 4f));
        float segLen = totalLen / segments;

        // Low concrete curb wall + continuous collider
        Vector3 mid = (start + end) * 0.5f;
        var curb = Box(parent, "FenceCurb", mid + Vector3.up * 0.22f, new Vector3(0.28f, 0.44f, totalLen), m.concrete, true);
        curb.transform.rotation = rot;

        for (int i = 0; i <= segments; i++)
        {
            Vector3 p = start + dir * (i * segLen);
            var post = Box(parent, "FencePillar", p + Vector3.up * 1.0f, new Vector3(0.36f, 2.0f, 0.36f), m.concreteDark, false);
            post.transform.rotation = rot;
            var cap = Box(parent, "PillarCap", p + Vector3.up * 2.05f, new Vector3(0.42f, 0.1f, 0.42f), m.iron, false);
            cap.transform.rotation = rot;

            if (i < segments)
            {
                Vector3 segMid = p + dir * (segLen * 0.5f);
                // Top and bottom iron rails
                var topRail = Box(parent, "TopRail", segMid + Vector3.up * 1.75f, new Vector3(0.06f, 0.06f, segLen - 0.3f), m.iron, false);
                topRail.transform.rotation = rot;
                var botRail = Box(parent, "BotRail", segMid + Vector3.up * 0.55f, new Vector3(0.06f, 0.06f, segLen - 0.3f), m.iron, false);
                botRail.transform.rotation = rot;

                // Vertical iron bars
                int bars = Mathf.Max(3, Mathf.RoundToInt((segLen - 0.5f) / 0.32f));
                for (int b = 1; b < bars; b++)
                {
                    float t = (float)b / bars;
                    Vector3 bp = p + dir * (t * segLen);
                    var bar = Box(parent, "Bar", bp + Vector3.up * 1.15f, new Vector3(0.035f, 1.24f, 0.035f), m.iron, false);
                    bar.transform.rotation = rot;
                }
            }
        }
    }

    static void BuildRoadAndSidewalks(Transform parent, Palette m)
    {
        var group = Group(parent, "City Road & Sidewalks");

        // Front sidewalk (between fence Z=-35 and asphalt Z=-38.6)
        Box(group, "SidewalkNear", new Vector3(0, 0.05f, -36.8f), new Vector3(190f, 0.1f, 3.4f), m.sidewalk, false);
        Box(group, "CurbNear", new Vector3(0, 0.08f, -38.55f), new Vector3(190f, 0.16f, 0.22f), m.concreteDark, false);

        // Two-lane modern asphalt road (Z = -38.65 to -48.65)
        Box(group, "AsphaltRoad", new Vector3(0, 0.01f, -43.65f), new Vector3(200f, 0.04f, 10.0f), m.asphalt, false);

        // Solid road edge lines
        Box(group, "EdgeLineNear", new Vector3(0, 0.036f, -39.05f), new Vector3(190f, 0.01f, 0.14f), m.roadMark, false);
        Box(group, "EdgeLineFar", new Vector3(0, 0.036f, -48.25f), new Vector3(190f, 0.01f, 0.14f), m.roadMark, false);

        // Dashed centerline
        for (float x = -84f; x <= 84f; x += 6f)
        {
            if (Mathf.Abs(x) < 4.5f) continue; // clear for zebra cross
            Box(group, "CenterDash", new Vector3(x, 0.036f, -43.65f), new Vector3(3.0f, 0.01f, 0.16f), m.roadMark, false);
        }

        // Zebra crossing stripes parallel to road & sidewalks (long along X, stepped across Z)
        for (int i = 0; i < 8; i++)
        {
            float zz = Mathf.Lerp(-39.65f, -47.65f, i / 7f);
            Box(group, "ZebraStripe", new Vector3(0f, 0.038f, zz), new Vector3(4.6f, 0.01f, 0.48f), m.roadMark, false);
        }

        // Far sidewalk across the street
        Box(group, "CurbFar", new Vector3(0, 0.08f, -48.75f), new Vector3(190f, 0.16f, 0.22f), m.concreteDark, false);
        Box(group, "SidewalkFar", new Vector3(0, 0.05f, -50.5f), new Vector3(190f, 0.1f, 3.4f), m.sidewalk, false);

        // Modern streetlights along both sidewalks
        for (float lx = -60f; lx <= 60f; lx += 15f)
        {
            if (Mathf.Abs(lx) < 5f) continue;
            CreateStreetlight(group, new Vector3(lx, 0.1f, -38.1f), 180f, m);
            CreateStreetlight(group, new Vector3(lx + 7.5f, 0.1f, -49.2f), 0f, m);
        }
    }

    static void CreateStreetlight(Transform parent, Vector3 pos, float yaw, Palette m)
    {
        var lamp = Group(parent, "Streetlight");
        lamp.position = pos;
        lamp.rotation = Quaternion.Euler(0, yaw, 0);

        Box(lamp, "Base", new Vector3(0, 0.2f, 0), new Vector3(0.28f, 0.4f, 0.28f), m.concreteDark, false);
        Cyl(lamp, "Pole", new Vector3(0, 2.75f, 0), new Vector3(0.11f, 2.6f, 0.11f), m.iron, false);
        Box(lamp, "Arm", new Vector3(0, 5.25f, 0.65f), new Vector3(0.08f, 0.08f, 1.4f), m.iron, false);
        Box(lamp, "Head", new Vector3(0, 5.2f, 1.32f), new Vector3(0.32f, 0.1f, 0.52f), m.iron, false);
        Box(lamp, "Bulb", new Vector3(0, 5.13f, 1.32f), new Vector3(0.26f, 0.05f, 0.44f), m.lampGlow, false);
    }

    static void BuildFrontParkFurniture(Transform parent, Palette m)
    {
        var group = Group(parent, "Park Furniture");

        // Four symmetric park seating pads flanking the main walkway (aligned with seated NPCs at ±6.2, Z=-18 & -24)
        var benchSpecs = new[]
        {
            (pos: new Vector3(-6.2f, 0f, -18.0f), yaw: 90f),
            (pos: new Vector3(-6.2f, 0f, -24.0f), yaw: 90f),
            (pos: new Vector3(6.2f, 0f, -18.0f), yaw: -90f),
            (pos: new Vector3(6.2f, 0f, -24.0f), yaw: -90f),
            (pos: new Vector3(-18.5f, 0f, -28.0f), yaw: 0f),
            (pos: new Vector3(18.5f, 0f, -28.0f), yaw: 0f)
        };

        foreach (var spec in benchSpecs)
        {
            Box(group, "BenchPad", new Vector3(spec.pos.x, 0.015f, spec.pos.z), new Vector3(2.8f, 0.03f, 2.8f), m.paving, false);
            CreateParkBench(group, spec.pos, spec.yaw, m);
        }

        // Modern trash bins near seating areas
        CreateTrashBin(group, new Vector3(-6.2f, 0f, -21.0f), m);
        CreateTrashBin(group, new Vector3(6.2f, 0f, -21.0f), m);
        CreateTrashBin(group, new Vector3(-3.9f, 0f, -33.2f), m);
        CreateTrashBin(group, new Vector3(3.9f, 0f, -33.2f), m);

        // Low modern bollard lamps lining the front brick walkway
        for (float bz = -33f; bz <= -12f; bz += 4.2f)
        {
            CreateBollardLamp(group, new Vector3(-2.35f, 0f, bz), m);
            CreateBollardLamp(group, new Vector3(2.35f, 0f, bz), m);
        }

        // Flower planter boxes flanking the gate & walkway
        foreach (float px in new[] { -6.5f, 6.5f })
        {
            CreatePlanterBox(group, new Vector3(px, 0f, -31.8f), 4.2f, 1.3f, m, true);
        }
        CreatePlanterBox(group, new Vector3(-13.5f, 0f, -11.5f), 5.0f, 1.2f, m, true);
        CreatePlanterBox(group, new Vector3(13.5f, 0f, -11.5f), 5.0f, 1.2f, m, true);

        // Modern wooden-steel park pergolas on West & East front park
        CreateModernPergola(group, new Vector3(-18.5f, 0f, -28.0f), m);
        CreateModernPergola(group, new Vector3(18.5f, 0f, -28.0f), m);
    }

    static void CreateModernPergola(Transform parent, Vector3 pos, Palette m)
    {
        var pergola = Group(parent, "ModernPergola");
        pergola.position = pos;
        Box(pergola, "Deck", new Vector3(0, 0.03f, 0), new Vector3(4.6f, 0.06f, 3.6f), m.sidewalk, false);
        foreach (float px in new[] { -2.0f, 2.0f })
        foreach (float pz in new[] { -1.5f, 1.5f })
        {
            Box(pergola, "Post", new Vector3(px, 1.45f, pz), new Vector3(0.14f, 2.9f, 0.14f), m.iron, true);
        }
        Box(pergola, "BeamFront", new Vector3(0, 2.92f, 1.5f), new Vector3(4.3f, 0.14f, 0.16f), m.iron, false);
        Box(pergola, "BeamBack", new Vector3(0, 2.92f, -1.5f), new Vector3(4.3f, 0.14f, 0.16f), m.iron, false);
        for (float sx = -1.9f; sx <= 1.95f; sx += 0.48f)
        {
            Box(pergola, "WoodSlat", new Vector3(sx, 3.02f, 0), new Vector3(0.12f, 0.08f, 3.4f), m.wood, false);
        }
    }

    static void CreateParkBench(Transform parent, Vector3 pos, float yaw, Palette m)
    {
        var bench = Group(parent, "ParkBench");
        bench.position = pos;
        bench.rotation = Quaternion.Euler(0, yaw, 0);

        // Legs
        Box(bench, "LegL", new Vector3(-0.72f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.48f), m.iron, true);
        Box(bench, "LegR", new Vector3(0.72f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.48f), m.iron, true);
        // Seat slats
        Box(bench, "SeatFront", new Vector3(0, 0.44f, 0.12f), new Vector3(1.68f, 0.06f, 0.18f), m.wood, true);
        Box(bench, "SeatBack", new Vector3(0, 0.44f, -0.10f), new Vector3(1.68f, 0.06f, 0.18f), m.wood, false);
        // Backrest supports & slats
        var supL = Box(bench, "SupL", new Vector3(-0.72f, 0.68f, -0.22f), new Vector3(0.06f, 0.52f, 0.06f), m.iron, false);
        var supR = Box(bench, "SupR", new Vector3(0.72f, 0.68f, -0.22f), new Vector3(0.06f, 0.52f, 0.06f), m.iron, false);
        supL.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
        supR.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
        var rest1 = Box(bench, "BackSlat1", new Vector3(0, 0.66f, -0.22f), new Vector3(1.68f, 0.12f, 0.05f), m.wood, false);
        var rest2 = Box(bench, "BackSlat2", new Vector3(0, 0.84f, -0.26f), new Vector3(1.68f, 0.12f, 0.05f), m.wood, false);
        rest1.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
        rest2.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
    }

    static void CreateTrashBin(Transform parent, Vector3 pos, Palette m)
    {
        var bin = Group(parent, "TrashBin");
        bin.position = pos;
        Cyl(bin, "Body", new Vector3(0, 0.4f, 0), new Vector3(0.34f, 0.4f, 0.34f), m.iron, true);
        Cyl(bin, "Band", new Vector3(0, 0.64f, 0), new Vector3(0.36f, 0.05f, 0.36f), m.wood, false);
        Cyl(bin, "Lid", new Vector3(0, 0.83f, 0), new Vector3(0.38f, 0.04f, 0.38f), m.concreteDark, false);
    }

    static void CreateBollardLamp(Transform parent, Vector3 pos, Palette m)
    {
        var bollard = Group(parent, "BollardLamp");
        bollard.position = pos;
        Cyl(bollard, "Body", new Vector3(0, 0.34f, 0), new Vector3(0.14f, 0.34f, 0.14f), m.iron, false);
        Cyl(bollard, "Glow", new Vector3(0, 0.74f, 0), new Vector3(0.12f, 0.09f, 0.12f), m.lampGlow, false);
        Cyl(bollard, "Cap", new Vector3(0, 0.85f, 0), new Vector3(0.15f, 0.03f, 0.15f), m.iron, false);
    }

    static void CreatePlanterBox(Transform parent, Vector3 pos, float width, float depth, Palette m, bool withFlowers)
    {
        var planter = Group(parent, "PlanterBox");
        planter.position = pos;
        Box(planter, "Wall", new Vector3(0, 0.24f, 0), new Vector3(width, 0.48f, depth), m.concrete, true);
        Box(planter, "Soil", new Vector3(0, 0.46f, 0), new Vector3(width - 0.22f, 0.08f, depth - 0.22f), m.bark, false);

        int shrubs = Mathf.Max(2, Mathf.RoundToInt(width / 0.9f));
        for (int i = 0; i < shrubs; i++)
        {
            float sx = Mathf.Lerp(-width * 0.38f, width * 0.38f, shrubs == 1 ? 0.5f : (float)i / (shrubs - 1));
            var foliageMat = i % 2 == 0 ? m.foliageMid : m.foliageLight;
            Sphere(planter, "Shrub", new Vector3(sx, 0.68f, 0f), new Vector3(0.75f, 0.52f, depth * 0.72f), foliageMat, false);
            if (withFlowers)
            {
                var flowerMat = i % 2 == 0 ? m.flowerWarm : m.flowerPink;
                Sphere(planter, "Flower", new Vector3(sx + 0.12f, 0.9f, 0.08f), new Vector3(0.22f, 0.16f, 0.22f), flowerMat, false);
                Sphere(planter, "Flower2", new Vector3(sx - 0.14f, 0.86f, -0.06f), new Vector3(0.18f, 0.14f, 0.18f), m.flowerWarm, false);
            }
        }
    }

    static void BuildParkTreesAndHedges(Transform parent, Palette m)
    {
        var group = Group(parent, "Park Trees & Hedges");

        // Neat modern park trees inside yard (avoiding building footprint, spawn, walkway, and NPC patrol lanes)
        var treeCoords = new List<(Vector3 pos, float scale, int variant)>
        {
            // Front park West
            (new Vector3(-11.5f, 0, -30.0f), 1.15f, 0),
            (new Vector3(-21.0f, 0, -30.5f), 1.25f, 1),
            (new Vector3(-24.5f, 0, -21.5f), 1.1f, 2),
            (new Vector3(-24.5f, 0, -12.5f), 1.2f, 0),
            (new Vector3(-13.0f, 0, -18.5f), 0.95f, 1),
            // Front park East
            (new Vector3(11.5f, 0, -30.0f), 1.15f, 1),
            (new Vector3(21.0f, 0, -30.5f), 1.25f, 0),
            (new Vector3(24.5f, 0, -21.5f), 1.1f, 2),
            (new Vector3(24.5f, 0, -12.5f), 1.2f, 1),
            (new Vector3(13.0f, 0, -18.5f), 0.95f, 0),
            // West & East sides alongside museum
            (new Vector3(-26.0f, 0, -2.0f), 1.2f, 2),
            (new Vector3(-26.0f, 0, 9.0f), 1.3f, 0),
            (new Vector3(-26.0f, 0, 20.0f), 1.15f, 1),
            (new Vector3(-26.0f, 0, 31.0f), 1.25f, 2),
            (new Vector3(26.0f, 0, -2.0f), 1.2f, 1),
            (new Vector3(26.0f, 0, 9.0f), 1.3f, 2),
            (new Vector3(26.0f, 0, 20.0f), 1.15f, 0),
            (new Vector3(26.0f, 0, 31.0f), 1.25f, 1),
            // Back park corners
            (new Vector3(-16.0f, 0, 18.0f), 1.3f, 0),
            (new Vector3(-16.0f, 0, 29.0f), 1.2f, 1),
            (new Vector3(16.0f, 0, 18.0f), 1.3f, 2),
            (new Vector3(16.0f, 0, 29.0f), 1.2f, 0),
            (new Vector3(-9.0f, 0, 36.2f), 1.15f, 1),
            (new Vector3(0.0f, 0, 36.2f), 1.25f, 0),
            (new Vector3(9.0f, 0, 36.2f), 1.15f, 2),
        };

        // Street trees along outer sidewalks
        for (float sx = -52f; sx <= 52f; sx += 13f)
        {
            if (Mathf.Abs(sx) < 6f) continue;
            treeCoords.Add((new Vector3(sx, 0.1f, -36.5f), 1.05f, Mathf.Abs((int)sx) % 3));
            treeCoords.Add((new Vector3(sx + 6.5f, 0.1f, -50.8f), 1.15f, (Mathf.Abs((int)sx) + 1) % 3));
        }

        for (int i = 0; i < treeCoords.Count; i++)
        {
            var t = treeCoords[i];
            CreateModernTree(group, t.pos, t.scale, t.variant, m);
        }

        // Low trimmed hedges inside front fence
        Box(group, "HedgeFrontWest", new Vector3(-15.5f, 0.45f, -34.1f), new Vector3(21f, 0.9f, 0.8f), m.foliageDark, false);
        Box(group, "HedgeFrontEast", new Vector3(15.5f, 0.45f, -34.1f), new Vector3(21f, 0.9f, 0.8f), m.foliageDark, false);
    }

    static void CreateModernTree(Transform parent, Vector3 pos, float scale, int variant, Palette m)
    {
        var tree = Group(parent, "ParkTree");
        tree.position = pos;
        tree.localScale = Vector3.one * scale;

        var leafMat = variant == 0 ? m.foliageMid : (variant == 1 ? m.foliageDark : m.foliageLight);
        var topMat = variant == 2 ? m.foliageMid : m.foliageLight;

        // Concrete tree ring at base
        Cyl(tree, "TreeRing", new Vector3(0, 0.08f, 0), new Vector3(1.1f, 0.08f, 1.1f), m.concrete, false);
        // Trunk with collider
        Cyl(tree, "Trunk", new Vector3(0, 1.45f, 0), new Vector3(0.32f, 1.45f, 0.32f), m.bark, true);
        // Layered stylized canopy
        Sphere(tree, "CanopyMain", new Vector3(0, 3.35f, 0), new Vector3(2.9f, 2.1f, 2.9f), leafMat, false);
        Sphere(tree, "CanopyTop", new Vector3(0.18f, 4.35f, -0.12f), new Vector3(2.0f, 1.55f, 2.0f), topMat, false);
        Sphere(tree, "CanopySide", new Vector3(-0.75f, 3.05f, 0.55f), new Vector3(1.65f, 1.35f, 1.65f), m.foliageDark, false);
    }

    static void BuildCitySkylineBackdrop(Transform parent, Palette m)
    {
        var group = Group(parent, "City Skyline Backdrop");

        // Detailed modern mid-rise city buildings surrounding the museum park
        var buildings = new[]
        {
            // Across the main avenue (South, Z = -68 to -80)
            (x: -68f, z: -72f, w: 16f, floors: 4, d: 13f, style: 0, spire: false),
            (x: -46f, z: -68f, w: 15f, floors: 6, d: 13f, style: 1, spire: true),
            (x: -24f, z: -74f, w: 16f, floors: 5, d: 14f, style: 2, spire: false),
            (x: 0f,   z: -78f, w: 20f, floors: 7, d: 15f, style: 1, spire: true),
            (x: 26f,  z: -72f, w: 16f, floors: 5, d: 13f, style: 0, spire: false),
            (x: 48f,  z: -68f, w: 15f, floors: 6, d: 13f, style: 2, spire: true),
            (x: 70f,  z: -74f, w: 18f, floors: 4, d: 14f, style: 0, spire: false),
            // West & East flank modern office/cultural buildings
            (x: -54f, z: -16f, w: 15f, floors: 4, d: 18f, style: 2, spire: false),
            (x: -58f, z: 16f,  w: 16f, floors: 5, d: 20f, style: 1, spire: true),
            (x: 54f,  z: -16f, w: 15f, floors: 5, d: 18f, style: 0, spire: false),
            (x: 58f,  z: 16f,  w: 16f, floors: 4, d: 20f, style: 2, spire: false),
            // North skyline behind museum
            (x: -36f, z: 66f,  w: 18f, floors: 5, d: 15f, style: 0, spire: false),
            (x: 0f,   z: 72f,  w: 22f, floors: 6, d: 16f, style: 1, spire: true),
            (x: 38f,  z: 66f,  w: 18f, floors: 5, d: 15f, style: 2, spire: false),
        };

        for (int i = 0; i < buildings.Length; i++)
        {
            var b = buildings[i];
            CreateCityBuilding(group, "CityBuilding_" + i, new Vector3(b.x, 0f, b.z), b.w, b.floors, b.d, b.style, b.spire, i, m);
        }

        // Outer ring of distant park trees framing the museum against the city
        for (float tz = -30f; tz <= 52f; tz += 16f)
        {
            CreateModernTree(group, new Vector3(-38f, 0, tz), 1.45f, 0, m);
            CreateModernTree(group, new Vector3(38f, 0, tz), 1.45f, 1, m);
        }
        for (float tx = -32f; tx <= 32f; tx += 12f)
        {
            CreateModernTree(group, new Vector3(tx, 0, 48f), 1.5f, 2, m);
        }
    }

    static void CreateCityBuilding(Transform parent, string name, Vector3 pos, float width, int floors, float depth, int style, bool hasSpire, int seed, Palette m)
    {
        var bldg = Group(parent, name);
        bldg.position = pos;

        const float lobbyHeight = 4.0f;
        const float floorHeight = 3.2f;
        float upperHeight = floors * floorHeight;
        float totalHeight = lobbyHeight + upperHeight;

        var wallMat = style == 0 ? m.skylineA : (style == 1 ? m.skylineGlassFrame : m.skylineWarm);
        var trimMat = style == 1 ? m.iron : m.concreteDark;

        // 1. Ground-floor podium / lobby base (slightly wider)
        Box(bldg, "LobbyBase", new Vector3(0, lobbyHeight * 0.5f, 0), new Vector3(width + 0.6f, lobbyHeight, depth + 0.6f), m.concreteDark, false);
        // Warm-lit glass lobby strip on all 4 sides
        Box(bldg, "LobbyGlassNS", new Vector3(0, lobbyHeight * 0.48f, 0), new Vector3(width - 1.6f, lobbyHeight * 0.62f, depth + 0.72f), m.windowLit, false);
        Box(bldg, "LobbyGlassEW", new Vector3(0, lobbyHeight * 0.48f, 0), new Vector3(width + 0.72f, lobbyHeight * 0.62f, depth - 1.6f), m.windowLit, false);
        // Podium roof overhang / canopy ledge
        Box(bldg, "PodiumLedge", new Vector3(0, lobbyHeight + 0.14f, 0), new Vector3(width + 1.1f, 0.28f, depth + 1.1f), m.concrete, false);

        // 2. Main tower core
        Box(bldg, "TowerCore", new Vector3(0, lobbyHeight + upperHeight * 0.5f, 0), new Vector3(width, upperHeight, depth), wallMat, false);

        // 3. Horizontal floor ledges + window grids on all 4 sides
        int baysX = Mathf.Max(3, Mathf.FloorToInt((width - 2.0f) / 2.6f));
        int baysZ = Mathf.Max(3, Mathf.FloorToInt((depth - 2.0f) / 2.6f));
        float winW = 1.65f;
        float winH = 1.85f;

        for (int f = 0; f < floors; f++)
        {
            float floorY = lobbyHeight + f * floorHeight;
            float winCenterY = floorY + floorHeight * 0.54f;

            // Floor slab spandrel ledge
            Box(bldg, "Ledge_" + f, new Vector3(0, floorY + floorHeight - 0.1f, 0), new Vector3(width + 0.34f, 0.22f, depth + 0.34f), trimMat, false);

            // Front (+Z) & Back (-Z) windows
            for (int bx = 0; bx < baysX; bx++)
            {
                float wx = Mathf.Lerp(-width * 0.42f, width * 0.42f, baysX == 1 ? 0.5f : (float)bx / (baysX - 1));
                bool litF = ((seed * 7 + f * 13 + bx * 5) % 5) == 0;
                bool litB = ((seed * 11 + f * 7 + bx * 3) % 5) == 1;
                Box(bldg, "WinN", new Vector3(wx, winCenterY, depth * 0.5f + 0.04f), new Vector3(winW, winH, 0.08f), litF ? m.windowLit : m.windowDark, false);
                Box(bldg, "WinS", new Vector3(wx, winCenterY, -depth * 0.5f - 0.04f), new Vector3(winW, winH, 0.08f), litB ? m.windowLit : m.windowDark, false);
            }

            // East (+X) & West (-X) windows
            for (int bz = 0; bz < baysZ; bz++)
            {
                float wz = Mathf.Lerp(-depth * 0.42f, depth * 0.42f, baysZ == 1 ? 0.5f : (float)bz / (baysZ - 1));
                bool litE = ((seed * 5 + f * 11 + bz * 7) % 5) == 2;
                bool litW = ((seed * 3 + f * 17 + bz * 5) % 5) == 0;
                Box(bldg, "WinE", new Vector3(width * 0.5f + 0.04f, winCenterY, wz), new Vector3(0.08f, winH, winW), litE ? m.windowLit : m.windowDark, false);
                Box(bldg, "WinW", new Vector3(-width * 0.5f - 0.04f, winCenterY, wz), new Vector3(0.08f, winH, winW), litW ? m.windowLit : m.windowDark, false);
            }
        }

        // 4. Corner vertical architectural pilasters
        foreach (float cx in new[] { -width * 0.5f, width * 0.5f })
        foreach (float cz in new[] { -depth * 0.5f, depth * 0.5f })
        {
            Box(bldg, "CornerPilaster", new Vector3(cx, lobbyHeight + upperHeight * 0.5f, cz), new Vector3(0.55f, upperHeight + 0.4f, 0.55f), trimMat, false);
        }

        // 5. Roof parapet & mechanical penthouse
        Box(bldg, "ParapetN", new Vector3(0, totalHeight + 0.45f, depth * 0.5f - 0.15f), new Vector3(width + 0.35f, 0.9f, 0.35f), trimMat, false);
        Box(bldg, "ParapetS", new Vector3(0, totalHeight + 0.45f, -depth * 0.5f + 0.15f), new Vector3(width + 0.35f, 0.9f, 0.35f), trimMat, false);
        Box(bldg, "ParapetE", new Vector3(width * 0.5f - 0.15f, totalHeight + 0.45f, 0), new Vector3(0.35f, 0.9f, depth + 0.35f), trimMat, false);
        Box(bldg, "ParapetW", new Vector3(-width * 0.5f + 0.15f, totalHeight + 0.45f, 0), new Vector3(0.35f, 0.9f, depth + 0.35f), trimMat, false);

        float pentW = width * 0.46f;
        float pentD = depth * 0.42f;
        float pentH = floors >= 6 ? 3.0f : 2.1f;
        Box(bldg, "Penthouse", new Vector3(width * 0.08f, totalHeight + pentH * 0.5f, -depth * 0.06f), new Vector3(pentW, pentH, pentD), m.concreteDark, false);
        Box(bldg, "PenthouseCap", new Vector3(width * 0.08f, totalHeight + pentH + 0.12f, -depth * 0.06f), new Vector3(pentW + 0.3f, 0.24f, pentD + 0.3f), m.iron, false);

        // Small rooftop HVAC unit
        Box(bldg, "HVAC", new Vector3(-width * 0.22f, totalHeight + 0.65f, depth * 0.18f), new Vector3(2.2f, 1.3f, 1.8f), m.concrete, false);

        // Optional sleek rooftop antenna / spire on taller buildings
        if (hasSpire)
        {
            Cyl(bldg, "SpireBase", new Vector3(width * 0.08f, totalHeight + pentH + 1.1f, -depth * 0.06f), new Vector3(0.28f, 1.1f, 0.28f), m.iron, false);
            Cyl(bldg, "SpireMast", new Vector3(width * 0.08f, totalHeight + pentH + 3.8f, -depth * 0.06f), new Vector3(0.08f, 2.8f, 0.08f), m.iron, false);
            Sphere(bldg, "SpireBeacon", new Vector3(width * 0.08f, totalHeight + pentH + 6.6f, -depth * 0.06f), new Vector3(0.26f, 0.26f, 0.26f), m.lampGlow, false);
        }
    }

    static Transform Group(Transform parent, string name)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        return obj.transform;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ConfigurePrimitive(obj, parent, name, pos, scale, mat, keepCollider);
        return obj;
    }

    static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ConfigurePrimitive(obj, parent, name, pos, scale, mat, keepCollider);
        return obj;
    }

    static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ConfigurePrimitive(obj, parent, name, pos, scale, mat, keepCollider);
        return obj;
    }

    static void ConfigurePrimitive(GameObject obj, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        if (!keepCollider && obj.TryGetComponent<Collider>(out var col))
            Object.DestroyImmediate(col);
        var renderer = obj.GetComponent<Renderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    static void EnsureMaterialFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/MuseumEnvironment"))
            AssetDatabase.CreateFolder("Assets", "MuseumEnvironment");
        if (!AssetDatabase.IsValidFolder("Assets/MuseumEnvironment/Materials"))
            AssetDatabase.CreateFolder("Assets/MuseumEnvironment", "Materials");
    }

    static Material GetOrCreateMat(string name, Color color, float smoothness = 0.2f, Color? emission = null)
    {
        string path = MaterialFolder + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    sealed class Palette
    {
        public readonly Material outerGrass = GetOrCreateMat("Env_OuterGrass", new Color32(82, 102, 48, 255), 0.1f);
        public readonly Material asphalt = GetOrCreateMat("Env_Asphalt", new Color32(52, 54, 60, 255), 0.15f);
        public readonly Material roadMark = GetOrCreateMat("Env_RoadMark", new Color32(236, 232, 222, 255), 0.2f);
        public readonly Material sidewalk = GetOrCreateMat("Env_Sidewalk", new Color32(168, 162, 152, 255), 0.18f);
        public readonly Material paving = GetOrCreateMat("Env_Paving", new Color32(156, 144, 130, 255), 0.2f);
        public readonly Material concrete = GetOrCreateMat("Env_Concrete", new Color32(182, 176, 166, 255), 0.2f);
        public readonly Material concreteDark = GetOrCreateMat("Env_ConcreteDark", new Color32(108, 106, 104, 255), 0.22f);
        public readonly Material iron = GetOrCreateMat("Env_Iron", new Color32(42, 46, 52, 255), 0.45f);
        public readonly Material wood = GetOrCreateMat("Env_BenchWood", new Color32(138, 86, 48, 255), 0.25f);
        public readonly Material bark = GetOrCreateMat("Env_TreeBark", new Color32(94, 66, 44, 255), 0.12f);
        public readonly Material foliageDark = GetOrCreateMat("Env_FoliageDark", new Color32(54, 92, 46, 255), 0.12f);
        public readonly Material foliageMid = GetOrCreateMat("Env_FoliageMid", new Color32(74, 118, 56, 255), 0.15f);
        public readonly Material foliageLight = GetOrCreateMat("Env_FoliageLight", new Color32(104, 142, 64, 255), 0.15f);
        public readonly Material flowerWarm = GetOrCreateMat("Env_FlowerWarm", new Color32(232, 178, 62, 255), 0.2f);
        public readonly Material flowerPink = GetOrCreateMat("Env_FlowerPink", new Color32(218, 102, 126, 255), 0.2f);
        public readonly Material lampGlow = GetOrCreateMat("Env_LampGlow", new Color32(255, 240, 198, 255), 0.6f, new Color(1.0f, 0.84f, 0.52f) * 1.4f);
        public readonly Material skylineA = GetOrCreateMat("Env_SkylineA", new Color32(162, 154, 146, 255), 0.18f);
        public readonly Material skylineGlassFrame = GetOrCreateMat("Env_SkylineFrame", new Color32(94, 102, 114, 255), 0.3f);
        public readonly Material skylineWarm = GetOrCreateMat("Env_SkylineWarm", new Color32(174, 148, 128, 255), 0.18f);
        public readonly Material windowDark = GetOrCreateMat("Env_WindowDark", new Color32(34, 48, 64, 255), 0.78f);
        public readonly Material windowLit = GetOrCreateMat("Env_WindowLit", new Color32(255, 224, 164, 255), 0.65f, new Color(1.0f, 0.78f, 0.42f) * 0.85f);
    }
}
