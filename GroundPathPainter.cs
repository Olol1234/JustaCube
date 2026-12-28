using System.Collections.Generic;
using UnityEngine;

// Paints every GroundPath under it into a top-down texture that the Block
// Stylized shader reads. Repaints by itself when a path is edited.
[ExecuteAlways]
public class GroundPathPainter : MonoBehaviour
{
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private Color soilColor = new Color(0.40f, 0.27f, 0.15f);
    [SerializeField] private Color stoneColor = new Color(0.63f, 0.58f, 0.48f);

    private const float Pixel = 1f;
    private const float Spacing = 2f;
    private const float Margin = 4f;
    private const float RayLift = 12f;
    private const int MaxSize = 4096;

    private static readonly int MaskId = Shader.PropertyToID("_PathMask");
    private static readonly int RectId = Shader.PropertyToID("_PathRect");
    private static readonly int SoilId = Shader.PropertyToID("_PathSoil");
    private static readonly int StoneId = Shader.PropertyToID("_PathStone");

    private Texture2D mask;
    private int paintedHash;

    private void OnEnable() => Paint();

    private void OnDisable()
    {
        Shader.SetGlobalVector(RectId, Vector4.zero);
        DestroyImmediate(mask);
    }

    private void Update()
    {
        if (!Application.isPlaying && CurrentHash() != paintedHash) Paint();
    }

    // use this after moving ground blocks
    [ContextMenu("Repaint")]
    public void Paint()
    {
        paintedHash = CurrentHash();
        Shader.SetGlobalColor(SoilId, soilColor);
        Shader.SetGlobalColor(StoneId, stoneColor);
        if (!Application.isPlaying) Physics.SyncTransforms();

        var paths = new List<GroundPath>();
        var lines = new List<List<Vector3>>();
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        float pad = Margin;

        foreach (var path in GetComponentsInChildren<GroundPath>())
        {
            var line = new List<Vector3>();
            path.Sample(line, Spacing);
            if (line.Count < 2) continue;

            for (int i = 0; i < line.Count; i++)
            {
                line[i] = OnGround(line[i]);
                var flat = new Vector2(line[i].x, line[i].z);
                min = Vector2.Min(min, flat);
                max = Vector2.Max(max, flat);
            }
            paths.Add(path);
            lines.Add(line);
            pad = Mathf.Max(pad, path.Width * 0.5f + Margin);
        }

        if (lines.Count == 0)
        {
            Shader.SetGlobalVector(RectId, Vector4.zero);
            return;
        }

        min -= Vector2.one * pad;
        max += Vector2.one * pad;
        int width = Mathf.Clamp(Mathf.CeilToInt((max.x - min.x) / Pixel), 4, MaxSize);
        int height = Mathf.Clamp(Mathf.CeilToInt((max.y - min.y) / Pixel), 4, MaxSize);
        var cell = new Vector2((max.x - min.x) / width, (max.y - min.y) / height);

        // r = soil, g = stone road, b = ground height under the path
        var pixels = new Color[width * height];
        var nearest = new float[width * height];
        for (int i = 0; i < nearest.Length; i++) nearest[i] = float.MaxValue;

        for (int p = 0; p < paths.Count; p++)
            for (int i = 1; i < lines[p].Count; i++)
                PaintSegment(paths[p], lines[p][i - 1], lines[p][i], pixels, nearest, min, cell, width, height);

        if (mask == null || mask.width != width || mask.height != height)
        {
            DestroyImmediate(mask);
            mask = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
        }
        mask.SetPixels(pixels);
        mask.Apply(false);

        Shader.SetGlobalTexture(MaskId, mask);
        Shader.SetGlobalVector(RectId, new Vector4(min.x, min.y, 1f / (max.x - min.x), 1f / (max.y - min.y)));
    }

    private void PaintSegment(GroundPath path, Vector3 a, Vector3 b, Color[] pixels, float[] nearest,
        Vector2 min, Vector2 cell, int width, int height)
    {
        float half = path.Width * 0.5f, reach = half + Margin;
        var start = new Vector2(a.x, a.z);
        var along = new Vector2(b.x, b.z) - start;

        int x0 = Mathf.Max(0, (int)((Mathf.Min(a.x, b.x) - reach - min.x) / cell.x));
        int x1 = Mathf.Min(width - 1, (int)((Mathf.Max(a.x, b.x) + reach - min.x) / cell.x));
        int y0 = Mathf.Max(0, (int)((Mathf.Min(a.z, b.z) - reach - min.y) / cell.y));
        int y1 = Mathf.Min(height - 1, (int)((Mathf.Max(a.z, b.z) + reach - min.y) / cell.y));

        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            var point = min + new Vector2((x + 0.5f) * cell.x, (y + 0.5f) * cell.y);
            float t = Mathf.Clamp01(Vector2.Dot(point - start, along) / Mathf.Max(along.sqrMagnitude, 0.001f));
            float edge = Vector2.Distance(point, start + along * t) - half;
            if (edge > Margin) continue;

            int n = y * width + x;
            if (edge < nearest[n])
            {
                nearest[n] = edge;
                pixels[n].b = Mathf.Lerp(a.y, b.y, t);
            }

            float cover = Mathf.Clamp01(0.5f - edge * 0.5f) * path.Strength;
            if (path.Broken > 0f)
            {
                float noise = Mathf.PerlinNoise(point.x / 11f + 331f, point.y / 11f + 757f);
                cover *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(path.Broken - 0.1f, path.Broken + 0.1f, noise));
            }

            if (path.Kind == PathKind.Soil) pixels[n].r = Mathf.Max(pixels[n].r, cover);
            else pixels[n].g = Mathf.Max(pixels[n].g, cover);
        }
    }

    // the ray starts only a little above, so a tunnel roof is not taken for the floor
    private Vector3 OnGround(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * RayLift, Vector3.down, out var hit, RayLift * 4f,
                groundMask, QueryTriggerInteraction.Ignore))
            p.y = hit.point.y;
        return p;
    }

    private int CurrentHash()
    {
        int hash = soilColor.GetHashCode() * 31 + stoneColor.GetHashCode();
        foreach (var path in GetComponentsInChildren<GroundPath>())
        {
            hash = hash * 31 + (int)path.Kind;
            hash = hash * 31 + path.Width.GetHashCode();
            hash = hash * 31 + path.Strength.GetHashCode();
            hash = hash * 31 + path.Broken.GetHashCode();
            foreach (Transform point in path.transform)
                hash = hash * 31 + point.position.GetHashCode();
        }
        return hash;
    }
}
