using UnityEngine;
using UnityEngine.SceneManagement;

// Orbits around a target using look input and follows its position only,
// so the camera stays steady while the cube tumbles.
// Has a small state machine: Free (look input orbits) and Locked (the camera
// steers itself toward a Lockable and ignores look input) and Aiming (look input
// orbits again, even if a target is locked, and the follow runs on unscaled time so slow-mo
// does not make the camera lag). Whoever starts an aim calls EnterAim / ExitAim; the camera
// does not know who that is.
// Resting: the look input is ignored and the camera blends to a fixed shot (a Transform placed
// in the scene). The normal orbit keeps being computed underneath, so leaving blends back smoothly.
[RequireComponent(typeof(TargetFinder))]
public class ThirdPersonCamera : MonoBehaviour
{
    private enum CameraState { Free, Locked, Aiming, Resting }

    // Announced so other scripts (e.g. the lock-on marker) can react without the camera knowing them.
    public event System.Action<Lockable> TargetLocked;
    public event System.Action TargetUnlocked;

    [SerializeField] private Transform target;
    [SerializeField] private InputReader input;
    [SerializeField] private CameraSettings settings;

    private TargetFinder finder;
    private CameraState state = CameraState.Free;
    private CameraState stateBeforeAim = CameraState.Free;   // Free or Locked, restored by ExitAim
    private Lockable lockedTarget;

    private float yaw;
    private float pitch;
    private float yawVelocity;
    private float pitchVelocity;
    private Vector3 focusPoint;
    private Vector3 focusVelocity;

    // How far the camera currently gets along each cast. Infinity = take the first result as is.
    private float currentLift = Mathf.Infinity;
    private float currentDistance = Mathf.Infinity;

    private Transform restShot;
    private float restBlend;   // 0 = normal orbit, 1 = fully on the rest shot

    public bool IsResting => state == CameraState.Resting;

    // Current orbit angles in degrees, read by Checkpoint to save the view.
    public float Yaw => yaw;
    public float Pitch => pitch;

    private void Awake()
    {
        finder = GetComponent<TargetFinder>();
    }

    private void Start()
    {
        yaw = transform.eulerAngles.y;
        pitch = settings.startPitch;

        // Continue from the saved view after a reload or a loaded game.
        if (RunState.TryGetSpawn(SceneManager.GetActiveScene().name, out _, out float savedYaw, out float savedPitch))
        {
            yaw = savedYaw;
            pitch = Mathf.Clamp(savedPitch, settings.minPitch, settings.maxPitch);
        }

        if (target != null) focusPoint = FocusTarget();
    }

    private void OnEnable()
    {
        if (input != null)
        {
            input.Enable();
            input.LockOnPerformed += OnLockOn;
            input.ReleaseCursorPerformed += OnReleaseCursor;
            input.CaptureCursorPerformed += OnCaptureCursor;
        }
        if (settings != null && settings.lockCursor) SetCursorLocked(true);
    }

    private void OnDisable()
    {
        if (input != null)
        {
            input.LockOnPerformed -= OnLockOn;
            input.ReleaseCursorPerformed -= OnReleaseCursor;
            input.CaptureCursorPerformed -= OnCaptureCursor;
            input.Disable();
        }
        SetCursorLocked(false);
    }

    // The game sets the cursor state itself: the Editor's own Esc handling frees the mouse
    // without Cursor.lockState reliably showing it.
    private void OnReleaseCursor() => SetCursorLocked(false);

    private void OnCaptureCursor()
    {
        // Resting keeps the cursor free, so a click on the rest menu does not lock it again.
        if (state == CameraState.Resting) return;
        if (settings != null && settings.lockCursor) SetCursorLocked(true);
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    // Lock key: unlock if locked, otherwise lock onto the best target (if any).
    private void OnLockOn()
    {
        // The lock key does nothing mid-aim or while resting (it would leave the rest shot).
        if (state == CameraState.Aiming || state == CameraState.Resting) return;

        if (state == CameraState.Locked)
        {
            Unlock();
            return;
        }

        Lockable best = finder.FindBest();
        if (best == null) return;

        lockedTarget = best;
        state = CameraState.Locked;
        yawVelocity = 0f;
        pitchVelocity = 0f;
        TargetLocked?.Invoke(best);
    }

    private void Unlock()
    {
        lockedTarget = null;
        state = CameraState.Free;
        TargetUnlocked?.Invoke();
    }

    // Frees the camera for manual aim. A locked target stays remembered, so ExitAim can go back to it.
    public void EnterAim()
    {
        if (state == CameraState.Aiming) return;
        stateBeforeAim = state;
        state = CameraState.Aiming;
    }

    // Returns to what the camera was doing before the aim. If it was locked and that target is
    // gone by now, it unlocks instead of pointing at nothing.
    public void ExitAim()
    {
        if (state != CameraState.Aiming) return;

        yawVelocity = 0f;
        pitchVelocity = 0f;

        if (stateBeforeAim == CameraState.Locked && lockedTarget == null)
        {
            Unlock();
            return;
        }
        state = stateBeforeAim;
    }

    // Blends to a fixed shot and ignores look input. A lock is dropped (nothing to look at while resting).
    public void EnterRest(Transform shot)
    {
        if (shot == null || state == CameraState.Resting) return;

        if (state == CameraState.Locked) Unlock();
        restShot = shot;
        state = CameraState.Resting;
        yawVelocity = 0f;
        pitchVelocity = 0f;

        // The rest menu needs the mouse.
        SetCursorLocked(false);
    }

    // Back to free look. The blend eases out on its own in LateUpdate.
    public void ExitRest()
    {
        if (state != CameraState.Resting) return;
        state = CameraState.Free;

        if (settings != null && settings.lockCursor) SetCursorLocked(true);
    }

    private void LateUpdate()
    {
        if (target == null || settings == null) return;

        // The target was destroyed or turned off (a dead enemy) while locked.
        if (state == CameraState.Locked && (lockedTarget == null || !lockedTarget.isActiveAndEnabled))
            Unlock();

        // Slow-mo must not make the camera lag behind the cube, so aiming follows on unscaled time.
        bool unscaled = state == CameraState.Aiming || state == CameraState.Resting;
        float followDelta = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        focusPoint = Vector3.SmoothDamp(focusPoint, FocusTarget(), ref focusVelocity,
            settings.followSmoothTime, Mathf.Infinity, followDelta);

        switch (state)
        {
            case CameraState.Free:
            case CameraState.Aiming: UpdateFree(); break;
            case CameraState.Locked: UpdateLocked(); break;
            // Resting: yaw and pitch stay as they are.
        }

        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = ResolvePivot(followDelta);
        Vector3 back = orbit * Vector3.back;
        currentDistance = Ease(currentDistance, ClearDistance(pivot, back, settings.distance), followDelta);
        Vector3 position = pivot + back * currentDistance;
        Quaternion rotation = Quaternion.Euler(pitch + settings.tiltOffset, yaw, 0f);

        BlendRestShot(ref position, ref rotation);
        transform.SetPositionAndRotation(position, rotation);
    }

    // The look-at point sits above the cube, so it can end up inside a low ceiling.
    // Cast from the cube toward it and stop short of whatever is in the way.
    private Vector3 ResolvePivot(float delta)
    {
        Vector3 toFocus = focusPoint - target.position;
        float length = toFocus.magnitude;
        if (length < 0.001f) return focusPoint;

        Vector3 direction = toFocus / length;
        currentLift = Ease(currentLift, ClearDistance(target.position, direction, length), delta);
        return target.position + direction * currentLift;
    }

    // How far a camera-sized sphere can travel before it hits something on the collision mask.
    private float ClearDistance(Vector3 from, Vector3 direction, float maxDistance)
    {
        return Physics.SphereCast(from, settings.collisionRadius, direction, out RaycastHit hit,
            maxDistance, settings.collisionMask, QueryTriggerInteraction.Ignore)
            ? hit.distance
            : maxDistance;
    }

    // Pulls in at once (never shows the inside of a wall) and eases back out.
    private float Ease(float current, float allowed, float delta)
    {
        if (allowed < current || float.IsInfinity(current)) return allowed;
        return Mathf.MoveTowards(current, allowed, settings.collisionReturnSpeed * delta);
    }

    // Moves the blend toward 1 while resting and back to 0 after, then mixes the orbit pose with the shot.
    private void BlendRestShot(ref Vector3 position, ref Quaternion rotation)
    {
        float goal = state == CameraState.Resting ? 1f : 0f;
        restBlend = Mathf.MoveTowards(restBlend, goal, Time.unscaledDeltaTime / settings.restBlendTime);

        if (restBlend <= 0f || restShot == null) return;

        float eased = Mathf.SmoothStep(0f, 1f, restBlend);
        position = Vector3.Lerp(position, restShot.position, eased);
        rotation = Quaternion.Slerp(rotation, restShot.rotation, eased);
    }

    private void UpdateFree()
    {
        // With cursor locking on, a freed cursor (Esc in the Editor) must not turn the camera.
        bool canLook = !settings.lockCursor || Cursor.lockState == CursorLockMode.Locked;
        Vector2 look = input != null && canLook ? input.Look : Vector2.zero;
        yaw += look.x * settings.sensitivity;
        pitch += look.y * settings.sensitivity * (settings.invertY ? 1f : -1f);
        pitch = Mathf.Clamp(pitch, settings.minPitch, settings.maxPitch);
    }

    // Look input is ignored: yaw and pitch ease toward the direction from the cube to the target.
    private void UpdateLocked()
    {
        Vector3 toTarget = lockedTarget.AimPosition - focusPoint;
        float horizontal = new Vector2(toTarget.x, toTarget.z).magnitude;

        // Directly above or below the cube there is no meaningful yaw, so keep the current one.
        float wantedYaw = horizontal > 0.01f ? Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg : yaw;

        // Looking down gives positive pitch, so a target above the cube gives a negative angle.
        float wantedPitch = -Mathf.Atan2(toTarget.y, horizontal) * Mathf.Rad2Deg + settings.lockPitchOffset;
        wantedPitch = Mathf.Clamp(wantedPitch, settings.minPitch, settings.maxPitch);

        yaw = Mathf.SmoothDampAngle(yaw, wantedYaw, ref yawVelocity, settings.lockTurnSmoothTime);
        pitch = Mathf.SmoothDampAngle(pitch, wantedPitch, ref pitchVelocity, settings.lockTurnSmoothTime);
    }

    private Vector3 FocusTarget() => target.position + Vector3.up * settings.heightOffset;
}
