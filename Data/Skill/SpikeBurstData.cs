using System.Collections.Generic;
using UnityEngine;

// How the start times of a burst are spread.
public enum SpikeTiming { All, Ripple, Random }

// The spike burst skill: spikes erupt at random spots in a ring around the owner.
// Data only: never write to it at runtime, one asset is shared by every use.
// With a CubeSlam on the owner (the player), Use() plays the slam (or the air dive) and the burst
// starts at the impact. Without one (the boss) it starts right away. Like the line skill, the
// owner's pivot should sit on the ground.
[CreateAssetMenu(menuName = "TheOneCube/Spike Burst Data", fileName = "SpikeBurstData")]
public class SpikeBurstData : SkillData
{
    [Header("Cast")]
    [Tooltip("The cube's own motion while casting (rise, hang, slam, recovery). Only used by an owner with a CubeSlam.")]
    public SlamMotion motion = new SlamMotion();

    [Header("Area")]
    [Tooltip("Closest a spike can appear to the owner (world units).")]
    [Min(0f)] public float innerRadius = 0.5f;
    [Tooltip("Farthest a spike can appear from the owner (world units).")]
    [Min(0.1f)] public float outerRadius = 6f;

    [Header("Count and size")]
    [Min(1)] public int minCount = 6;
    [Min(1)] public int maxCount = 10;
    [Tooltip("Smallest spike (width, height, depth). One random value picks between min and max.")]
    public Vector3 minSize = new Vector3(0.8f, 2f, 0.8f);
    public Vector3 maxSize = new Vector3(1.4f, 3f, 1.4f);

    [Header("Spacing")]
    [Tooltip("Smallest distance between two spikes' centres. 0 = pure random.")]
    [Min(0f)] public float minSpacing = 1.5f;
    [Tooltip("Tries per spike to find a free spot. If all fail, that spike is skipped.")]
    [Min(1)] public int maxTries = 15;

    [Header("Timing")]
    [Tooltip("All = together, Ripple = outward from the owner, Random = random delays.")]
    public SpikeTiming timingMode = SpikeTiming.Ripple;
    [Tooltip("Ripple: seconds of delay per unit of distance from the owner.")]
    [Min(0f)] public float rippleDelay = 0.05f;
    [Tooltip("Random: the longest delay a spike can get (seconds).")]
    [Min(0f)] public float randomDelayMax = 0.4f;
    [Min(0.01f)] public float riseTime = 0.2f;
    public AnimationCurve riseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Min(0f)] public float holdTime = 0.4f;
    [Min(0.01f)] public float lowerTime = 0.3f;

    [Header("Spike")]
    [Min(0f)] public float damage = 20f;
    [Tooltip("Prefab of one spike's visual (1x1x1 at scale 1, pivot in the center, no collider). Empty = a plain cube.")]
    public GameObject spikePrefab;

    [Header("Knockback")]
    [Tooltip("How hard a hit pushes the target away from the owner (the player's launch speed). 0 = no push.")]
    [Min(0f)] public float knockbackStrength = 0f;
    [Tooltip("Extra seconds the target stays stunned after landing, on top of its own recovery.")]
    [Min(0f)] public float knockbackStunTime = 0f;

    [Header("Effects")]
    [Tooltip("Plays once at the owner's position when the burst starts (e.g. a dust ring). Empty prefab = none.")]
    public EffectSpawner impactEffect = new EffectSpawner();
    [Tooltip("Plays at the ground point of every spike when it starts rising (e.g. a small dust puff). Keep it light: a burst has many spikes.")]
    public EffectSpawner spikeEffect = new EffectSpawner();

    [Header("Surface")]
    [Tooltip("Layers a spike can rise from (the ground layer). A spot inside a block or over a pit is skipped.")]
    public LayerMask groundMask;

    public override string GetStats()
    {
        string push = knockbackStrength > 0f ? "Pushes   " : "";
        return "Damage " + Format(damage) + "   Radius " + Format(outerRadius) + "   Spikes " + minCount + "-" + maxCount
            + "   " + push + base.GetStats();
    }

    public override bool Use(SkillContext ctx)
    {
        if (ctx.owner == null) return false;

        GameObject owner = ctx.owner;
        LayerMask targetMask = ctx.targetMask;

        // The cast motion is optional. An owner without a CubeSlam (the boss) has its own motion,
        // so the burst starts right away from its position.
        CubeSlam slam = owner.GetComponent<CubeSlam>();
        if (slam == null)
        {
            SpawnBurst(owner.transform.position, owner, targetMask);
            return true;
        }

        // Play returns false when the slam refuses: passing that on starts no cooldown. The centre is
        // read at the impact, because a cast in the air dives first and the cube ends up elsewhere.
        return slam.Play(motion, () =>
        {
            if (owner == null) return;   // destroyed before the impact (a destroyed object is a fake null)
            SpawnBurst(owner.transform.position, owner, targetMask);
        });
    }

    // Picks the spots and hands them to a runner. Called at the impact (player) or at once (boss).
    void SpawnBurst(Vector3 origin, GameObject owner, LayerMask targetMask)
    {
        impactEffect.Spawn(origin, Quaternion.identity);

        int count = Random.Range(minCount, Mathf.Max(minCount, maxCount) + 1);

        var specs = new List<SpikeSpec>(count);
        var placed = new List<Vector3>(count);

        for (int i = 0; i < count; i++)
            TryPlaceSpike(origin, placed, specs);

        var runner = new GameObject("EarthSpikeRunner").AddComponent<EarthSpikeRunner>();
        runner.Init(specs, BuildStyle(origin), owner, targetMask);
    }

    // Tries a few random spots. The first free one becomes a spike, otherwise nothing is added.
    void TryPlaceSpike(Vector3 origin, List<Vector3> placed, List<SpikeSpec> specs)
    {
        for (int attempt = 0; attempt < maxTries; attempt++)
        {
            // Square root keeps the spread even: a plain random radius would bunch near the centre.
            float inner = innerRadius;
            float outer = Mathf.Max(outerRadius, innerRadius);
            float radius = Mathf.Sqrt(Mathf.Lerp(inner * inner, outer * outer, Random.value));
            float angle = Random.value * Mathf.PI * 2f;
            Vector3 flatPos = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;

            if (IsTooClose(flatPos, placed)) continue;

            GroundResult result = EarthSpikeRunner.FindGround(flatPos, groundMask, out Vector3 groundPoint);
            if (result != GroundResult.Found) continue;

            placed.Add(flatPos);
            specs.Add(new SpikeSpec
            {
                groundPoint = groundPoint,
                size = Vector3.Lerp(minSize, maxSize, Random.value),
                rotation = Quaternion.Euler(0f, Random.value * 360f, 0f),
                startDelay = GetDelay(radius),
            });
            return;
        }
    }

    bool IsTooClose(Vector3 flatPos, List<Vector3> placed)
    {
        if (minSpacing <= 0f) return false;

        float minSqr = minSpacing * minSpacing;
        for (int i = 0; i < placed.Count; i++)
        {
            // Flat distance only: the height of the ground does not matter here.
            Vector3 offset = placed[i] - flatPos;
            offset.y = 0f;
            if (offset.sqrMagnitude < minSqr) return true;
        }
        return false;
    }

    float GetDelay(float radius)
    {
        switch (timingMode)
        {
            case SpikeTiming.Ripple: return radius * rippleDelay;
            case SpikeTiming.Random: return Random.value * randomDelayMax;
            default: return 0f;
        }
    }

    // centre = the owner's position at the cast; hits push away from it.
    SpikeStyle BuildStyle(Vector3 centre)
    {
        return new SpikeStyle
        {
            riseTime = riseTime,
            riseCurve = riseCurve,
            holdTime = holdTime,
            lowerTime = lowerTime,
            damage = damage,
            prefab = spikePrefab,
            effect = spikeEffect,
            knockbackStrength = knockbackStrength,
            knockbackStunTime = knockbackStunTime,
            knockbackCentre = centre,
        };
    }
}
