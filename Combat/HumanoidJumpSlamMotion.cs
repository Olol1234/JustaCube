using UnityEngine;
using UnityEngine.Serialization;

// A two-hand slam with a jump: crouch while tracking, jump during locked, land on the release.
// The body rises through foot grounding's height offset. With a leap distance, the motion also
// asks the mover to carry the root to the landing spot (the aim point frozen at the lock).
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(HumanoidFootGrounding))]
public class HumanoidJumpSlamMotion : HumanoidPoseMotion
{
    [Header("1. Crouch (during tracking)")]
    [Tooltip("The part of the tracking time spent getting into the crouch. After that it is held.")]
    [FormerlySerializedAs("raisePortion")]
    [SerializeField, Range(0.1f, 1f)] private float crouchPortion = 0.8f;

    [Tooltip("How the body moves from the walk pose into the crouch. Time and value both go from 0 to 1.")]
    [FormerlySerializedAs("raiseCurve")]
    [SerializeField] private AnimationCurve crouchCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Where the right upper arm points in the crouch, in the boss's space (+Z forward). Down and back = a wind-up.")]
    [FormerlySerializedAs("loadArmDirection")]
    [SerializeField] private Vector3 crouchArmDirection = new Vector3(0.25f, -1f, -0.6f);

    [Tooltip("Degrees each elbow bends in the crouch. Positive = inward (arms down: toward the legs).")]
    [FormerlySerializedAs("loadElbowBend")]
    [SerializeField, Range(-90f, 150f)] private float crouchElbowBend = 10f;

    [Tooltip("Degrees the torso leans in the crouch. Positive = forward.")]
    [SerializeField, Range(-45f, 90f)] private float crouchWaistAngle = 45f;

    [Tooltip("Degrees each thigh swings forward in the crouch. The knee bends kneeRatio times this.")]
    [SerializeField, Range(0f, 80f)] private float crouchSquatAngle = 40f;

    [Header("2. Jump (during locked, before the slam)")]
    [Tooltip("Peak height of the feet, in the boss's own units (it scales with the boss).")]
    [SerializeField, Min(0f)] private float jumpHeight = 2f;

    [Tooltip("Height over the locked time, 0 to 1. Land (back to 0) when the slam curve reaches 1.")]
    [SerializeField] private AnimationCurve heightCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 4.4f), new Keyframe(0.45f, 1f, 0f, 0f), new Keyframe(0.9f, 0f, -4.4f, 0f));

    [Tooltip("Furthest the root travels toward the target during the jump. 0 = hop in place.")]
    [SerializeField, Min(0f)] private float maxLeapDistance = 0f;

    [Tooltip("The leap lands this far short of the target, so the boss doesn't land on top of it.")]
    [SerializeField, Min(0f)] private float landingGap = 1f;

    [Tooltip("How far along the leap the root is over the locked time, 0 to 1. Arrive (1) when the feet land.")]
    [SerializeField] private AnimationCurve travelCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 1.11f), new Keyframe(0.9f, 1f, 1.11f, 0f));

    [Tooltip("The part of the locked time spent going from the crouch to the air pose (takeoff). Keep it below where the slam curve starts.")]
    [FormerlySerializedAs("armSwingPortion")]
    [SerializeField, Range(0.05f, 0.9f)] private float takeoffPortion = 0.3f;

    [Tooltip("How the body goes from the crouch to the air pose. Time and value both go from 0 to 1.")]
    [FormerlySerializedAs("armSwingCurve")]
    [SerializeField] private AnimationCurve takeoffCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("The arms pass this direction on takeoff, so they swing forward, not up behind the body.")]
    [SerializeField] private Vector3 swingThroughDirection = new Vector3(0.15f, -0.1f, 1f);

    [Tooltip("Where the right upper arm points in the air, in the boss's space. The left arm is mirrored.")]
    [FormerlySerializedAs("raisedArmDirection")]
    [SerializeField] private Vector3 airArmDirection = new Vector3(0.3f, 1f, -0.3f);

    [Tooltip("Degrees each elbow bends in the air. Positive = inward (overhead: the hands come together).")]
    [FormerlySerializedAs("raisedElbowBend")]
    [SerializeField, Range(-90f, 150f)] private float airElbowBend = 30f;

    [Tooltip("Degrees the torso leans in the air. Positive = forward, negative = back.")]
    [FormerlySerializedAs("raisedWaistAngle")]
    [SerializeField, Range(-45f, 90f)] private float airWaistAngle = -10f;

    [Tooltip("Degrees each thigh swings forward in the air (tucked legs = higher).")]
    [FormerlySerializedAs("raisedSquatAngle")]
    [SerializeField, Range(0f, 80f)] private float airSquatAngle = 20f;

    [Header("3. Slam (end of locked)")]
    [Tooltip("From the air pose (0) to impact (1) over the locked time. Reach 1 when the feet land.")]
    [SerializeField] private AnimationCurve slamCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.6f, 0f), new Keyframe(0.9f, 1f, 6.7f, 0f));

    [Tooltip("Where the right upper arm points at impact, in the boss's space. The left arm is mirrored.")]
    [SerializeField] private Vector3 impactArmDirection = new Vector3(0.2f, -1f, 0.7f);

    [Tooltip("Degrees each elbow bends at impact. Positive = inward, toward the other arm.")]
    [SerializeField, Range(-90f, 150f)] private float impactElbowBend = 0f;

    [Tooltip("Degrees the torso leans at impact. Positive = forward.")]
    [SerializeField, Range(-45f, 90f)] private float impactWaistAngle = 70f;

    [Tooltip("Degrees each thigh swings forward at impact (the landing). Foot grounding lowers the body to match.")]
    [SerializeField, Range(0f, 80f)] private float impactSquatAngle = 55f;

    [Header("4. Return, and shared")]
    [Tooltip("How the walk pose takes the body back. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve lowerCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Knee bend = squat angle x this. 2 keeps the foot under the hip when thigh and shin match.")]
    [SerializeField, Range(0f, 3f)] private float kneeRatio = 2f;

    [Tooltip("Draws each arm's wanted direction from its shoulder (needs Gizmos on in the Game view).")]
    [SerializeField] private bool drawArmDirections = false;

    private HumanoidFootGrounding grounding;
    private EnemyMover mover;   // optional: without one the jump is always a hop in place

    private bool leapPlanned;   // the landing spot is chosen once, on the first locked frame
    private bool driving;       // the mover is carrying the root
    private Vector3 leapStart;
    private Vector3 leapEnd;

    private BodyPose Crouch => new BodyPose(crouchArmDirection, crouchElbowBend, crouchWaistAngle, crouchSquatAngle);
    private BodyPose Air => new BodyPose(airArmDirection, airElbowBend, airWaistAngle, airSquatAngle);
    private BodyPose Impact => new BodyPose(impactArmDirection, impactElbowBend, impactWaistAngle, impactSquatAngle);

    protected override void Awake()
    {
        base.Awake();
        grounding = GetComponent<HumanoidFootGrounding>();
        mover = GetComponent<EnemyMover>();
    }

    protected override void OnPose(AttackPhase phase, float progress)
    {
        float weight;       // walk pose (0) -> jump slam pose (1)
        BodyPose pose;
        float height = 0f;  // only off the ground while locked

        switch (phase)
        {
            case AttackPhase.Tracking:
                weight = crouchCurve.Evaluate(Mathf.Clamp01(progress / crouchPortion));
                pose = Crouch;
                leapPlanned = false;
                break;
            case AttackPhase.Locked:
                weight = 1f;
                pose = progress < takeoffPortion
                    ? Takeoff(takeoffCurve.Evaluate(progress / takeoffPortion))
                    : BodyPose.Lerp(Air, Impact, slamCurve.Evaluate(progress));
                height = heightCurve.Evaluate(progress);
                UpdateLeap(progress);
                break;
            case AttackPhase.Return:
                weight = 1f - lowerCurve.Evaluate(progress);
                pose = Impact;
                break;
            default: // release and follow-through: hold the landing pose
                weight = 1f;
                pose = Impact;
                break;
        }

        // Landed (or not leaping): hand the root back to the brain.
        if (phase != AttackPhase.Locked) StopDriving();

        ApplyPose(pose, weight, kneeRatio, drawArmDirections);
        grounding.HeightOffset = jumpHeight * Mathf.Max(0f, height);
    }

    private void UpdateLeap(float progress)
    {
        if (!leapPlanned)
        {
            PlanLeap();
            leapPlanned = true;
        }
        if (leapEnd == leapStart) return; // a hop in place

        // The motion only asks; the mover still moves the root, so walls block the leap.
        mover.DriveTo(Vector3.Lerp(leapStart, leapEnd, travelCurve.Evaluate(progress)));
        driving = true;
    }

    // From where the jump starts toward the aim point (frozen at the lock), along the ground.
    private void PlanLeap()
    {
        leapStart = transform.position;
        leapEnd = leapStart;
        if (mover == null || maxLeapDistance <= 0f) return;

        Vector3 offset = AimPoint - leapStart;
        offset.y = 0f;
        float distance = Mathf.Min(offset.magnitude - landingGap, maxLeapDistance);
        if (distance <= 0f) return; // already close enough: hop in place

        leapEnd = leapStart + offset.normalized * distance;
    }

    private void StopDriving()
    {
        if (!driving) return;
        mover.StopMoving();
        driving = false;
    }

    // Crouch -> air. The arms go the long way, through swingThroughDirection (in front):
    // a single arc would take the short way, up behind the body.
    private BodyPose Takeoff(float t)
    {
        BodyPose pose = BodyPose.Lerp(Crouch, Air, t);

        Vector3 from = crouchArmDirection.normalized;
        Vector3 through = swingThroughDirection.normalized;
        Vector3 to = airArmDirection.normalized;
        pose.armDirection = t < 0.5f
            ? Vector3.Slerp(from, through, t * 2f)
            : Vector3.Slerp(through, to, (t - 0.5f) * 2f);

        return pose;
    }

    protected override void OnStopped()
    {
        // A cancel mid-air (death) must not leave the body floating or the mover still driving.
        grounding.HeightOffset = 0f;
        StopDriving();
        leapPlanned = false;
    }
}
