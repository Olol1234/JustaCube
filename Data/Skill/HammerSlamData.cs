using UnityEngine;

// The hammer slam skill: a hammer fades in above the caster already swinging, and slams down in
// an arc along the aimed direction. Anything the head touches while it swings is hurt.
// Data only: never write to it at runtime. The caster never moves: a motion can add that later.
// Prefab: pivot at the grip, +Z along the handle toward the head, no collider needed.
// A caster with a HammerGrip (the boss) holds the hammer in its hand: the arm's motion is the
// swing, so the Arc fields and pivotHeight are ignored, and swingTime is how long the head hurts.
[CreateAssetMenu(menuName = "TheOneCube/Hammer Slam Data", fileName = "HammerSlamData")]
public class HammerSlamData : SkillData
{
    [Header("Shape")]
    [Tooltip("Handle length: grip (pivot) to the centre of the head (world units).")]
    [Min(0.1f)] public float reach = 3f;
    [Tooltip("Size of the head's hit box (width, height, length along the handle).")]
    public Vector3 headSize = new Vector3(1f, 1f, 1.5f);
    [Tooltip("How high the pivot is above the caster's feet. The swing follows the caster, so a jump carries it up.")]
    [Min(0f)] public float pivotHeight = 2.5f;
    [Tooltip("How far the caster's origin is above its feet: the cube = half its size (0.5), the boss = 0.")]
    [Min(0f)] public float casterFootOffset = 0f;

    [Header("Arc")]
    [Tooltip("Where the swing starts. 0 = handle flat forward, 90 = straight up, over 90 = tipped back.")]
    public float startAngle = 120f;
    [Tooltip("On: the swing ends where the head touches the ground (only right for an overhead slam).")]
    public bool autoEndAtGround = true;
    [Tooltip("Where the swing ends when Auto End At Ground is off. Negative = below the horizontal.")]
    public float endAngle = -40f;
    [Tooltip("Tilts the swing plane around the aim. 0 = overhead slam, 90 = a side sweep.")]
    public float arcTilt = 0f;

    [Header("Timing")]
    [Tooltip("Seconds from the start angle to the end angle.")]
    [Min(0.01f)] public float swingTime = 0.25f;
    [Tooltip("Shape of the swing (0 = start angle, 1 = end angle). Steep at the end = a hard slam.")]
    public AnimationCurve swingCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 0.5f),
        new Keyframe(1f, 1f, 2.5f, 0f));
    [Tooltip("The head hurts from this fraction of the swing time until the swing ends.")]
    [Range(0f, 1f)] public float activeFrom = 0.3f;
    [Tooltip("Seconds the hammer takes to become solid, while it is already swinging.")]
    [Min(0f)] public float fadeInTime = 0.1f;
    [Tooltip("Seconds the hammer stays after the swing ends (harmless).")]
    [Min(0f)] public float holdTime = 0.2f;
    [Tooltip("Seconds the hammer takes to fade away.")]
    [Min(0f)] public float fadeOutTime = 0.2f;

    [Header("Hit")]
    [Min(0f)] public float damage = 20f;
    [Tooltip("How hard a hit pushes the target away from the caster. 0 = no push.")]
    [Min(0f)] public float knockbackStrength = 0f;
    [Tooltip("Extra seconds the target stays stunned after landing.")]
    [Min(0f)] public float knockbackStunTime = 0f;

    [Header("Player commitment")]
    [Tooltip("How the player cube is held during the swing and after it. Ignored by a caster with no CubeCast.")]
    public CastCommit commit = new CastCommit();

    [Header("Visual")]
    [Tooltip("The hammer. Its material should be transparent to fade. Empty = plain boxes.")]
    public GameObject hammerPrefab;

    public override string GetStats()
    {
        float arc = Mathf.Abs(startAngle - ResolveEndAngle());
        string push = knockbackStrength > 0f ? "Pushes   " : "";
        return "Damage " + Format(damage) + "   Reach " + Format(reach) + "   Arc " + arc.ToString("0") + "°   "
            + push + base.GetStats();
    }

    public override bool Use(SkillContext ctx)
    {
        if (ctx.owner == null) return false;

        // The caster's position right now, read before the hold starts moving the cube.
        Vector3 ownerPos = ctx.owner.transform.position;

        // The player cube is held for the swing and a recovery. A caster without CubeCast (the boss)
        // has its own motion. A refused hold means a refused cast: no hammer, no cooldown.
        // If the hold is interrupted (a push, death), the hammer is cancelled with it.
        HammerRunner runner = null;
        CubeCast cast = ctx.owner.GetComponent<CubeCast>();
        if (cast != null && !cast.Play(commit, swingTime, ctx.direction, () =>
            {
                if (runner != null) runner.Cancel();
            })) return false;

        // The swing ignores pitch: flatten the aim onto the ground plane.
        Vector3 flat = Vector3.ProjectOnPlane(ctx.direction, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f)
            flat = Vector3.ProjectOnPlane(ctx.owner.transform.forward, Vector3.up);
        Vector3 forward = flat.normalized;

        // The pivot hangs above the caster's feet, wherever they are (on the ground or mid-jump).
        Vector3 feet = ownerPos - Vector3.up * casterFootOffset;

        // A grip on the caster means the hammer is held and follows it.
        HammerGrip grip = ctx.owner.GetComponentInChildren<HammerGrip>();

        var spec = new HammerSpec
        {
            grip = grip != null ? grip.transform : null,
            pivot = grip != null ? grip.transform.position : feet + Vector3.up * pivotHeight,
            forward = forward,
            swingUp = Quaternion.AngleAxis(arcTilt, forward) * Vector3.up,
            reach = reach,
            headSize = headSize,
            startAngle = startAngle,
            endAngle = ResolveEndAngle(),
            swingTime = swingTime,
            swingCurve = swingCurve,
            activeFrom = activeFrom,
            fadeInTime = fadeInTime,
            holdTime = holdTime,
            fadeOutTime = fadeOutTime,
            damage = damage,
            knockbackStrength = knockbackStrength,
            knockbackStunTime = knockbackStunTime,
            prefab = hammerPrefab,
        };

        runner = new GameObject("HammerRunner").AddComponent<HammerRunner>();
        runner.Init(spec, ctx.owner, ctx.targetMask);
        return true;
    }

    // The angle where the head's centre sits just above the ground (a tilted arc is lifted less).
    float ResolveEndAngle()
    {
        if (!autoEndAtGround) return endAngle;

        float clearance = headSize.y * 0.5f;
        float tiltFactor = Mathf.Max(0.0001f, Mathf.Abs(Mathf.Cos(arcTilt * Mathf.Deg2Rad)));
        float sine = -(pivotHeight - clearance) / (reach * tiltFactor);
        return Mathf.Asin(Mathf.Clamp(sine, -1f, 1f)) * Mathf.Rad2Deg;
    }
}
