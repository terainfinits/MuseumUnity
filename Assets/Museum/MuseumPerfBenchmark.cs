using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Repeatable performance measurement for the optimisation report.
/// Press F9 in Play mode (or call Run): the main camera visits fixed viewpoints, waits for the scene
/// to settle, then averages rendering statistics over a number of frames:
/// batches, SetPass calls, draw calls, triangles, shadow casters, CPU render-loop time, and
/// CPU/GPU frame time (FrameTimingManager, where the platform supports it).
/// Results are written as CSV to Application.persistentDataPath and printed to the Console.
/// For the report, run it in a Development build: Editor timings include Editor overhead.
/// </summary>
public sealed class MuseumPerfBenchmark : MonoBehaviour
{
    [Serializable]
    public struct View { public string name; public Vector3 position; public Vector3 lookAt; }

    public View[] views =
    {
        new View { name = "Taman depan", position = new Vector3(0f, 1.7f, -24f), lookAt = new Vector3(0f, 3f, -6f) },
        new View { name = "Lobi", position = new Vector3(-3.5f, 1.7f, -5.5f), lookAt = new Vector3(2f, 1.4f, 2f) },
        new View { name = "Aula", position = new Vector3(-3.5f, 1.8f, 13.5f), lookAt = new Vector3(1f, 2f, 19f) },
    };
    public int warmupFrames = 40;
    public int sampleFrames = 150;
    public Key runKey = Key.F9;

    public bool Running { get; private set; }
    public string LastCsvPath { get; private set; }
    public string LastSummary { get; private set; }

    void Update()
    {
        var kb = Keyboard.current;
        if (!Running && kb != null && kb[runKey].wasPressedThisFrame) Run("run");
    }

    public void Run(string label) { if (!Running) StartCoroutine(Bench(label)); }

    IEnumerator Bench(string label)
    {
        Running = true;
        var cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
        var game = FindAnyObjectByType<MuseumGame>();
        bool gameWasEnabled = game && game.enabled;
        if (game) game.enabled = false; // stop the game from driving the camera
        var savedPos = cam.transform.position; var savedRot = cam.transform.rotation;

        var rec = new Dictionary<string, ProfilerRecorder>
        {
            ["Batches"] = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"),
            ["SetPass"] = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"),
            ["DrawCalls"] = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"),
            ["Triangles"] = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"),
            ["ShadowCasters"] = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count"),
            ["RenderLoopMs"] = ProfilerRecorder.StartNew(ProfilerCategory.Render, "RenderPipelineManager.DoRenderLoop_Internal()", 1),
        };
        var timings = new FrameTiming[1];
        var sb = new StringBuilder();
        sb.AppendLine("label,view,batches,setpass,drawcalls,triangles,shadowcasters,render_loop_ms,cpu_frame_ms,gpu_frame_ms,fps_estimate");
        var summary = new StringBuilder($"Benchmark '{label}'\n");

        foreach (var v in views)
        {
            cam.transform.position = v.position;
            cam.transform.LookAt(v.lookAt);
            for (int i = 0; i < warmupFrames; i++) yield return null;

            var sum = new Dictionary<string, double>(); foreach (var k in rec.Keys) sum[k] = 0;
            double cpu = 0, gpu = 0; int timingSamples = 0;
            for (int i = 0; i < sampleFrames; i++)
            {
                yield return null;
                foreach (var kv in rec) sum[kv.Key] += kv.Value.Valid ? kv.Value.LastValue : 0;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].cpuFrameTime > 0)
                { cpu += timings[0].cpuFrameTime; gpu += timings[0].gpuFrameTime; timingSamples++; }
            }
            double A(string k) => sum[k] / sampleFrames;
            double renderMs = A("RenderLoopMs") / 1e6; // recorder reports nanoseconds
            double cpuMs = timingSamples > 0 ? cpu / timingSamples : 0, gpuMs = timingSamples > 0 ? gpu / timingSamples : 0;
            double fps = Math.Max(cpuMs, gpuMs) > 0 ? 1000.0 / Math.Max(cpuMs, gpuMs) : 0;
            sb.AppendLine($"{label},{v.name},{A("Batches"):F0},{A("SetPass"):F0},{A("DrawCalls"):F0},{A("Triangles"):F0},{A("ShadowCasters"):F0},{renderMs:F2},{cpuMs:F2},{gpuMs:F2},{fps:F0}");
            summary.AppendLine($"  {v.name,-12} batches {A("Batches"),6:F0}  setpass {A("SetPass"),4:F0}  draw {A("DrawCalls"),6:F0}  tris {A("Triangles") / 1000,7:F0}k  shadowCasters {A("ShadowCasters"),5:F0}  render {renderMs,5:F2} ms  cpu {cpuMs,5:F2} ms  gpu {gpuMs,5:F2} ms");
        }
        foreach (var r in rec.Values) r.Dispose();

        cam.transform.SetPositionAndRotation(savedPos, savedRot);
        if (game) game.enabled = gameWasEnabled;

        var dir = Application.persistentDataPath;
        LastCsvPath = Path.Combine(dir, $"benchmark_{label}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        File.WriteAllText(LastCsvPath, sb.ToString());
        LastSummary = summary.ToString();
        Debug.Log(LastSummary + "CSV: " + LastCsvPath);
        Running = false;
    }
}
