using UnityEngine;

// Attack motion for a body with no joints: squash down, hop in place, release on landing.
// Only the body pivot is scaled and lifted. The root and its collider never move.
public class HopMotion : AttackMotion
{
    [Tooltip("Pivot at floor level, with the visible shape as its child.")]
    [SerializeField] private Transform body;

    [Header("Wind-up (tracking time)")]
    [Tooltip("Height scale at the deepest squash.")]
    [SerializeField, Range(0.2f, 1f)] private float crouchScale = 0.55f;

    [Tooltip("Part of the tracking time spent squashing. The rest holds it.")]
    [SerializeField, Range(0.1f, 1f)] private float crouchPortion = 0.7f;

    [Header("Hop (locked time = air time)")]
    [SerializeField, Min(0f)] private float hopHeight = 2f;

    [Tooltip("Height scale when leaving and nearing the ground.")]
    [SerializeField, Min(1f)] private float stretchScale = 1.35f;

    [Header("Landing (follow-through)")]
    [Tooltip("Height scale on impact. It wobbles back from this.")]
    [SerializeField, Range(0.2f, 1f)] private float landScale = 0.5f;

    private Vector3 restPosition;
    private Vector3 restScale;

    private void Awake()
    {
        restPosition = body.localPosition;
        restScale = body.localScale;
    }

    protected override void OnPose(AttackPhase phase, float progress)
    {
        float height = 1f;
        float lift = 0f;

        switch (phase)
        {
            case AttackPhase.Tracking:
                height = Mathf.Lerp(1f, crouchScale, Mathf.SmoothStep(0f, 1f, progress / crouchPortion));
                break;

            case AttackPhase.Locked:
                // Lands at 90%, because a phase's progress may never reach 1.
                float air = Mathf.Clamp01(progress / 0.9f);
                lift = 4f * hopHeight * air * (1f - air);

                // Stretched when moving fast, normal at the top, eased out of the crouch.
                float stretch = Mathf.Lerp(1f, stretchScale, Mathf.Abs(1f - 2f * air));
                height = air < 1f ? Mathf.Lerp(crouchScale, stretch, air / 0.15f) : landScale;
                break;

            case AttackPhase.Release:
                height = landScale;
                break;

            case AttackPhase.FollowThrough:
                // A fading wobble, so it lands like jelly.
                height = 1f - (1f - landScale) * (1f - progress) * Mathf.Cos(progress * 9f);
                break;
        }

        Apply(height, lift);
    }

    protected override void OnStopped()
    {
        if (body != null) Apply(1f, 0f);
    }

    // Wider as it gets shorter, so it keeps its volume.
    private void Apply(float height, float lift)
    {
        float width = 1f / Mathf.Sqrt(height);
        body.localScale = Vector3.Scale(restScale, new Vector3(width, height, width));
        body.localPosition = restPosition + Vector3.up * lift;
    }
}
