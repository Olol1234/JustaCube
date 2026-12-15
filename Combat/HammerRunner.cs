using System.Collections.Generic;
using UnityEngine;

// Everything one hammer swing needs, resolved by the skill. The runner never reads the skill asset.
public struct HammerSpec
{
    public Vector3 pivot;          // the grip, in the world
    public Vector3 forward;        // flat aim direction (angle 0 points this way)
    public Vector3 swingUp;        // the swing plane's "up" (angle 90 points this way)
    public float reach;
    public Vector3 headSize;       // width, height, length along the handle
    public float startAngle;
    public float endAngle;
    public float swingTime;
    public AnimationCurve swingCurve;
    public float activeFrom;       // fraction of swingTime where the head starts to hurt
    public float fadeInTime;
    public float holdTime;
    public float fadeOutTime;
    public float damage;
    public float knockbackStrength;
    public float knockbackStunTime;
    public GameObject prefab;      // empty = plain boxes
    public Transform grip;         // set = the hammer follows it (its forward = the handle) and the arc fields are ignored
}

// Plays one hammer swing: the hammer fades in while it already swings, hurts while the head moves
// through its active part, then rests and fades away. Spawned by HammerSlamData, destroys itself.
// With a grip it is held by a body part instead: the arm's own motion is the swing. It runs in
// LateUpdate after the pose scripts (foot grounding is 200), so it reads the finished pose.
[DefaultExecutionOrder(300)]
public class HammerRunner : MonoBehaviour
{
    private class FadeTarget
    {
        public Renderer renderer;
        public Color baseColor;
    }

    // Shared by every runner: avoids allocating a new array for each hit test.
    private static readonly Collider[] overlapBuffer = new Collider[16];
    private static readonly int baseColorId = Shader.PropertyToID("_BaseColor");

    private HammerSpec spec;
    private GameObject source;
    private LayerMask targetMask;
    private Transform visual;
    private MaterialPropertyBlock block;
    private readonly List<FadeTarget> fadeTargets = new List<FadeTarget>();
    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();
    // How fast a cancelled hammer fades away (seconds).
    private const float CancelFadeTime = 0.1f;

    private float elapsed;
    private float totalTime;
    private bool initialized;
    private bool cancelled;
    private float cancelledAt;

    // Where the hammer is now. Fixed at the spec's pivot, or following the grip.
    private Vector3 pivot;
    private Quaternion gripRotation;
    private Vector3 previousPivot;
    private Quaternion previousRotation;
    private bool attached;

    // Call right after creating the runner. `owner` = who cast it (never hurt), `targets` = layers
    // this swing can hurt.
    public void Init(HammerSpec hammerSpec, GameObject owner, LayerMask targets)
    {
        spec = hammerSpec;
        if (spec.swingCurve == null) spec.swingCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        source = owner;
        targetMask = targets;

        attached = spec.grip != null;
        pivot = attached ? spec.grip.position : spec.pivot;
        gripRotation = attached ? spec.grip.rotation : Quaternion.identity;
        previousPivot = pivot;
        previousRotation = gripRotation;

        transform.position = pivot;
        visual = CreateVisual();
        block = new MaterialPropertyBlock();
        totalTime = spec.swingTime + spec.holdTime + spec.fadeOutTime;
        elapsed = 0f;
        initialized = true;

        // Show the first frame right away, fully transparent: at the start angle, or in the hand.
        if (attached) visual.SetPositionAndRotation(pivot, gripRotation);
        else PoseAt(0f);
        ApplyAlpha();
    }

    // Stops the swing where it is: no more hits, the hammer fades away fast. Safe to call twice.
    public void Cancel()
    {
        if (!initialized || cancelled) return;
        cancelled = true;
        cancelledAt = elapsed;
    }

    private void LateUpdate()
    {
        if (!initialized) return;

        float previous = elapsed;
        elapsed += Time.deltaTime;

        if (attached)
        {
            // The hand is gone (the caster was destroyed): the hammer goes with it.
            if (spec.grip == null)
            {
                Destroy(gameObject);
                return;
            }
            pivot = spec.grip.position;
            gripRotation = spec.grip.rotation;
        }

        if (cancelled)
        {
            if (attached) visual.SetPositionAndRotation(pivot, gripRotation);
            ApplyAlpha();
            if (elapsed - cancelledAt >= CancelFadeTime) Destroy(gameObject);
            return;
        }

        float before = SwingFraction(previous);
        float now = SwingFraction(elapsed);

        if (attached)
        {
            SweepAttached(before, now);
            visual.SetPositionAndRotation(pivot, gripRotation);
            previousPivot = pivot;
            previousRotation = gripRotation;
        }
        else
        {
            SweepHits(before, now);
            PoseAt(now);
        }
        ApplyAlpha();

        if (elapsed >= totalTime) Destroy(gameObject);
    }

    private float SwingFraction(float time)
    {
        return spec.swingTime > 0f ? Mathf.Clamp01(time / spec.swingTime) : 1f;
    }

    private float AngleAt(float fraction)
    {
        return Mathf.Lerp(spec.startAngle, spec.endAngle, spec.swingCurve.Evaluate(fraction));
    }

    // The handle's direction and the hammer's rotation (local +Z = handle, local X = swing axis).
    private void GetPose(float angle, out Vector3 handle, out Quaternion rotation)
    {
        float rad = angle * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        handle = spec.forward * cos + spec.swingUp * sin;
        Vector3 across = spec.swingUp * cos - spec.forward * sin;
        rotation = Quaternion.LookRotation(handle, across);
    }

    private void PoseAt(float fraction)
    {
        GetPose(AngleAt(fraction), out _, out Quaternion rotation);
        visual.SetPositionAndRotation(spec.pivot, rotation);
    }

    // Tests the head along the part of the arc covered this frame, in steps smaller than the head,
    // so a fast swing cannot skip a target.
    private void SweepHits(float before, float now)
    {
        if (before >= 1f) return;
        if (now <= spec.activeFrom) return;

        float angleFrom = AngleAt(Mathf.Max(before, spec.activeFrom));
        float angleTo = AngleAt(now);

        float arcLength = Mathf.Abs(angleTo - angleFrom) * Mathf.Deg2Rad * spec.reach;
        float smallest = Mathf.Min(spec.headSize.x, Mathf.Min(spec.headSize.y, spec.headSize.z));
        float step = Mathf.Max(0.1f, smallest * 0.5f);
        int steps = Mathf.Max(1, Mathf.CeilToInt(arcLength / step));

        for (int i = 0; i <= steps; i++)
            HitAt(Mathf.Lerp(angleFrom, angleTo, i / (float)steps));
    }

    // Held by a grip: tests the head along the path it took since last frame (position and turn),
    // in steps smaller than the head, so a fast arm cannot skip a target.
    private void SweepAttached(float before, float now)
    {
        if (before >= 1f) return;
        if (now <= spec.activeFrom) return;

        Vector3 from = previousPivot + previousRotation * Vector3.forward * spec.reach;
        Vector3 to = pivot + gripRotation * Vector3.forward * spec.reach;

        float smallest = Mathf.Min(spec.headSize.x, Mathf.Min(spec.headSize.y, spec.headSize.z));
        float step = Mathf.Max(0.1f, smallest * 0.5f);
        int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, to) / step), 1, 30);

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            HitBox(Vector3.Lerp(from, to, t), Quaternion.Slerp(previousRotation, gripRotation, t));
        }
    }

    private void HitAt(float angle)
    {
        GetPose(angle, out Vector3 handle, out Quaternion rotation);
        HitBox(spec.pivot + handle * spec.reach, rotation);
    }

    // One overlap test of the head box at a centre and rotation.
    private void HitBox(Vector3 center, Quaternion rotation)
    {
        DebugShapes.Box(center, rotation, spec.headSize, DebugShapes.TeamColor(targetMask));

        int count = Physics.OverlapBoxNonAlloc(
            center,
            spec.headSize * 0.5f,
            overlapBuffer,
            rotation,
            targetMask,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Health health = overlapBuffer[i].GetComponentInParent<Health>();
            if (health == null || health.gameObject == source) continue;

            // Each target is hurt at most once per swing.
            if (!alreadyHit.Add(health)) continue;

            health.TakeDamage(new DamageInfo(spec.damage, source, KnockbackFor(health.transform.position)));
        }
    }

    // The push for one target: flat, away from the pivot. Worked out at hit time, where the target is.
    private KnockbackInfo KnockbackFor(Vector3 targetPos)
    {
        if (spec.knockbackStrength <= 0f) return KnockbackInfo.None;

        Vector3 away = targetPos - pivot;
        away.y = 0f;

        // Target exactly under the pivot: push along the swing instead.
        if (away.sqrMagnitude < 0.0001f) away = spec.forward;

        return new KnockbackInfo(away, spec.knockbackStrength, spec.knockbackStunTime);
    }

    private Transform CreateVisual()
    {
        GameObject go = spec.prefab != null ? Instantiate(spec.prefab, transform) : BuildPlainHammer();

        // Remember each renderer's own colour, so the fade only changes its alpha.
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r.sharedMaterial == null || !r.sharedMaterial.HasProperty(baseColorId)) continue;
            fadeTargets.Add(new FadeTarget { renderer = r, baseColor = r.sharedMaterial.GetColor(baseColorId) });
        }
        return go.transform;
    }

    // No prefab assigned: a thin handle and a head, so the skill can be tested without wiring anything.
    private GameObject BuildPlainHammer()
    {
        var root = new GameObject("PlainHammer");
        root.transform.SetParent(transform, false);

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(handle.GetComponent<Collider>());
        handle.transform.SetParent(root.transform, false);
        handle.transform.localPosition = new Vector3(0f, 0f, spec.reach * 0.5f);
        handle.transform.localScale = new Vector3(0.15f, 0.15f, spec.reach);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0f, 0f, spec.reach);
        head.transform.localScale = spec.headSize;

        return root;
    }

    // Fades in at the start and out at the end (needs a transparent material to show).
    private void ApplyAlpha()
    {
        float alpha = 1f;
        if (spec.fadeInTime > 0f)
            alpha = Mathf.Min(alpha, Mathf.Clamp01(elapsed / spec.fadeInTime));

        float fadeOutStart = spec.swingTime + spec.holdTime;
        if (spec.fadeOutTime > 0f && elapsed > fadeOutStart)
            alpha = Mathf.Min(alpha, 1f - Mathf.Clamp01((elapsed - fadeOutStart) / spec.fadeOutTime));

        // A cancelled hammer fades from wherever it was, whichever fade it was in.
        if (cancelled)
            alpha = Mathf.Min(alpha, 1f - Mathf.Clamp01((elapsed - cancelledAt) / CancelFadeTime));

        for (int i = 0; i < fadeTargets.Count; i++)
        {
            FadeTarget target = fadeTargets[i];
            Color color = target.baseColor;
            color.a *= alpha;

            target.renderer.GetPropertyBlock(block);
            block.SetColor(baseColorId, color);
            target.renderer.SetPropertyBlock(block);
        }
    }
}
