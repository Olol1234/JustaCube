using UnityEngine;

// Keeps the sun in one direction from the camera, so it never gets closer or farther.
// Runs after the camera scripts, so it uses this frame's camera position.
[ExecuteAlways]
[DefaultExecutionOrder(100)]
public class SkySun : MonoBehaviour
{
    private static readonly int GlowId = Shader.PropertyToID("_GlowDir");
    private static readonly int CloudColorId = Shader.PropertyToID("_CloudColor");
    private static readonly int CloudAmountId = Shader.PropertyToID("_CloudAmount");
    private static readonly int CloudHeightId = Shader.PropertyToID("_CloudHeight");
    private static readonly int CloudScaleId = Shader.PropertyToID("_CloudScale");
    private static readonly int CloudSpeedId = Shader.PropertyToID("_CloudSpeed");
    private static readonly int CloudThicknessId = Shader.PropertyToID("_CloudThickness");
    private static readonly int CloudShadowId = Shader.PropertyToID("_CloudShadow");
    private static readonly int CloudSunDirId = Shader.PropertyToID("_CloudSunDir");

    [SerializeField] private Transform cam; // empty = the main camera

    [Header("Place in the sky")]
    [SerializeField] private float azimuth = 18f;   // degrees clockwise from north (+Z)
    [SerializeField] private float elevation = 13f; // degrees above the horizon
    [SerializeField, Min(1f)] private float distance = 3400f;
    [SerializeField, Min(0.01f)] private float size = 45f; // scale of the whole sun

    [Header("Clouds over the world")]
    [SerializeField, Range(0f, 1f)] private float cloudShadow = 0.6f; // shadows and ray fading, 0 = off

    // a negative X angle tips "forward" upward
    private Vector3 Direction => Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward;

    private void Start()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
    }

    private void OnEnable() => ShareClouds();

    private void OnDisable() => Shader.SetGlobalFloat(CloudShadowId, 0f);

    private void LateUpdate()
    {
        ShareClouds(); // after MoodBlender, which changes the sky's cloud colour and amount
        if (!Application.isPlaying || cam == null) return; // the sun only moves in Play mode

        Vector3 direction = Direction;

        transform.position = cam.position + direction * distance;
        transform.localScale = Vector3.one * size; // every frame, so it can be tuned in Play mode

        // the sky's glow sits behind the sun (w = 1 tells the shader to use it)
        Material sky = RenderSettings.skybox;
        if (sky != null) sky.SetVector(GlowId, new Vector4(direction.x, direction.y, direction.z, 1f));
    }

    // The sun, ground and rays all read the sky's clouds, so they need the same values.
    private void ShareClouds()
    {
        Material sky = RenderSettings.skybox;
        if (sky == null || !sky.HasProperty(CloudScaleId)) return;

        // a global vector isn't colour converted, so convert here
        Shader.SetGlobalVector(CloudColorId, sky.GetColor(CloudColorId).linear);
        Shader.SetGlobalFloat(CloudAmountId, sky.GetFloat(CloudAmountId));
        Shader.SetGlobalFloat(CloudHeightId, sky.GetFloat(CloudHeightId));
        Shader.SetGlobalFloat(CloudScaleId, sky.GetFloat(CloudScaleId));
        Shader.SetGlobalFloat(CloudSpeedId, sky.GetFloat(CloudSpeedId));
        Shader.SetGlobalFloat(CloudThicknessId, sky.GetFloat(CloudThicknessId));
        Shader.SetGlobalFloat(CloudShadowId, cloudShadow);
        Shader.SetGlobalVector(CloudSunDirId, Direction);
    }
}
