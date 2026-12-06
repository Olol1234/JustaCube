using UnityEngine;

// A humanoid's one-arm hammer swing: the right arm rises (the wind-up the player reads), holds,
// then swings down across the body at the release while the torso turns with it. Poses the waist
// and the right arm only; the legs and the left arm keep the walk pose. The hammer is held by a
// HammerGrip on the arm (see HammerSlamData), so this motion IS the swing.
// Pair it with a hammer asset whose swingTime matches the Swing time below.
[DefaultExecutionOrder(50)]
public class HumanoidHammerSwingMotion : HumanoidPoseMotion
{
    [Header("1. Raise (during tracking), held through locked")]
    [Tooltip("The part of the tracking time spent raising the arm. After that it is held up.")]
    [SerializeField, Range(0.1f, 1f)] private float raisePortion = 0.7f;

    [Tooltip("How the body moves from the walk pose to the raised pose. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve raiseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Where the right upper arm points when raised, in the boss's space (+Z forward, +X its right).")]
    [SerializeField] private Vector3 raisedArmDirection = new Vector3(0.7f, 1f, -0.4f);

    [Tooltip("Degrees the elbow bends. Positive = inward.")]
    [SerializeField, Range(-90f, 150f)] private float raisedElbowBend = 20f;

    [Tooltip("Degrees the torso leans. Positive = forward, negative = back.")]
    [SerializeField, Range(-45f, 90f)] private float raisedWaistAngle = -10f;

    [Tooltip("Degrees the torso turns. Positive = toward the boss's right (the hammer arm goes back).")]
    [SerializeField, Range(-90f, 90f)] private float raisedWaistTwist = 30f;

    [Header("2. Swing (from the release)")]
    [Tooltip("Seconds the swing takes. Keep it equal to the hammer asset's Swing Time, and below the shortest follow-through.")]
    [SerializeField, Min(0.05f)] private float swingTime = 0.25f;

    [Tooltip("Shape of the swing (0 = raised, 1 = end pose). Steep at the end = a hard chop.")]
    [SerializeField] private AnimationCurve swingCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 0.5f), new Keyframe(1f, 1f, 2.5f, 0f));

    [Tooltip("Where the right upper arm points at the end of the swing. Across and down = a diagonal chop; level and across = a side swing.")]
    [SerializeField] private Vector3 swungArmDirection = new Vector3(-0.5f, -0.5f, 0.9f);

    [Tooltip("Degrees the elbow bends at the end. Positive = inward.")]
    [SerializeField, Range(-90f, 150f)] private float swungElbowBend = 0f;

    [Tooltip("Degrees the torso leans at the end. Positive = forward.")]
    [SerializeField, Range(-45f, 90f)] private float swungWaistAngle = 35f;

    [Tooltip("Degrees the torso turns at the end. Negative = toward the boss's left (the arm comes across).")]
    [SerializeField, Range(-90f, 90f)] private float swungWaistTwist = -35f;

    [Header("3. Return, and shared")]
    [Tooltip("How the walk pose takes the body back. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve lowerCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Draws the arm's wanted direction from the shoulder (needs Gizmos on in the Game view).")]
    [SerializeField] private bool drawArmDirections = false;

    private const PoseParts Parts = PoseParts.Waist | PoseParts.RightArm;

    // Seconds since the swing began (the start of the follow-through). Own timer, because the
    // follow-through's length is random and its progress says nothing about seconds.
    private float swingTimer;

    private BodyPose Raised => new BodyPose(raisedArmDirection, raisedElbowBend, raisedWaistAngle, 0f, raisedWaistTwist);
    private BodyPose Swung => new BodyPose(swungArmDirection, swungElbowBend, swungWaistAngle, 0f, swungWaistTwist);

    protected override void OnPose(AttackPhase phase, float progress)
    {
        // Counts through the follow-through and the return, so a short follow-through cannot
        // leave the swing half done when the return starts.
        if (phase == AttackPhase.FollowThrough || phase == AttackPhase.Return)
            swingTimer += Time.deltaTime;
        else
            swingTimer = 0f;

        float weight;   // walk pose (0) -> hammer pose (1)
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
