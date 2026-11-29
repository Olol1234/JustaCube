using UnityEngine;

// An attack with no animation: it only runs the timed steps and sends the signals, so a fight can
// be built and tested before the real motions exist. A colored cue shows the current step.
//
// It poses nothing, but it still needs the execution order: the release point can sit on a limb
// (the muzzle), so it must be read after the walk pose has posed that limb.
[DefaultExecutionOrder(50)]
public class WaitMotion : AttackMotion
{
    [Tooltip("Where the attack comes from, e.g. the muzzle. Empty = this object's position (the feet on an enemy root).")]
    [SerializeField] private Transform releasePoint;

    [Header("Cue")]
    [Tooltip("A small sphere (no collider) that is shown during the attack and colored by step. Optional.")]
    [SerializeField] private Renderer cue;

    [SerializeField] private Color trackingColor = Color.yellow;
    [SerializeField] private Color lockedColor = Color.red;
    [Tooltip("Only seen between releases, when an attack has more than one.")]
    [SerializeField] private Color releaseColor = Color.white;
    [SerializeField] private Color followThroughColor = Color.green;
    [SerializeField] private Color returnColor = Color.blue;

    // The cue's own copy of its material, so coloring it does not change other objects.
    private Material cueMaterial;

    protected override Vector3 ReleaseOrigin =>
        releasePoint != null ? releasePoint.position : base.ReleaseOrigin;

    private void Awake()
    {
        if (cue != null)
        {
            cueMaterial = cue.material;
            cue.enabled = false;
        }
    }

    private void OnDestroy()
    {
        // A material made through renderer.material is not destroyed with its object.
        if (cueMaterial != null)
        {
            Destroy(cueMaterial);
        }
    }

    protected override void OnPose(AttackPhase phase, float progress)
    {
        Color color = ColorFor(phase);

        // Temporary aim line, to check that the aim follows and then locks.
        Debug.DrawLine(ReleaseOrigin, AimPoint, color);

        if (cue != null)
        {
            cue.enabled = true;
            cueMaterial.color = color;
        }
    }

    protected override void OnStopped()
    {
        if (cue != null)
        {
            cue.enabled = false;
        }
    }

    private Color ColorFor(AttackPhase phase)
    {
        switch (phase)
        {
            case AttackPhase.Tracking: return trackingColor;
            case AttackPhase.Locked: return lockedColor;
            case AttackPhase.Release: return releaseColor;
            case AttackPhase.FollowThrough: return followThroughColor;
            default: return returnColor;
        }
    }
}
