using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws the see-through beams over the cookie's bright squares, only near the camera.
// Nothing is added to the scene: the beams are drawn straight to the screen each frame.
[ExecuteAlways]
[RequireComponent(typeof(SunCookie))]
public class CookieBeams : MonoBehaviour
{
    [SerializeField] private Mesh mesh;         // a 1 x 1 x 1 bar along +Z, fading toward the far end
    [SerializeField] private Material material; // Sun Shaft Glow
    [SerializeField] private Transform viewer;  // empty = whichever camera is drawing

    [Header("Which squares get a beam")]
    [SerializeField, Min(0f)] private float minSize = 5f; // smaller squares stay ground light only
    [SerializeField, Range(1, 100)] private int maxBeams = 30;
    [SerializeField, Min(10f)] private float radius = 140f;

    [Header("Look")]
    [SerializeField, Min(1f)] private float length = 150f;
    [SerializeField, Range(0f, 1f)] private float strength = 0.11f;
    [SerializeField, Min(0.1f)] private float fadeHeight = 12f; // full strength this far above the landing
    [SerializeField] private LayerMask groundMask;

    private struct Beam
    {
        public Vector3 landing;
        public float size;
        public float brightness;
    }

    private static readonly int StrengthId = Shader.PropertyToID("_Strength");
    private static readonly int LandingId = Shader.PropertyToID("_Landing");
    private static readonly int FadeHeightId = Shader.PropertyToID("_FadeHeight");
    private const float RefreshDistance = 6f; // the viewer moves this far before the list is redone
    private const float Sink = 1f;            // extra depth into the ground, to leave no gap

    // each camera keeps its own list, so the Scene and Game views don't fight
    private class View
    {
        public readonly List<Beam> beams = new List<Beam>();
        public Vector3 builtAt;
        public int version = -1;
        public int zoneVersion = -1;
    }

    private readonly Dictionary<Camera, View> views = new Dictionary<Camera, View>();
    private MaterialPropertyBlock block;
    private SunCookie cookie;

    private void OnEnable()
    {
        cookie = GetComponent<SunCookie>();
        views.Clear();
        RenderPipelineManager.beginCameraRendering += Draw;
    }

    private void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

    private void OnValidate() => views.Clear();

    private void Draw(ScriptableRenderContext context, Camera target)
    {
        if (target.cameraType != CameraType.Game && target.cameraType != CameraType.SceneView) return;
        if (mesh == null || material == null || !cookie.isActiveAndEnabled) return;

        Vector3 eye = viewer != null ? viewer.position : target.transform.position;
        if (!views.TryGetValue(target, out View view)) views[target] = view = new View();
        bool changed = view.version != cookie.Version || view.zoneVersion != MoodZone.Version;
        if (changed || Vector3.Distance(eye, view.builtAt) > RefreshDistance) Find(view, eye);

        block ??= new MaterialPropertyBlock();
        Quaternion towardSun = Quaternion.LookRotation(-transform.forward, transform.up);

        // a low sun stretches a square on the ground: size / 2 / tan(sun height) past its centre
        float down = Mathf.Max(0.1f, -transform.forward.y);
        float stretch = 0.5f * Mathf.Sqrt(1f - Mathf.Min(1f, down * down)) / down;

        foreach (Beam beam in view.beams)
        {
            float away = Vector3.Distance(beam.landing, eye);
            float fade = 1f - Mathf.InverseLerp(radius * 0.6f, radius, away);
            if (fade <= 0f) continue;

            block.SetFloat(StrengthId, strength * beam.brightness * fade);
            block.SetVector(LandingId, beam.landing);
            block.SetFloat(FadeHeightId, fadeHeight);
            float sink = beam.size * stretch + Sink;
            Vector3 start = beam.landing + transform.forward * sink;
            Matrix4x4 matrix = Matrix4x4.TRS(start, towardSun, new Vector3(beam.size, beam.size, length + sink));
            Graphics.DrawMesh(mesh, matrix, material, 0, target, 0, block, false, false);
        }
    }

    // URP puts the cookie at: uv = (position seen from the light) / tileSize + 0.5
    // so each square is a straight line along the light, repeating every tileSize.
    private void Find(View view, Vector3 eye)
    {
        view.builtAt = eye;
        view.version = cookie.Version;
        view.zoneVersion = MoodZone.Version;
        List<Beam> beams = view.beams;
        beams.Clear();

        float tile = cookie.TileSize;
        Vector3 origin = transform.position, forward = transform.forward;
        Vector3 right = transform.right, up = transform.up;
        float eyeX = Vector3.Dot(eye - origin, right), eyeY = Vector3.Dot(eye - origin, up);

        foreach (SunCookie.Square square in cookie.Squares)
        {
            if (square.size < minSize) continue;
            float baseX = square.centre.x - tile * 0.5f, baseY = square.centre.y - tile * 0.5f;

            // every copy of this square that passes near the viewer
            for (float x = baseX + tile * Mathf.Ceil((eyeX - radius - baseX) / tile); x <= eyeX + radius; x += tile)
            for (float y = baseY + tile * Mathf.Ceil((eyeY - radius - baseY) / tile); y <= eyeY + radius; y += tile)
            {
                Vector3 line = origin + right * x + up * y;
                Vector3 from = line + forward * (Vector3.Dot(eye - line, forward) - 300f); // well toward the sun

                // the first thing hit is where the light lands, so walls stop the beam
                if (!Physics.Raycast(from, forward, out RaycastHit hit, 700f, groundMask)) continue;
                if (Vector3.Distance(hit.point, eye) > radius) continue;

                // a weak or dead sun over that spot: a fainter ray, or none
                float brightness = square.brightness * MoodZone.SunlightAt(hit.point);
                if (brightness <= 0.01f) continue;

                beams.Add(new Beam { landing = hit.point, size = square.size, brightness = brightness });
            }
        }

        beams.Sort((a, b) => (a.landing - eye).sqrMagnitude.CompareTo((b.landing - eye).sqrMagnitude));
        if (beams.Count > maxBeams) beams.RemoveRange(maxBeams, beams.Count - maxBeams);
    }
}
