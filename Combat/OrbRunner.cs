using UnityEngine;

// Everything one orb needs, resolved by the skill. The runner never reads the skill asset.
public struct OrbSpec
{
    public Vector3 position;        // where it starts
    public Vector3 direction;       // flat, normalized: the orb floats level along it
    public float speed;
    public float lifetime;
    public float radius;
    public bool stopsAtBlocks;
    public LayerMask blockMask;
    public SkillData payload;       // used every pulse, with the orb as the caster
    public float pulseInterval;
    public float firstPulseDelay;
    public bool diesWithOwner;
    public GameObject prefab;       // empty = a plain sphere
    public Color color;
}

// A slow floating orb that uses another skill every pulse (a ring wave, say) from where it is.
// Spawned by OrbData, destroys itself when its lifetime ends, it touches a block or its owner dies.
// Later: put a Health (and a collider on a layer the player's attacks hit) on the orb prefab and it
// can be shot down. Health.Died already calls Despawn, nothing else needs to change.
public class OrbRunner : MonoBehaviour
{
    private const float GrowTime = 0.25f;
    private const float ShrinkTime = 0.3f;

    private OrbSpec spec;
    private GameObject owner;
    private LayerMask targetMask;
    private Transform visual;
    private Health ownerHealth;
    private Health orbHealth;

    private float age;
    private float pulseTimer;
    private bool initialized;

    // Call right after creating the runner. `caster` = who threw the orb, `targets` = who the
    // payload may hurt.
    public void Init(OrbSpec orbSpec, GameObject caster, LayerMask targets)
    {
        spec = orbSpec;
        owner = caster;
        targetMask = targets;
        pulseTimer = spec.firstPulseDelay;

        transform.position = spec.position;
        visual = CreateVisual();

        // Dies with its owner (a dead boss leaves no ring thrower behind).
        ownerHealth = owner != null ? owner.GetComponentInParent<Health>() : null;
        if (spec.diesWithOwner && ownerHealth != null) ownerHealth.Died += Despawn;

        // The hook for a destroyable orb: a Health on the prefab ends it when it dies.
        orbHealth = GetComponentInChildren<Health>();
        if (orbHealth != null) orbHealth.Died += Despawn;

        initialized = true;
    }

    // The one place an orb ends, so an effect or a sound can be added here later.
    public void Despawn()
    {
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (ownerHealth != null) ownerHealth.Died -= Despawn;
        if (orbHealth != null) orbHealth.Died -= Despawn;
    }

    private void Update()
    {
        if (!initialized) return;

        float dt = Time.deltaTime;
        age += dt;

        if (age >= spec.lifetime) { Despawn(); return; }
        if (spec.diesWithOwner && owner == null) { Despawn(); return; }

        if (!Move(dt)) return;

        pulseTimer -= dt;
        if (pulseTimer <= 0f)
        {
            pulseTimer += Mathf.Max(0.05f, spec.pulseInterval);
            Pulse();
        }

        UpdateScale();
    }

    // Floats along the flat direction. Returns false if it hit a block and ended.
    private bool Move(float dt)
    {
        // Yellow: the orb itself hurts nothing, this is its size for the block check.
        DebugShapes.Sphere(transform.position, spec.radius, Color.yellow);

        float step = spec.speed * dt;
        if (step <= 0f) return true;

        if (spec.stopsAtBlocks && Physics.SphereCast(transform.position, spec.radius, spec.direction,
                out _, step, spec.blockMask, QueryTriggerInteraction.Ignore))
        {
            Despawn();
            return false;
        }

        transform.position += spec.direction * step;
        return true;
    }

    // Uses the payload from here, with the orb as the caster. The ring centres on its caster.
    private void Pulse()
    {
        if (spec.payload == null) return;

        var ctx = new SkillContext(gameObject, transform.position, spec.direction, null, targetMask);
        spec.payload.Use(ctx);
    }

    // Grows in at the start and shrinks away at the end of its life.
    private void UpdateScale()
    {
        float grow = Mathf.Clamp01(age / GrowTime);
        float shrink = Mathf.Clamp01((spec.lifetime - age) / ShrinkTime);
        visual.localScale = Vector3.one * Mathf.Min(grow, shrink) * (spec.prefab != null ? 1f : spec.radius * 2f);
    }

    private Transform CreateVisual()
    {
        if (spec.prefab != null)
        {
            GameObject instance = Instantiate(spec.prefab, transform);
            instance.transform.localPosition = Vector3.zero;
            return instance.transform;
        }

        // No prefab: a plain sphere in the orb's colour (no collider: it is only a visual).
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(sphere.GetComponent<Collider>());
        sphere.transform.SetParent(transform, false);

        var renderer = sphere.GetComponent<Renderer>();
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", spec.color);
        renderer.SetPropertyBlock(block);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return sphere.transform;
    }
}
