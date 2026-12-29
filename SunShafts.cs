using UnityEngine;

// Each child is one sun beam, standing where it lands. Sends those spots to the block shader.
// Runs in edit mode too, so beams can be dragged around and seen straight away.
[ExecuteAlways]
public class SunShafts : MonoBehaviour
{
    private const int MaxBeams = 16; // must match MAX_SHAFTS in the block shader

    [Header("Where the beams come from")]
    [SerializeField] private float azimuth = 18f;
    [SerializeField] private float elevation = 22f;

    [Header("Light where they land")]
    [SerializeField] private Color color = new Color(1f, 0.45f, 0.12f);
    [SerializeField, Range(0f, 6f)] private float strength = 2f;

    private static readonly int CountId = Shader.PropertyToID("_ShaftCount");
    private static readonly int BaseId = Shader.PropertyToID("_ShaftBase");
    private static readonly int DirectionId = Shader.PropertyToID("_ShaftDir");
    private static readonly int ColorId = Shader.PropertyToID("_ShaftColor");

    private readonly Vector4[] bases = new Vector4[MaxBeams];

    private void OnEnable() => Send();
    private void Update() => Send();
    private void OnDisable() => Shader.SetGlobalFloat(CountId, 0f);

    private void Send()
    {
        Vector3 direction = Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward;
        Quaternion facing = Quaternion.LookRotation(direction);
        int count = 0;

        foreach (Transform beam in transform)
        {
            if (!beam.gameObject.activeSelf || count >= MaxBeams) continue;
            if (Quaternion.Angle(beam.rotation, facing) > 0.01f) beam.rotation = facing;

            // the first child is the visible bar, so its width is the width of the lit square
            float halfWidth = beam.childCount > 0 ? beam.GetChild(0).lossyScale.x * 0.5f : 2f;
            Vector3 p = beam.position;
            bases[count++] = new Vector4(p.x, p.y, p.z, halfWidth);
        }

        Shader.SetGlobalFloat(CountId, count);
        Shader.SetGlobalVectorArray(BaseId, bases);
        Shader.SetGlobalVector(DirectionId, direction);
        Shader.SetGlobalColor(ColorId, color * strength);
    }
}
