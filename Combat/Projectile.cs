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

    // A surface whose normal points up at least this much is a floor to ride on. Anything else is a wall.
    private const float FloorNormalY = 0.7f;

    // How far below the step-up check height the ground ray looks (m).
    private const float GroundSearchDepth = 3f;
    private static readonly Comparer<RaycastHit> byDistance =
        Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

    private AttackData data;
    private Vector3 direction;
    private GameObject source;
    private LayerMask targetMask;
    private float travelled;
    private int hitCount;
    private float rideLift;
    private float roll;
    private bool initialized;

    // Ground riding. A rider flies along its aim until it reaches its ride height, then flattens and
    // follows the floor ("riding"). A follower rides nothing itself: it keeps its aim, ignoring floors,
    // until its leader is riding (or gone), then flattens and keeps the height it has.
    private bool riding;
    private bool isFollower;
    private bool flattened;
    private Projectile leader;

    // True once this shot has started following the floor. A follower reads it from its leader.
    public bool IsRiding => riding;

    // A shot that ignores floors when testing for blocks: only walls stop it.
    private bool IgnoresFloors => data.followGround || isFollower;

    // Targets already hit, so a target with several colliders is not hit twice in one sweep.
    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();

    // Call right after spawning. `dir` must be worked out by the caller (camera forward, or the
    // direction to the locked target at the moment of firing). `targets` = layers this shot can hurt.
    // `roll` turns the shot around its flight line (degrees), so a wide box can lie at an angle.
    // `lift` is extra height a ground rider keeps above its ride height (so shots can be stacked).
    public void Init(AttackData attackData, Vector3 dir, GameObject owner, LayerMask targets, float roll = 0f, float lift = 0f)
    {
        data = attackData;
        rideLift = lift;
        this.roll = roll;
        direction = dir.normalized;

        riding = false;
        isFollower = false;
        flattened = false;
        leader = null;

        source = owner;
        targetMask = targets;

        // Only the picture is scaled. The hit shape comes from the asset (see MakeProbe).
        transform.localScale = data.visualScale;
        transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 0f, roll);

        travelled = 0f;
        hitCount = 0;
        alreadyHit.Clear();
        initialized = true;
    }

    // Call after Init to make this shot a follower of `leadShot` (see the fields above). The leader may
    // already be destroyed: the follower then flattens at once.
    public void Follow(Projectile leadShot)
    {
        isFollower = true;
        leader = leadShot;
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

        // Set the height for this frame's step first, so the sweeps below run at the right height.
        if (isFollower) FollowLeader();
        else if (data.followGround) RideGround(step);

        // A block only shortens this frame's sweep, so targets behind it are not hit.
        float reach = step;
        bool blocked = data.stopsAtBlocks && FindBlock(step, out reach);

        Probe hitProbe = MakeProbe(false);
        DrawSweep(hitProbe, reach, DebugShapes.TeamColor(targetMask));

        // A sweep (not a point check) so a fast, small shot cannot skip over a thin target in one frame.
        int count = Sweep(hitProbe, reach, targetMask);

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

    // Nearest block within this step. The shape is slimmed (see MakeProbe), so a wide or tall
    // shot is not stopped by the floor it skims or a wall it only grazes.
    private bool FindBlock(float step, out float distance)
    {
        Probe probe = MakeProbe(true);

        // Yellow = the slimmer shape that tests for blocks.
        DrawSweep(probe, step, Color.yellow);

        int count = Sweep(probe, step, blockMask);
        distance = step;
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            // A ground rider ignores floors: only walls (surfaces not facing up) stop it.
            if (IgnoresFloors && hitBuffer[i].normal.y > FloorNormalY) continue;

            distance = Mathf.Min(distance, hitBuffer[i].distance);
            found = true;
        }

        return found;
    }

    // A rider: flies along its aim until it reaches the ride height above the floor ahead, then
    // flattens and keeps its height on the floor from then on. Looking ahead (not below) lets the
    // sweep run over a small step instead of hitting its side. With no floor found (a ledge or pit)
    // the height is kept, so the shot flies on level.
    private void RideGround(float step)
    {
        Vector3 ahead = transform.position + direction * step;
        Vector3 rayStart = ahead + Vector3.up * data.maxStepUp;

        if (!Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, data.maxStepUp + GroundSearchDepth,
                blockMask, QueryTriggerInteraction.Ignore))
            return;

        if (hit.normal.y < FloorNormalY) return;

        if (!riding)
        {
            // Still on its way down (or level above the floor): ride only once the ride height is reached.
            if (ahead.y > RideHeight(hit.point.y)) return;

            riding = true;
            FlattenDirection();
        }

        // The shot's centre rides its lowest reach above the floor plus the hover gap, so a tilted or
        // vertical shot rides on its lowest edge instead of sinking into the floor.
        Vector3 pos = transform.position;
        pos.y = RideHeight(hit.point.y);
        transform.position = pos;
    }

    // A follower keeps its aim (and its height) until its leader is riding or gone, then stops
    // changing height. It never snaps to the floor itself.
    private void FollowLeader()
    {
        if (flattened) return;
        if (leader == null || leader.IsRiding) FlattenDirection();
    }

    private float RideHeight(float floorY)
    {
        return floorY + data.groundHover + LowestReach() + rideLift;
    }

    // Turns the flight level (no more climbing or falling) and rebuilds the rotation, keeping the roll.
    private void FlattenDirection()
    {
        flattened = true;

        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f) return;

        direction = flat.normalized;
        transform.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 0f, roll);
    }

    // How far the hit shape reaches below its centre, given how it is turned right now.
    private float LowestReach()
    {
        switch (data.hitShape)
        {
            case HitShape.Sphere:
                return data.sphereRadius;

            case HitShape.Capsule:
                // The flight is flat, so the capsule's axis adds no height.
                return data.capsuleRadius;

            default:
            {
                // A turned box reaches down by the sum of each axis' vertical share of its half size.
                Vector3 half = data.HitSize * 0.5f;
                Quaternion rot = transform.rotation;
                return Mathf.Abs((rot * Vector3.right).y) * half.x
                     + Mathf.Abs((rot * Vector3.up).y) * half.y
                     + Mathf.Abs((rot * Vector3.forward).y) * half.z;
            }
        }
    }

    // The shape to sweep with: the asset's hit shape, or its slimmer version for blocks.
    private struct Probe
    {
        public HitShape shape;
        public Vector3 box;     // Box: full size
        public float radius;    // Sphere and Capsule
        public float length;    // Capsule: tip to tip along the flight
    }

    private Probe MakeProbe(bool forBlocks)
    {
        float maxRadius = MaxBlockProbe * 0.5f;
        var probe = new Probe { shape = data.hitShape };

        switch (data.hitShape)
        {
            case HitShape.Sphere:
                probe.radius = forBlocks ? Mathf.Min(data.sphereRadius, maxRadius) : data.sphereRadius;
                break;

            case HitShape.Capsule:
                probe.radius = forBlocks ? Mathf.Min(data.capsuleRadius, maxRadius) : data.capsuleRadius;
                probe.length = Mathf.Max(data.capsuleLength, probe.radius * 2f);
                break;

            default:
                probe.box = data.HitSize;
                if (forBlocks)
                {
                    probe.box.x = Mathf.Min(probe.box.x, MaxBlockProbe);
                    probe.box.y = Mathf.Min(probe.box.y, MaxBlockProbe);
                }
                break;
        }
        return probe;
    }

    private int Sweep(Probe probe, float distance, LayerMask mask)
    {
        switch (probe.shape)
        {
            case HitShape.Sphere:
                return Physics.SphereCastNonAlloc(transform.position, probe.radius, direction,
                    hitBuffer, distance, mask, QueryTriggerInteraction.Ignore);

            case HitShape.Capsule:
            {
                float half = probe.length * 0.5f - probe.radius;
                return Physics.CapsuleCastNonAlloc(
                    transform.position - direction * half,
                    transform.position + direction * half,
                    probe.radius, direction, hitBuffer, distance, mask, QueryTriggerInteraction.Ignore);
            }

            default:
                return Physics.BoxCastNonAlloc(transform.position, probe.box * 0.5f, direction, hitBuffer,
                    transform.rotation, distance, mask, QueryTriggerInteraction.Ignore);
        }
    }

    // Draws the shape at the start and the end of this frame's sweep (editor only).
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    private void DrawSweep(Probe probe, float distance, Color color)
    {
        Vector3 start = transform.position;
        Vector3 end = start + direction * distance;

        switch (probe.shape)
        {
            case HitShape.Sphere:
                DebugShapes.Sphere(start, probe.radius, color);
                DebugShapes.Sphere(end, probe.radius, color);
                Debug.DrawLine(start, end, color);
                break;

            case HitShape.Capsule:
                DebugShapes.Capsule(start, transform.rotation, probe.length, probe.radius, color);
                DebugShapes.Capsule(end, transform.rotation, probe.length, probe.radius, color);
                Debug.DrawLine(start, end, color);
                break;

            default:
                DebugShapes.Sweep(start, transform.rotation, probe.box, direction, distance, color);
                break;
        }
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
