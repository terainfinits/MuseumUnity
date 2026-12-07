using UnityEngine;

public sealed class MuseumAmbientAudio : MonoBehaviour
{
    void Start()
    {
        CreateParkLeaves("Daun sore barat", new Vector3(-14f, 4.2f, -22f), new Vector3(16f, 2.5f, 18f));
        CreateParkLeaves("Daun sore timur", new Vector3(14f, 4.2f, -22f), new Vector3(16f, 2.5f, 18f));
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
