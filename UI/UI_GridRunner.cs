using UnityEngine;
using UnityEngine.UI;

// One circle that travels the lines of a UI_GridBackground for a limited time.
// A spawner calls Launch and takes it back once IsDone is true.
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class UI_GridRunner : MonoBehaviour
{
    [SerializeField] private Image glow;
    [SerializeField] private Image core;
    [SerializeField] private UI_GridTrail trail;
    [Tooltip("Chance to keep going at a crossing. The rest is split evenly between left and right.")]
    [SerializeField, Range(0f, 1f)] private float straightChance = 0.1f;
    [SerializeField, Min(0.01f)] private float fadeInTime = 0.6f;
    [SerializeField, Min(0.01f)] private float fadeOutTime = 1.2f;

    private static readonly Vector2Int[] Directions =
        { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    private RectTransform rect;
    private CanvasGroup group;
    private UI_GridBackground grid;
    private Vector2Int from;
    private Vector2Int to;
    private float progress; // 0 at 'from', 1 at 'to'
    private float speed;
    private float lifetime;
    private float age;

    public bool IsDone => age >= lifetime;

    private void Awake()
    {
        rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); // matches GetPoint
        group = GetComponent<CanvasGroup>();
    }

    // Resets everything, because a pooled runner keeps its old values. The grid must be built.
    public void Launch(UI_GridBackground onGrid, float moveSpeed, float seconds, Color color)
    {
        grid = onGrid;
        speed = moveSpeed;
        lifetime = seconds;
        age = 0f;
        group.alpha = 0f;

        trail.color = color;
        glow.color = new Color(color.r, color.g, color.b, 0.75f);
        core.color = Color.Lerp(color, Color.white, 0.7f);

        Place();
    }

    // Unscaled time, so a game left paused or slowed cannot freeze the menu.
    private void Update()
    {
        if (grid == null) return;

        float deltaTime = Time.unscaledDeltaTime;
        age += deltaTime;
        group.alpha = Mathf.Clamp01(Mathf.Min(age / fadeInTime, (lifetime - age) / fadeOutTime));

        // The grid shrank and left the runner outside it.
        if (!IsOnGrid(from) || !IsOnGrid(to)) Place();

        progress += speed * deltaTime / Vector2.Distance(Point(from), Point(to));

        if (progress >= 1f)
        {
            progress = Mathf.Min(progress - 1f, 1f); // carry the leftover into the next line
            Vector2Int direction = to - from;
            from = to;
            to = from + PickDirection(direction);
            trail.AddCorner(Point(from));
        }

        MoveToProgress();
    }

    private void MoveToProgress()
    {
        Vector2 position = Vector2.Lerp(Point(from), Point(to), progress);
        rect.anchoredPosition = position;
        trail.SetHead(position);
    }

    // Starts on a random crossing, heading a random way that stays on the grid.
    private void Place()
    {
        from = new Vector2Int(Random.Range(0, grid.Columns + 1), Random.Range(0, grid.Rows + 1));

        int first = Random.Range(0, Directions.Length);
        for (int i = 0; i < Directions.Length; i++)
        {
            to = from + Directions[(first + i) % Directions.Length];
            if (IsOnGrid(to)) break;
        }

        progress = 0f;
        trail.Clear();
        trail.AddCorner(Point(from));
        MoveToProgress();
    }

    // Weighted roll between straight, left and right. Ways off the grid get no weight.
    private Vector2Int PickDirection(Vector2Int direction)
    {
        Vector2Int left = new Vector2Int(-direction.y, direction.x);
        Vector2Int right = new Vector2Int(direction.y, -direction.x);
        float side = (1f - straightChance) * 0.5f;

        float straightWeight = IsOnGrid(from + direction) ? straightChance : 0f;
        float leftWeight = IsOnGrid(from + left) ? side : 0f;
        float rightWeight = IsOnGrid(from + right) ? side : 0f;
        float total = straightWeight + leftWeight + rightWeight;

        // Only when straightChance is 0 or 1 and every weighted way is blocked.
        if (total <= 0f)
        {
            if (IsOnGrid(from + left)) return left;
            return IsOnGrid(from + right) ? right : direction;
        }

        float roll = Random.value * total;
        if (roll < straightWeight) return direction;
        if (roll < straightWeight + leftWeight) return left;
        if (rightWeight > 0f) return right;
        return leftWeight > 0f ? left : direction;
    }

    private bool IsOnGrid(Vector2Int crossing) => grid.Contains(crossing.x, crossing.y);

    private Vector2 Point(Vector2Int crossing) => grid.GetPoint(crossing.x, crossing.y);
}
