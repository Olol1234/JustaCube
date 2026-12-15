using System.Collections.Generic;
using UnityEngine;

// Everything one ring needs, resolved by the skill. The runner never reads the skill asset.
public struct RingSpec
{
    public Vector3 normal;          // the ring's plane faces this way (a horizontal ring = up)
    public Vector3 axisA;           // any direction inside the plane (used for drawing and as a fallback)
    public Vector3 centerOffset;    // from the owner's position to the ring's centre
    public Vector3 fallbackCenter;  // used if the owner is gone when the ring starts
    public float startDelay;        // seconds before the ring appears
    public float startRadius;
    public float endRadius;
    public float speed;             // radius growth per second
    public float thickness;         // how thin the ring is, in its own plane (radially)
    public float height;            // how thick the ring is along its normal
    public float damage;
    public float knockbackStrength;
    public float knockbackStunTime;
    public Color color;
    public float lineWidth;
    public Material material;       // empty = a plain unlit one
}

// One expanding ring: a thin torus-shaped band that grows from the caster and hurts what it passes
// through. Drawn with a LineRenderer. Spawned by RingWaveData, destroys itself at the end.
public class RingWaveRunner : MonoBehaviour
{
    private const int CirclePoints = 48;
    private const float FadeInTime = 0.08f;

    // Shared by every runner: no allocating per hit test.
    private static readonly Collider[] candidateBuffer = new Collider[32];
    private static readonly Collider[] hitBuffer = new Collider[16];
    private static Material fallbackMaterial;

    private RingSpec spec;
    private GameObject source;
    private LayerMask targetMask;
    private LineRenderer line;
    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();
    private readonly Vector3[] points = new Vector3[CirclePoints];
    private readonly Vector3[] unitCircle = new Vector3[CirclePoints];

    private bool initialized;
    private bool started;
    private float delay;
    private float radius;
    private float activeTime;
    private Vector3 center;

    // Call right after creating the runner. `owner` = who cast it (never hurt).
    public void Init(RingSpec ringSpec, GameObject owner, LayerMask targets)
    {
        spec = ringSpec;
        source = owner;
        targetMask = targets;
        delay = spec.startDelay;

        for (int i = 0; i < CirclePoints; i++)
        {
            float angle = i / (float)CirclePoints * Mathf.PI * 2f;
            unitCircle[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        line = gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = CirclePoints;
        line.alignment = LineAlignment.View;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = spec.material != null ? spec.material : GetFallbackMaterial();
        line.widthMultiplier = spec.lineWidth;
        line.enabled = false;

        initialized = true;
    }

    // Stops a ring that has not appeared yet. A ring already out keeps going: it exists in the world.
    public void Cancel()
    {
        if (!initialized || started) return;
        Destroy(gameObject);
    }

    private void Update()
    {
        if (!initialized) return;

        if (!started)
        {
            delay -= Time.deltaTime;
            if (delay > 0f) return;
            Begin();
            return;
        }

        float dt = Time.deltaTime;
        activeTime += dt;

        float previous = radius;
        radius = Mathf.Min(spec.endRadius, radius + spec.speed * dt);

        SweepHits(previous, radius);
        DrawRing();

        if (radius >= spec.endRadius) Destroy(gameObject);
    }

    // The ring starts where the owner is now, at the moment of release.
    private void Begin()
    {
        started = true;
        center = source != null ? source.transform.position + spec.centerOffset : spec.fallbackCenter;
        radius = spec.startRadius;

        // Local Z = a direction in the plane, local Y = the normal: the circle is drawn in local XZ.
        transform.SetPositionAndRotation(center, Quaternion.LookRotation(spec.axisA, spec.normal));
        line.enabled = true;
        DrawRing();
    }

    private void DrawRing()
    {
        for (int i = 0; i < CirclePoints; i++)
            points[i] = unitCircle[i] * radius;
        line.SetPositions(points);

        float travelled = Mathf.InverseLerp(spec.startRadius, spec.endRadius, radius);
        float alpha = Mathf.Min(Mathf.Clamp01(activeTime / FadeInTime),
            1f - Mathf.Clamp01((travelled - 0.6f) / 0.4f));

        Color color = spec.color;
        color.a *= alpha;
        line.startColor = color;
        line.endColor = color;
    }

    // Tests the band the ring covered this frame (so a fast ring or a slow frame cannot skip a
    // target). A cheap sphere query finds candidates, then a few boxes along the ring near each one
    // do the exact overlap.
    private void SweepHits(float radiusBefore, float radiusNow)
    {
        float halfRadial = spec.thickness * 0.5f + (radiusNow - radiusBefore) * 0.5f;
        float radiusMid = (radiusBefore + radiusNow) * 0.5f;
        float boxLength = Mathf.Max(0.5f, spec.thickness);

        DebugShapes.Band(center, transform.rotation, radiusMid - halfRadial, radiusMid + halfRadial,
            spec.height * 0.5f, DebugShapes.TeamColor(targetMask));

        float sphereRadius = radiusNow + spec.thickness * 0.5f + spec.height * 0.5f;
        int candidates = Physics.OverlapSphereNonAlloc(center, sphereRadius, candidateBuffer,
            targetMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < candidates; i++)
        {
            Collider candidate = candidateBuffer[i];
            Health health = candidate.GetComponentInParent<Health>();
            if (health == null || health.gameObject == source || alreadyHit.Contains(health)) continue;

            Bounds bounds = candidate.bounds;
            Vector3 offset = bounds.center - center;
            float reach = bounds.extents.magnitude;

            // Quick rejects: too far above or below the plane, or not near the ring's radius.
            float along = Vector3.Dot(offset, spec.normal);
            if (Mathf.Abs(along) > spec.height * 0.5f + reach) continue;

            Vector3 inPlane = offset - spec.normal * along;
            float distance = inPlane.magnitude;
            if (Mathf.Abs(distance - radiusMid) > halfRadial + reach) continue;

            // Boxes along the ring around the direction of the candidate, wide enough to cover it.
            Vector3 direction = distance > 0.01f ? inPlane / distance : spec.axisA;
            int samples = Mathf.Clamp(Mathf.CeilToInt(2f * reach / boxLength) + 1, 1, 20);
            for (int s = 0; s < samples; s++)
            {
                float arc = (s - (samples - 1) * 0.5f) * boxLength;
                float degrees = radiusMid > 0.01f ? arc / radiusMid * Mathf.Rad2Deg : 0f;
                Vector3 sampleDirection = Quaternion.AngleAxis(degrees, spec.normal) * direction;
                TestBox(sampleDirection, radiusMid, halfRadial, boxLength);
            }
        }
    }

    // One box on the ring: local X = across the ring, Y = along the normal, Z = along the ring.
    private void TestBox(Vector3 direction, float ringRadius, float halfRadial, float boxLength)
    {
        Vector3 boxCenter = center + direction * ringRadius;
        Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(spec.normal, direction), spec.normal);
        Vector3 halfExtents = new Vector3(halfRadial, spec.height * 0.5f, boxLength * 0.5f);

        int count = Physics.OverlapBoxNonAlloc(boxCenter, halfExtents, hitBuffer, rotation,
            targetMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Health health = hitBuffer[i].GetComponentInParent<Health>();
            if (health == null || health.gameObject == source) continue;

            // Each target is hurt at most once per ring.
            if (!alreadyHit.Add(health)) continue;

            health.TakeDamage(new DamageInfo(spec.damage, source, KnockbackFor(health.transform.position)));
        }
    }

    // The push for one target: flat, away from the ring's centre, worked out where it is now.
    private KnockbackInfo KnockbackFor(Vector3 targetPos)
    {
        if (spec.knockbackStrength <= 0f) return KnockbackInfo.None;

        Vector3 away = targetPos - center;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f) away = Vector3.ProjectOnPlane(spec.axisA, Vector3.up);
        if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;

        return new KnockbackInfo(away, spec.knockbackStrength, spec.knockbackStunTime);
    }

    // No material assigned: a plain unlit one that takes the line's colour and alpha.
    private static Material GetFallbackMaterial()
    {
        if (fallbackMaterial != null) return fallbackMaterial;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        fallbackMaterial = new Material(shader) { name = "RingWaveFallback" };
        return fallbackMaterial;
    }
}
