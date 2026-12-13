using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A fading UI line behind a grid runner, built as its own mesh. It bends at the corners
// passed in. Put it on a child at the runner's centre; colour comes from the Graphic.
[RequireComponent(typeof(CanvasRenderer))]
public class UI_GridTrail : MaskableGraphic
{
    [SerializeField, Min(0f)] private float length = 220f;
    [SerializeField, Min(0f)] private float width = 5f;

    private const int MaxCorners = 32;
    private readonly List<Vector2> corners = new List<Vector2>(); // oldest first
    private Vector2 head;

    public void Clear()
    {
        corners.Clear();
        SetVerticesDirty();
    }

    public void AddCorner(Vector2 point)
    {
        corners.Add(point);
        if (corners.Count > MaxCorners) corners.RemoveAt(0);
    }

    // Where the runner is now, in the same space as the corners.
    public void SetHead(Vector2 point)
    {
        head = point;
        SetVerticesDirty();
    }

    // Walks back from the head through the corners until the length is used up.
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();

        float remaining = length;
        Vector2 start = head;
        for (int i = corners.Count - 1; i >= 0 && remaining > 0f; i--)
        {
            float segment = Vector2.Distance(start, corners[i]);
            if (segment > 0.001f)
            {
                float used = Mathf.Min(segment, remaining);
                Vector2 end = Vector2.Lerp(start, corners[i], used / segment);
                AddSegment(mesh, start - head, end - head, remaining / length, (remaining - used) / length);
                remaining -= used;
            }
            start = corners[i];
        }
    }

    // One quad. Strength (1 at the head, 0 at the tip) sets both width and alpha.
    private void AddSegment(VertexHelper mesh, Vector2 a, Vector2 b, float strengthA, float strengthB)
    {
        Vector2 side = Vector2.Perpendicular(b - a).normalized * (width * 0.5f);
        Color colorA = color;
        Color colorB = color;
        colorA.a *= strengthA;
        colorB.a *= strengthB;

        int first = mesh.currentVertCount;
        mesh.AddVert(a + side * strengthA, colorA, Vector2.zero);
        mesh.AddVert(a - side * strengthA, colorA, Vector2.zero);
        mesh.AddVert(b - side * strengthB, colorB, Vector2.zero);
        mesh.AddVert(b + side * strengthB, colorB, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
