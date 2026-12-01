using UnityEngine;

// A humanoid's right leg stomp: the leg lifts, holds, slams down and blends back to the walk pose.
// It only poses the right hip and knee. The release comes from the base origin (the boss root).
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(HumanoidRig))]
public class HumanoidStompMotion : AttackMotion
{
    [Header("Raise (during tracking)")]
    [Tooltip("The part of the tracking time spent raising the leg. After that it is held up.")]
    [SerializeField, Range(0.1f, 1f)] private float raisePortion = 0.7f;

    [Tooltip("How the leg rises. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve raiseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Raised pose")]
    [Tooltip("Degrees the thigh swings forward from its rest pose.")]
    [SerializeField, Range(0f, 120f)] private float hipRaiseAngle = 60f;

    [Tooltip("Degrees the knee bends.")]
    [SerializeField, Range(0f, 150f)] private float kneeBendAngle = 80f;

    [Header("Slam (during locked)")]
    [Tooltip("Leg height over the locked time: 1 = raised, 0 = down. Reach 0 before the end of the time.")]
    [SerializeField] private AnimationCurve slamCurve = new AnimationCurve(
        new Keyframe(0f, 1f), new Keyframe(0.6f, 1f), new Keyframe(0.9f, 0f, -6.7f, 0f));

    [Header("Return")]
    [Tooltip("How the walk pose takes the leg back. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve lowerCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private HumanoidRig rig;

    private void Awake()
    {
        rig = GetComponent<HumanoidRig>();
    }

    protected override void OnPose(AttackPhase phase, float progress)
    {
        Transform hip = rig.HipRight.Pivot;
        Transform knee = rig.KneeRight.Pivot;
        if (hip == null || knee == null) return;

        // The walk pose has already run this frame, so these are its rotations.
        Quaternion walkHip = hip.localRotation;
        Quaternion walkKnee = knee.localRotation;

        // Negative X swings the thigh forward, positive X bends the knee.
        float lift = LiftFor(phase, progress);
        Quaternion stompHip = Quaternion.Euler(-hipRaiseAngle * lift, 0f, 0f) * rig.HipRight.RestRotation;
        Quaternion stompKnee = Quaternion.Euler(kneeBendAngle * lift, 0f, 0f) * rig.KneeRight.RestRotation;

        float weight = WeightFor(phase, progress);
        hip.localRotation = Quaternion.Slerp(walkHip, stompHip, weight);
        knee.localRotation = Quaternion.Slerp(walkKnee, stompKnee, weight);
    }

    // How much of the stomp pose to show over the walk pose.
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

    // How high the leg is inside the stomp pose. The drop during locked is the slam.
    private float LiftFor(AttackPhase phase, float progress)
    {
        switch (phase)
        {
            case AttackPhase.Tracking:
                return 1f;
            case AttackPhase.Locked:
                return slamCurve.Evaluate(progress);
            default:
                return 0f;
        }
    }
}
