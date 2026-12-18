using UnityEngine;

// A humanoid's one-arm slash: the arm rises (the wind-up the player reads), holds, then swings
// across the body while the torso turns with it. Poses the waist and one arm only.
// The swing starts before the release, so the cut leaves mid-swing. Right or left arm by 'side',
// and the slash direction (down, rising) is only the pose numbers, so one script serves all.
[DefaultExecutionOrder(50)]
public class HumanoidDiagonalSlashMotion : HumanoidPoseMotion
{
    public enum Side { Right, Left }

    [Header("1. Raise (during tracking), held through locked")]
    [Tooltip("The part of the tracking time spent raising the arm. After that it is held up.")]
    [SerializeField, Range(0.1f, 1f)] private float raisePortion = 0.7f;

    [Tooltip("How the body moves from the walk pose to the raised pose. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve raiseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Where the upper arm points when raised, written for the RIGHT arm (the left is mirrored). Boss space: +Z forward, +X its right.")]
    [SerializeField] private Vector3 raisedArmDirection = new Vector3(0.7f, 1f, -0.4f);

    [Tooltip("Degrees the elbow bends. Positive = inward.")]
    [SerializeField, Range(-90f, 150f)] private float raisedElbowBend = 20f;

    [Tooltip("Degrees the torso leans. Positive = forward, negative = back.")]
    [SerializeField, Range(-45f, 90f)] private float raisedWaistAngle = -10f;

    [Tooltip("Degrees the torso turns, right-arm sign: positive = toward the arm's side (the arm goes back). Flipped for the left.")]
    [SerializeField, Range(-90f, 90f)] private float raisedWaistTwist = 30f;

    [Header("2. Swing")]
    [Tooltip("When the swing starts, as a part of the locked phase (0 to 1). The release comes at the end of it, so a lower value = the cut leaves later in the swing.")]
    [SerializeField, Range(0f, 1f)] private float swingStartPortion = 0.6f;

    [Tooltip("Seconds the swing takes.")]
    [SerializeField, Min(0.05f)] private float swingTime = 0.25f;

    [Tooltip("Shape of the swing (0 = raised, 1 = end pose). Steep at the end = a hard chop.")]
    [SerializeField] private AnimationCurve swingCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 0.5f), new Keyframe(1f, 1f, 2.5f, 0f));

    [Tooltip("Where the upper arm points at the end of the swing (right-arm direction). Across and down = a diagonal chop; across and up = a rising cut.")]
    [SerializeField] private Vector3 swungArmDirection = new Vector3(-0.5f, -0.5f, 0.9f);

    [Tooltip("Degrees the elbow bends at the end. Positive = inward.")]
    [SerializeField, Range(-90f, 150f)] private float swungElbowBend = 0f;

    [Tooltip("Degrees the torso leans at the end. Positive = forward.")]
    [SerializeField, Range(-45f, 90f)] private float swungWaistAngle = 35f;

    [Tooltip("Degrees the torso turns at the end, right-arm sign. Negative = the arm comes across.")]
    [SerializeField, Range(-90f, 90f)] private float swungWaistTwist = -35f;

    [Header("3. Return, and shared")]
    [Tooltip("How the walk pose takes the body back. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve lowerCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Which arm slashes.")]
    [SerializeField] private Side side = Side.Right;

    [Tooltip("Where the cut leaves from (an empty child, e.g. at chest height). Empty = the boss's feet.")]
    [SerializeField] private Transform releasePoint;

    [Tooltip("Draws the arm's wanted direction from the shoulder (needs Gizmos on in the Game view).")]
    [SerializeField] private bool drawArmDirections = false;

    // Seconds since the swing began. Own timer, because the phases' lengths are not known here.
    private float swingTimer;

    private PoseParts Parts => side == Side.Right
        ? PoseParts.Waist | PoseParts.RightArm
        : PoseParts.Waist | PoseParts.LeftArm;

    // The twist is not mirrored by the arm code, so it flips for the left.
    private float TwistSign => side == Side.Right ? 1f : -1f;

    private BodyPose Raised => new BodyPose(raisedArmDirection, raisedElbowBend, raisedWaistAngle, 0f, raisedWaistTwist * TwistSign);
    private BodyPose Swung => new BodyPose(swungArmDirection, swungElbowBend, swungWaistAngle, 0f, swungWaistTwist * TwistSign);

    protected override Vector3 ReleaseOrigin => releasePoint != null ? releasePoint.position : base.ReleaseOrigin;

    protected override void OnPose(AttackPhase phase, float progress)
    {
        // Counts from the late part of locked through the follow-through and the return.
        bool swinging = phase == AttackPhase.Release
            || phase == AttackPhase.FollowThrough
            || phase == AttackPhase.Return
            || (phase == AttackPhase.Locked && progress >= swingStartPortion);

        if (swinging)
            swingTimer += Time.deltaTime;
        else
            swingTimer = 0f;

        float weight;   // walk pose (0) -> slash pose (1)
        switch (phase)
        {
            case AttackPhase.Tracking:
                weight = raiseCurve.Evaluate(Mathf.Clamp01(progress / raisePortion));
                break;
            case AttackPhase.Return:
                weight = 1f - lowerCurve.Evaluate(progress);
                break;
            default:
                weight = 1f;
                break;
        }

        float swing = swingCurve.Evaluate(Mathf.Clamp01(swingTimer / swingTime));
        BodyPose pose = BodyPose.Lerp(Raised, Swung, swing);

        ApplyPose(pose, weight, 0f, drawArmDirections, Parts);
    }

    protected override void OnStopped()
    {
        swingTimer = 0f;
    }
}
