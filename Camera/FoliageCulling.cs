using UnityEngine;

// Stops the camera drawing anything on the Foliage layer beyond a set distance.
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class FoliageCulling : MonoBehaviour
{
    [SerializeField, Min(0f)] private float distance = 200f; // 0 = never cull

    private void OnEnable() => Apply(distance);
    private void OnDisable() => Apply(0f);
    private void OnValidate() { if (isActiveAndEnabled) Apply(distance); }

    private void Apply(float cullDistance)
    {
        int layer = LayerMask.NameToLayer("Foliage");
        if (layer < 0) return;

        Camera cam = GetComponent<Camera>();
        float[] distances = new float[32]; // one per layer, 0 = the camera's far plane
        distances[layer] = cullDistance;
        cam.layerCullDistances = distances;
    }
}
