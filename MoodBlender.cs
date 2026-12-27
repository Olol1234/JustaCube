using UnityEngine;

// Mixes the base mood with every zone around the target, then applies it to sun, ambient, fog and sky.
public class MoodBlender : MonoBehaviour
{
    [SerializeField] private Mood baseMood;
    [SerializeField] private Transform target; // empty = the object tagged Player
    [SerializeField] private Light sun;        // empty = the scene's sun

    private static readonly int ZenithId = Shader.PropertyToID("_Zenith");
    private static readonly int HorizonId = Shader.PropertyToID("_Horizon");
    private static readonly int CloudColorId = Shader.PropertyToID("_CloudColor");
    private static readonly int CloudAmountId = Shader.PropertyToID("_CloudAmount");

    private Material originalSky;
    private Material skyCopy;

    private void OnEnable()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }
        if (sun == null) sun = RenderSettings.sun;

        // change a copy, so playing never alters the sky asset
        originalSky = RenderSettings.skybox;
        if (originalSky != null)
        {
            skyCopy = new Material(originalSky);
            RenderSettings.skybox = skyCopy;
        }
    }

    private void OnDisable()
    {
        if (skyCopy == null) return;
        RenderSettings.skybox = originalSky;
        Destroy(skyCopy);
    }

    private void LateUpdate()
    {
        if (baseMood == null || target == null) return;
        Apply(Blend(target.position));
    }

    // Weighted average of the zones, so their order doesn't matter. The base fills any strength left.
    private MoodValues Blend(Vector3 position)
    {
        MoodValues mix = baseMood.values;
        float total = 0f;

        foreach (MoodZone zone in MoodZone.All)
        {
            if (zone.Mood == null) continue;
            float strength = zone.StrengthAt(position);
            if (strength <= 0f) continue;

            total += strength;
            mix = MoodValues.Lerp(mix, zone.Mood.values, strength / total);
        }

        return MoodValues.Lerp(baseMood.values, mix, Mathf.Clamp01(total));
    }

    private void Apply(MoodValues mood)
    {
        if (sun != null)
        {
            sun.color = mood.sunColor;
            sun.intensity = mood.sunIntensity;
        }

        RenderSettings.ambientSkyColor = mood.ambientSky;
        RenderSettings.ambientEquatorColor = mood.ambientEquator;
        RenderSettings.ambientGroundColor = mood.ambientGround;

        RenderSettings.fogColor = mood.fogColor;
        RenderSettings.fogStartDistance = mood.fogStart;
        RenderSettings.fogEndDistance = mood.fogEnd;

        if (skyCopy == null) return;
        skyCopy.SetColor(ZenithId, mood.skyZenith);
        skyCopy.SetColor(HorizonId, mood.skyHorizon);
        skyCopy.SetColor(CloudColorId, mood.cloudColor);
        skyCopy.SetFloat(CloudAmountId, mood.cloudAmount);
    }
}
