using UnityEngine;

// Keeps the sun in one direction from the camera, so it never gets closer or farther.
// Runs after the camera scripts, so it uses this frame's camera position.
[DefaultExecutionOrder(100)]
public class SkySun : MonoBehaviour
{
    private static readonly int GlowId = Shader.PropertyToID("_GlowDir");

    [SerializeField] private Transform cam; // empty = the main camera

    [Header("Place in the sky")]
    [SerializeField] private float azimuth = 18f;   // degrees clockwise from north (+Z)
    [SerializeField] private float elevation = 13f; // degrees above the horizon
    [SerializeField, Min(1f)] private float distance = 3400f;
    [SerializeField, Min(0.01f)] private float size = 45f; // scale of the whole sun

    private void Start()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        // a negative X angle tips "forward" upward
        Vector3 direction = Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward;

        transform.position = cam.position + direction * distance;
        transform.localScale = Vector3.one * size; // every frame, so it can be tuned in Play mode

        // the sky's glow sits behind the sun (w = 1 tells the shader to use it)
        Material sky = RenderSettings.skybox;
        if (sky != null) sky.SetVector(GlowId, new Vector4(direction.x, direction.y, direction.z, 1f));
    }
}
