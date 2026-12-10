using System;
using UnityEngine;

// On the player. Finds the nearest IInteractable around the cube and passes the Interact key to it.
// It knows nothing about checkpoints or chests: each interactable decides what use means and when
// it is refused. The prompt UI reads Focus, PromptText and BlockedReason and listens to Changed.
public class PlayerInteractor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InputReader input;

    [Header("Detection")]
    [Tooltip("Only the Interactable layer. Interactables need a collider (a trigger is fine).")]
    [SerializeField] private LayerMask interactMask;
    [SerializeField] private float reach = 3f;

    // What the player would use right now (null = nothing in reach or not allowed to look).
    public IInteractable Focus { get; private set; }
    public string PromptText { get; private set; }
    public bool IsBlocked { get; private set; }
    public string BlockedReason { get; private set; }

    // Raised when the focus, its text or its blocked state changes.
    public event Action Changed;

    private readonly Collider[] hits = new Collider[8];
    private Health health;
    private CubeRoller roller;

    private void Awake()
    {
        health = GetComponent<Health>();
        roller = GetComponent<CubeRoller>();
    }

    private void OnEnable()
    {
        if (input == null)
        {
            Debug.LogWarning("PlayerInteractor: no InputReader assigned.", this);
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

        Apply(null);
    }

    private void Update()
    {
        Apply(ChooseFocus());
    }

    private IInteractable ChooseFocus()
    {
        if (health != null && health.IsDead) return null;

        // A focus that holds on (a checkpoint while resting) keeps every press.
        if (Focus != null && IsAlive(Focus) && Focus.HoldsFocus) return Focus;

        // No new interaction while a skill, an aim or a knockback has the cube.
        if (roller != null && (roller.IsControlled || roller.IsStunned)) return null;

        return FindNearest();
    }

    // ClosestPoint needs box, sphere, capsule or convex mesh colliders.
    private IInteractable FindNearest()
    {
        Vector3 position = transform.position;
        int count = Physics.OverlapSphereNonAlloc(
            position, reach, hits, interactMask, QueryTriggerInteraction.Collide);

        IInteractable best = null;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            IInteractable found = hits[i].GetComponentInParent<IInteractable>();
            if (found == null) continue;

            float sqr = (hits[i].ClosestPoint(position) - position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = found;
            }
        }

        return best;
    }

    // Stores the new focus and tells listeners, but only if something visible changed.
    private void Apply(IInteractable next)
    {
        string text = null;
        string reason = null;
        bool blocked = false;

        if (next != null)
        {
            text = next.PromptText;
            blocked = !next.CanInteract(out reason);
            if (!blocked) reason = null;
        }

        if (next == Focus && text == PromptText && blocked == IsBlocked && reason == BlockedReason)
            return;

        Focus = next;
        PromptText = text;
        IsBlocked = blocked;
        BlockedReason = reason;
        Changed?.Invoke();
    }

    private void OnInteract()
    {
        if (Focus == null || !IsAlive(Focus)) return;
        if (!Focus.CanInteract(out _)) return;

        Focus.Interact(gameObject);

        // Show the new text (Rest -> Leave) this frame, not next.
        Apply(ChooseFocus());
    }

    // A destroyed Unity object is a fake null, which a plain null check on the interface misses.
    private static bool IsAlive(IInteractable interactable)
    {
        return interactable is UnityEngine.Object obj ? obj != null : interactable != null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, reach);
    }
}
