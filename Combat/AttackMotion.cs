using System;
using System.Collections;
using UnityEngine;

// The step an attack is in. Release only takes time when there is more than one release.
public enum AttackPhase { Tracking, Locked, Release, FollowThrough, Return }

// The shared flow of one enemy attack: tracking -> locked -> release(s) -> follow-through ->
// decision point -> return -> finished. It knows nothing about skills or bodies. A subclass only
// fills in what is different through the hooks at the bottom.
//
// Promises to the caller:
//  - Play returns false = nothing changed and no callbacks will come.
//  - A completed attack calls onRelease (once or more), then onDecisionPoint once, then onFinished once.
//  - Cancel (also on disable, safe when idle) calls none of them.
//
// The sequence is written like a coroutine but is NOT started with StartCoroutine. LateUpdate steps
// it right after posing, so the limbs are posed when the release origin is read. (A coroutine
// resumes before LateUpdate, while HumanoidRig still has the joints at rest.)
// A subclass that poses joints needs a DefaultExecutionOrder after the walk pose and before the
// head look, e.g. [DefaultExecutionOrder(50)].
public abstract class AttackMotion : MonoBehaviour, ICancellable
{
    public bool IsPlaying { get; private set; }

    // Once true, the caller should stop turning toward AimPoint.
    public bool IsAimLocked { get; private set; }

    // The world point the attack is aimed at. Follows the target until the aim locks.
    public Vector3 AimPoint { get; private set; }

    // Which release is coming up or happening, starting at 0. For hooks with several releases.
    protected int ReleaseIndex { get; private set; }

    private Transform target;
    private AttackTiming timing;
    private Action<Vector3, Vector3> onRelease;   // origin, aim point
    private Action onDecisionPoint;
    private Action onFinished;

    private IEnumerator sequence;
    private AttackPhase phase;
    private float progress;

    // Goes up on every Play and Cancel. A sequence whose number no longer matches is outdated and
    // must stop. IsPlaying is not enough: Cancel + Play inside a callback makes it true again.
    private int currentRun;

    public bool Play(Transform target, AttackTiming timing, Action<Vector3, Vector3> onRelease,
        Action onDecisionPoint, Action onFinished)
    {
        // Every check comes before any change, so a refused Play leaves nothing half-started.
        if (IsPlaying || !isActiveAndEnabled || target == null || timing == null)
        {
            return false;
        }

        this.target = target;
        this.timing = timing;
        this.onRelease = onRelease;
        this.onDecisionPoint = onDecisionPoint;
        this.onFinished = onFinished;

        IsPlaying = true;
        AimPoint = target.position;
        IsAimLocked = timing.trackingTime <= 0f;
        ReleaseIndex = 0;
        phase = IsAimLocked ? AttackPhase.Locked : AttackPhase.Tracking;
        progress = 0f;

        // Creating the sequence runs none of it. The first step happens in LateUpdate, so no
        // callback can arrive before Play has returned.
        currentRun++;
        sequence = Sequence(currentRun);
        return true;
    }

    public void Cancel()
    {
        if (!IsPlaying)
        {
            return;
        }

        currentRun++;
        End();
    }

    protected virtual void LateUpdate()
    {
        if (!IsPlaying)
        {
            return;
        }

        // Pose first, then step, so a release fired by this step sees posed joints.
        OnPose(phase, progress);
        sequence.MoveNext();
    }

    protected virtual void OnDisable()
    {
        Cancel();
    }

    // Each "yield return null" waits until the next LateUpdate.
    private IEnumerator Sequence(int run)
    {
        foreach (object frame in RunPhase(AttackPhase.Tracking, timing.trackingTime))
        {
            yield return frame;
        }

        if (!IsAimLocked)
        {
            FollowTarget();   // one last sample at the moment of the lock
            IsAimLocked = true;
        }

        foreach (object frame in RunPhase(AttackPhase.Locked, timing.lockedTime))
        {
            yield return frame;
        }

        int releases = Mathf.Max(1, ReleaseCount);
        for (int i = 0; i < releases; i++)
        {
            ReleaseIndex = i;

            if (i > 0)
            {
                foreach (object frame in RunPhase(AttackPhase.Release, GetReleaseGap(i)))
                {
                    yield return frame;
                }
            }

            phase = AttackPhase.Release;
            onRelease?.Invoke(ReleaseOrigin, AimPoint);
            if (run != currentRun) yield break;
        }

        // Rolled once and passed on, so the length does not change while it runs.
        foreach (object frame in RunPhase(AttackPhase.FollowThrough, timing.RollFollowThrough()))
        {
            yield return frame;
        }

        onDecisionPoint?.Invoke();
        if (run != currentRun) yield break;

        foreach (object frame in RunPhase(AttackPhase.Return, timing.returnTime))
        {
            yield return frame;
        }

        // End first (IsPlaying = false), so the caller can call Play from inside onFinished.
        // End clears the callbacks, so keep this one.
        Action finished = onFinished;
        End();
        finished?.Invoke();
    }

    // One timed step: saves the phase and its 0..1 progress each frame. A duration of 0 does
    // nothing, so there is no divide by zero. The caller always waits at least one frame for any
    // longer step, so a slow frame cannot jump past a release.
    private IEnumerable RunPhase(AttackPhase newPhase, float duration)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            phase = newPhase;
            progress = elapsed / duration;

            if (newPhase == AttackPhase.Tracking)
            {
                FollowTarget();
            }

            yield return null;
        }
    }

    // A destroyed target keeps the last point.
    private void FollowTarget()
    {
        if (target != null)
        {
            AimPoint = target.position;
        }
    }

    // The only way out, for both a finished and a cancelled attack.
    private void End()
    {
        IsPlaying = false;
        IsAimLocked = false;
        sequence = null;
        target = null;
        timing = null;
        onRelease = null;
        onDecisionPoint = null;
        onFinished = null;

        OnStopped();
    }

    // ---- Hooks ----

    // Where the attack comes from, read at each release. Override for a muzzle or a foot. The
    // default is this object's position, which on an enemy root is at its feet.
    protected virtual Vector3 ReleaseOrigin => transform.position;

    // How many times the attack releases (at least 1).
    protected virtual int ReleaseCount => 1;

    // Seconds to wait before release number 'index' (1 or higher).
    protected virtual float GetReleaseGap(int index) => 0f;

    // Called every LateUpdate while playing. Pose only the limbs the attack needs, never the root.
    // Progress may never reach exactly 1, and a 0 second phase is never seen.
    protected virtual void OnPose(AttackPhase phase, float progress) { }

    // Called when the attack finishes or is cancelled. Undo anything besides joint poses here
    // (joints reset by themselves once posing stops).
    protected virtual void OnStopped() { }
}
