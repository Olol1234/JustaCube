using UnityEngine;

// Put on a projectile prefab's root: draws the shape that actually hurts, from an AttackData.
// Visual aid only, the damage code never reads it.
public class ProjectileHitGizmo : MonoBehaviour
{
    [SerializeField] private AttackData data;
    [SerializeField] private bool draw = true;

    [Tooltip("Preview of the cut's angle (degrees around the flight line), like FlyingCutData's angle.")]
    [SerializeField] private float previewRoll = 0f;

    private void OnDrawGizmos()
    {
        if (!draw || data == null) return;

        // In the game the root scale becomes visualScale, so the hit shape is drawn in units of
        // this picture: root scale / visualScale. Then the fit is right at any root scale.
        Vector3 visual = data.visualScale;
        Vector3 fit = new Vector3(
            transform.lossyScale.x / Mathf.Max(visual.x, 0.0001f),
            transform.lossyScale.y / Mathf.Max(visual.y, 0.0001f),
            transform.lossyScale.z / Mathf.Max(visual.z, 0.0001f));

        Quaternion rotation = transform.rotation * Quaternion.Euler(0f, 0f, previewRoll);
        Gizmos.color = Color.red;

        switch (data.hitShape)
        {
            case HitShape.Sphere:
                Gizmos.matrix = Matrix4x4.TRS(transform.position, rotation, Vector3.one * Average(fit));
                Gizmos.DrawWireSphere(Vector3.zero, data.sphereRadius);
                break;

            case HitShape.Capsule:
                Gizmos.matrix = Matrix4x4.TRS(transform.position, rotation, Vector3.one * Average(fit));
                DrawCapsule(data.capsuleRadius, Mathf.Max(data.capsuleLength, data.capsuleRadius * 2f));
                break;

            default:
                Gizmos.matrix = Matrix4x4.TRS(transform.position, rotation, fit);
                Gizmos.DrawWireCube(Vector3.zero, data.HitSize);
                break;
        }

        // The flight direction.
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(Vector3.zero, Vector3.forward * 1.5f);
    }

    // A capsule along Z: a sphere at each end and four lines between them.
    private static void DrawCapsule(float radius, float length)
    {
        float half = length * 0.5f - radius;
        Vector3 a = Vector3.back * half;
        Vector3 b = Vector3.forward * half;

        Gizmos.DrawWireSphere(a, radius);
        Gizmos.DrawWireSphere(b, radius);
        Gizmos.DrawLine(a + Vector3.up * radius, b + Vector3.up * radius);
        Gizmos.DrawLine(a + Vector3.down * radius, b + Vector3.down * radius);
        Gizmos.DrawLine(a + Vector3.left * radius, b + Vector3.left * radius);
        Gizmos.DrawLine(a + Vector3.right * radius, b + Vector3.right * radius);
    }

    private static float Average(Vector3 v) => (v.x + v.y + v.z) / 3f;
}
