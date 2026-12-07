using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class MuseumCharacterRig : MonoBehaviour
{
    [Serializable]
    public struct Appearance
    {
        public Color shirtColor;
        public Color accentColor;
        public Color pantsColor;
        public Color skinColor;
        public Color hairColor;
        public Color shoeColor;
        public float heightScale;
        public bool hasBackpack;

        public static Appearance PlayerDefault => new()
        {
            shirtColor = new Color32(48, 86, 118, 255),
            accentColor = new Color32(214, 168, 92, 255),
            pantsColor = new Color32(46, 48, 56, 255),
            skinColor = new Color32(214, 169, 134, 255),
            hairColor = new Color32(34, 28, 25, 255),
            shoeColor = new Color32(58, 44, 36, 255),
            heightScale = 1.0f,
            hasBackpack = true
        };
    }

    Transform hips, torso, headPivot, leftArm, rightArm, leftLeg, rightLeg;
    Renderer[] renderers = Array.Empty<Renderer>();
    float walkPhase;
    float idlePhase;
    bool built;

    public static MuseumCharacterRig Create(Transform parent, string objectName, Appearance appearance)
    {
        var root = new GameObject(objectName);
        if (parent) root.transform.SetParent(parent, false);
        var rig = root.AddComponent<MuseumCharacterRig>();
        rig.Build(appearance);
        return rig;
    }

    public void Build(Appearance appearance)
    {
        if (built) return;
        if (BindExistingRig()) return;
        built = true;

        float scale = appearance.heightScale > 0.2f ? appearance.heightScale : 1f;
        transform.localScale = Vector3.one * scale;

        var shirtMat = MakeMaterial(appearance.shirtColor, 0.25f);
        var accentMat = MakeMaterial(appearance.accentColor, 0.3f);
        var pantsMat = MakeMaterial(appearance.pantsColor, 0.2f);
        var skinMat = MakeMaterial(appearance.skinColor, 0.2f);
        var hairMat = MakeMaterial(appearance.hairColor, 0.18f);
        var shoeMat = MakeMaterial(appearance.shoeColor, 0.25f);
        var eyeMat = MakeMaterial(new Color32(24, 24, 28, 255), 0.5f);

        hips = Pivot(transform, "Hips", new Vector3(0, 0.84f, 0));

        // Pelvis / belt
        Part(hips, "Pelvis", PrimitiveType.Cube, new Vector3(0, 0.02f, 0), new Vector3(0.34f, 0.14f, 0.2f), pantsMat);
        Part(hips, "Belt", PrimitiveType.Cube, new Vector3(0, 0.08f, 0), new Vector3(0.355f, 0.045f, 0.215f), accentMat);

        // Torso
        torso = Pivot(hips, "Torso", new Vector3(0, 0.09f, 0));
        Part(torso, "Chest", PrimitiveType.Cube, new Vector3(0, 0.24f, 0), new Vector3(0.38f, 0.46f, 0.22f), shirtMat);
        Part(torso, "Collar", PrimitiveType.Cube, new Vector3(0, 0.46f, 0.01f), new Vector3(0.22f, 0.06f, 0.19f), accentMat);

        if (appearance.hasBackpack)
        {
            Part(torso, "Backpack", PrimitiveType.Cube, new Vector3(0, 0.25f, -0.16f), new Vector3(0.27f, 0.34f, 0.12f), shoeMat);
            Part(torso, "BackpackPocket", PrimitiveType.Cube, new Vector3(0, 0.16f, -0.225f), new Vector3(0.21f, 0.14f, 0.04f), accentMat);
        }

        // Neck & Head
        headPivot = Pivot(torso, "HeadPivot", new Vector3(0, 0.49f, 0));
        Part(headPivot, "Neck", PrimitiveType.Cylinder, new Vector3(0, 0.045f, 0), new Vector3(0.11f, 0.055f, 0.11f), skinMat);
        Part(headPivot, "Head", PrimitiveType.Cube, new Vector3(0, 0.21f, 0), new Vector3(0.25f, 0.27f, 0.25f), skinMat);
        // Hair cap + back hair
        // z -0.006 (not -0.01): front face sits 4 mm ahead of the head's front face instead of exactly on it, which z-fought
        Part(headPivot, "HairTop", PrimitiveType.Cube, new Vector3(0, 0.335f, -0.006f), new Vector3(0.268f, 0.085f, 0.27f), hairMat);
        Part(headPivot, "HairBack", PrimitiveType.Cube, new Vector3(0, 0.23f, -0.115f), new Vector3(0.265f, 0.19f, 0.055f), hairMat);
        // Eyes
        Part(headPivot, "EyeL", PrimitiveType.Cube, new Vector3(-0.055f, 0.22f, 0.126f), new Vector3(0.032f, 0.032f, 0.014f), eyeMat);
        Part(headPivot, "EyeR", PrimitiveType.Cube, new Vector3(0.055f, 0.22f, 0.126f), new Vector3(0.032f, 0.032f, 0.014f), eyeMat);

        // Arms
        leftArm = Pivot(torso, "LeftArm", new Vector3(-0.245f, 0.42f, 0));
        BuildArm(leftArm, shirtMat, skinMat);
        rightArm = Pivot(torso, "RightArm", new Vector3(0.245f, 0.42f, 0));
        BuildArm(rightArm, shirtMat, skinMat);

        // Legs
        leftLeg = Pivot(hips, "LeftLeg", new Vector3(-0.095f, -0.02f, 0));
        BuildLeg(leftLeg, pantsMat, shoeMat);
        rightLeg = Pivot(hips, "RightLeg", new Vector3(0.095f, -0.02f, 0));
        BuildLeg(rightLeg, pantsMat, shoeMat);

        renderers = GetComponentsInChildren<Renderer>(true);
    }

    public bool BindExistingRig()
    {
        hips = transform.Find("Hips");
        if (!hips) return false;
        torso = hips.Find("Torso");
        headPivot = torso ? torso.Find("HeadPivot") : null;
        leftArm = torso ? torso.Find("LeftArm") : null;
        rightArm = torso ? torso.Find("RightArm") : null;
        leftLeg = hips.Find("LeftLeg");
        rightLeg = hips.Find("RightLeg");
        renderers = GetComponentsInChildren<Renderer>(true);
        built = hips && torso && headPivot && leftArm && rightArm && leftLeg && rightLeg;
        return built;
    }

    static void BuildArm(Transform pivot, Material shirtMat, Material skinMat)
    {
        Part(pivot, "UpperArm", PrimitiveType.Cube, new Vector3(0, -0.13f, 0), new Vector3(0.11f, 0.28f, 0.11f), shirtMat);
        Part(pivot, "Forearm", PrimitiveType.Cube, new Vector3(0, -0.37f, 0), new Vector3(0.095f, 0.24f, 0.095f), skinMat);
        Part(pivot, "Hand", PrimitiveType.Cube, new Vector3(0, -0.51f, 0), new Vector3(0.085f, 0.085f, 0.085f), skinMat);
    }

    static void BuildLeg(Transform pivot, Material pantsMat, Material shoeMat)
    {
        Part(pivot, "Leg", PrimitiveType.Cube, new Vector3(0, -0.37f, 0), new Vector3(0.13f, 0.72f, 0.14f), pantsMat);
        Part(pivot, "Shoe", PrimitiveType.Cube, new Vector3(0, -0.765f, 0.035f), new Vector3(0.135f, 0.09f, 0.23f), shoeMat);
    }

    static Transform Pivot(Transform parent, string name, Vector3 localPos)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        return obj.transform;
    }

    static void Part(Transform parent, string name, PrimitiveType primitive, Vector3 localPos, Vector3 localScale, Material material)
    {
        var obj = GameObject.CreatePrimitive(primitive);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        var col = obj.GetComponent<Collider>();
        if (col)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }
        var renderer = obj.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    static Material MakeMaterial(Color color, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    public void SetVisible(bool visible)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i]) renderers[i].enabled = visible;
        }
    }

    public void AnimateLocomotion(float horizontalSpeed, bool isRunning, bool isGrounded, float dt)
    {
        if (!built) return;
        idlePhase += dt * 1.8f;

        if (!isGrounded)
        {
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0, 0.87f, 0), dt * 10f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(8f, 0, 0), dt * 10f);
            leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.Euler(-22f, 0, 0), dt * 10f);
            rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.Euler(18f, 0, 0), dt * 10f);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(-35f, 0, -14f), dt * 10f);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-35f, 0, 14f), dt * 10f);
            return;
        }

        float moveFactor = Mathf.Clamp01(horizontalSpeed / 3.0f);
        if (moveFactor > 0.04f)
        {
            float freq = isRunning ? 10.5f : 7.2f;
            walkPhase += dt * freq;
            float swing = Mathf.Sin(walkPhase) * (isRunning ? 40f : 26f) * moveFactor;
            float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * (isRunning ? 0.045f : 0.024f) * moveFactor;

            hips.localPosition = new Vector3(0, 0.84f + bob, 0);
            torso.localRotation = Quaternion.Euler(isRunning ? 7f : 3f, Mathf.Sin(walkPhase) * 3.5f * moveFactor, 0);
            leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
            leftArm.localRotation = Quaternion.Euler(-swing * 0.85f, 0, -4f);
            rightArm.localRotation = Quaternion.Euler(swing * 0.85f, 0, 4f);
            headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.identity, dt * 8f);
        }
        else
        {
            float breath = Mathf.Sin(idlePhase) * 0.008f;
            float armIdle = Mathf.Sin(idlePhase * 0.7f) * 2.5f;
            hips.localPosition = Vector3.Lerp(hips.localPosition, new Vector3(0, 0.84f + breath, 0), dt * 8f);
            torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.identity, dt * 8f);
            leftLeg.localRotation = Quaternion.Slerp(leftLeg.localRotation, Quaternion.identity, dt * 10f);
            rightLeg.localRotation = Quaternion.Slerp(rightLeg.localRotation, Quaternion.identity, dt * 10f);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(armIdle, 0, -3f), dt * 8f);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-armIdle, 0, 3f), dt * 8f);
            headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.Euler(0, Mathf.Sin(idlePhase * 0.45f) * 6f, 0), dt * 4f);
        }
    }

    public void AnimateSeated(float dt)
    {
        if (!built) return;
        idlePhase += dt * 1.4f;
        hips.localPosition = new Vector3(0, 0.56f, 0.02f);
        torso.localRotation = Quaternion.Euler(-4f, 0, 0);
        leftLeg.localRotation = Quaternion.Euler(-84f, 0, 0);
        rightLeg.localRotation = Quaternion.Euler(-84f, 0, 0);
        leftArm.localRotation = Quaternion.Euler(-22f, 0, -6f);
        rightArm.localRotation = Quaternion.Euler(-22f, 0, 6f);
        headPivot.localRotation = Quaternion.Euler(0, Mathf.Sin(idlePhase * 0.5f) * 14f, 0);
    }
}
