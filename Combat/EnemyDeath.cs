using UnityEngine;

// Turns off what a dead enemy should no longer have. The list is set per enemy,
// so this script never needs to know what a particular enemy is made of.
[RequireComponent(typeof(Health))]
public class EnemyDeath : MonoBehaviour
{
    [Tooltip("Turned off on death, e.g. Lockable and EnemyMover.")]
    [SerializeField] private Behaviour[] disableOnDeath = new Behaviour[0];

    [Tooltip("The collider that stops blocking and being hit. A CharacterController goes here.")]
    [SerializeField] private Collider body;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        health.Died += OnDied;
    }

    private void OnDisable()
    {
        health.Died -= OnDied;
    }

    private void OnDied()
    {
        foreach (Behaviour behaviour in disableOnDeath)
        {
            if (behaviour != null) behaviour.enabled = false;
        }

        // After the list, so a mover is already off when its controller goes.
        if (body != null) body.enabled = false;
    }
}
