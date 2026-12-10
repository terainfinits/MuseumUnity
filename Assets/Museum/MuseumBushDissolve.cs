using UnityEngine;

/// <summary>
/// A walk-through shrub: when the player pushes into it, it dissolves away (Shader Graph
/// "Museum/MuseumFoliageDissolve": noise alpha-clip with a glowing edge) while a burst of leaves
/// flies off; after <see cref="regrowDelay"/> seconds it grows back (dissolve reversed + scale pop).
/// Per-bush state goes through a MaterialPropertyBlock so all bushes share one material.
/// </summary>
public sealed class MuseumBushDissolve : MonoBehaviour
{
    public Renderer[] parts;
    public ParticleSystem leafBurst;
    public AudioClip rustle;
    public float triggerRadius = 0.75f;
    public float dissolveTime = 0.7f;
    public float regrowDelay = 8f;
    public float regrowTime = 1.6f;

    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
    enum State { Idle, Dissolving, Gone, Growing }
    State state;
    float t;
    MaterialPropertyBlock block;
    MuseumGame game;
    Vector3 baseScale;

    void Start()
    {
        block = new MaterialPropertyBlock();
        game = FindAnyObjectByType<MuseumGame>();
        baseScale = transform.localScale;
        SetDissolve(0f);
    }

    void Update()
    {
        switch (state)
        {
            case State.Idle:
                if (game && game.isActiveAndEnabled)
                {
                    var p = game.PlayerPosition; var c = transform.position;
                    float dx = p.x - c.x, dz = p.z - c.z;
                    if (dx * dx + dz * dz < triggerRadius * triggerRadius) Break(new Vector3(p.x, c.y, p.z));
                }
                break;
            case State.Dissolving:
                t += Time.deltaTime / dissolveTime;
                SetDissolve(Mathf.SmoothStep(0f, 1f, t));
                if (t >= 1f) { state = State.Gone; t = 0f; SetVisible(false); }
                break;
            case State.Gone:
                t += Time.deltaTime;
                if (t >= regrowDelay) { state = State.Growing; t = 0f; SetVisible(true); }
                break;
            case State.Growing:
                t += Time.deltaTime / regrowTime;
                float k = Mathf.Clamp01(t);
                SetDissolve(1f - k);
                transform.localScale = baseScale * Mathf.Lerp(0.6f, 1f, 1f - (1f - k) * (1f - k));
                if (t >= 1f) { state = State.Idle; transform.localScale = baseScale; SetDissolve(0f); }
                break;
        }
    }

    public void Break(Vector3 from)
    {
        if (state != State.Idle) return;
        state = State.Dissolving; t = 0f;
        if (leafBurst)
        {
            leafBurst.transform.position = transform.position + Vector3.up * 0.3f;
            var away = transform.position - from; away.y = 0;
            leafBurst.transform.rotation = away.sqrMagnitude > 0.001f ? Quaternion.LookRotation(away.normalized + Vector3.up * 0.6f) : Quaternion.identity;
            leafBurst.Emit(36);
        }
        if (rustle) AudioSource.PlayClipAtPoint(rustle, transform.position, 0.8f);
    }

    void SetDissolve(float v)
    {
        foreach (var r in parts)
        {
            if (!r) continue;
            r.GetPropertyBlock(block);
            block.SetFloat(DissolveId, v);
            r.SetPropertyBlock(block);
        }
    }

    void SetVisible(bool v) { foreach (var r in parts) if (r) r.enabled = v; }
}
