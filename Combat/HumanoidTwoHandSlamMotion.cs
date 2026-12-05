using UnityEngine;

// A humanoid's two-hand slam: both arms rise overhead, slam forward and down, hold, then blend
// back to the walk pose. Poses the waist, arms and legs (a squat). Release = the root.
[DefaultExecutionOrder(50)]
public class HumanoidTwoHandSlamMotion : HumanoidPoseMotion
{
    [Header("1. Raise (during tracking)")]
    [Tooltip("The part of the tracking time spent raising the arms. After that they are held up.")]
    [SerializeField, Range(0.1f, 1f)] private float raisePortion = 0.7f;

    [Tooltip("How the body moves from the walk pose to the raised pose. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve raiseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Where the right upper arm points, in the boss's space (+Z forward). The left arm is mirrored.")]
    [SerializeField] private Vector3 raisedArmDirection = new Vector3(0.3f, 1f, -0.3f);

    [Tooltip("Degrees each elbow bends. Positive = inward (overhead: the hands come together).")]
    [SerializeField, Range(-90f, 150f)] private float raisedElbowBend = 30f;

    [Tooltip("Degrees the torso leans. Positive = forward, negative = back.")]
    [SerializeField, Range(-45f, 90f)] private float raisedWaistAngle = -15f;

    [Tooltip("Degrees each thigh swings forward for a crouch. The knee bends kneeRatio times this.")]
    [SerializeField, Range(0f, 80f)] private float raisedSquatAngle = 10f;

    [Header("2. Slam (during locked)")]
    [Tooltip("From raised (0) to impact (1) over the locked time. Reach 1 before the end of the time.")]
    [SerializeField] private AnimationCurve slamCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.6f, 0f), new Keyframe(0.9f, 1f, 6.7f, 0f));

    [Tooltip("Where the right upper arm points at impact, in the boss's space. The left arm is mirrored.")]
    [SerializeField] private Vector3 impactArmDirection = new Vector3(0.2f, -1f, 0.7f);

    [Tooltip("Degrees each elbow bends at impact. Positive = inward, toward the other arm.")]
    [SerializeField, Range(-90f, 150f)] private float impactElbowBend = 0f;

    [Tooltip("Degrees the torso leans at impact. Positive = forward.")]
    [SerializeField, Range(-45f, 90f)] private float impactWaistAngle = 70f;

    [Tooltip("Degrees each thigh swings forward at impact. Foot grounding lowers the body to match.")]
    [SerializeField, Range(0f, 80f)] private float impactSquatAngle = 55f;

    [Header("3. Return, and shared")]
    [Tooltip("How the walk pose takes the body back. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve lowerCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Knee bend = squat angle x this. 2 keeps the foot under the hip when thigh and shin match.")]
    [SerializeField, Range(0f, 3f)] private float kneeRatio = 2f;

    [Tooltip("Draws each arm's wanted direction from its shoulder (needs Gizmos on in the Game view).")]
    [SerializeField] private bool drawArmDirections = false;

    private BodyPose Raised => new BodyPose(raisedArmDirection, raisedElbowBend, raisedWaistAngle, raisedSquatAngle);
    private BodyPose Impact => new BodyPose(impactArmDirection, impactElbowBend, impactWaistAngle, impactSquatAngle);

    protected override void OnPose(AttackPhase phase, float progress)
    {
        float weight;   // walk pose (0) -> slam pose (1)
        BodyPose pose;

        switch (phase)
        {
            case AttackPhase.Tracking:
                weight = raiseCurve.Evaluate(Mathf.Clamp01(progress / raisePortion));
                pose = Raised;
                break;
            case AttackPhase.Locked:
                weight = 1f;
                pose = BodyPose.Lerp(Raised, Impact, slamCurve.Evaluate(progress));
                break;
            case AttackPhase.Return:
                weight = 1f - lowerCurve.Evaluate(progress);
                pose = Impact;
                break;
            default: // release and follow-through: hold the impact pose
                weight = 1f;
                pose = Impact;
                break;
        }

        ApplyPose(pose, weight, kneeRatio, drawArmDirections);
    }
}
