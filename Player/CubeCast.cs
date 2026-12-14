using System.Collections;
using UnityEngine;

// Holds the player cube while a skill plays: the roller refuses input, the cube floats a little,
// and it stays stuck for a recovery afterwards. Knows nothing about the skill it commits for:
// the skill starts it and spawns its own effect. ICancellable, so PlayerAttacker blocks other
// skills while it plays, and knockback or death cancel it safely.
[RequireComponent(typeof(CubeRoller))]
public class CubeCast : MonoBehaviour, ICancellable
{
    public bool IsPlaying { get; private set; }

    private CubeRoller roller;
    private Coroutine routine;
    private System.Action cancelCallback;

    private void Awake()
    {
        roller = GetComponent<CubeRoller>();
    }

    // If the cube is switched off mid-cast, hand control back so the roller is never left frozen.
    private void OnDisable()
    {
        Cancel();
    }

    // Starts the hold. `activeTime` = how long the skill's own action lasts (a swing). Returns false
    // if it can't start (already playing, stunned, controlled by something else): no cooldown then.
    // `direction` = the aim, for the spin (flattened here, zero falls back to the cube's forward).
    // `onCancelled` is called only if the hold is interrupted, never when it finishes by itself, so
    // a skill can cancel its own effect (a hammer already in the world).
    // `customAxis` = the spin axis when the commit says Custom (ignored otherwise; zero = vertical).
    // `onRelease` runs once when the active time ends, for an effect that leaves after the spin.
    public bool Play(CastCommit commit, float activeTime, Vector3 direction = default,
        System.Action onCancelled = null, Vector3 customAxis = default, System.Action onRelease = null)
    {
        if (commit == null || IsPlaying) return false;
        if (!roller.BeginControl(commit.controlMode)) return false;

        cancelCallback = onCancelled;

        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f) flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;

        // Flip: rotating around the sideways axis tips the front of the cube down (a forward tumble).
        // Yaw: around the vertical axis. Custom: the axis the skill passed in.
        Vector3 spinAxis;
        switch (commit.spinAxis)
        {
            case SpinAxis.Yaw:
                spinAxis = Vector3.up;
                break;
            case SpinAxis.Custom:
                spinAxis = customAxis.sqrMagnitude > 0.0001f ? customAxis.normalized : Vector3.up;
                break;
            default:
                spinAxis = Vector3.Cross(Vector3.up, flat.normalized);
                break;
        }

        IsPlaying = true;
        routine = StartCoroutine(Run(commit, Mathf.Max(0f, activeTime), spinAxis, onRelease));
        return true;
    }

    // Stops the hold where it is and gives the cube back to the roller.
    public void Cancel()
    {
        if (!IsPlaying) return;

        if (routine != null) StopCoroutine(routine);
        routine = null;
        IsPlaying = false;

        // Take the callback out first, so it can never run twice.
        System.Action callback = cancelCallback;
        cancelCallback = null;

        if (roller != null) roller.EndControl();
        callback?.Invoke();
    }

    private IEnumerator Run(CastCommit commit, float activeTime, Vector3 spinAxis, System.Action onRelease)
    {
        bool released = false;
        Vector3 start = transform.position;
        Quaternion startRotation = transform.rotation;
        float total = activeTime + commit.recoveryTime;
        float elapsed = 0f;

        while (elapsed < total)
        {
            elapsed += Time.deltaTime;
            float lift = commit.floatHeight * FloatAmount(commit, activeTime, elapsed);
            transform.position = start + Vector3.up * lift;

            float spin = SpinAngle(commit, activeTime, elapsed);
            transform.rotation = Quaternion.AngleAxis(spin, spinAxis) * startRotation;

            if (!released && elapsed >= activeTime)
            {
                released = true;
                onRelease?.Invoke();
                if (!IsPlaying) yield break;   // cancelled from inside the release
            }
            yield return null;
        }

        // Only reached unreleased when both times are 0.
        if (!released) onRelease?.Invoke();

        transform.SetPositionAndRotation(start, startRotation);
        routine = null;
        cancelCallback = null;   // finished by itself: nothing to cancel
        IsPlaying = false;
        roller.EndControl();
    }

    // Degrees turned so far. Follows the curve during the active part, then eases to the nearest
    // full turn (a 360 spin is already there, a partial lean eases back to upright).
    private static float SpinAngle(CastCommit commit, float activeTime, float elapsed)
    {
        if (commit.spinDegrees == 0f) return 0f;

        float progress = activeTime > 0f ? Mathf.Clamp01(elapsed / activeTime) : 1f;
        float angle = commit.spinDegrees * commit.spinCurve.Evaluate(progress);
        if (elapsed <= activeTime) return angle;

        float target = Mathf.Round(commit.spinDegrees / 360f) * 360f;
        float easeLength = Mathf.Min(commit.lowerTime, commit.recoveryTime);
        float ease = easeLength > 0f ? Mathf.Clamp01((elapsed - activeTime) / easeLength) : 1f;
        return Mathf.Lerp(commit.spinDegrees, target, Mathf.SmoothStep(0f, 1f, ease));
    }

    // 0 to 1: rises at the start, stays up through the active part, sinks at the start of the recovery.
    private static float FloatAmount(CastCommit commit, float activeTime, float elapsed)
    {
        float rise = commit.riseTime > 0f ? Mathf.Clamp01(elapsed / commit.riseTime) : 1f;

        // The sink can never be longer than the recovery, or the cube would pop back at the end.
        float lowerLength = Mathf.Min(commit.lowerTime, commit.recoveryTime);
        float lower = 0f;
        if (elapsed > activeTime)
            lower = lowerLength > 0f ? Mathf.Clamp01((elapsed - activeTime) / lowerLength) : 1f;

        return Mathf.SmoothStep(0f, 1f, rise) * (1f - Mathf.SmoothStep(0f, 1f, lower));
    }
}
