using UnityEngine;

// A humanoid's two-arm wind clap: the arms open wide, then snap together in front of the body.
// The clap closes during locked, so the hands meet as the skill releases. The legs keep walking.
[DefaultExecutionOrder(50)]
public class HumanoidClapMotion : HumanoidPoseMotion
{
    [Tooltip("An empty child of the boss root, where the hands meet. The attack starts and aims from here.")]
    [SerializeField] private Transform releasePoint;

    [Header("1. Open (during tracking)")]
    [Tooltip("The part of the tracking time spent opening the arms. After that they are held open.")]
    [SerializeField, Range(0.1f, 1f)] private float openPortion = 0.7f;

    [Tooltip("How the body moves from the walk pose to the open pose. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve openCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Where the right upper arm points when open (+Z forward, +X its right). The left is mirrored.")]
    [SerializeField] private Vector3 openArmDirection = new Vector3(1f, 0.1f, -0.2f);

    [Tooltip("Degrees the elbows bend when open. Positive = inward.")]
    [SerializeField, Range(-90f, 150f)] private float openElbowBend = 15f;

    [Tooltip("Degrees the torso leans when open. Positive = forward, negative = back.")]
    [SerializeField, Range(-45f, 90f)] private float openWaistAngle = -10f;

    [Header("2. Clap (during locked)")]
    [Tooltip("Open (0) to clapped (1) over the locked time. Flat at the start = a held warning.")]
    [SerializeField] private AnimationCurve clapCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.6f, 0f), new Keyframe(0.9f, 1f, 6.7f, 0f));

    [Tooltip("Where the right upper arm points when clapped. Negative X brings it in toward the middle.")]
    [SerializeField] private Vector3 clapArmDirection = new Vector3(-0.25f, -0.35f, 1f);

    [Tooltip("Degrees the elbows bend when clapped. Positive = inward.")]
    [SerializeField, Range(-90f, 150f)] private float clapElbowBend = 20f;

    [Tooltip("Degrees the torso leans when clapped. Positive = forward.")]
    [SerializeField, Range(-45f, 90f)] private float clapWaistAngle = 15f;

    [Header("3. Return, and shared")]
    [Tooltip("How the walk pose takes the body back. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve lowerCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Draws each arm's wanted direction from the shoulder (needs Gizmos on in the Game view).")]
    [SerializeField] private bool drawArmDirections = false;

    private const PoseParts Parts = PoseParts.Waist | PoseParts.RightArm | PoseParts.LeftArm;

    private BodyPose Open => new BodyPose(openArmDirection, openElbowBend, openWaistAngle, 0f);
    private BodyPose Clapped => new BodyPose(clapArmDirection, clapElbowBend, clapWaistAngle, 0f);

    protected override Vector3 ReleaseOrigin =>
        releasePoint != null ? releasePoint.position : base.ReleaseOrigin;

    protected override void Awake()
    {
        base.Awake();

        if (releasePoint == null) Debug.LogWarning($"{name}: the clap has no release point assigned.", this);
    }

    protected override void OnPose(AttackPhase phase, float progress)
    {
        float weight = 1f;   // walk pose (0) -> clap motion (1)
        float clap = 1f;     // open (0) -> clapped (1)

        switch (phase)
        {
            case AttackPhase.Tracking:
                weight = openCurve.Evaluate(Mathf.Clamp01(progress / openPortion));
                clap = 0f;
                break;
            case AttackPhase.Locked:
                clap = clapCurve.Evaluate(progress);
                break;
            case AttackPhase.Return:
                weight = 1f - lowerCurve.Evaluate(progress);
                break;
        }

        ApplyPose(BodyPose.Lerp(Open, Clapped, clap), weight, 0f, drawArmDirections, Parts);
    }
}
