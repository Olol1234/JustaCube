using System;
using UnityEngine;

// One look per rarity: a plain colour (for UI) and a glow strength (for emissive 3D parts).
// A single asset read by the pickup glow and the reward popup, so they always match.
[CreateAssetMenu(menuName = "TheOneCube/Reward/Rarity Palette", fileName = "RarityPalette")]
public class RarityPalette : ScriptableObject
{
    [Serializable]
    public struct RarityStyle
    {
        [Tooltip("Normal colour. Used by the UI and as the base of the glow.")]
        public Color color;

        [Tooltip("Multiplies the colour for emissive parts. Above about 1.5 the bloom picks it up.")]
        [Min(0f)] public float glowIntensity;
    }

    [SerializeField] private RarityStyle common = new RarityStyle { color = new Color(0.8f, 0.85f, 0.9f), glowIntensity = 2f };
    [SerializeField] private RarityStyle rare = new RarityStyle { color = new Color(1f, 0.8f, 0.25f), glowIntensity = 3f };
    [SerializeField] private RarityStyle legendary = new RarityStyle { color = new Color(0.75f, 0.35f, 1f), glowIntensity = 4f };

    public RarityStyle GetStyle(RewardRarity rarity)
    {
        switch (rarity)
        {
            case RewardRarity.Rare: return rare;
            case RewardRarity.Legendary: return legendary;
            default: return common;
        }
    }

    // For UI: the plain colour.
    public Color GetColor(RewardRarity rarity) => GetStyle(rarity).color;

    // For emissive materials and lights: the colour times the glow strength (HDR, alpha kept at 1).
    public Color GetGlowColor(RewardRarity rarity)
    {
        RarityStyle style = GetStyle(rarity);
        Color glow = style.color * style.glowIntensity;
        glow.a = 1f;
        return glow;
    }
}
