using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// A rest point the player uses through PlayerInteractor. Interact to rest: the checkpoint is saved,
// the player is locked and safe, and the camera blends to a shot. Interact again to leave: a short
// delay for the fade, then the scene reloads and PlayerSpawn puts the cube back here.
// Resting is refused while an enemy is fighting near the checkpoint.
public class Checkpoint : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private ThirdPersonCamera cam;
    [SerializeField] private Transform restShot;     // camera pose while resting; empty = no camera move
    [SerializeField] private Transform spawnPoint;   // where the cube appears; empty = this object

    [Header("Prompt")]
    [Tooltip("Where the prompt floats. Empty = this object's position plus Prompt Height.")]
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private float promptHeight = 2f;

    [Header("Rest")]
    [Tooltip("Resting is refused while an enemy is fighting within this distance of the checkpoint. 0 = never refused.")]
    [SerializeField] private float combatRange = 25f;
    [Tooltip("Interact is ignored this long after resting starts, so a double tap does not leave at once.")]
    [SerializeField] private float leaveLockTime = 0.8f;
    [Tooltip("Seconds between leaving and the reload. Match the UI fade.")]
    [SerializeField] private float leaveDelay = 0.6f;

    // For UI. Static, so a menu or fade listens once for every checkpoint in the scene.
    // The checkpoint does not know the UI exists.
    public static event Action<Checkpoint> RestStarted;
    public static event Action<Checkpoint> LeaveStarted;

    // The checkpoint being rested at right now (null when none).
    public static Checkpoint Active { get; private set; }

    public bool IsResting { get; private set; }

    private Health playerHealth;
    private CubeRoller playerRoller;
    private float restStartTime;
    private bool invulnerableHeld;
    private bool leaving;

    // --- IInteractable ---

    public Vector3 PromptPosition =>
        promptAnchor != null ? promptAnchor.position : transform.position + Vector3.up * promptHeight;

    // Empty while leaving, so the prompt hides.
    public string PromptText => leaving ? "" : IsResting ? "Leave" : "Rest";

    // While resting the same key leaves, so the interactor sends every press here.
    public bool HoldsFocus => IsResting;

    public bool CanInteract(out string blockedReason)
    {
        blockedReason = null;

        if (leaving) return false;
        if (IsResting) return true;

        if (EnemyCombatBrain.AnyFightingNear(transform.position, combatRange))
        {
            blockedReason = "Enemies nearby";
            return false;
        }

        return true;
    }

    public void Interact(GameObject user)
    {
        if (leaving) return;

        if (IsResting) Leave();
        else TryStartRest(user);
    }

    // Same as the second Interact press. Also used by the rest menu's Exit button.
    public void Leave()
    {
        if (IsResting && !leaving) TryLeave();
    }

    // --- Unity ---

    private void OnDisable()
    {
        if (Active == this) Active = null;

        if (invulnerableHeld && playerHealth != null) playerHealth.ReleaseInvulnerable();
        invulnerableHeld = false;
    }

    private void Update()
    {
        // PlayerCubeInput is off while resting, so let a tipped cube settle here.
        if (IsResting && playerRoller != null) playerRoller.Release(Time.deltaTime);
    }

    // --- Rest ---

    private void TryStartRest(GameObject user)
    {
        Health health = user.GetComponent<Health>();
        CubeRoller roller = user.GetComponent<CubeRoller>();
        if (health == null || roller == null || !IsSafeToRest(roller)) return;

        playerHealth = health;
        playerRoller = roller;
        IsResting = true;
        restStartTime = Time.unscaledTime;

        SaveCheckpoint();

        LockPlayer(user);
        playerHealth.HoldInvulnerable();
        invulnerableHeld = true;

        Active = this;
        if (cam != null && restShot != null) cam.EnterRest(restShot);
        RestStarted?.Invoke(this);
    }

    // Saves where the cube is and which way the camera looks.
    private void SaveCheckpoint()
    {
        if (playerRoller == null) return;

        float yaw = cam != null ? cam.Yaw : 0f;
        float pitch = cam != null ? cam.Pitch : 0f;
        RunState.SetCheckpoint(SceneManager.GetActiveScene().name, playerRoller.transform.position, yaw, pitch);
    }

    // Standing still on the ground, nothing else controlling the cube.
    private static bool IsSafeToRest(CubeRoller roller)
    {
        return !roller.IsAirborne && !roller.IsRolling && !roller.IsDashing
            && !roller.IsControlled && !roller.IsStunned;
    }

    private static void LockPlayer(GameObject player)
    {
        Behaviour[] toLock =
        {
            player.GetComponent<PlayerCubeInput>(),
            player.GetComponent<PlayerAttacker>(),
            player.GetComponent<CubeAim>()
        };

        foreach (Behaviour b in toLock)
            if (b != null) b.enabled = false;
    }

    private void TryLeave()
    {
        if (Time.unscaledTime - restStartTime < leaveLockTime) return;
        if (playerHealth == null || playerHealth.IsDead) return;

        // Save again, as a tipped cube has settled by now. Skipped if it is falling,
        // so a mid-air spot never becomes the respawn point.
        if (IsSafeToRest(playerRoller)) SaveCheckpoint();

        leaving = true;
        LeaveStarted?.Invoke(this);
        StartCoroutine(LeaveRoutine());
    }

    private IEnumerator LeaveRoutine()
    {
        yield return new WaitForSecondsRealtime(leaveDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDrawGizmosSelected()
    {
        // Orange = the area where fighting enemies block resting.
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, combatRange);

        if (spawnPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(spawnPoint.position, Vector3.one);
        }

        if (restShot != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, restShot.position);
            Gizmos.DrawRay(restShot.position, restShot.forward * 2f);
        }
    }
}
