using UnityEngine;

// Warm tint where the sun reaches and cool tint in shade, on every block and cliff material.
// White leaves a colour unchanged. Updates in edit mode, so it can be tuned without Play.
[ExecuteAlways]
public class SunTint : MonoBehaviour
{
    private static readonly int LightId = Shader.PropertyToID("_SunTintLight");
    private static readonly int ShadeId = Shader.PropertyToID("_SunTintShade");
    private static readonly int StrengthId = Shader.PropertyToID("_SunTintStrength");

    [SerializeField, ColorUsage(false, true)] private Color lightTint = new Color(1f, 0.92f, 0.78f);
    [SerializeField] private Color shadeTint = new Color(0.82f, 0.76f, 1f);
    [SerializeField, Range(0f, 1f)] private float strength = 0.5f;

    private void OnEnable() => Apply();
    private void OnDisable() => Shader.SetGlobalFloat(StrengthId, 0f);

    private void OnValidate()
    {
        if (isActiveAndEnabled) Apply();
    }

    private void Apply()
    {
        // shader colours are linear, the Inspector's are not
        Shader.SetGlobalVector(LightId, lightTint.linear);
        Shader.SetGlobalVector(ShadeId, shadeTint.linear);
        Shader.SetGlobalFloat(StrengthId, strength);
    }
}
