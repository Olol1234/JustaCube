using UnityEngine;

// Draws hit shapes as wire lines for debugging. Turn it on in Tools > Debug > Draw Skill Hitboxes.
// The draw calls compile out of builds. Lines show in the Scene view, and in the Game view
// when the Gizmos button is on.
public static class DebugShapes
{
    public const string PrefKey = "TheOneCube.DrawSkillHitboxes";

    private const int CircleSegments = 32;

    // Reused for every box, so drawing allocates nothing.
    private static readonly Vector3[] corners = new Vector3[8];
    private static readonly Vector3[] startCorners = new Vector3[8];
    private static int playerLayer = -2;

    public static bool Enabled { get; set; }

#if UNITY_EDITOR
    // The menu item saves its choice in EditorPrefs; read it again on every entry to Play mode.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void LoadSetting() => Enabled = UnityEditor.EditorPrefs.GetBool(PrefKey, false);
#endif

    // Red when the shape can hurt the Player layer, cyan otherwise.
    public static Color TeamColor(LayerMask targets)
    {
        if (playerLayer == -2) playerLayer = LayerMask.NameToLayer("Player");
        bool hurtsPlayer = playerLayer >= 0 && (targets.value & (1 << playerLayer)) != 0;
        return hurtsPlayer ? new Color(1f, 0.25f, 0.25f) : new Color(0.2f, 0.9f, 1f);
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void Box(Vector3 center, Quaternion rotation, Vector3 size, Color color)
    {
        if (!Enabled) return;
        FillCorners(center, rotation, size);
        DrawBoxLines(color);
    }

    // A box moved along a direction: the box at the start and the end, and lines between the corners.
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void Sweep(Vector3 start, Quaternion rotation, Vector3 size, Vector3 direction,
        float distance, Color color)
    {
        if (!Enabled) return;

        Vector3 offset = direction.normalized * distance;
        FillCorners(start, rotation, size);
        DrawBoxLines(color);

        System.Array.Copy(corners, startCorners, 8);
        FillCorners(start + offset, rotation, size);
        DrawBoxLines(color);

        for (int i = 0; i < 8; i++)
            Debug.DrawLine(startCorners[i], corners[i], color);
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void Sphere(Vector3 center, float radius, Color color)
    {
        if (!Enabled) return;
        Circle(center, Quaternion.identity, radius, color);
        Circle(center, Quaternion.Euler(90f, 0f, 0f), radius, color);
        Circle(center, Quaternion.Euler(0f, 0f, 90f), radius, color);
    }

    // A capsule lying along the rotation's local Z. `length` is tip to tip.
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void Capsule(Vector3 center, Quaternion rotation, float length, float radius, Color color)
    {
        if (!Enabled) return;

        Vector3 axis = rotation * Vector3.forward;
        Vector3 right = rotation * Vector3.right * radius;
        Vector3 up = rotation * Vector3.up * radius;
        float half = Mathf.Max(0f, length * 0.5f - radius);
        Vector3 a = center - axis * half;
        Vector3 b = center + axis * half;

        Sphere(a, radius, color);
        Sphere(b, radius, color);
        Debug.DrawLine(a + right, b + right, color);
        Debug.DrawLine(a - right, b - right, color);
        Debug.DrawLine(a + up, b + up, color);
        Debug.DrawLine(a - up, b - up, color);
    }

    // A circle in the rotation's local XZ plane (its local Y is the normal).
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void Circle(Vector3 center, Quaternion rotation, float radius, Color color)
    {
        if (!Enabled) return;

        Vector3 previous = center + rotation * new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= CircleSegments; i++)
        {
            float angle = i / (float)CircleSegments * Mathf.PI * 2f;
            Vector3 next = center + rotation * new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            Debug.DrawLine(previous, next, color);
            previous = next;
        }
    }

    // A flat ring with thickness: two radii, and a half height up and down the rotation's local Y.
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void Band(Vector3 center, Quaternion rotation, float innerRadius, float outerRadius,
        float halfHeight, Color color)
    {
        if (!Enabled) return;

        Vector3 lift = rotation * Vector3.up * halfHeight;
        innerRadius = Mathf.Max(0f, innerRadius);
        Circle(center + lift, rotation, innerRadius, color);
        Circle(center + lift, rotation, outerRadius, color);
        Circle(center - lift, rotation, innerRadius, color);
        Circle(center - lift, rotation, outerRadius, color);
    }

    private static void FillCorners(Vector3 center, Quaternion rotation, Vector3 size)
    {
        Vector3 half = size * 0.5f;
        for (int i = 0; i < 8; i++)
        {
            var local = new Vector3(
                (i & 1) == 0 ? -half.x : half.x,
                (i & 2) == 0 ? -half.y : half.y,
                (i & 4) == 0 ? -half.z : half.z);
            corners[i] = center + rotation * local;
        }
    }

    // Corner index bits: 1 = x, 2 = y, 4 = z. An edge joins two corners that differ in one bit.
    private static void DrawBoxLines(Color color)
    {
        for (int i = 0; i < 8; i++)
        {
            if ((i & 1) == 0) Debug.DrawLine(corners[i], corners[i | 1], color);
            if ((i & 2) == 0) Debug.DrawLine(corners[i], corners[i | 2], color);
            if ((i & 4) == 0) Debug.DrawLine(corners[i], corners[i | 4], color);
        }
    }
}
