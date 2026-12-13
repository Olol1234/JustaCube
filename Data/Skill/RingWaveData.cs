using System.Collections.Generic;
using UnityEngine;

// The ring wave skill: one or more thin rings expand from the caster, each in its own plane, and
// hurt what they pass through. A flat low ring is a shockwave (jump over it), a flat ring at body
// height needs a different answer, a vertical ring is dodged by stepping out of its plane.
// Data only: never write to it at runtime. The caster never moves.
// With a CubeCast on the owner (the player) the cube spins inside the first ring's plane and the
// rings leave at the end of the spin. A boss motion calls Use at the moment it wants the ring (set
// Release Delay to 0).
[CreateAssetMenu(menuName = "TheOneCube/Ring Wave Data", fileName = "RingWaveData")]
public class RingWaveData : SkillData
{
    [Header("Ring")]
    [Tooltip("Radius the ring starts at (world units).")]
    [Min(0f)] public float startRadius = 0.5f;
    [Tooltip("Radius where the ring ends and disappears.")]
    [Min(0.1f)] public float endRadius = 12f;
    [Tooltip("How fast the radius grows (units per second). Faster = harder to react to.")]
    [Min(0.1f)] public float speed = 12f;
    [Tooltip("How thin the ring is across (units). A thin ring is easier to slip through.")]
    [Min(0.05f)] public float thickness = 0.5f;
    [Tooltip("How thick the ring is along its normal (units). A flat ring this tall hurts anything that touches the band, so a low ring is a jump check.")]
    [Min(0.05f)] public float height = 0.8f;

    [Header("Position")]
    [Tooltip("Height of the ring's centre above the caster's feet. A low ground wave = about half its Height, the cube's centre = 0.5.")]
    public float heightOffset = 0.5f;
    [Tooltip("How far the caster's origin is above its feet: the cube = 0.5, the boss = 0.")]
    [Min(0f)] public float casterFootOffset = 0f;

    [Header("Plane (degrees)")]
    [Tooltip("Tips the ring around the aim's sideways axis. 0 = horizontal, 90 = a vertical hoop facing the aim.")]
    public float tilt = 0f;
    [Tooltip("Turns the ring around the aim direction. With tilt 0, 90 = a vertical ring along the aim.")]
    public float roll = 0f;

    [Header("Several rings")]
    [Min(1)] public int ringCount = 1;
    [Tooltip("Seconds between one ring and the next.")]
    [Min(0f)] public float ringInterval = 0.3f;
    [Tooltip("Added to the tilt for each following ring (0 = all the same plane).")]
    public float tiltStep = 0f;
    [Tooltip("Added to the roll for each following ring.")]
    public float rollStep = 0f;
    [Tooltip("Each ring's tilt gets a random amount between minus and plus this (0 = off). 90 = any plane around the sideways axis.")]
    [Min(0f)] public float randomTilt = 0f;
    [Tooltip("Each ring's roll gets a random amount between minus and plus this (0 = off). 180 = any direction around the aim.")]
    [Min(0f)] public float randomRoll = 0f;

    [Header("Timing")]
    [Tooltip("Seconds from the cast to the first ring. The player's spin runs in this time. A boss motion releases at the right moment, so use 0 there.")]
    [Min(0f)] public float releaseDelay = 0.4f;

    [Header("Hit")]
    [Min(0f)] public float damage = 15f;
    [Tooltip("How hard a hit pushes the target away from the ring's centre. 0 = no push.")]
    [Min(0f)] public float knockbackStrength = 0f;
    [Tooltip("Extra seconds the target stays stunned after landing.")]
    [Min(0f)] public float knockbackStunTime = 0f;

    [Header("Player commitment")]
    [Tooltip("How the player cube is held while it casts. Custom spin follows the first ring's plane. Ignored by a caster with no CubeCast.")]
    public CastCommit commit = new CastCommit
    {
        spinAxis = SpinAxis.Custom,
        spinDegrees = 720f,
        floatHeight = 0.3f,
        recoveryTime = 0.4f,
    };

    [Header("Visual")]
    [ColorUsage(true, true)] public Color color = new Color(0.3f, 0.9f, 1f, 1f);
    [Tooltip("Width of the drawn line (units).")]
    [Min(0.01f)] public float lineWidth = 0.3f;
    [Tooltip("Unlit material for the line. Empty = a plain one.")]
    public Material ringMaterial;

    public override string GetStats()
    {
        string rings = ringCount > 1 ? "Rings " + ringCount + "   " : "";
        string push = knockbackStrength > 0f ? "Pushes   " : "";
        return "Damage " + Format(damage) + "   Radius " + Format(endRadius) + "   " + rings + push + base.GetStats();
    }

    public override bool Use(SkillContext ctx)
    {
        if (ctx.owner == null) return false;
        GameObject owner = ctx.owner;

        // The rings use the aim's direction on the ground plane (pitch is ignored).
        Vector3 forward = Vector3.ProjectOnPlane(ctx.direction, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        int count = Mathf.Max(1, ringCount);
        float activeTime = releaseDelay + (count - 1) * ringInterval;

        // Each ring's plane, with its step and its random part.
        var normals = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float tiltAngle = tilt + i * tiltStep + Random.Range(-randomTilt, randomTilt);
            float rollAngle = roll + i * rollStep + Random.Range(-randomRoll, randomRoll);
            normals[i] = NormalFor(tiltAngle, rollAngle, forward, right);
        }

        // The player cube spins inside the first ring's plane. A refused hold = a refused cast: no
        // rings, no cooldown. If the hold is interrupted, rings that have not appeared yet are
        // cancelled (rings already out keep going).
        var runners = new List<RingWaveRunner>(count);
        CubeCast cast = owner.GetComponent<CubeCast>();
        if (cast != null && !cast.Play(commit, activeTime, forward, () =>
            {
                for (int i = 0; i < runners.Count; i++)
                    if (runners[i] != null) runners[i].Cancel();
            }, normals[0])) return false;

        Vector3 centerOffset = Vector3.up * (heightOffset - casterFootOffset);
        Vector3 ownerPos = owner.transform.position;

        for (int i = 0; i < count; i++)
        {
            Vector3 normal = normals[i];
            Vector3 axisA = Vector3.ProjectOnPlane(forward, normal);
            if (axisA.sqrMagnitude < 0.0001f) axisA = right;

            var spec = new RingSpec
            {
                normal = normal,
                axisA = axisA.normalized,
                centerOffset = centerOffset,
                fallbackCenter = ownerPos + centerOffset,
                startDelay = releaseDelay + i * ringInterval,
                startRadius = startRadius,
                endRadius = Mathf.Max(endRadius, startRadius + 0.1f),
                speed = speed,
                thickness = thickness,
                height = height,
                damage = damage,
                knockbackStrength = knockbackStrength,
                knockbackStunTime = knockbackStunTime,
                color = color,
                lineWidth = lineWidth,
                material = ringMaterial,
            };

            var runner = new GameObject("RingWaveRunner").AddComponent<RingWaveRunner>();
            runner.Init(spec, owner, ctx.targetMask);
            runners.Add(runner);
        }
        return true;
    }

    // A plane's normal: up, tipped around the sideways axis, then rolled around the aim.
    // Tilt 90 points it along the aim (a vertical hoop facing the target).
    private static Vector3 NormalFor(float tiltAngle, float rollAngle, Vector3 forward, Vector3 right)
    {
        Vector3 normal = Quaternion.AngleAxis(tiltAngle, right) * Vector3.up;
        return (Quaternion.AngleAxis(rollAngle, forward) * normal).normalized;
    }
}
