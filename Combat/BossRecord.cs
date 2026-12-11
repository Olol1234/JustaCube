using UnityEngine;

// On a dedicated boss only. Remembers its death in RunState, so after a scene reload
// (resting at a checkpoint) the boss removes itself instead of coming back.
// Normal mobs do not use this: they respawn on every reload.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Health))]
public class BossRecord : MonoBehaviour
{
    [Tooltip("Unique per boss. Never reuse an ID, and do not change it once a save may hold it.")]
    [SerializeField] private string bossId;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();

        if (string.IsNullOrEmpty(bossId))
        {
            Debug.LogWarning("BossRecord has no boss ID, so this boss's death is not remembered.", this);
            return;
        }

        // Runs before the other scripts (execution order), so a dead boss never starts fighting.
        if (RunState.IsBossDead(bossId)) gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (health == null) health = GetComponent<Health>();
        health.Died += OnDied;
    }

    private void OnDisable()
    {
        if (health != null) health.Died -= OnDied;
    }

    private void OnDied()
    {
        RunState.MarkBossDead(bossId);
    }
}
