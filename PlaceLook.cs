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
    private static readonly int SunId = Shader.PropertyToID("_PlaceSun");

    private readonly Vector4[] centres = new Vector4[MaxPlaces];
    private readonly Vector4[] tints = new Vector4[MaxPlaces];
    private readonly Vector4[] mists = new Vector4[MaxPlaces];
    private readonly float[] heights = new float[MaxPlaces];
    private readonly float[] suns = new float[MaxPlaces];

    private void OnDisable() => Shader.SetGlobalFloat(CountId, 0f);

    private void LateUpdate()
    {
        int count = 0;
        foreach (MoodZone zone in MoodZone.All)
        {
            if (count == MaxPlaces) break;
            Mood mood = zone.Mood;
            // a zone without a mood still counts if it weakens the sun
            if (mood == null && zone.Sunlight >= 1f) continue;

            Vector3 p = zone.transform.position;
            centres[count] = new Vector4(p.x, p.y, p.z, zone.LookRadius);

            // shader colours are linear, the Inspector's are not. No mood = no tint, no mist
            Color tint = mood != null ? mood.placeTint.linear : Color.white;
            tints[count] = new Vector4(tint.r, tint.g, tint.b, zone.LookFade);
            Color mist = mood != null ? mood.mistColor.linear : Color.black;
            mists[count] = new Vector4(mist.r, mist.g, mist.b, mood != null ? mood.mistAmount : 0f);
            heights[count] = mood != null ? mood.mistHeight : 1f;
            suns[count] = zone.Sunlight;
            count++;
        }

        Shader.SetGlobalVectorArray(CentreId, centres);
        Shader.SetGlobalVectorArray(TintId, tints);
        Shader.SetGlobalVectorArray(MistId, mists);
        Shader.SetGlobalFloatArray(HeightId, heights);
        Shader.SetGlobalFloatArray(SunId, suns);
        Shader.SetGlobalFloat(CountId, count);
    }
}
