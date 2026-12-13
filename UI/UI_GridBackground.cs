using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Draws a centred grid of square tiles with thin UI lines, filling this RectTransform.
// Also answers where each crossing is, so other scripts can move along the lines.
[RequireComponent(typeof(RectTransform))]
public class UI_GridBackground : MonoBehaviour
{
    [SerializeField, Min(20f)] private float cellSize = 120f;
    [SerializeField, Min(1f)] private float lineWidth = 2f;
    [SerializeField] private Color lineColor = new Color(0.2f, 0.8f, 1f, 0.15f);

    private readonly List<GameObject> lines = new List<GameObject>();
    private RectTransform rect;
    private RectTransform lineParent;
    private Vector2 builtSize;
    private Vector2 origin; // bottom-left crossing, measured from the centre

    // Number of tiles. Crossings go from 0 to Columns and 0 to Rows.
    public int Columns { get; private set; }
    public int Rows { get; private set; }

    // Position of a crossing, for children anchored at this object's centre.
    public Vector2 GetPoint(int x, int y) => origin + new Vector2(x, y) * cellSize;

    public bool Contains(int x, int y) => x >= 0 && x <= Columns && y >= 0 && y <= Rows;

    private void Awake()
    {
        rect = (RectTransform)transform;
        CreateLineParent();
    }

    // Rebuilds only when the size changes (first frame, window resize, Inspector edit).
    private void Update()
    {
        if (rect.rect.size != builtSize) Build();
    }

    // Lets Inspector changes show up while playing.
    private void OnValidate() => builtSize = Vector2.zero;

    // A stretched child that keeps the lines behind anything added later.
    private void CreateLineParent()
    {
        var parent = new GameObject("Lines", typeof(RectTransform));
        lineParent = (RectTransform)parent.transform;
        lineParent.SetParent(rect, false);
        lineParent.anchorMin = Vector2.zero;
        lineParent.anchorMax = Vector2.one;
        lineParent.offsetMin = Vector2.zero;
        lineParent.offsetMax = Vector2.zero;
        lineParent.SetAsFirstSibling();
    }

    private void Build()
    {
        builtSize = rect.rect.size;

        foreach (GameObject line in lines) Destroy(line);
        lines.Clear();

        Columns = Mathf.FloorToInt(builtSize.x / cellSize);
        Rows = Mathf.FloorToInt(builtSize.y / cellSize);
        Vector2 gridSize = new Vector2(Columns, Rows) * cellSize;
        origin = -gridSize * 0.5f;

        // The extra lineWidth in each length closes the corners.
        for (int x = 0; x <= Columns; x++)
            AddLine(new Vector2(GetPoint(x, 0).x, 0f), new Vector2(lineWidth, gridSize.y + lineWidth));

        for (int y = 0; y <= Rows; y++)
            AddLine(new Vector2(0f, GetPoint(0, y).y), new Vector2(gridSize.x + lineWidth, lineWidth));
    }

    private void AddLine(Vector2 position, Vector2 size)
    {
        var line = new GameObject("Line", typeof(RectTransform), typeof(Image));

        var lineRect = (RectTransform)line.transform;
        lineRect.SetParent(lineParent, false);
        lineRect.anchoredPosition = position;
        lineRect.sizeDelta = size;

        var image = line.GetComponent<Image>();
        image.color = lineColor;
        image.raycastTarget = false;

        lines.Add(line);
    }
}
