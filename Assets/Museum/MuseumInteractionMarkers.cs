using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Floating diamond markers above every interactive exhibit, rendered with the
/// "Museum/MuseumPulse" Shader Graph (emission pulse + fresnel rim).
/// The shader is tied to interaction: once an exhibit is recorded (or a painting found),
/// its marker switches to a calm green pulse through a MaterialPropertyBlock, so all markers
/// keep sharing one material (one shader variant, SRP-batcher friendly).
/// </summary>
public sealed class MuseumInteractionMarkers : MonoBehaviour
{
    public Material markerMaterial;
    public float heightAboveTarget = 0.35f;
    public float size = 0.13f;
    public float spinSpeed = 55f;
    public float bobHeight = 0.05f;

    [Header("State after the exhibit is recorded")]
    [ColorUsage(true, true)] public Color doneEmission = new Color(0.25f, 1f, 0.5f) * 1.3f;
    public float donePulseSpeed = 0.8f;
    public float donePulseMax = 0.7f;

    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    static readonly int SpeedId = Shader.PropertyToID("_PulseSpeed");
    static readonly int MaxId = Shader.PropertyToID("_PulseMax");

    readonly Dictionary<string, Transform> markers = new();
    readonly List<(Transform t, Vector3 basePos, float phase)> animated = new();
    MaterialPropertyBlock block;

    void Start()
    {
        block = new MaterialPropertyBlock();
        var mesh = BuildOctahedron();
        foreach (var target in FindObjectsByType<MuseumTarget>(FindObjectsInactive.Exclude))
        {
            if (string.IsNullOrEmpty(target.id) || markers.ContainsKey(target.id)) continue;
            var col = target.GetComponent<Collider>();
            var b = col ? col.bounds : new Bounds(target.transform.position, Vector3.one * 0.5f);
            var go = new GameObject("Penanda " + target.id);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(b.center.x, b.max.y + heightAboveTarget, b.center.z);
            go.transform.localScale = new Vector3(size, size * 1.6f, size);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = markerMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            markers[target.id] = go.transform;
            animated.Add((go.transform, go.transform.position, Random.value * 6.28f));
        }
        var game = FindAnyObjectByType<MuseumGame>();
        if (game) game.ItemInspected += (id, _) => MarkDone(id);
    }

    void Update()
    {
        float t = Time.time;
        foreach (var (tr, basePos, phase) in animated)
        {
            tr.position = basePos + Vector3.up * (Mathf.Sin(t * 1.6f + phase) * bobHeight);
            tr.rotation = Quaternion.Euler(0, t * spinSpeed + phase * 57f, 0);
        }
    }

    public void MarkDone(string id)
    {
        if (!markers.TryGetValue(id, out var tr)) return;
        tr.localScale = new Vector3(size * 0.72f, size * 1.15f, size * 0.72f);
        var r = tr.GetComponent<Renderer>();
        r.GetPropertyBlock(block);
        block.SetColor(EmissionId, doneEmission);
        block.SetFloat(SpeedId, donePulseSpeed);
        block.SetFloat(MaxId, donePulseMax);
        r.SetPropertyBlock(block);
    }

    static Mesh BuildOctahedron()
    {
        // flat-shaded octahedron (diamond): 8 faces, separate vertices per face for hard normals
        Vector3[] p = { Vector3.up * 0.5f, Vector3.down * 0.5f, new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 0, 0), new Vector3(0, 0, 0.5f), new Vector3(0, 0, -0.5f) };
        int[,] f = { { 0, 4, 2 }, { 0, 2, 5 }, { 0, 5, 3 }, { 0, 3, 4 }, { 1, 2, 4 }, { 1, 5, 2 }, { 1, 3, 5 }, { 1, 4, 3 } };
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i < 8; i++) for (int j = 0; j < 3; j++) { tri.Add(v.Count); v.Add(p[f[i, j]]); }
        var m = new Mesh { name = "MarkerDiamond" };
        m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }
}
