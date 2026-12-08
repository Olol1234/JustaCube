using UnityEngine;

// Strolls around the starting spot while the brain is Idle. It only sends mover
// requests, and sends none once the fight has started.
[RequireComponent(typeof(EnemyMover))]
public class EnemyWander : MonoBehaviour
{
    [Header("Area")]
    [Tooltip("How far from the starting spot it may walk.")]
    [SerializeField, Min(0f)] private float radius = 6f;

    [Tooltip("Points with no ground on these layers are rejected. Nothing = no check.")]
    [SerializeField] private LayerMask groundMask;

    [Header("Walking")]
    [SerializeField, Min(0.1f)] private float speed = 1.5f;

    [Tooltip("Shortest rest (s) between walks.")]
    [SerializeField, Min(0f)] private float waitMin = 1f;

    [Tooltip("Longest rest (s).")]
    [SerializeField, Min(0f)] private float waitMax = 3f;

    [Tooltip("Gives up on a point after this long, e.g. when stuck on a wall.")]
    [SerializeField, Min(0.5f)] private float walkTimeout = 6f;

    private const float ArrivalDistance = 0.5f;

    private EnemyMover mover;
    private EnemyCombatBrain brain; // optional: without one it always wanders
    private Vector3 home;
    private Vector3 point;
    private float timer;
    private bool walking;

    private void Awake()
    {
        mover = GetComponent<EnemyMover>();
        brain = GetComponent<EnemyCombatBrain>();
        home = transform.position;

        // A random first rest, so several mobs do not step off together.
        timer = Random.Range(0f, waitMax);
    }

    private void Update()
    {
        if (brain != null && brain.Current != EnemyCombatBrain.State.Idle) return;

        timer -= Time.deltaTime;

        if (walking)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            if (offset.magnitude <= ArrivalDistance || timer <= 0f) Rest();
        }
        else if (timer <= 0f)
        {
            StartWalk();
        }
    }

    // Mover requests stay active on their own, so they are sent only once.
    private void StartWalk()
    {
        if (!TryPickPoint(out point))
        {
            timer = waitMin;
            return;
        }

        walking = true;
        timer = walkTimeout;
        mover.MoveTo(point, speed);
        mover.Face(point);
    }

    private void Rest()
    {
        walking = false;
        timer = Random.Range(waitMin, Mathf.Max(waitMin, waitMax));
        mover.StopMoving();
        mover.StopFacing();
    }

    // A few tries for a spot with ground near the starting height (not over a ledge).
    private bool TryPickPoint(out Vector3 picked)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            picked = home + new Vector3(offset.x, 0f, offset.y);

            if (groundMask == 0) return true;
            if (Physics.Raycast(picked + Vector3.up, Vector3.down, 2f, groundMask,
                    QueryTriggerInteraction.Ignore)) return true;
        }

        picked = home;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, radius);
    }
}
