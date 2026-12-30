using System.Collections.Generic;
using UnityEngine;

// A round area that has a mood: full inside innerRadius, fading to nothing at outerRadius.
[ExecuteAlways]
public class MoodZone : MonoBehaviour
{
    [SerializeField] private Mood mood;
    [SerializeField, Min(0f)] private float innerRadius = 100f;
    [SerializeField, Min(0f)] private float outerRadius = 250f;

    [Header("Look of the place (seen from anywhere)")]
    [SerializeField, Min(0f)] private float lookRadius = 270f;
    [SerializeField, Min(1f)] private float lookFade = 130f;

    [Header("Sun over this place (inside the look circle)")]
    [SerializeField, Range(0f, 1f)] private float sunlight = 1f; // 1 = normal, 0 = dead, no rays

    // every enabled zone, so the blender doesn't need them wired by hand
    private static readonly List<MoodZone> zones = new List<MoodZone>();
    public static IReadOnlyList<MoodZone> All => zones;
    public static int Version { get; private set; } // goes up when a zone changes

    public Mood Mood => mood;
    public float LookRadius => lookRadius;
    public float LookFade => lookFade;
    public float Sunlight => sunlight;

    private void OnEnable()
    {
        zones.Add(this);
        Version++;
    }

    private void OnDisable()
    {
        zones.Remove(this);
        Version++;
    }

    // the weakest sun over this spot, 1 outside every zone. Height is ignored.
    public static float SunlightAt(Vector3 position)
    {
        float light = 1f;
        foreach (MoodZone zone in zones)
        {
            Vector3 offset = position - zone.transform.position;
            offset.y = 0f;
            float inside = Mathf.Clamp01(1f - (offset.magnitude - zone.lookRadius) / zone.lookFade);
            light = Mathf.Min(light, Mathf.Lerp(1f, zone.sunlight, Mathf.SmoothStep(0f, 1f, inside)));
        }
        return light;
    }

    // 0 = no effect, 1 = fully this mood. Height is ignored.
    public float StrengthAt(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        offset.y = 0f;
        float t = Mathf.InverseLerp(outerRadius, innerRadius, offset.magnitude);
        return Mathf.SmoothStep(0f, 1f, t);
    }

    private void OnValidate()
    {
        outerRadius = Mathf.Max(outerRadius, innerRadius + 1f);
        Version++;
    }

    private void OnDrawGizmos()
    {
        DrawCircle(innerRadius, Color.yellow);
        DrawCircle(outerRadius, Color.gray);
        DrawCircle(lookRadius, Color.magenta);
    }

    private void DrawCircle(float radius, Color color)
    {
        const int Steps = 64;
        Gizmos.color = color;
        Vector3 previous = transform.position + Vector3.forward * radius;
        for (int i = 1; i <= Steps; i++)
        {
            float angle = i * Mathf.PI * 2f / Steps;
            Vector3 next = transform.position + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}
