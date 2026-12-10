using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for world objects the player can use with E while walking (garden lamps, …).
/// MuseumGame asks for the nearest one in range that the player is roughly facing and shows its prompt.
/// </summary>
public abstract class MuseumInteractable : MonoBehaviour
{
    static readonly List<MuseumInteractable> all = new();

    [Tooltip("Horizontal distance from the interaction point within which E works")]
    public float range = 1.7f;

    /// <summary>Point the distance is measured from (defaults to this transform).</summary>
    public virtual Vector3 InteractionPoint => transform.position;
    public abstract string PromptText { get; }
    public abstract void Interact();

    protected virtual void OnEnable() => all.Add(this);
    protected virtual void OnDisable() => all.Remove(this);

    /// <summary>Nearest interactable within range of the player, preferring the one in front.</summary>
    public static MuseumInteractable Nearest(Vector3 player, Vector3 forward)
    {
        MuseumInteractable best = null; float bestScore = float.MaxValue;
        forward.y = 0; forward.Normalize();
        foreach (var it in all)
        {
            var d = it.InteractionPoint - player; d.y = 0;
            float dist = d.magnitude;
            if (dist > it.range) continue;
            float facing = dist > 0.01f ? Vector3.Dot(d / dist, forward) : 1f;
            if (facing < -0.2f) continue; // behind the player
            float score = dist * (1.5f - facing);
            if (score < bestScore) { bestScore = score; best = it; }
        }
        return best;
    }
}
