using UnityEngine;

// A humanoid's two-hand slam: both arms rise overhead, slam forward and down, hold, then blend
// back to the walk pose. Poses the waist, arms and legs (a squat). Release = the root.
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(HumanoidRig))]
public class HumanoidTwoHandSlamMotion : AttackMotion
{
    [Header("Raise (during tracking)")]
    [Tooltip("The part of the tracking time spent raising the arms. After that they are held up.")]
    [SerializeField, Range(0.1f, 1f)] private float raisePortion = 0.7f;

    [Tooltip("How the arms rise. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve raiseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Raised pose")]
    [Tooltip("Where the right upper arm points, in the boss's space (+Z forward). The left arm is mirrored.")]
    [SerializeField] private Vector3 raisedArmDirection = new Vector3(0.3f, 1f, -0.3f);

    [Tooltip("Degrees each elbow bends. Positive = a human elbow.")]
    [SerializeField, Range(-90f, 150f)] private float raisedElbowBend = 30f;

    [Tooltip("Degrees the torso leans. Positive = forward, negative = back.")]
    [SerializeField, Range(-45f, 90f)] private float raisedWaistAngle = -15f;

    [Tooltip("Degrees each thigh swings forward for a crouch. The knee bends kneeRatio times this.")]
    [SerializeField, Range(0f, 80f)] private float raisedSquatAngle = 10f;

    [Header("Impact pose")]
    [Tooltip("Where the right upper arm points at impact, in the boss's space. The left arm is mirrored.")]
    [SerializeField] private Vector3 impactArmDirection = new Vector3(0.2f, -1f, 0.7f);

    [Tooltip("Degrees each elbow bends at impact. Positive = a human elbow.")]
    [SerializeField, Range(-90f, 150f)] private float impactElbowBend = 0f;

    [Tooltip("Degrees the torso leans at impact. Positive = forward.")]
    [SerializeField, Range(-45f, 90f)] private float impactWaistAngle = 70f;

    [Tooltip("Degrees each thigh swings forward at impact. Foot grounding lowers the body to match.")]
    [SerializeField, Range(0f, 80f)] private float impactSquatAngle = 55f;

    [Header("Legs")]
    [Tooltip("Knee bend = squat angle x this. 2 keeps the foot under the hip when thigh and shin match.")]
    [SerializeField, Range(0f, 3f)] private float kneeRatio = 2f;

    [Header("Slam (during locked)")]
    [Tooltip("From raised (0) to impact (1) over the locked time. Reach 1 before the end of the time.")]
    [SerializeField] private AnimationCurve slamCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.6f, 0f), new Keyframe(0.9f, 1f, 6.7f, 0f));

    [Header("Return")]
    [Tooltip("How the walk pose takes the body back. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve lowerCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Debug")]
    [Tooltip("Draws each arm's wanted direction from its shoulder (needs Gizmos on in the Game view).")]
    [SerializeField] private bool drawArmDirections = false;

    private HumanoidRig rig;

    private void Awake()
    {
        rig = GetComponent<HumanoidRig>();
    }

    protected override void OnPose(AttackPhase phase, float progress)
    {
        float weight = WeightFor(phase, progress);
        float slam = SlamFor(phase, progress);

        // The waist first: the arms are its children, so their directions are measured after it.
        PoseWaist(weight, slam);

        PoseArm(rig.ShoulderRight, rig.ElbowRight, 1f, weight, slam);
        PoseArm(rig.ShoulderLeft, rig.ElbowLeft, -1f, weight, slam);

        // The squat lifts the soles, and HumanoidFootGrounding (runs later) lowers the body to match.
        PoseLeg(rig.HipRight, rig.KneeRight, weight, slam);
        PoseLeg(rig.HipLeft, rig.KneeLeft, weight, slam);
    }

    private void PoseLeg(RigJoint hipJoint, RigJoint kneeJoint, float weight, float slam)
    {
        Transform hip = hipJoint.Pivot;
        Transform knee = kneeJoint.Pivot;
        if (hip == null || knee == null) return;

        Quaternion walkHip = hip.localRotation;
        Quaternion walkKnee = knee.localRotation;

        // Negative X swings the thigh forward, positive X bends the knee.
        float angle = Mathf.Lerp(raisedSquatAngle, impactSquatAngle, slam);
        Quaternion squatHip = Quaternion.Euler(-angle, 0f, 0f) * hipJoint.RestRotation;
        Quaternion squatKnee = Quaternion.Euler(angle * kneeRatio, 0f, 0f) * kneeJoint.RestRotation;

        hip.localRotation = Quaternion.Slerp(walkHip, squatHip, weight);
        knee.localRotation = Quaternion.Slerp(walkKnee, squatKnee, weight);
    }

    private void PoseWaist(float weight, float slam)
    {
        Transform waist = rig.Waist.Pivot;
        if (waist == null) return;

        // The walk pose has already run this frame (its lean included).
        Quaternion walkWaist = waist.localRotation;

        float angle = Mathf.Lerp(raisedWaistAngle, impactWaistAngle, slam);
        Quaternion slamWaist = Quaternion.Euler(angle, 0f, 0f) * rig.Waist.RestRotation;

        waist.localRotation = Quaternion.Slerp(walkWaist, slamWaist, weight);
    }

    // side: +1 = right arm, -1 = left arm (mirrors the directions and the elbow axis).
    private void PoseArm(RigJoint shoulderJoint, RigJoint elbowJoint, float side, float weight, float slam)
    {
        Transform shoulder = shoulderJoint.Pivot;
        Transform elbow = elbowJoint.Pivot;
        if (shoulder == null || elbow == null) return;

        Quaternion walkShoulder = shoulder.localRotation;
        Quaternion walkElbow = elbow.localRotation;

        // At rest the upper arm points from the shoulder to the elbow, in the parent's space.
        Vector3 restDirection = shoulderJoint.RestRotation * elbowJoint.RestPosition;

        Quaternion raised = AimShoulder(shoulderJoint, restDirection, Mirror(raisedArmDirection, side));
        Quaternion impact = AimShoulder(shoulderJoint, restDirection, Mirror(impactArmDirection, side));
        Quaternion slamShoulder = Quaternion.Slerp(raised, impact, slam);

        // Right elbow bends around -Y, left around +Y.
        float bend = Mathf.Lerp(raisedElbowBend, impactElbowBend, slam);
        Quaternion slamElbow = Quaternion.Euler(0f, -bend * side, 0f) * elbowJoint.RestRotation;

        shoulder.localRotation = Quaternion.Slerp(walkShoulder, slamShoulder, weight);
        elbow.localRotation = Quaternion.Slerp(walkElbow, slamElbow, weight);

        if (drawArmDirections)
        {
            Vector3 wanted = Vector3.Slerp(Mirror(raisedArmDirection, side).normalized,
                Mirror(impactArmDirection, side).normalized, slam);
            Debug.DrawRay(shoulder.position, transform.TransformDirection(wanted) * 2f, Color.cyan);
        }
    }

    // The shoulder rotation that turns the rest direction toward a direction given in the boss's space.
    private Quaternion AimShoulder(RigJoint shoulderJoint, Vector3 restDirection, Vector3 bossDirection)
    {
        Vector3 world = transform.TransformDirection(bossDirection);
        Vector3 wanted = shoulderJoint.Pivot.parent.InverseTransformDirection(world);
        return Quaternion.FromToRotation(restDirection, wanted) * shoulderJoint.RestRotation;
    }

    private static Vector3 Mirror(Vector3 direction, float side)
    {
        return new Vector3(direction.x * side, direction.y, direction.z);
    }

    // How much of the slam pose to show over the walk pose.
    private float WeightFor(AttackPhase phase, float progress)
    {
        switch (phase)
        {
            case AttackPhase.Tracking:
                return raiseCurve.Evaluate(Mathf.Clamp01(progress / raisePortion));
            case AttackPhase.Return:
                return 1f - lowerCurve.Evaluate(progress);
            default:
                return 1f;
        }
    }

    // Where the body is between the raised pose (0) and the impact pose (1).
    private float SlamFor(AttackPhase phase, float progress)
    {
        switch (phase)
        {
            case AttackPhase.Tracking:
                return 0f;
            case AttackPhase.Locked:
                return slamCurve.Evaluate(progress);
            default:
                return 1f;
        }
    }
}
