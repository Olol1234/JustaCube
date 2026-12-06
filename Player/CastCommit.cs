using System;
using UnityEngine;

// How the player cube is held while a skill plays: frozen, with a small float, then a recovery
// where it is still stuck. Data only: skill assets embed one as a foldout, like SlamMotion.
// The skill passes the active time (the swing) itself, so only the extra numbers live here.
[Serializable]
public class CastCommit
{
    [Tooltip("Pause keeps the cube's pose and restores it exactly afterwards. Override re-grounds it.")]
    public ControlMode controlMode = ControlMode.Pause;

    [Tooltip("How high the cube floats during the active part (world units). 0 = no float.")]
    [Min(0f)] public float floatHeight = 0.25f;
    [Tooltip("Seconds to rise to the float height at the start.")]
    [Min(0f)] public float riseTime = 0.1f;
    [Tooltip("Seconds to sink back, starting when the active part ends. Cut short by the recovery.")]
    [Min(0f)] public float lowerTime = 0.2f;

    [Header("Spin")]
    [Tooltip("Forward tumble in the aim direction, finished by the end of the active part. 0 = off, 360 = a full flip. Needs a float of 0.2+ so the corners clear the floor.")]
    public float spinDegrees = 0f;
    [Tooltip("Shape of the spin over the active part (0 = start, 1 = done). Steep at the end = a hard finish.")]
    public AnimationCurve spinCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 0.5f),
        new Keyframe(1f, 1f, 2.5f, 0f));

    [Header("Recovery")]
    [Tooltip("Seconds the cube stays stuck after the active part. This is the punishable window.")]
    [Min(0f)] public float recoveryTime = 0.5f;
}
