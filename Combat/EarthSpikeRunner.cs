using System.Collections.Generic;
using UnityEngine;

// One spike to play: where it stands, how big it is, and when it starts.
public struct SpikeSpec
{
    public Vector3 groundPoint;   // x/z = where it stands, y = the surface height under it
    public Vector3 size;          // width, height, depth at full height
    public Quaternion rotation;
    public float startDelay;      // seconds after the cast when it starts rising
}

// How every spike of one cast moves and hurts. Built by the skill, shared by all its spikes.
public struct SpikeStyle
{
    public float riseTime;
    public AnimationCurve riseCurve;
    public float holdTime;
    public float lowerTime;
    public float damage;
    public GameObject prefab;     // empty = a plain cube
    public EffectSpawner effect;  // played at each spike's ground point when it starts; null or empty = none

    // Optional push with each hit, flat and away from knockbackCentre. Strength 0 = no push.
    public float knockbackStrength;
    public float knockbackStunTime;
    public Vector3 knockbackCentre;
}

public enum GroundResult { Found, Blocked, NoGround }

// Plays one cast of earth spikes: each spike rises, holds, then sinks, and hurts while up.
// Spawned by a skill at the moment of impact (not placed in the scene). One runner handles the
// whole cast, so there is one Update for all spikes. It knows nothing about the pattern: the
// skill decides where the spikes are (a line, a burst) and hands over the list.
public class EarthSpikeRunner : MonoBehaviour
{
    private class Spike
    {
        public SpikeSpec spec;
        public Transform visual;    // created when the spike starts, destroyed when it is done
        public bool finished;
    }

    // Shared by every runner: avoids allocating a new array for each hit test.
    private static readonly Collider[] overlapBuffer = new Collider[16];

    // How far above the point the ground ray starts, and how far down it looks.
    private const float rayStartHeight = 2f;
    private const float rayLength = 6f;

    private SpikeStyle style;
    private GameObject source;
    private LayerMask targetMask;
    private readonly List<Spike> spikes = new List<Spike>();
    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();
    private float elapsed;
    private bool initialized;

    // Finds the surface under a flat position. Blocked = the ray starts inside a block (a wall),
    // NoGround = nothing below (a pit). A skill decides what each result means for its pattern.
    public static GroundResult FindGround(Vector3 flatPos, LayerMask groundMask, out Vector3 groundPoint)
    {
        groundPoint = flatPos;
        Vector3 rayStart = flatPos + Vector3.up * rayStartHeight;

        if (Physics.CheckSphere(rayStart, 0.1f, groundMask, QueryTriggerInteraction.Ignore))
            return GroundResult.Blocked;

        if (!Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, rayLength,
                groundMask, QueryTriggerInteraction.Ignore))
            return GroundResult.NoGround;

        groundPoint = new Vector3(flatPos.x, hit.point.y, flatPos.z);
        return GroundResult.Found;
    }

    // Call right after creating the runner. `owner` = who cast it (never hurt), `targets` = layers
    // this cast can hurt.
    public void Init(List<SpikeSpec> specs, SpikeStyle spikeStyle, GameObject owner, LayerMask targets)
    {
        style = spikeStyle;
        source = owner;
        targetMask = targets;

        for (int i = 0; i < specs.Count; i++)
            spikes.Add(new Spike { spec = specs[i] });

        elapsed = 0f;
        initialized = true;
    }

    private void Update()
    {
        if (!initialized) return;

        elapsed += Time.deltaTime;
        bool allFinished = true;

        float riseEnd = style.riseTime;
        float holdEnd = riseEnd + style.holdTime;
        float lowerEnd = holdEnd + style.lowerTime;

        for (int i = 0; i < spikes.Count; i++)
        {
            Spike spike = spikes[i];
            if (spike.finished) continue;

            float t = elapsed - spike.spec.startDelay;
            if (t < 0f)
            {
                allFinished = false;
                continue;
            }

            if (t >= lowerEnd)
            {
                if (spike.visual != null) Destroy(spike.visual.gameObject);
                spike.finished = true;
                continue;
            }

            allFinished = false;
            if (spike.visual == null)
            {
                spike.visual = CreateVisual(spike.spec.size);
                style.effect?.Spawn(spike.spec.groundPoint, Quaternion.identity);
            }

            // 0 = buried (top level with the ground), 1 = fully up (bottom level with the ground).
            float rise;
            if (t < riseEnd) rise = style.riseCurve.Evaluate(t / style.riseTime);
            else if (t < holdEnd) rise = style.riseCurve.Evaluate(1f);
            else rise = style.riseCurve.Evaluate(1f - (t - holdEnd) / style.lowerTime);

            Vector3 ground = spike.spec.groundPoint;
            float centerY = ground.y + spike.spec.size.y * (rise - 0.5f);
            Vector3 center = new Vector3(ground.x, centerY, ground.z);
            spike.visual.SetPositionAndRotation(center, spike.spec.rotation);

            // Dangerous while rising and holding, harmless while sinking.
            if (t < holdEnd) HitTargets(center, spike.spec);
        }

        if (allFinished) Destroy(gameObject);
    }

    private Transform CreateVisual(Vector3 size)
    {
        GameObject go;
        if (style.prefab != null)
        {
            go = Instantiate(style.prefab);
        }
        else
        {
            // No prefab assigned: a plain cube so the skill can be tested without wiring anything.
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
        }
        go.transform.localScale = size;
        return go.transform;
    }

    private void HitTargets(Vector3 center, SpikeSpec spec)
    {
        DebugShapes.Box(center, spec.rotation, spec.size, DebugShapes.TeamColor(targetMask));

        int count = Physics.OverlapBoxNonAlloc(
            center,
            spec.size * 0.5f,
            overlapBuffer,
            spec.rotation,
            targetMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Health health = overlapBuffer[i].GetComponentInParent<Health>();
            if (health == null || health.gameObject == source) continue;

            // Each target is hurt at most once per cast, by all the spikes together.
            if (!alreadyHit.Add(health)) continue;

            health.TakeDamage(new DamageInfo(style.damage, source, KnockbackFor(health.transform.position, spec)));
        }
    }

    // The push for one target: flat, away from the centre. Worked out at hit time, where the target is.
    private KnockbackInfo KnockbackFor(Vector3 targetPos, SpikeSpec spec)
    {
        if (style.knockbackStrength <= 0f) return KnockbackInfo.None;

        Vector3 away = targetPos - style.knockbackCentre;
        away.y = 0f;

        // Target exactly on the centre: push along the spike's facing instead.
        if (away.sqrMagnitude < 0.0001f) away = spec.rotation * Vector3.forward;

        return new KnockbackInfo(away, style.knockbackStrength, style.knockbackStunTime);
    }
}
