using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class MuseumBuilder
{
    const string Generated = "Assets/MuseumGenerated/";
    const string Museum = "Assets/Scenes/Museum.unity";
    const string ImportTest = "Assets/Scenes/MuseumImportTest.unity";
    static readonly string[] Modules = { "building", "aula", "courtyard", "facade", "booth", "door", "exhibits", "outdoor", "garden", "stone" };

    [MenuItem("Museum/Build imported scenes")]
    public static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var manifest = Load<TextAsset>("museum.json");
        var data = JsonUtility.FromJson<MuseumData>(manifest.text);
        if (data.rooms.Length != 8 || data.items.Length != 35 || data.items.Count(item => item.kuis) != 3)
            throw new InvalidDataException("The source manifest does not contain all rooms, exhibits and quizzes.");
        foreach (var module in Modules.Append("import-test")) Load<GameObject>(module + ".glb");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var testRoot = Import("import-test");
        var pivot = new GameObject("Pivot penanda");
        pivot.transform.position = new Vector3(2, 1, -2.6f);
        pivot.AddComponent<MuseumImportPreview>();
        var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.transform.SetParent(pivot.transform, false);
        marker.transform.localPosition = Vector3.right * .23f;
        marker.transform.localScale = new Vector3(.5f, .07f, .07f);
        var testCamera = CreateCamera();
        testCamera.transform.SetPositionAndRotation(new Vector3(4, 2.2f, -6.5f),
            Quaternion.LookRotation(new Vector3(0, 1, -2.6f) - new Vector3(4, 2.2f, -6.5f)));
        CreateLighting();
        var ship = Find(testRoot.transform, "item-pinisi");
        var shipBounds = ship.GetComponentsInChildren<Renderer>().Select(renderer => renderer.bounds).Aggregate((left, right) => { left.Encapsulate(right); return left; });
        if (Mathf.Abs(Mathf.Max(shipBounds.size.x, shipBounds.size.z) - 3.2f) > .01f)
            throw new InvalidDataException("The imported Pinisi is not 3.2 metres long: " + shipBounds.size);
        Save(test, ImportTest);

        var scene = EditorSceneManager.OpenScene(Museum);
        var oldPrototype = scene.GetRootGameObjects().Where(root => root.name == "Pinisi" || root.name == "Museum World"
            || root.name == "Main Camera" || root.name == "Directional Light" || root.name == "Global Volume"
            || root.name == "Museum Lighting" || root.name == "Museum Player"
            || root.name == "Museum Environment" || root.name == "Museum Visitors").ToArray();
        foreach (var obj in oldPrototype) UnityEngine.Object.DestroyImmediate(obj);

        var world = new GameObject("Museum World");
        foreach (var module in Modules) Import(module).transform.SetParent(world.transform, true);
        MuseumEnvironmentBuilder.BuildEnvironment(scene);
        MuseumVisitorNPC.CreateVisitorsGroup(null);
        var camera = CreateCamera();
        camera.gameObject.name = "Museum Player";
        camera.transform.position = new Vector3(0, 1.6f, -20);
        CreateLighting();
        var game = camera.gameObject.AddComponent<MuseumGame>();
        game.manifest = manifest;
        game.world = world.transform;
        game.quizMap = Load<Texture2D>("quiz-map.png");
        game.secretImage = Load<Texture2D>("tugas.png");
        game.music = data.tracks.Select(track => Load<AudioClip>("Audio/music/" + track.file)).ToArray();
        game.sounds = AssetDatabase.FindAssets("t:AudioClip", new[] { Generated + "Audio/sfx" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
            .OrderBy(clip => clip.name, StringComparer.Ordinal).ToArray();
        game.uiFont = AssetDatabase.LoadAssetAtPath<Font>(Generated + "MuseumMono.ttf");
        foreach (var item in data.items)
        {
            var model = Find(world.transform, "item-" + item.id);
            if (!model) throw new InvalidDataException("Missing display " + item.id);
            var hit = new GameObject("Interact " + item.id);
            hit.transform.SetParent(world.transform, false);
            hit.transform.position = MuseumData.Position(item.focus);
            var size = item.hitSize;
            hit.AddComponent<BoxCollider>().size = new Vector3(size[0], size[1], size[2]) + Vector3.one * .06f;
            var target = hit.AddComponent<MuseumTarget>();
            target.id = item.id;
            target.model = model;
        }
        Save(scene, Museum);
        if (!EditorBuildSettings.scenes.Any(entry => entry.path == Museum && entry.enabled))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(entry => entry.path != Museum)
                .Append(new EditorBuildSettingsScene(Museum, true)).ToArray();
        Debug.Log("Museum imported: 8 rooms, 35 displays, 3 quizzes. Pinisi bounds " + shipBounds.size);
    }

    [MenuItem("Museum/Capture comparison screenshots")]
    public static void Capture()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<MuseumGame>();
        if (!game) throw new InvalidOperationException("Open Museum first.");
        var data = JsonUtility.FromJson<MuseumData>(game.manifest.text);
        var directory = "Library/MuseumComparisons";
        Directory.CreateDirectory(directory);
        var camera = game.GetComponent<Camera>();
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        var priorTarget = camera.targetTexture;
        var priorActive = RenderTexture.active;
        var target = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        var lights = new GameObject("Screenshot lights");
        try
        {
            camera.targetTexture = target;
            foreach (var shot in data.views)
            {
                var eye = MuseumData.Position(shot.eye);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(MuseumData.Position(shot.target) - eye));
                MuseumGame.UpdateLights(lights.transform, data, eye);
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                File.WriteAllBytes(Path.Combine(directory, "unity-" + shot.name + ".png"), pixels.EncodeToPNG());
            }
        }
        finally
        {
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.targetTexture = priorTarget;
            RenderTexture.active = priorActive;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
            UnityEngine.Object.DestroyImmediate(lights);
        }
    }

    static void Save(Scene scene, string path)
    {
        if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Unable to save " + path);
    }

    static GameObject Import(string name)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(name + ".glb"));
        instance.name = name;
        var rotate = Quaternion.Euler(0, 180, 0);
        instance.transform.SetPositionAndRotation(rotate * instance.transform.position, rotate * instance.transform.rotation);
        return instance;
    }

    static Camera CreateCamera()
    {
        var obj = new GameObject("Main Camera") { tag = "MainCamera" };
        var camera = obj.AddComponent<Camera>();
        obj.AddComponent<AudioListener>();
        camera.fieldOfView = 70;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 300;
        camera.allowHDR = true;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        return camera;
    }

    static void CreateLighting()
    {
        var root = new GameObject("Museum Lighting");
        var sun = root.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color32(255,179,107,255);
        sun.intensity = 2.1f;
        sun.shadows = LightShadows.Soft;
        root.transform.rotation = Quaternion.LookRotation(new Vector3(30,-14,40));

        var sky = GetMaterial("MuseumSky", "Skybox/Panoramic");
        sky.SetTexture("_MainTex", Load<Texture2D>("sky.png"));
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color32(191, 161, 130, 255);
        RenderSettings.ambientEquatorColor = new Color32(134, 118, 103, 255);
        RenderSettings.ambientGroundColor = new Color32(102, 85, 62, 255);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color32(233,180,131,255);
        RenderSettings.fogStartDistance = 35;
        RenderSettings.fogEndDistance = 140;

        var volume = root.AddComponent<Volume>();
        volume.isGlobal = true;
        const string path = Generated + "MuseumVolume.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (!profile)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);
            AssetDatabase.AddObjectToAsset(tonemapping, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }
        volume.sharedProfile = profile;
    }

    static Material GetMaterial(string name, string shader)
    {
        var path = Generated + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find(shader));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static T Load<T>(string path) where T : UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(Generated + path) is { } asset
            ? asset : throw new FileNotFoundException("Import required asset first", Generated + path);

    static Transform Find(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);
}

