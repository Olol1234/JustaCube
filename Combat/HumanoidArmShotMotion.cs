using UnityEngine;

// A humanoid's right arm shot: the arm rises from whatever pose it is in, points at the aim point,
// fires from the muzzle, kicks up and lowers again. It only poses the right shoulder and elbow.
//
// Sharing the arm: the walk pose sets it first every frame. This runs after it and blends from
// that pose toward the aim with a weight (0 = only the walk pose, 1 = only the aim).
// Assumes the arm is straight in the rest pose (a T-pose body).
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(HumanoidRig))]
public class HumanoidArmShotMotion : AttackMotion
{
    [Tooltip("The tip of the right hand, under the right elbow. The shot starts here, and the arm is lined up through it.")]
    [SerializeField] private Transform muzzle;

    [Header("Raise (during tracking)")]
    [Tooltip("The part of the tracking time spent raising the arm. After that it is fully up and only follows.")]
    [SerializeField, Range(0.1f, 1f)] private float raisePortion = 0.7f;

    [Tooltip("How the arm rises. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve raiseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Recoil (during follow-through)")]
    [Tooltip("Degrees the arm kicks upward after the shot. 0 = no kick.")]
    [SerializeField, Range(0f, 90f)] private float recoilAngle = 20f;

    [Tooltip("The kick over the follow-through: 0 = on target, 1 = the full angle. Start and end at 0.")]
    [SerializeField] private AnimationCurve recoilCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f));

    [Header("Lower (during return)")]
    [Tooltip("How the arm lowers. Time and value both go from 0 to 1.")]
    [SerializeField] private AnimationCurve lowerCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Debug")]
    [Tooltip("Draws a line from the muzzle to the aim point: yellow while following, red once locked.")]
    [SerializeField] private bool drawAimLine = true;

    private HumanoidRig rig;

    protected override Vector3 ReleaseOrigin =>
        muzzle != null ? muzzle.position : base.ReleaseOrigin;

    private void Awake()
    {
        rig = GetComponent<HumanoidRig>();

        if (muzzle == null) Debug.LogWarning($"{name}: the arm shot has no muzzle assigned.", this);
    }

    protected override void OnPose(AttackPhase phase, float progress)
    {
        Transform shoulder = rig.ShoulderRight.Pivot;
        Transform elbow = rig.ElbowRight.Pivot;
        if (shoulder == null || elbow == null || muzzle == null) return;

        // 1. Remember the pose the walk made this frame.
        Quaternion walkShoulder = shoulder.localRotation;
        Quaternion walkElbow = elbow.localRotation;

        // 2. Put the arm in its rest pose and measure which way it points there.
        shoulder.localRotation = rig.ShoulderRight.RestRotation;
        elbow.localRotation = rig.ElbowRight.RestRotation;
        Vector3 restDirection = shoulder.parent.InverseTransformDirection(muzzle.position - shoulder.position);

        // 3. Find the shoulder rotation that turns that direction toward the aim point.
        //    Both directions are in the parent's space, which is where localRotation works.
        Vector3 worldDirection = AimPoint - shoulder.position;
        float kick = KickFor(phase, progress) * recoilAngle;
        worldDirection = Vector3.RotateTowards(worldDirection, Vector3.up, kick * Mathf.Deg2Rad, 0f);

        Vector3 wantedDirection = shoulder.parent.InverseTransformDirection(worldDirection);
        Quaternion aimShoulder =
            Quaternion.FromToRotation(restDirection, wantedDirection) * rig.ShoulderRight.RestRotation;

        // 4. Blend from the walk pose to the aim. The aimed elbow is the straight (rest) one.
        float weight = WeightFor(phase, progress);
        shoulder.localRotation = Quaternion.Slerp(walkShoulder, aimShoulder, weight);
        elbow.localRotation = Quaternion.Slerp(walkElbow, rig.ElbowRight.RestRotation, weight);

        if (drawAimLine)
        {
            Debug.DrawLine(muzzle.position, AimPoint, IsAimLocked ? Color.red : Color.yellow);
        }
    }

    // How much of the aim pose to show: rises while tracking, stays full, falls during the return.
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

    // Only the follow-through has recoil, so the arm is dead on target at the release.
    private float KickFor(AttackPhase phase, float progress)
    {
        return phase == AttackPhase.FollowThrough ? recoilCurve.Evaluate(progress) : 0f;
    }
}
