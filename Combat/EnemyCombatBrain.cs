using System;
using System.Collections.Generic;
using UnityEngine;

// One attack an enemy can do: WHAT happens (skill), HOW it looks (motion), how long each step
// takes (timing) and WHEN the enemy chooses it (ranges, cooldown, weight).
// Serializable, so each enemy has its own list in the Inspector.
// The skill's own reach is separate: set maxRange comfortably below it by hand.
[Serializable]
public class AttackEntry
{
    // First field on purpose: Unity uses it to label the list element.
    [Tooltip("For the Inspector list and logs.")]
    public string name;

    [Tooltip("The effect. Its own cooldown is not used by enemies.")]
    public SkillData skill;

    [Tooltip("The motion on this enemy that plays the attack and decides when it fires.")]
    public AttackMotion motion;

    public AttackTiming timing = new AttackTiming();

    [Header("When to use it (distance along the ground, centre to centre)")]
    [Tooltip("Not picked while the player is closer than this. 0 = no minimum.")]
    [Min(0f)] public float minRange = 0f;

    [Tooltip("The enemy gets at least this close before starting it.")]
    [Min(0f)] public float maxRange = 5f;

    [Tooltip("Seconds after the attack finishes before it can be picked again.")]
    [Min(0f)] public float cooldown = 3f;

    [Tooltip("How often it is picked compared with the other candidates. 0 = never.")]
    [Min(0f)] public float weight = 1f;

    [Header("Approach")]
    [Tooltip("Speed while walking or rushing into range for this attack. 0 = the mover's normal speed.")]
    [Min(0f)] public float approachSpeed = 0f;

    [Tooltip("Keeps approaching even if another attack could start on the way. For rushes.")]
    public bool commitToApproach = false;

    [Header("Combo")]
    [Tooltip("Name of the attack to go straight into after this one. Empty = none.")]
    public string followUp;

    [Tooltip("Chance of going into the follow-up. 0 = never.")]
    [Range(0f, 1f)] public float followUpChance = 0f;

    // Changes during play, so it is not saved or shown. 0 = ready from the start.
    private float readyTime;

    private bool IsReady => Time.time >= readyTime;

    // "Can I pick it at all?" Being too far is fine, because the enemy can walk closer.
    public bool IsUsable(float distance)
    {
        return weight > 0f && skill != null && motion != null && IsReady && distance >= minRange;
    }

    // "Can I start it from here?" Only about distance; IsUsable covers the rest.
    public bool IsInRange(float distance)
    {
        return distance >= minRange && distance <= maxRange;
    }

    public void StartCooldown()
    {
        readyTime = Time.time + cooldown;
    }
}

// Decides WHAT a moving, fighting enemy does. It only decides: EnemyMover walks and turns, an
// AttackMotion runs an attack's timing and aim, and the SkillData does the effect.
// Used by bosses and normal enemies, so it knows nothing about the body's shape.
//
// Idle -> Choose -> Approach -> Attack -> Pause -> Choose, and Stopped when either side dies.
[RequireComponent(typeof(EnemyMover))]
public class EnemyCombatBrain : MonoBehaviour
{
    public enum State { Idle, Choose, Approach, Attack, Pause, Stopped }

    [Header("Target")]
    [Tooltip("The player.")]
    [SerializeField] private Transform target;

    [Tooltip("Who the attacks can hurt. Set to the Player layer.")]
    [SerializeField] private LayerMask targetMask;

    [Header("Attacks")]
    [SerializeField] private List<AttackEntry> attacks = new List<AttackEntry>();

    [Tooltip("Most follow-ups in a row before it has to pause. 0 = no combos.")]
    [SerializeField, Min(0)] private int maxChain = 1;

    [Header("Noticing")]
    [Tooltip("Starts the fight when the player is this close. 0 = never by distance.")]
    [SerializeField, Min(0f)] private float noticeRange = 15f;

    [Header("Pause between attacks")]
    [Tooltip("Shortest wait (s) after an attack.")]
    [SerializeField, Min(0f)] private float pauseMin = 0.5f;

    [Tooltip("Longest wait (s). If it is below the min, the min is used.")]
    [SerializeField, Min(0f)] private float pauseMax = 1.5f;

    [Header("Approach")]
    [Tooltip("How closely (degrees to either side) it must face the player before starting an attack.")]
    [SerializeField, Range(1f, 180f)] private float facingAngle = 20f;

    [Tooltip("After this many seconds of approaching, it chooses again.")]
    [SerializeField, Min(0.1f)] private float approachTimeout = 3f;

    [Header("Repositioning")]
    [Tooltip("Beyond this distance it walks straight at the player.")]
    [SerializeField, Min(0f)] private float farDistance = 8f;

    [Tooltip("Inside this distance it circles. Keep it above the shortest attack's min range.")]
    [SerializeField, Min(0f)] private float nearDistance = 5f;

    [Tooltip("Chance to walk straight closer while between the near and far distances.")]
    [SerializeField, Range(0f, 1f)] private float straightChance = 0.3f;

    // Walking angles, measured from the direction to the player: 0 = straight in,
    // 90 = circling, 180 = straight back. It faces where it walks, so over 90 turns it away.
    [Tooltip("Walking angle beyond the far distance.")]
    [SerializeField, Range(0f, 180f)] private float farAngle = 0f;

    [Tooltip("Walking angle between the near and far distances.")]
    [SerializeField, Range(0f, 180f)] private float middleAngle = 60f;

    [Tooltip("Walking angle inside the near distance. Over 90 opens up distance.")]
    [SerializeField, Range(0f, 180f)] private float nearAngle = 90f;

    [Tooltip("How far ahead the move point is put. Too short and the mover starts braking.")]
    [SerializeField, Min(0.5f)] private float stepDistance = 3f;

    [Header("Debug")]
    [Tooltip("Log every state change to the Console.")]
    [SerializeField] private bool logStates = true;

    public State Current { get; private set; } = State.Idle;

    public event Action<State> StateChanged; // new state

    // True while the enemy is in a fight (anything but Idle and Stopped).
    public bool IsFighting =>
        Current == State.Choose || Current == State.Approach ||
        Current == State.Attack || Current == State.Pause;

    // Every enabled brain, so a script can ask "is anyone fighting near here?".
    private static readonly List<EnemyCombatBrain> all = new List<EnemyCombatBrain>();

    // Flat distance (height ignored). A range of 0 or less counts as "never in combat".
    public static bool AnyFightingNear(Vector3 point, float range)
    {
        if (range <= 0f) return false;

        float rangeSqr = range * range;
        for (int i = 0; i < all.Count; i++)
        {
            EnemyCombatBrain brain = all[i];
            if (!brain.IsFighting) continue;

            Vector3 offset = brain.transform.position - point;
            offset.y = 0f;
            if (offset.sqrMagnitude <= rangeSqr) return true;
        }

        return false;
    }

    private EnemyMover mover;
    private Health ownHealth;
    private Health targetHealth;
    private AttackEntry currentAttack;
    private float stateTimer;
    private int chainCount; // follow-ups done in the current combo

    // The reposition plan: decided once, then followed, so it doesn't jitter between sides.
    private float strafeSide = 1f; // +1 or -1, multiplies the walking angle
    private bool goStraight;

    // Candidate list for choosing. Kept and cleared instead of made new, because Choose can
    // run every frame while nothing is usable.
    private readonly List<AttackEntry> usableAttacks = new List<AttackEntry>();

    // --- Unity ---

    private void Awake()
    {
        mover = GetComponent<EnemyMover>();
        ownHealth = GetComponentInParent<Health>();

        // A prefab cannot hold a scene reference, so an empty slot falls back to the Player tag.
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (target != null) targetHealth = target.GetComponentInParent<Health>();
    }

    private void OnEnable()
    {
        all.Add(this);

        if (ownHealth != null)
        {
            ownHealth.Damaged += OnDamaged;
            ownHealth.Died += OnFightOver;
        }

        if (targetHealth != null) targetHealth.Died += OnFightOver;

        ChangeState(State.Idle);
    }

    private void OnDisable()
    {
        all.Remove(this);

        if (ownHealth != null)
        {
            ownHealth.Damaged -= OnDamaged;
            ownHealth.Died -= OnFightOver;
        }

        if (targetHealth != null) targetHealth.Died -= OnFightOver;

        // Motion and mover requests stay active on their own, so they must be stopped here too.
        CancelCurrentMotion();
        StopMover();
    }

    private void Update()
    {
        if (target == null) return;

        switch (Current)
        {
            case State.Idle:
                UpdateIdle();
                break;
            case State.Choose:
                UpdateChoose();
                break;
            case State.Approach:
                UpdateApproach();
                break;
            case State.Attack:
                UpdateAttack();
                break;
            case State.Pause:
                UpdatePause();
                break;
        }
    }

    // --- Starting the fight ---

    // Leaves Idle and starts fighting. Public so other scripts can wake the enemy
    // (an arena trigger, a statue). Does nothing in any other state.
    public void Engage()
    {
        if (!isActiveAndEnabled || Current != State.Idle) return;
        if (target == null || !TargetAlive()) return;

        RollRepositionPlan();
        ChangeState(State.Choose);
    }

    // Wake on hit, so it cannot be shot from outside its notice range while it stands there.
    private void OnDamaged(DamageInfo info)
    {
        Engage();
    }

    // The enemy or the player died.
    private void OnFightOver()
    {
        if (Current == State.Stopped) return;

        ChangeState(State.Stopped);
    }

    // --- States ---

    // Every state change goes through here. Entry actions happen once; the Update methods
    // only do what has to be repeated every frame.
    private void ChangeState(State next)
    {
        Current = next;

        switch (next)
        {
            case State.Idle:
                StopMover();
                break;

            case State.Choose:
                currentAttack = null;
                chainCount = 0; // every broken or finished combo ends up here
                break;

            case State.Approach:
                // Counts down the whole stay, turning included.
                stateTimer = approachTimeout;
                break;

            case State.Attack:
                mover.StopMoving();
                break;

            case State.Pause:
                // UnityEngine.Random is written in full because System also has a Random.
                stateTimer = UnityEngine.Random.Range(pauseMin, Mathf.Max(pauseMin, pauseMax));
                // A new plan after each attack. Choose keeps it, so a longer wait walks the same way.
                RollRepositionPlan();
                break;

            case State.Stopped:
                // Cancel is silent (no callbacks), so the brain cleans up itself.
                CancelCurrentMotion();
                StopMover();
                break;
        }

        if (logStates)
        {
            string attackText = currentAttack != null ? $" ({currentAttack.name})" : "";
            Debug.Log($"{name}: {next}{attackText} at distance {(target != null ? DistanceToTarget() : 0f):F1}", this);
        }
        StateChanged?.Invoke(next);
    }

    private void UpdateIdle()
    {
        if (noticeRange > 0f && DistanceToTarget() <= noticeRange) Engage();
    }

    private void UpdateChoose()
    {
        AttackEntry chosen = ChooseAttack(DistanceToTarget());
        if (chosen == null)
        {
            Reposition(); // nothing usable: walk around and try again next frame
            return;
        }

        // Set before the change, so the new state (and the log) already has it.
        currentAttack = chosen;

        // Always through Approach, even when already in range: it checks range and facing.
        ChangeState(State.Approach);
    }

    // --- Repositioning ---

    // Walks around while waiting to attack. Call it every frame, because the player keeps moving.
    // The point stays a step ahead, so the mover never gets close enough to brake.
    private void Reposition()
    {
        float distance = DistanceToTarget();

        // Once this close, drop the straight walk. Otherwise drifting back out
        // would make it twitch between walking straight and circling.
        if (distance < nearDistance) goStraight = false;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        // Rotating around the up axis turns the direction left or right, depending on the side.
        Quaternion turn = Quaternion.AngleAxis(PickWalkAngle(distance) * strafeSide, Vector3.up);
        Vector3 walkPoint = transform.position + turn * toTarget.normalized * stepDistance;

        mover.MoveTo(walkPoint);
        mover.Face(walkPoint); // the body faces where it walks; the head watches the player
    }

    private float PickWalkAngle(float distance)
    {
        if (distance > farDistance) return farAngle;
        if (distance < nearDistance) return nearAngle;

        return goStraight ? 0f : middleAngle;
    }

    private void RollRepositionPlan()
    {
        strafeSide = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        goStraight = UnityEngine.Random.value < straightChance;
    }

    // --- Choosing ---

    // Only decides: it does not move the enemy or change state. Returns null if nothing is usable.
    // Weight decides among all usable attacks. Being too far is fine: Approach walks into range.
    private AttackEntry ChooseAttack(float distance)
    {
        usableAttacks.Clear();

        foreach (AttackEntry attack in attacks)
        {
            if (attack.IsUsable(distance)) usableAttacks.Add(attack);
        }

        return PickWeighted(usableAttacks);
    }

    // A random pick where a bigger weight gets a bigger share. Picture the weights as pieces of
    // one line: roll a point on the line and take the piece it lands in.
    // Static and separate, because it only needs the candidates it is given.
    private static AttackEntry PickWeighted(List<AttackEntry> candidates)
    {
        if (candidates.Count == 0) return null;

        float total = 0f;
        foreach (AttackEntry attack in candidates)
        {
            total += attack.weight;
        }

        float roll = UnityEngine.Random.Range(0f, total);
        foreach (AttackEntry attack in candidates)
        {
            roll -= attack.weight;
            if (roll <= 0f) return attack;
        }

        // Only reached if float rounding leaves a tiny bit over.
        return candidates[candidates.Count - 1];
    }

    // "Can I start the chosen attack yet?" It needs to be in range and roughly facing the player.
    // The checks run in this order, and the first state change ends the frame (each one returns).
    private void UpdateApproach()
    {
        float distance = DistanceToTarget();
        mover.Face(target.position);

        // 1. Too close for this attack. There is no backing away yet, so pick another.
        if (distance < currentAttack.minRange)
        {
            ChangeState(State.Choose);
            return;
        }

        if (currentAttack.IsInRange(distance))
        {
            // 2. In range: stand still, and start once facing. Otherwise keep turning.
            mover.StopMoving();

            if (IsFacingTarget())
            {
                StartAttack();
                return;
            }
        }
        else
        {
            // 3. Still too far. Unless committed, don't keep going if another attack could start here.
            // Only checked out of range, so two in-range attacks cannot swap during a turn.
            if (!currentAttack.commitToApproach && HasAttackInRange(distance))
            {
                ChangeState(State.Choose);
                return;
            }

            mover.MoveTo(target.position, currentAttack.approachSpeed);
        }

        // 4. Last, so an attack that is ready on the final frame still starts.
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f) ChangeState(State.Choose);
    }

    // --- Attacking ---

    // Play is called after the state change, not inside it: if it is refused, this moves on to
    // Pause, and one state change must not start in the middle of another.
    private void StartAttack()
    {
        ChangeState(State.Attack);

        // The methods are passed without (), so the motion can call them later.
        bool started = currentAttack.motion.Play(
            target, currentAttack.timing, OnRelease, OnDecisionPoint, OnFinished);

        if (!started)
        {
            // No callbacks will come, so staying here would freeze the enemy.
            Debug.LogWarning($"{name}: the motion for '{currentAttack.name}' refused to play.", this);
            ChangeState(State.Pause);
            return;
        }

        // Applied right away, which matters when the aim is locked from the start.
        UpdateAttack();
    }

    // The motion owns the timing. The brain only steers the facing.
    private void UpdateAttack()
    {
        AttackMotion motion = currentAttack.motion;

        // Safety net: if something else stopped the motion (such as disabling it), Cancel is
        // silent, so OnFinished would never come.
        if (motion == null || !motion.IsPlaying)
        {
            Debug.LogWarning($"{name}: the motion for '{currentAttack.name}' stopped early.", this);
            ChangeState(State.Pause);
            return;
        }

        // Turning stops at the lock, which is the player's chance to dodge.
        if (motion.IsAimLocked)
        {
            mover.StopFacing();
        }
        else
        {
            mover.Face(motion.AimPoint);
        }
    }

    // The motion says "now, from here, aimed there". The direction is worked out at this moment,
    // because the origin (an arm, a foot) moves during the wind-up.
    // It can run more than once per attack, so no state change or cooldown here.
    private void OnRelease(Vector3 origin, Vector3 aimPoint)
    {
        if (logStates) Debug.Log($"{name}: release ({currentAttack.name})", this);

        // No lock-on target: that is a player feature.
        var context = new SkillContext(gameObject, origin, aimPoint - origin, null, targetMask);

        if (!currentAttack.skill.Use(context))
        {
            // Most likely a setup mistake. The motion still finishes normally.
            Debug.LogWarning($"{name}: the skill for '{currentAttack.name}' did not fire.", this);
        }
    }

    // After the follow-through. Not used yet: combos are decided in OnFinished, after the return.
    private void OnDecisionPoint()
    {
    }

    // The whole attack is over, return included.
    private void OnFinished()
    {
        currentAttack.StartCooldown();

        AttackEntry next = PickFollowUp();
        if (next == null)
        {
            ChangeState(State.Pause);
            return;
        }

        // Skips Pause. Approach still checks range and facing for the follow-up.
        chainCount++;
        currentAttack = next;
        ChangeState(State.Approach);
    }

    // The attack to chain into, or null. A follow-up ignores its own cooldown and weight.
    private AttackEntry PickFollowUp()
    {
        if (chainCount >= maxChain) return null;
        if (UnityEngine.Random.value >= currentAttack.followUpChance) return null;

        AttackEntry next = FindAttack(currentAttack.followUp);
        if (next == null || next.skill == null || next.motion == null) return null;

        return next;
    }

    private void UpdatePause()
    {
        Reposition();

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f) ChangeState(State.Choose);
    }

    // --- Helpers ---

    // Along the ground, so a jumping player does not count as farther away.
    private float DistanceToTarget()
    {
        Vector3 offset = target.position - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    // Compared along the ground, because the enemy only turns left and right.
    private bool IsFacingTarget()
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        return Vector3.Angle(transform.forward, toTarget) <= facingAngle;
    }

    // Is there any attack that could start from this distance right now?
    private bool HasAttackInRange(float distance)
    {
        foreach (AttackEntry attack in attacks)
        {
            if (attack.IsUsable(distance) && attack.IsInRange(distance)) return true;
        }

        return false;
    }

    // An empty name means "none". A name that matches nothing is most likely a typo.
    private AttackEntry FindAttack(string attackName)
    {
        if (string.IsNullOrEmpty(attackName)) return null;

        foreach (AttackEntry attack in attacks)
        {
            if (attack.name == attackName) return attack;
        }

        Debug.LogWarning($"{name}: no attack named '{attackName}'.", this);
        return null;
    }

    private bool TargetAlive()
    {
        return targetHealth == null || !targetHealth.IsDead;
    }

    private void CancelCurrentMotion()
    {
        if (currentAttack != null && currentAttack.motion != null) currentAttack.motion.Cancel();
    }

    private void StopMover()
    {
        mover.StopMoving();
        mover.StopFacing();
    }

    // TEMPORARY test: delete once the checkpoint uses AnyFightingNear.
    [ContextMenu("Test: fighting near me (25 m)")]
    private void TestFightingNearMe()
    {
        Debug.Log($"AnyFightingNear: {AnyFightingNear(transform.position, 25f)}", this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, noticeRange);
    }
}
