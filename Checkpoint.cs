using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// A rest point. The player walks up, presses Interact, and the scene reloads from here.
// Reloading resets every Health to full, so no separate heal is needed.
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private InputReader input;
    [SerializeField] private LayerMask playerMask;   // Player layer only
    [SerializeField] private float reach = 3f;
    [SerializeField] private Transform spawnPoint;   // where the cube appears; empty = this object

    // For a prompt UI. The checkpoint does not know the UI exists.
    public event Action PlayerEntered;
    public event Action PlayerLeft;
    public bool PlayerInRange { get; private set; }

    private readonly Collider[] hits = new Collider[4];
    private bool resting;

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

        if (PlayerInRange)
        {
            PlayerInRange = false;
            PlayerLeft?.Invoke();
        }
    }

    private void Update()
    {
        bool near = IsPlayerNear();
        if (near == PlayerInRange) return;

        PlayerInRange = near;
        if (near) PlayerEntered?.Invoke();
        else PlayerLeft?.Invoke();
    }

    // A dead player counts as out of range, so the prompt hides on death.
    private bool IsPlayerNear()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position, reach, hits, playerMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Health health = hits[i].GetComponentInParent<Health>();
            if (health != null && !health.IsDead) return true;
        }
        return false;
    }

    private void OnInteract()
    {
        if (!PlayerInRange || resting) return;
        Rest();
    }

    private void Rest()
    {
        resting = true;

        Vector3 position = spawnPoint != null ? spawnPoint.position : transform.position;
        Scene scene = SceneManager.GetActiveScene();
        RunState.SetCheckpoint(scene.name, position);

        SceneManager.LoadScene(scene.buildIndex);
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
    }
}
