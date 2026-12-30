using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Paints random squares and puts them on the sun as a cookie (a stencil over the light).
// Runs in edit mode, so changing a value shows at once.
[ExecuteAlways]
[RequireComponent(typeof(Light))]
public class SunCookie : MonoBehaviour
{
    private const int Pixels = 1024;
    private static readonly int ShadeId = Shader.PropertyToID("_CookieShade");

    [Header("Layout")]
    [SerializeField] private int seed = 4; // another number = another layout
    [SerializeField, Min(20f)] private float tileSize = 300f; // metres before it repeats
    [SerializeField, Range(1, 200)] private int groups = 85;
    [SerializeField, Range(0, 6)] private int maxSmallPerGroup = 3;

    [Header("Square sizes (metres)")]
    [SerializeField] private Vector2 bigSize = new Vector2(5f, 18f);
    [SerializeField] private Vector2 smallSize = new Vector2(1.5f, 5f);

    [Header("Soft fill (no beams)")]
    [SerializeField, Range(0f, 0.95f)] private float coverage = 0.8f; // share of the ground that is lit
    [SerializeField] private Vector2 fillSize = new Vector2(5f, 22f);
    [SerializeField] private Vector2 fillBrightness = new Vector2(0.45f, 0.72f);

    [Header("Light")]
    [SerializeField] private Color litColor = new Color(1f, 0.88f, 0.66f);
    [SerializeField] private Color shadeColor = new Color(0.14f, 0.17f, 0.28f); // outside squares

    // a bright square, in metres inside the tile. CookieBeams stands a beam on each big one
    public struct Square
    {
        public Vector2 centre;
        public float size;
        public float brightness;
    }

    private Texture2D texture;
    private Color[] pixels;
    private bool[] lit;
    private int litCount;
    private readonly List<Square> squares = new List<Square>();

    public IReadOnlyList<Square> Squares => squares;
    public float TileSize => tileSize;
    public int Version { get; private set; } // goes up on every repaint

    private void OnEnable() => Build();

    private void OnValidate()
    {
        if (isActiveAndEnabled) Build();
    }

    private void OnDisable()
    {
        GetComponent<Light>().cookie = null;
        Shader.SetGlobalVector(ShadeId, Vector4.zero);
    }

    private void Build()
    {
        if (texture == null)
        {
            // linear, so the colours act as plain multipliers on the light
            texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, true, true)
            {
                name = "Sun Cookie",
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.DontSave
            };
        }
        if (pixels == null) pixels = new Color[Pixels * Pixels];
        if (lit == null) lit = new bool[Pixels * Pixels];

        for (int i = 0; i < pixels.Length; i++) pixels[i] = shadeColor;
        System.Array.Clear(lit, 0, lit.Length);
        litCount = 0;
        squares.Clear();
        var random = new System.Random(seed);
        PaintGroups(random);
        PaintFill(random);
        texture.SetPixels(pixels);
        texture.Apply();
        Version++;

        // the block shader needs the colour between squares (w = 1: the cookie is on)
        Shader.SetGlobalVector(ShadeId, new Vector4(shadeColor.r, shadeColor.g, shadeColor.b, 1f));

        Light sun = GetComponent<Light>();
        sun.cookie = texture;
        sun.GetUniversalAdditionalLightData().lightCookieSize = new Vector2(tileSize, tileSize);
    }

    // one big square per group with a few small ones beside it, so it doesn't look like a grid
    private void PaintGroups(System.Random random)
    {
        var centres = new List<Vector2>();
        float gap = tileSize / Mathf.Sqrt(groups) * 0.55f;

        for (int tries = 0; centres.Count < groups && tries < groups * 30; tries++)
        {
            var centre = new Vector2(Roll(random, 0f, tileSize), Roll(random, 0f, tileSize));
            if (centres.Exists(other => WrappedDistance(centre, other) < gap)) continue;
            centres.Add(centre);

            // squared roll: mostly small ones, now and then a really big one
            float roll = Roll(random, 0f, 1f);
            float size = Mathf.Lerp(bigSize.x, bigSize.y, roll * roll);
            Paint(centre, size, Roll(random, 0.9f, 1f));

            int small = random.Next(maxSmallPerGroup + 1);
            for (int i = 0; i < small; i++)
            {
                float angle = Roll(random, 0f, Mathf.PI * 2f);
                float away = size * Roll(random, 0.6f, 1.8f);
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * away;
                Paint(centre + offset, Roll(random, smallSize.x, smallSize.y), Roll(random, 0.8f, 1f));
            }
        }
    }

    // dimmer squares dropped at random until enough of the ground is lit
    private void PaintFill(System.Random random)
    {
        int wanted = Mathf.RoundToInt(coverage * pixels.Length);
        for (int i = 0; i < 4000 && litCount < wanted; i++)
        {
            var centre = new Vector2(Roll(random, 0f, tileSize), Roll(random, 0f, tileSize));
            float size = Roll(random, fillSize.x, fillSize.y);
            Paint(centre, size, Roll(random, fillBrightness.x, fillBrightness.y), false);
        }
    }

    private static float Roll(System.Random random, float min, float max) =>
        Mathf.Lerp(min, max, (float)random.NextDouble());

    private float WrappedDistance(Vector2 a, Vector2 b)
    {
        float x = Mathf.Abs(a.x - b.x), y = Mathf.Abs(a.y - b.y);
        return new Vector2(Mathf.Min(x, tileSize - x), Mathf.Min(y, tileSize - y)).magnitude;
    }

    // soft edged square; pixels past one side of the tile wrap to the other
    private void Paint(Vector2 centre, float size, float brightness, bool beam = true)
    {
        if (beam) squares.Add(new Square { centre = centre, size = size, brightness = brightness });

        float scale = Pixels / tileSize;
        float cx = centre.x * scale, cy = centre.y * scale, half = size * scale * 0.5f;

        for (int y = Mathf.FloorToInt(cy - half - 1f); y <= cy + half + 1f; y++)
        for (int x = Mathf.FloorToInt(cx - half - 1f); x <= cx + half + 1f; x++)
        {
            float cover = Mathf.Clamp01(half - Mathf.Abs(x - cx) + 0.5f)
                        * Mathf.Clamp01(half - Mathf.Abs(y - cy) + 0.5f);
            int index = Wrap(y) * Pixels + Wrap(x);
            Color target = Color.Lerp(shadeColor, litColor, brightness);
            Color blended = Color.Lerp(pixels[index], target, cover);
            if (cover > 0.5f && !lit[index]) { lit[index] = true; litCount++; }
            // overlapping squares keep the brighter one
            pixels[index] = blended.grayscale > pixels[index].grayscale ? blended : pixels[index];
        }
    }

    private static int Wrap(int i) => (i % Pixels + Pixels) % Pixels;
}
