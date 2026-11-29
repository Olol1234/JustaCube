using System;
using UnityEngine;

// How long each step of one enemy attack lasts: tracking -> locked -> (release) -> follow-through
// -> (decision point) -> return. Release and the decision point are moments, so they have no number.
// Serializable, so each attack entry can hold its own and one motion can make a quick or a heavy
// attack. It keeps no runtime state; the motion owns the timers.
[Serializable]
public class AttackTiming
{
    [Header("Wind-up")]
    [Tooltip("Seconds of wind-up while the aim follows the target. 0 = the aim locks at the start.")]
    [Min(0f)] public float trackingTime = 0.6f;

    [Tooltip("Seconds between the aim locking and the release. This is the dodge window.")]
    [Min(0f)] public float lockedTime = 0.3f;

    [Header("Follow-through")]
    [Tooltip("Shortest time (s) the body stays committed after the release. This is the opening to hit back.")]
    [Min(0f)] public float followThroughMin = 0.3f;

    [Tooltip("Longest follow-through (s). If it is below the min, the min is used.")]
    [Min(0f)] public float followThroughMax = 0.8f;

    [Header("Return")]
    [Tooltip("Seconds the body takes to ease back to standing.")]
    [Min(0f)] public float returnTime = 0.5f;

    // A new random value on every call, so call it once per attack and keep the result.
    public float RollFollowThrough()
    {
        // UnityEngine.Random is written in full because System also has a Random.
        return UnityEngine.Random.Range(followThroughMin, Mathf.Max(followThroughMin, followThroughMax));
    }
}
