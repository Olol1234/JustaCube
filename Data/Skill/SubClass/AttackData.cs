using UnityEngine;

// The shape a projectile hurts with. Sphere and capsule are measured by radius.
// A capsule lies along the flight direction.
public enum HitShape { Box, Sphere, Capsule }

// A projectile skill: spawns a Projectile that flies a fixed straight line and damages what it
// touches. The numbers live here, the flying and hitting live in Projectile.
// `cooldown` is inherited from SkillData.
[CreateAssetMenu(fileName = "AttackData", menuName = "TheOneCube/Attack Data")]
public class AttackData : SkillData
{
    [Header("Damage")]
    [Tooltip("Damage dealt to each target it hits.")]
    [Min(0f)] public float damage = 10f;

    [Header("Flight")]
    [Tooltip("Speed (m/s) along its fixed line. No homing.")]
    [Min(0.1f)] public float speed = 20f;

    [Tooltip("Distance (m) it can travel before it disappears.")]
    [Min(0.1f)] public float range = 30f;

    [Header("Hit shape")]
    [Tooltip("The shape that hurts. It is separate from the prefab: use the debug draw to fit it to the visual.")]
    public HitShape hitShape = HitShape.Box;

    [Tooltip("Box only: base size (m) of the hit box, before the shape scale.")]
    [Min(0.05f)] public float size = 1f;

    [Tooltip("Box only: stretches the size. X = width, Y = height, Z = length along the flight.")]
    public Vector3 shapeScale = Vector3.one;

    [Tooltip("Sphere only: radius (m).")]
    [Min(0.05f)] public float sphereRadius = 0.5f;

    [Tooltip("Capsule only: radius (m) of the rounded body.")]
    [Min(0.05f)] public float capsuleRadius = 0.25f;

    [Tooltip("Capsule only: length (m) tip to tip along the flight. At least twice the radius.")]
    [Min(0.1f)] public float capsuleLength = 1.5f;

    [Header("Visual")]
    [Tooltip("Scale of the prefab, as a multiplier on its own size. (1,1,1) = as drawn. It never changes the hit shape.")]
    public Vector3 visualScale = Vector3.one;

    [Header("Knockback")]
    [Tooltip("Push along the flight direction. 0 = no push.")]
    [Min(0f)] public float knockbackStrength = 0f;

    [Tooltip("Extra stun (s) after a push.")]
    [Min(0f)] public float knockbackStunTime = 0f;

    // Final box size (Box shape), never thinner than 0.05 so a bad value can't break the sweep.
    public Vector3 HitSize => Vector3.Max(shapeScale * size, Vector3.one * 0.05f);

    [Header("Hit rules")]
    [Tooltip("How many targets it can hit before it stops. 1 = stops at the first hit.")]
    [Min(1)] public int pierceCount = 1;

    [Tooltip("Does a block (anything on the ground mask) stop it? Off = it flies through walls.")]
    public bool stopsAtBlocks = true;

    [Tooltip("Hit each target at most once. Off = a piercing shot could hit the same target again on later frames.")]
    public bool hitOncePerTarget = true;

    [Header("Spawn")]
    [Tooltip("What gets spawned. Different attacks can use different looks. The prefab needs a Projectile component.")]
    public Projectile projectilePrefab;

    [Tooltip("How far (m) in front of the firer the shot starts, so it begins clear of the cube (a sweep does not detect colliders it already overlaps).")]
    [Min(0f)] public float spawnOffset = 1.2f;

    [Tooltip("Fly flat, ignoring the aim's pitch. Ignored while locked on: the shot then aims at the target.")]
    public bool flyLevel = false;

    [Header("Ground riding")]
    [Tooltip("The shot flies flat and rides the floor, following steps and bumps, instead of stopping at it. Walls still stop it. Needs the projectile's block mask set to the ground layer.")]
    public bool followGround = false;

    [Tooltip("The gap between the shot's lowest point and the floor, however the shot is turned (a vertical cut rides on its lower end). Keep it above 0.1 or so, or the shot skims the floor.")]
    [Min(0f)] public float groundHover = 0.4f;

    [Tooltip("The tallest step it climbs. A block taller than this counts as a wall and stops it.")]
    [Min(0f)] public float maxStepUp = 0.6f;

    [Header("Player commitment")]
    [Tooltip("The player cube floats and spins, then the shot leaves. Leave off on an aim shot: the aim already holds the cube, so the cast would be refused.")]
    public bool useCastSpin = false;

    [Tooltip("Seconds of spin before the shot leaves.")]
    [Min(0f)] public float releaseDelay = 0.25f;

    [Tooltip("How the player cube is held. Ignored by a caster with no CubeCast.")]
    public CastCommit commit = new CastCommit
    {
        spinAxis = SpinAxis.Yaw,
        spinDegrees = 360f,
        recoveryTime = 0.3f,
    };

    public override bool Use(SkillContext ctx)
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"{name}: no projectile prefab assigned.", this);
            return false;
        }

        GameObject owner = ctx.owner;
        LayerMask targets = ctx.targetMask;
        // A locked shot keeps its pitch, so it can aim down at the target from a jump.
        Vector3 direction = flyLevel && ctx.target == null ? Flatten(ctx) : ctx.direction;

        CubeCast cast = useCastSpin && owner != null ? owner.GetComponent<CubeCast>() : null;
        if (cast == null)
        {
            Fire(ctx.origin, direction, owner, targets);
            return true;
        }

        // The shot leaves from where the cube is when the spin ends. An interrupted spin fires nothing.
        return cast.Play(commit, releaseDelay, direction, onRelease: () =>
        {
            if (owner != null) Fire(owner.transform.position, direction, owner, targets);
        });
    }

    private void Fire(Vector3 origin, Vector3 direction, GameObject owner, LayerMask targets)
    {
        Vector3 spawnPos = origin + direction * spawnOffset;

        Projectile shot = Instantiate(projectilePrefab, spawnPos, Quaternion.LookRotation(direction));
        shot.Init(this, direction, owner, targets);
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
