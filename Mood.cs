using System;
using UnityEngine;

// The values that make up one area's vibe. A struct, so mixing never writes into an asset.
[Serializable]
public struct MoodValues
{
    [Header("Sun")]
    public Color sunColor;
    public float sunIntensity;

    [Header("Ambient")]
    public Color ambientSky;
    public Color ambientEquator;
    public Color ambientGround;

    [Header("Fog")]
    public Color fogColor;
    public float fogStart;
    public float fogEnd;

    [Header("Sky")]
    public Color skyZenith;
    public Color skyHorizon;
    public Color cloudColor;
    [Range(0f, 1f)] public float cloudAmount;

    // t = 0 gives a, t = 1 gives b
    public static MoodValues Lerp(MoodValues a, MoodValues b, float t)
    {
        return new MoodValues
        {
            sunColor = Color.Lerp(a.sunColor, b.sunColor, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t),
            ambientEquator = Color.Lerp(a.ambientEquator, b.ambientEquator, t),
            ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t),
            fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
            fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t),
            fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t),
            skyZenith = Color.Lerp(a.skyZenith, b.skyZenith, t),
            skyHorizon = Color.Lerp(a.skyHorizon, b.skyHorizon, t),
            cloudColor = Color.Lerp(a.cloudColor, b.cloudColor, t),
            cloudAmount = Mathf.Lerp(a.cloudAmount, b.cloudAmount, t)
        };
    }
}

[CreateAssetMenu(menuName = "TheOneCube/Mood", fileName = "Mood")]
public class Mood : ScriptableObject
{
    public MoodValues values;

    // Not blended: how the area itself looks, seen from anywhere (used by PlaceLook).
    [Header("Look of the place")]
    public Color placeTint = Color.white;
    public Color mistColor = Color.gray;
    [Range(0f, 1f)] public float mistAmount;
    [Min(1f)] public float mistHeight = 40f;
}
