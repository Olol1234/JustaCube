using UnityEngine;

// A flying cut: one or more wide, thin projectiles that fly a straight line, each rolled to its own
// angle (0 = a flat horizontal slash, 90 = vertical). The projectile's numbers (prefab, speed, hit
// box, damage) come from the AttackData in 'cut', so they are not repeated here.
// With a CubeCast on the owner (the player) the cube spins and the cuts leave at the end of the
// spin. A boss motion calls Use at the moment of the swing (set Release Delay to 0).
// Data only: never write to it at runtime.
[CreateAssetMenu(menuName = "TheOneCube/Flying Cut Data", fileName = "FlyingCutData")]
public class FlyingCutData : SkillData
{
    [Header("Cut")]
    [Tooltip("The projectile asset: prefab, speed, range, hit box, damage, knockback. Its own cast spin and cooldown are ignored here.")]
    public AttackData cut;

    [Header("Angle (degrees, roll around the flight line)")]
    [Tooltip("Angle of the first cut. 0 = flat horizontal, 90 = vertical, 45 = a diagonal.")]
    public float baseAngle = 0f;

    [Tooltip("Added to the angle for each following cut (0 = all the same).")]
    public float angleStep = 0f;

    [Tooltip("Each cut's angle gets a random amount between minus and plus this (0 = off).")]
    [Min(0f)] public float randomAngle = 0f;

    [Header("Several cuts")]
    [Tooltip("How many cuts leave at once. 1 = a single cut.")]
    [Min(1)] public int cutCount = 1;

    [Tooltip("Sideways spread between neighbouring cuts, in degrees (0 = all the same line).")]
    [Min(0f)] public float fanAngle = 0f;

    [Tooltip("Distance (m) between neighbouring cuts, measured at right angles to the blades, so they always sit beside each other and fly parallel: sideways for a vertical cut, stacked for a horizontal one. 0 = all from the same spot. Combine with Fan Angle for a spread that also widens.")]
    [Min(0f)] public float sideSpacing = 0f;

    [Header("Second wave")]
    [Tooltip("Fires the same cuts a second time from the same spot, each turned 90 degrees from the first (a vertical cut then a horizontal one).")]
    public bool secondWave = false;

    [Tooltip("Seconds between the first wave and the second. 0 = both leave in the same moment.")]
    [Min(0f)] public float secondWaveDelay = 0.1f;

    [Tooltip("The second wave does not ride the ground itself. It keeps its aim (ignoring floors) until its partner in the first wave starts riding, then stops changing height. Needs Follow Ground on the cut asset.")]
    public bool secondWaveFollowsFirst = false;

    [Header("Timing")]
    [Tooltip("Seconds from the cast to the cuts leaving. The player's spin runs in this time. A boss motion releases at the right moment, so use 0 there.")]
    [Min(0f)] public float releaseDelay = 0.3f;

    [Header("Player commitment")]
    [Tooltip("How the player cube is held while it casts. Custom spin follows the first cut's plane. Ignored by a caster with no CubeCast.")]
    public CastCommit commit = new CastCommit
    {
        spinAxis = SpinAxis.Custom,
        spinDegrees = 360f,
        floatHeight = 0.3f,
        recoveryTime = 0.3f,
    };

    public override string GetStats()
    {
        string cuts = cutCount > 1 ? "Cuts " + cutCount + "   " : "";
        string damage = cut != null ? "Damage " + Format(cut.damage) + "   " : "";
        return damage + cuts + base.GetStats();
    }

    public override bool Use(SkillContext ctx)
    {
        if (cut == null || cut.projectilePrefab == null)
        {
            Debug.LogWarning($"{name}: no cut projectile (or it has no prefab).", this);
            return false;
        }

        GameObject owner = ctx.owner;
        LayerMask targets = ctx.targetMask;

        // Same rule as AttackData: level flight only when not locked on.
        Vector3 direction = cut.flyLevel && ctx.target == null ? Flatten(ctx) : ctx.direction;

        // Each cut's own direction (a fan around up) and angle, worked out once at the cast.
        int count = Mathf.Max(1, cutCount);
        var directions = new Vector3[count];
        var angles = new float[count];
        for (int i = 0; i < count; i++)
        {
            float fan = (i - (count - 1) * 0.5f) * fanAngle;
            directions[i] = Quaternion.AngleAxis(fan, Vector3.up) * direction;
            angles[i] = baseAngle + i * angleStep + Random.Range(-randomAngle, randomAngle);
        }

        CubeCast cast = owner != null ? owner.GetComponent<CubeCast>() : null;
        if (cast == null)
        {
            Release(ctx.origin, directions, angles, owner, targets);
            return true;
        }

        // The spin axis is the first cut's plane normal (up for a flat cut). An interrupted spin
        // fires nothing, and a refused hold is a refused cast.
        Vector3 planeNormal = Quaternion.LookRotation(directions[0]) * Quaternion.Euler(0f, 0f, angles[0]) * Vector3.up;
        return cast.Play(commit, releaseDelay, direction, null, planeNormal, onRelease: () =>
        {
            if (owner != null) Release(owner.transform.position, directions, angles, owner, targets);
        });
    }

    // One release: the first wave now, and the second (each angle turned 90 degrees) after its delay.
    // Both use the same spot and directions, captured here, so a pushed cube changes nothing.
    private void Release(Vector3 origin, Vector3[] directions, float[] angles, GameObject owner, LayerMask targets)
    {
        Projectile[] first = FireAll(origin, directions, angles, owner, targets, null);
        if (!secondWave) return;

        var turned = new float[angles.Length];
        for (int i = 0; i < angles.Length; i++)
            turned[i] = angles[i] + 90f;

        Projectile[] leaders = secondWaveFollowsFirst ? first : null;
        DelayedAction.Run(secondWaveDelay, () => FireAll(origin, directions, turned, owner, targets, leaders));
    }

    // Fires one wave and returns its shots. `leaders` (same order, may be null) are the first-wave shots
    // each new shot follows; a leader that is already destroyed is fine.
    private Projectile[] FireAll(Vector3 origin, Vector3[] directions, float[] angles, GameObject owner,
        LayerMask targets, Projectile[] leaders)
    {
        // Each cut shifts along its own thin axis (at right angles to its blade, in its flight plane),
        // so the blades always sit beside each other: sideways for a vertical cut, stacked for a
        // horizontal one, and in between for a diagonal.
        int count = directions.Length;
        var shifts = new Vector3[count];
        float lowest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Vector3 thin = Quaternion.LookRotation(directions[i]) * Quaternion.Euler(0f, 0f, angles[i]) * Vector3.up;
            shifts[i] = thin * ((i - (count - 1) * 0.5f) * sideSpacing);
            lowest = Mathf.Min(lowest, shifts[i].y);
        }

        var shots = new Projectile[count];
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPos = origin + directions[i] * cut.spawnOffset + shifts[i];
            Projectile shot = Instantiate(cut.projectilePrefab, spawnPos, Quaternion.LookRotation(directions[i]));

            // A ground rider sets its own height from the floor, so the stacking height is handed over
            // as a lift (the lowest cut of the wave gets 0, the others rise above it).
            shot.Init(cut, directions[i], owner, targets, angles[i], shifts[i].y - lowest);
            if (leaders != null && i < leaders.Length) shot.Follow(leaders[i]);

            shots[i] = shot;
        }

        return shots;
    }

    // The aim on the ground plane. Aiming straight up or down falls back to the caster's facing.
    private static Vector3 Flatten(SkillContext ctx)
    {
        Vector3 flat = Vector3.ProjectOnPlane(ctx.direction, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f && ctx.owner != null)
            flat = Vector3.ProjectOnPlane(ctx.owner.transform.forward, Vector3.up);

        return flat.sqrMagnitude < 0.0001f ? Vector3.forward : flat.normalized;
    }
}
