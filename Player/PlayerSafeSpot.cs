using UnityEngine;
using UnityEngine.SceneManagement;

// Records the last safe place the cube stood, so Load Game can return there.
// Safe = on the ground, under control, alive, not just hurt, and no enemy fighting nearby.
[RequireComponent(typeof(CubeRoller), typeof(GroundProbe), typeof(CubeCollisionProbe))]
[RequireComponent(typeof(Health))]
public class PlayerSafeSpot : MonoBehaviour
{
    [SerializeField] private ThirdPersonCamera cam;
    [Tooltip("Nothing is recorded while an enemy is fighting within this distance.")]
    [SerializeField, Min(0f)] private float combatRange = 25f;
    [Tooltip("Nothing is recorded this long after a hit, so lava never counts as safe.")]
    [SerializeField, Min(0f)] private float afterHitDelay = 3f;
    [SerializeField, Min(0.1f)] private float checkInterval = 0.5f;
    [Tooltip("How often a new spot is written to disk, in case the game is force closed.")]
    [SerializeField, Min(1f)] private float saveInterval = 5f;

    private CubeRoller roller;
    private GroundProbe ground;
    private CubeCollisionProbe collision;
    private Health health;
    private float nextCheck;
    private float nextSave;
    private float blockedUntil;
    private bool unsaved;

    private void Awake()
    {
        roller = GetComponent<CubeRoller>();
        ground = GetComponent<GroundProbe>();
        collision = GetComponent<CubeCollisionProbe>();
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        health.Damaged += OnDamaged;
        health.Died += OnDied;
    }

    private void OnDisable()
    {
        health.Damaged -= OnDamaged;
        health.Died -= OnDied;
    }

    private void Update()
    {
        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + checkInterval;
            Record();
        }

        if (unsaved && Time.time >= nextSave)
        {
            nextSave = Time.time + saveInterval;
            unsaved = false;
            RunState.Save();
        }
    }

    private void OnApplicationQuit() => RunState.Save();

    private void OnDamaged(DamageInfo info) => blockedUntil = Time.time + afterHitDelay;

    // Death sends the player to the checkpoint, even after quitting on the death screen.
    private void OnDied() => RunState.ClearLastSpot();

    private void Record()
    {
        if (!IsSafe()) return;

        // Where the cube would sit flat here, as it may be tipped right now.
        Vector3 spot = transform.position;
        spot.y = ground.GroundHeight + transform.localScale.y * 0.5f;
        if (collision.WouldOverlap(spot, Quaternion.identity)) return;

        string scene = SceneManager.GetActiveScene().name;
        if (scene != RunState.LastScene || (spot - RunState.LastPosition).sqrMagnitude > 0.01f) unsaved = true;

        float yaw = cam != null ? cam.Yaw : 0f;
        float pitch = cam != null ? cam.Pitch : 0f;
        RunState.SetLastSpot(scene, spot, yaw, pitch);
    }

    private bool IsSafe()
    {
        if (health.IsDead || Time.time < blockedUntil || Checkpoint.Active != null) return false;
        if (roller.IsAirborne || roller.IsDashing || roller.IsControlled || roller.IsStunned) return false;
        if (EnemyCombatBrain.AnyFightingNear(transform.position, combatRange)) return false;

        ground.Probe();
        return ground.IsGrounded;
    }
}
