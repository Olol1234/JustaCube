using UnityEngine;

// An attack motion that poses a humanoid's waist, arms and legs from a few numbers.
// It has no Inspector fields, so each subclass can order its own settings by phase.
[RequireComponent(typeof(HumanoidRig))]
public abstract class HumanoidPoseMotion : AttackMotion
{
    // One full-body pose. Arm direction = the right upper arm in the boss's space (+Z forward),
    // mirrored for the left. Positive elbow bend = inward, positive waist = forward lean.
    protected struct BodyPose
    {
        public Vector3 armDirection;
        public float elbowBend;
        public float waistAngle;
        public float squatAngle;
        public float waistTwist;   // around the spine; positive turns the torso toward the boss's right

        public BodyPose(Vector3 armDirection, float elbowBend, float waistAngle, float squatAngle,
            float waistTwist = 0f)
        {
            this.armDirection = armDirection;
            this.elbowBend = elbowBend;
            this.waistAngle = waistAngle;
            this.squatAngle = squatAngle;
            this.waistTwist = waistTwist;
        }

        public static BodyPose Lerp(BodyPose a, BodyPose b, float t)
        {
            return new BodyPose(
                Vector3.Slerp(a.armDirection.normalized, b.armDirection.normalized, t),
                Mathf.Lerp(a.elbowBend, b.elbowBend, t),
                Mathf.Lerp(a.waistAngle, b.waistAngle, t),
                Mathf.Lerp(a.squatAngle, b.squatAngle, t),
                Mathf.Lerp(a.waistTwist, b.waistTwist, t));
        }
    }

    // Which body parts a pose is applied to. A part left out keeps the walk pose.
    [System.Flags]
    protected enum PoseParts
    {
        Waist = 1,
        RightArm = 2,
        LeftArm = 4,
        Legs = 8,
        All = Waist | RightArm | LeftArm | Legs
    }

    protected HumanoidRig Rig { get; private set; }

    // Protected virtual so a subclass can add to it (a private Awake there would hide this one).
    protected virtual void Awake()
    {
        Rig = GetComponent<HumanoidRig>();
    }

    // Blends from the walk pose (already applied this frame) to the given pose.
    // weight: 0 = walk pose, 1 = the given pose. kneeRatio: knee bend = squat angle x this.
    protected void ApplyPose(BodyPose pose, float weight, float kneeRatio, bool drawArms,
        PoseParts parts = PoseParts.All)
    {
        // The waist first: the arms are its children, so their directions are measured after it.
        if ((parts & PoseParts.Waist) != 0) PoseWaist(pose.waistAngle, pose.waistTwist, weight);

        if ((parts & PoseParts.RightArm) != 0)
            PoseArm(Rig.ShoulderRight, Rig.ElbowRight, 1f, pose, weight, drawArms);
        if ((parts & PoseParts.LeftArm) != 0)
            PoseArm(Rig.ShoulderLeft, Rig.ElbowLeft, -1f, pose, weight, drawArms);

        // The squat lifts the soles, and HumanoidFootGrounding (runs later) lowers the body to match.
        if ((parts & PoseParts.Legs) != 0)
        {
            PoseLeg(Rig.HipRight, Rig.KneeRight, pose.squatAngle, kneeRatio, weight);
            PoseLeg(Rig.HipLeft, Rig.KneeLeft, pose.squatAngle, kneeRatio, weight);
        }
    }

    private void PoseWaist(float angle, float twist, float weight)
    {
        Transform waist = Rig.Waist.Pivot;
        if (waist == null) return;

        // Twist around the spine first, then lean: the lean stays forward while the shoulders turn.
        Quaternion target = Quaternion.Euler(angle, 0f, 0f) * Quaternion.Euler(0f, twist, 0f)
            * Rig.Waist.RestRotation;
        waist.localRotation = Quaternion.Slerp(waist.localRotation, target, weight);
    }

    // side: +1 = right arm, -1 = left arm (mirrors the direction and the elbow axis).
    private void PoseArm(RigJoint shoulderJoint, RigJoint elbowJoint, float side, BodyPose pose,
        float weight, bool drawArms)
    {
        Transform shoulder = shoulderJoint.Pivot;
        Transform elbow = elbowJoint.Pivot;
        if (shoulder == null || elbow == null) return;

        Quaternion targetShoulder = AimArm(shoulderJoint, elbowJoint, pose.armDirection, side);
        Quaternion targetElbow = BendElbow(elbowJoint, side, pose.elbowBend);

        shoulder.localRotation = Quaternion.Slerp(shoulder.localRotation, targetShoulder, weight);
        elbow.localRotation = Quaternion.Slerp(elbow.localRotation, targetElbow, weight);

        if (drawArms)
        {
            Vector3 wanted = Mirror(pose.armDirection, side).normalized;
            Debug.DrawRay(shoulder.position, transform.TransformDirection(wanted) * 2f, Color.cyan);
        }
    }

    // Negative X swings the thigh forward, positive X bends the knee.
    private static void PoseLeg(RigJoint hipJoint, RigJoint kneeJoint, float squatAngle, float kneeRatio, float weight)
    {
        Transform hip = hipJoint.Pivot;
        Transform knee = kneeJoint.Pivot;
        if (hip == null || knee == null) return;

        Quaternion targetHip = Quaternion.Euler(-squatAngle, 0f, 0f) * hipJoint.RestRotation;
        Quaternion targetKnee = Quaternion.Euler(squatAngle * kneeRatio, 0f, 0f) * kneeJoint.RestRotation;

        hip.localRotation = Quaternion.Slerp(hip.localRotation, targetHip, weight);
        knee.localRotation = Quaternion.Slerp(knee.localRotation, targetKnee, weight);
    }

    // The shoulder rotation that points the upper arm along a right-arm direction in the boss's space.
    private Quaternion AimArm(RigJoint shoulderJoint, RigJoint elbowJoint, Vector3 rightArmDirection, float side)
    {
        // At rest the upper arm points from the shoulder to the elbow, in the parent's space.
        Vector3 restDirection = shoulderJoint.RestRotation * elbowJoint.RestPosition;
        Vector3 world = transform.TransformDirection(Mirror(rightArmDirection, side));
        Vector3 wanted = shoulderJoint.Pivot.parent.InverseTransformDirection(world);

        // Like a person: turn the arm to point forward (around up), then swing it to the target.
        // The route sets where the elbow bends: overhead, a positive bend goes in toward the head.
        Quaternion toForward = Quaternion.FromToRotation(restDirection, Vector3.forward);
        Quaternion toWanted = Quaternion.FromToRotation(Vector3.forward, wanted);
        return toWanted * toForward * shoulderJoint.RestRotation;
    }

    // Right elbow bends around -Y, left around +Y. With AimArm, positive = inward.
    private static Quaternion BendElbow(RigJoint elbowJoint, float side, float bend)
    {
        return Quaternion.Euler(0f, -bend * side, 0f) * elbowJoint.RestRotation;
    }

    private static Vector3 Mirror(Vector3 direction, float side)
    {
        return new Vector3(direction.x * side, direction.y, direction.z);
    }
}
