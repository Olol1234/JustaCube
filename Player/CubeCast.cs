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
    public bool Play(CastCommit commit, float activeTime)
    {
        if (commit == null || IsPlaying) return false;
        if (!roller.BeginControl(commit.controlMode)) return false;

        IsPlaying = true;
        routine = StartCoroutine(Run(commit, Mathf.Max(0f, activeTime)));
        return true;
    }

    // Stops the hold where it is and gives the cube back to the roller.
    public void Cancel()
    {
        if (!IsPlaying) return;

        if (routine != null) StopCoroutine(routine);
        routine = null;
        IsPlaying = false;

        if (roller != null) roller.EndControl();
    }

    private IEnumerator Run(CastCommit commit, float activeTime)
    {
        Vector3 start = transform.position;
        float total = activeTime + commit.recoveryTime;
        float elapsed = 0f;

        while (elapsed < total)
        {
            elapsed += Time.deltaTime;
            float lift = commit.floatHeight * FloatAmount(commit, activeTime, elapsed);
            transform.position = start + Vector3.up * lift;
            yield return null;
        }

        transform.position = start;
        routine = null;
        IsPlaying = false;
        roller.EndControl();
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
