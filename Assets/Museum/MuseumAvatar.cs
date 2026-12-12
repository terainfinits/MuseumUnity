using UnityEngine;

public sealed class MuseumAvatar : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("Grounded");

    MuseumCharacterRig rig;
    Animator humanoidAnimator;
    Renderer[] humanoidRenderers;
    float facingYaw;
    bool initialized;

    public static MuseumAvatar Create(Transform parent, Vector3 eyePosition, float initialYaw)
    {
        var obj = new GameObject("Player Avatar");
        if (parent) obj.transform.SetParent(parent, false);
        var avatar = obj.AddComponent<MuseumAvatar>();
        avatar.Initialize(eyePosition, initialYaw);
        return avatar;
    }

    public void Initialize(Vector3 eyePosition, float initialYaw)
    {
        if (initialized) return;
        initialized = true;
        facingYaw = initialYaw;
        humanoidAnimator = GetComponentInChildren<Animator>(true);
        if (humanoidAnimator != null)
        {
            humanoidAnimator.applyRootMotion = false;
            humanoidRenderers = humanoidAnimator.GetComponentsInChildren<Renderer>(true);
        }
        else
        {
            rig = GetComponentInChildren<MuseumCharacterRig>(true);
            if (rig) rig.BindExistingRig();
            else rig = MuseumCharacterRig.Create(transform, "AvatarRig", MuseumCharacterRig.Appearance.PlayerDefault);
        }
        transform.SetPositionAndRotation(new Vector3(eyePosition.x, eyePosition.y - 1.6f, eyePosition.z), Quaternion.Euler(0, facingYaw, 0));
    }

    public void UpdatePose(Vector3 eyePosition, Vector3 horizontalDelta, bool grounded, bool running, float cameraYaw, float dt)
    {
        if (!initialized) Initialize(eyePosition, cameraYaw);

        float horizDist = new Vector2(horizontalDelta.x, horizontalDelta.z).magnitude;
        float speed = dt > 0.0001f ? horizDist / dt : 0f;

        if (horizDist > 0.0005f)
        {
            float moveYaw = Mathf.Atan2(horizontalDelta.x, horizontalDelta.z) * Mathf.Rad2Deg;
            facingYaw = Mathf.LerpAngle(facingYaw, moveYaw, Mathf.Min(1f, dt * 12f));
        }

        transform.SetPositionAndRotation(
            new Vector3(eyePosition.x, eyePosition.y - 1.6f, eyePosition.z),
            Quaternion.Euler(0, facingYaw, 0));

        if (humanoidAnimator != null)
        {
            float normSpeed = speed < 0.08f ? 0f : (running ? 1f : 0.5f);
            humanoidAnimator.SetFloat(SpeedHash, normSpeed, 0.10f, Mathf.Max(dt, 0.001f));
            humanoidAnimator.SetBool(GroundedHash, grounded);
        }
        else if (rig != null)
        {
            rig.AnimateLocomotion(speed, running, grounded, dt);
        }
    }

    public void SetVisible(bool visible)
    {
        if (humanoidRenderers != null)
        {
            foreach (var r in humanoidRenderers)
                if (r) r.enabled = visible;
        }
        else if (rig)
        {
            rig.SetVisible(visible);
        }
    }
}
