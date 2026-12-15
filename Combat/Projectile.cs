using System;
using System.Collections.Generic;
using UnityEngine;

// A box that flies in a straight line and damages what it touches. It only moves and hits:
// the caller decides the direction and who can be hurt, and the numbers come from an
// AttackData asset. It never reads the lock-on target, so there is no homing.
public class Projectile : MonoBehaviour
{
    [Tooltip("Layers that stop the shot when AttackData.stopsAtBlocks is on (the ground / block layer).")]
    [SerializeField] private LayerMask blockMask;

    // Largest width and height used to test for blocks, so a big shot can skim the floor.
    private const float MaxBlockProbe = 0.5f;

    // Shared by every projectile: avoids allocating a new array for each sweep.
    private static readonly RaycastHit[] hitBuffer = new RaycastHit[16];
    private static readonly Comparer<RaycastHit> byDistance =
        Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

    private AttackData data;
    private Vector3 direction;
    private GameObject source;
    private LayerMask targetMask;
    private float travelled;
    private int hitCount;
    private bool initialized;

    // Targets already hit, so a target with several colliders is not hit twice in one sweep.
    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();

    // Call right after spawning. `dir` must be worked out by the caller (camera forward, or the
    // direction to the locked target at the moment of firing). `targets` = layers this shot can hurt.
    public void Init(AttackData attackData, Vector3 dir, GameObject owner, LayerMask targets)
    {
        data = attackData;
        direction = dir.normalized;
        source = owner;
        targetMask = targets;

        transform.localScale = data.HitSize;
        transform.rotation = Quaternion.LookRotation(direction);

        travelled = 0f;
        hitCount = 0;
        alreadyHit.Clear();
        initialized = true;
    }

    private void Update()
    {
        if (!initialized) return;

        // Out of range is the only reason to despawn here. A zero step can also mean the game is
        // paused (deltaTime is 0), and a pause must freeze the shot, not destroy it.
        float remaining = data.range - travelled;
        if (remaining <= 0f)
        {
            Despawn();
            return;
        }

        float step = Mathf.Min(data.speed * Time.deltaTime, remaining);
        if (step <= 0f) return;

        // A block only shortens this frame's sweep, so targets behind it are not hit.
        float reach = step;
        bool blocked = data.stopsAtBlocks && FindBlock(step, out reach);

        DebugShapes.Sweep(transform.position, transform.rotation, data.HitSize, direction, reach,
            DebugShapes.TeamColor(targetMask));

        // A sweep (not a point check) so a fast, small shot cannot skip over a thin target in one frame.
        int count = Sweep(data.HitSize, reach, targetMask);

        // The buffer is unordered, so sort by distance: the closest thing in the path comes first.
        Array.Sort(hitBuffer, 0, count, byDistance);

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hitBuffer[i];

            Health health = hit.collider.GetComponentInParent<Health>();
            if (health == null || health.gameObject == source) continue;
            if (data.hitOncePerTarget && !alreadyHit.Add(health)) continue;

            health.TakeDamage(new DamageInfo(data.damage, source, Knockback()));
            hitCount++;

            if (hitCount >= data.pierceCount)
            {
                transform.position += direction * hit.distance;
                Despawn();
                return;
            }
        }

        transform.position += direction * reach;
        travelled += reach;

        if (blocked) Despawn();
    }

    // Nearest block within this step. Width and height are capped, so a wide or tall shot
    // is not stopped by the floor it skims or a wall it only grazes.
    private bool FindBlock(float step, out float distance)
    {
        Vector3 probe = data.HitSize;
        probe.x = Mathf.Min(probe.x, MaxBlockProbe);
        probe.y = Mathf.Min(probe.y, MaxBlockProbe);

        // Yellow = the smaller box that tests for blocks.
        DebugShapes.Sweep(transform.position, transform.rotation, probe, direction, step, Color.yellow);

        int count = Sweep(probe, step, blockMask);
        distance = step;
        for (int i = 0; i < count; i++)
            distance = Mathf.Min(distance, hitBuffer[i].distance);

        return count > 0;
    }

    private int Sweep(Vector3 boxSize, float distance, LayerMask mask)
    {
        return Physics.BoxCastNonAlloc(
            transform.position,
            boxSize * 0.5f,
            direction,
            hitBuffer,
            transform.rotation,
            distance,
            mask,
            QueryTriggerInteraction.Ignore);
    }

    // Pushes flat along the flight. A strength of 0 (or a straight-down shot) pushes nothing.
    private KnockbackInfo Knockback()
    {
        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        return new KnockbackInfo(flat, data.knockbackStrength, data.knockbackStunTime);
    }

    // One place to change when pooling is added later.
    private void Despawn()
    {
        initialized = false;
        Destroy(gameObject);
    }
}
