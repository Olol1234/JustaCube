using UnityEngine;

// Sends every mood zone's place look to the shaders, so each area is tinted whoever is looking.
[ExecuteAlways]
public class PlaceLook : MonoBehaviour
{
    private const int MaxPlaces = 8; // same as MAX_PLACES in the block shader

    private static readonly int CountId = Shader.PropertyToID("_PlaceCount");
    private static readonly int CentreId = Shader.PropertyToID("_PlaceCentre");
    private static readonly int TintId = Shader.PropertyToID("_PlaceTint");
    private static readonly int MistId = Shader.PropertyToID("_PlaceMist");
    private static readonly int HeightId = Shader.PropertyToID("_PlaceMistHeight");

    private readonly Vector4[] centres = new Vector4[MaxPlaces];
    private readonly Vector4[] tints = new Vector4[MaxPlaces];
    private readonly Vector4[] mists = new Vector4[MaxPlaces];
    private readonly float[] heights = new float[MaxPlaces];

    private void OnDisable() => Shader.SetGlobalFloat(CountId, 0f);

    private void LateUpdate()
    {
        int count = 0;
        foreach (MoodZone zone in MoodZone.All)
        {
            if (count == MaxPlaces) break;
            Mood mood = zone.Mood;
            if (mood == null) continue;

            Vector3 p = zone.transform.position;
            centres[count] = new Vector4(p.x, p.y, p.z, zone.LookRadius);

            // shader colours are linear, the Inspector's are not
            Color tint = mood.placeTint.linear;
            tints[count] = new Vector4(tint.r, tint.g, tint.b, zone.LookFade);
            Color mist = mood.mistColor.linear;
            mists[count] = new Vector4(mist.r, mist.g, mist.b, mood.mistAmount);
            heights[count] = mood.mistHeight;
            count++;
        }

        Shader.SetGlobalVectorArray(CentreId, centres);
        Shader.SetGlobalVectorArray(TintId, tints);
        Shader.SetGlobalVectorArray(MistId, mists);
        Shader.SetGlobalFloatArray(HeightId, heights);
        Shader.SetGlobalFloat(CountId, count);
    }
}
