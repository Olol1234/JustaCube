using UnityEngine;

[CreateAssetMenu(fileName = "CameraSettings", menuName = "TheOneCube/Camera Settings")]
public class CameraSettings : ScriptableObject
{
    [Header("Framing")]
    [Tooltip("Distance from the look-at point.")]
    [Min(0.5f)] public float distance = 6f;

    [Tooltip("Offset above the target the camera looks at.")]
    public float heightOffset = 0.5f;

    [Tooltip("Extra downward tilt in degrees, applied after positioning. Use it to aim lower when Height Offset is high.")]
    [Range(-45f, 45f)] public float tiltOffset = 0f;

    [Header("Orbit")]
    [Tooltip("Degrees per unit of look input.")]
    public float sensitivity = 0.15f;
    public bool invertY;
    [Range(-89f, 89f)] public float minPitch = 5f;
    [Range(-89f, 89f)] public float maxPitch = 70f;
    public float startPitch = 25f;

    [Header("Lock-on")]
    [Tooltip("Seconds the camera takes to swing round to a locked target. Lower = snappier.")]
    [Min(0.01f)] public float lockTurnSmoothTime = 0.15f;
    [Tooltip("Extra pitch (degrees) added while locked, so the camera sits above the cube-to-target line.")]
    [Range(-30f, 45f)] public float lockPitchOffset = 15f;

    [Header("Follow")]
    [Tooltip("Seconds to catch up with the target. 0 = locked on.")]
    [Min(0f)] public float followSmoothTime = 0.12f;

    [Header("Collision")]
    [Tooltip("Layers the camera cannot pass through. Nothing = no collision.")]
    public LayerMask collisionMask;
    [Tooltip("Size of the camera's hit sphere. Larger keeps it further off surfaces.")]
    [Min(0.05f)] public float collisionRadius = 0.35f;
    [Tooltip("Units per second the camera eases back out once the way is clear.")]
    [Min(0.1f)] public float collisionReturnSpeed = 8f;

    [Header("Rest")]
    [Tooltip("Seconds to blend into (and out of) a checkpoint rest shot.")]
    [Min(0.05f)] public float restBlendTime = 1.2f;

    [Header("Cursor")]
    public bool lockCursor = true;
}
