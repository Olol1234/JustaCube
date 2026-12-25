using System;
using UnityEngine;

// How rare a reward is. Decides the glow colour (through the rarity palette) and the popup accent.
public enum RewardRarity
{
    Common,
    Rare,
    Legendary
}

// Base for every reward asset: one fixed, one-time reward (a skill, +max HP...).
// It describes the reward and knows how to give it, and knows nothing about pickups or UI.
// Abstract: put CreateAssetMenu on the subclasses.
// Data only: never write to it at runtime, never hold scene objects.
public abstract class RewardData : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("What a save file stores. Unique per reward, never reused or changed once a save has it. A duplicated asset copies it, so set a new one.")]
    [SerializeField] private string id;
    public string Id => id;

    [Header("Display")]
    [Tooltip("Shown in the popup. Empty = the asset's file name.")]
    public string displayName;

    [Tooltip("Optional: shown in the popup.")]
    public Sprite icon;

    [Tooltip("Shown in the popup: one or two short sentences.")]
    [TextArea(2, 4)] public string description;

    [Tooltip("Sets the glow colour of the pickup and the popup accent.")]
    public RewardRarity rarity = RewardRarity.Common;

    // The name to show: displayName, or the asset's name if that is empty.
    public string Title => string.IsNullOrEmpty(displayName) ? name : displayName;

    // Raised after a reward was given, for the popup and anything else that reacts.
    // The float is how long the popup should wait before showing it (the reward itself is given at once).
    public static event Action<RewardData, float> Granted;

    // The one way to give a reward (pickup, boss kill): applies it once, records it, announces it.
    // Returns false if this reward was already collected.
    public bool Give(GameObject player, float popupDelay = 0f)
    {
        if (RunState.IsRewardCollected(id)) return false;

        Grant(player);
        RunState.CollectReward(id);
        Granted?.Invoke(this, popupDelay);
        return true;
    }

    // Apply the effect. Each subclass finds what it needs on the player object.
    // Do not call it directly: Give also records the reward and raises the event.
    protected abstract void Grant(GameObject player);
}
