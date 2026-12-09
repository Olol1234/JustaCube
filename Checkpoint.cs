using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// A rest point. Press Interact near it to rest: the checkpoint is saved, the player is locked and
// safe, and the camera blends to a shot. Press Interact again to leave: a short delay for the
// fade, then the scene reloads (mobs respawn, Health resets) and PlayerSpawn puts the cube back here.
public class Checkpoint : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InputReader input;
    [SerializeField] private ThirdPersonCamera cam;
    [SerializeField] private Transform restShot;     // camera pose while resting; empty = no camera move
    [SerializeField] private Transform spawnPoint;   // where the cube appears; empty = this object

    [Header("Detection")]
    [SerializeField] private LayerMask playerMask;   // Player layer only
    [SerializeField] private float reach = 3f;

    [Header("Rest")]
    [Tooltip("Interact is ignored this long after resting starts, so a double tap does not leave at once.")]
    [SerializeField] private float leaveLockTime = 0.8f;
    [Tooltip("Seconds between leaving and the reload. Match the UI fade.")]
    [SerializeField] private float leaveDelay = 0.6f;

    // For UI. The checkpoint does not know the UI exists.
    public event Action PlayerEntered;
    public event Action PlayerLeft;
    public event Action RestStarted;
    public event Action LeaveStarted;

    public bool PlayerInRange { get; private set; }
    public bool IsResting { get; private set; }

    private readonly Collider[] hits = new Collider[4];
    private Health playerHealth;
    private CubeRoller playerRoller;
    private float restStartTime;
    private bool invulnerableHeld;
    private bool leaving;

    private void OnEnable()
    {
        if (input == null)
        {
            Debug.LogWarning("Checkpoint: no InputReader assigned.", this);
            return;
        }
        input.Enable();
        input.InteractPerformed += OnInteract;
    }

    private void OnDisable()
    {
        if (input != null)
        {
            input.InteractPerformed -= OnInteract;
            input.Disable();
        }

        if (invulnerableHeld && playerHealth != null) playerHealth.ReleaseInvulnerable();
        invulnerableHeld = false;

        if (PlayerInRange)
        {
            PlayerInRange = false;
            PlayerLeft?.Invoke();
        }
    }

    private void Update()
    {
        Health found = FindPlayer();
        bool near = found != null;
        if (near) playerHealth = found;

        if (near != PlayerInRange)
        {
            PlayerInRange = near;
            if (near) PlayerEntered?.Invoke();
            else PlayerLeft?.Invoke();
        }

        // PlayerCubeInput is off while resting, so let a tipped cube settle here.
        if (IsResting && playerRoller != null) playerRoller.Release(Time.deltaTime);
    }

    // A dead player does not count, so the prompt hides on death.
    private Health FindPlayer()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position, reach, hits, playerMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Health health = hits[i].GetComponentInParent<Health>();
            if (health != null && !health.IsDead) return health;
        }
        return null;
    }

    private void OnInteract()
    {
        if (leaving) return;

        if (IsResting) TryLeave();
        else if (PlayerInRange) TryStartRest();
    }

    private void TryStartRest()
    {
        CubeRoller roller = playerHealth.GetComponent<CubeRoller>();
        if (roller == null || !IsSafeToRest(roller)) return;

        IsResting = true;
        playerRoller = roller;
        restStartTime = Time.unscaledTime;

        Scene scene = SceneManager.GetActiveScene();
        Vector3 position = spawnPoint != null ? spawnPoint.position : transform.position;
        RunState.SetCheckpoint(scene.name, position);

        LockPlayer(playerHealth.gameObject);
        playerHealth.HoldInvulnerable();
        invulnerableHeld = true;

        if (cam != null && restShot != null) cam.EnterRest(restShot);
        RestStarted?.Invoke();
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

        leaving = true;
        LeaveStarted?.Invoke();
        StartCoroutine(LeaveRoutine());
    }

    private IEnumerator LeaveRoutine()
    {
        yield return new WaitForSecondsRealtime(leaveDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, reach);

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
