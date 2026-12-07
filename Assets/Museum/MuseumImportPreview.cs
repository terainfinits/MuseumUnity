using UnityEngine;

public sealed class MuseumImportPreview : MonoBehaviour
{
    void Update() => transform.Rotate(0, 50 * Time.deltaTime, 0, Space.Self);
}

