using UnityEngine;

// The orb skill: a slow orb floats level along the aim direction and uses another skill (the
// payload, e.g. a ring wave with random planes) every pulse from where it is. It ends after its
// lifetime, at the first block, or when its caster dies.
// Data only: never write to it at runtime. The caster never moves.
// The orb is the payload's caster, so the payload centres on the orb. It needs no CubeSlam or
// CubeCast, so it works from a boss motion (the arm shot motion releases it from the muzzle).
[CreateAssetMenu(menuName = "TheOneCube/Orb Data", fileName = "OrbData")]
public class OrbData : SkillData
{
    [Header("Orb")]
    [Tooltip("How fast it floats (units per second). Slow = readable.")]
    [Min(0f)] public float speed = 2.5f;
    [Tooltip("Seconds until it fades away on its own.")]
    [Min(0.1f)] public float lifetime = 8f;
    [Tooltip("Radius of the plain sphere, and of the check that stops it at a block.")]
    [Min(0.05f)] public float radius = 0.4f;
    [Tooltip("Distance in front of the origin where it appears.")]
    [Min(0f)] public float spawnOffset = 0.5f;

    [Header("Ends")]
    [Tooltip("It ends when it touches a block on the Block Mask.")]
    public bool stopsAtBlocks = true;
    [Tooltip("Layers that stop it (the ground layer).")]
    public LayerMask blockMask;
    [Tooltip("It ends when its caster dies, so a dead boss leaves no orb behind.")]
    public bool diesWithOwner = true;

    [Header("Payload")]
    [Tooltip("The skill it uses every pulse, with the orb as the caster (a ring wave asset).")]
    public SkillData payload;
    [Tooltip("Seconds between pulses.")]
    [Min(0.05f)] public float pulseInterval = 1f;
    [Tooltip("Seconds from the start to the first pulse.")]
    [Min(0f)] public float firstPulseDelay = 0.6f;

    [Header("Visual")]
    [Tooltip("The orb's look. Empty = a plain sphere in the colour below.")]
    public GameObject orbPrefab;
    [ColorUsage(false, true)] public Color color = new Color(0.4f, 0.9f, 1f, 1f);

    public override bool Use(SkillContext ctx)
    {
        if (ctx.owner == null) return false;
        if (payload == null)
        {
            Debug.LogWarning($"{name}: no payload assigned, so the orb would do nothing.", this);
            return false;
        }

        // The orb floats level: the aim's pitch is ignored.
        Vector3 direction = Vector3.ProjectOnPlane(ctx.direction, Vector3.up);
        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.ProjectOnPlane(ctx.owner.transform.forward, Vector3.up);
        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;
        direction.Normalize();

        // It keeps the origin's height (the muzzle) and starts a little ahead of it.
        Vector3 start = ctx.origin + direction * spawnOffset;

        var spec = new OrbSpec
        {
            position = start,
            direction = direction,
            speed = speed,
            lifetime = lifetime,
            radius = radius,
            stopsAtBlocks = stopsAtBlocks,
            blockMask = blockMask,
            payload = payload,
            pulseInterval = pulseInterval,
            firstPulseDelay = firstPulseDelay,
            diesWithOwner = diesWithOwner,
            prefab = orbPrefab,
            color = color,
        };

        var runner = new GameObject("OrbRunner").AddComponent<OrbRunner>();
        runner.Init(spec, ctx.owner, ctx.targetMask);
        return true;
    }
}
