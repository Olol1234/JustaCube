using System.Collections.Generic;
using UnityEngine;

public enum PathKind { Soil, StoneRoad }

// One path painted on the ground. Its children are the points, in order.
// It needs a GroundPathPainter on a parent.
public class GroundPath : MonoBehaviour
{
    [SerializeField] private PathKind kind = PathKind.Soil;
    [SerializeField, Min(1f)] private float width = 5f;
    [SerializeField, Range(0f, 1f), Tooltip("Lower = fainter and patchy")] private float strength = 1f;
    [SerializeField, Range(0f, 1f), Tooltip("Higher = more missing stretches")] private float broken;

    public PathKind Kind => kind;
    public float Width => width;
    public float Strength => strength;
    public float Broken => broken;

    // smooth curve through the points, one sample about every 'spacing' metres
    public void Sample(List<Vector3> samples, float spacing)
    {
        samples.Clear();
        int count = transform.childCount;
        if (count < 2) return;

        for (int i = 0; i < count - 1; i++)
        {
            Vector3 a = Point(i - 1), b = Point(i), c = Point(i + 1), d = Point(i + 2);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(b, c) / spacing));
            for (int s = 0; s < steps; s++)
                samples.Add(CatmullRom(a, b, c, d, s / (float)steps));
        }
        samples.Add(Point(count - 1));
    }

    private Vector3 Point(int i) => transform.GetChild(Mathf.Clamp(i, 0, transform.childCount - 1)).position;

    private static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
    }

#if UNITY_EDITOR
    [ContextMenu("Add Point")]
    private void AddPoint()
    {
        int count = transform.childCount;
        Vector3 position = transform.position;
        if (count == 1) position = Point(0) + Vector3.forward * 20f;
        if (count > 1) position = Point(count - 1) * 2f - Point(count - 2);

        var point = new GameObject("Point " + count);
        point.transform.SetParent(transform);
        point.transform.position = position;
        UnityEditor.Undo.RegisterCreatedObjectUndo(point, "Add Point");
        UnityEditor.Selection.activeGameObject = point;
    }

    private void OnDrawGizmos()
    {
        var samples = new List<Vector3>();
        Sample(samples, 4f);
        Gizmos.color = kind == PathKind.Soil ? new Color(1f, 0.6f, 0.2f) : Color.white;
        for (int i = 1; i < samples.Count; i++)
            Gizmos.DrawLine(samples[i - 1] + Vector3.up, samples[i] + Vector3.up);
        foreach (Transform point in transform)
            Gizmos.DrawWireSphere(point.position + Vector3.up, 1.2f);
    }
#endif
}
