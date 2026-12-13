using System.Collections.Generic;
using UnityEngine;

// Run data that must survive a scene reload (statics live in the domain, not the scene).
// With a slot picked, progress is also written to that save file.
public static class RunState
{
    public const int NoSlot = -1;

    static readonly HashSet<string> defeatedIds = new HashSet<string>();
    static readonly HashSet<string> unlockedSkills = new HashSet<string>();
    static readonly HashSet<string> collectedRewards = new HashSet<string>();
    static readonly List<string> equippedSkills = new List<string>();

    // Skill IDs in slot order, "" = empty slot. No items = never set (keep the starting skills).
    public static IReadOnlyList<string> EquippedSkills => equippedSkills;

    // NoSlot = nothing is written, e.g. after pressing Play straight into a game scene.
    public static int Slot { get; private set; } = NoSlot;

    public static bool HasCheckpoint { get; private set; }
    public static string CheckpointScene { get; private set; }
    public static Vector3 CheckpointPosition { get; private set; }

    // Camera angle (degrees) at the moment of resting, so the player continues facing the same way.
    public static float CheckpointYaw { get; private set; }
    public static float CheckpointPitch { get; private set; }

    // The last safe place the player stood. Cleared on death.
    public static string LastScene { get; private set; }
    public static Vector3 LastPosition { get; private set; }
    public static float LastYaw { get; private set; }
    public static float LastPitch { get; private set; }

    // The scene Load Game should open; null = a game that has no spot yet.
    public static string ResumeScene =>
        !string.IsNullOrEmpty(LastScene) ? LastScene : HasCheckpoint ? CheckpointScene : null;

    public static void SetCheckpoint(string sceneName, Vector3 position, float yaw, float pitch)
    {
        HasCheckpoint = true;
        CheckpointScene = sceneName;
        CheckpointPosition = position;
        CheckpointYaw = yaw;
        CheckpointPitch = pitch;
        SetLastSpot(sceneName, position, yaw, pitch);
        Save();
    }

    // Memory only; the caller decides how often to Save.
    public static void SetLastSpot(string sceneName, Vector3 position, float yaw, float pitch)
    {
        LastScene = sceneName;
        LastPosition = position;
        LastYaw = yaw;
        LastPitch = pitch;
    }

    public static void ClearLastSpot()
    {
        LastScene = null;
        Save();
    }

    // Where to put the player in this scene: the last spot first, then the checkpoint.
    public static bool TryGetSpawn(string sceneName, out Vector3 position, out float yaw, out float pitch)
    {
        if (LastScene == sceneName)
        {
            position = LastPosition;
            yaw = LastYaw;
            pitch = LastPitch;
            return true;
        }

        position = CheckpointPosition;
        yaw = CheckpointYaw;
        pitch = CheckpointPitch;
        return HasCheckpoint && CheckpointScene == sceneName;
    }

    public static void MarkBossDead(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (defeatedIds.Add(id)) Save();
    }

    public static bool IsBossDead(string id)
    {
        return !string.IsNullOrEmpty(id) && defeatedIds.Contains(id);
    }

    public static void UnlockSkill(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (unlockedSkills.Add(id)) Save();
    }

    public static bool IsSkillUnlocked(string id)
    {
        return !string.IsNullOrEmpty(id) && unlockedSkills.Contains(id);
    }

    public static void CollectReward(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (collectedRewards.Add(id)) Save();
    }

    public static bool IsRewardCollected(string id)
    {
        return !string.IsNullOrEmpty(id) && collectedRewards.Contains(id);
    }

    // Replaces the whole loadout: one ID per slot, null or "" for an empty one.
    public static void SetEquipped(IEnumerable<string> ids)
    {
        equippedSkills.Clear();
        foreach (string id in ids) equippedSkills.Add(id ?? "");
        Save();
    }

    // Writes at once, so the slot's old game is replaced even before the first rest.
    public static void StartNewGame(int slot)
    {
        ResetAll();
        Slot = slot;
        Save();
    }

    // False = nothing usable in that slot, and the current state is left as it was.
    public static bool LoadSlot(int slot)
    {
        SaveData data = SaveSystem.Load(slot);
        if (data == null) return false;

        ResetAll();
        Slot = slot;

        HasCheckpoint = !string.IsNullOrEmpty(data.checkpointScene);
        CheckpointScene = data.checkpointScene;
        CheckpointPosition = data.checkpointPosition;
        CheckpointYaw = data.checkpointYaw;
        CheckpointPitch = data.checkpointPitch;
        SetLastSpot(data.lastScene, data.lastPosition, data.lastYaw, data.lastPitch);
        defeatedIds.UnionWith(data.defeatedIds);
        unlockedSkills.UnionWith(data.unlockedSkills);
        collectedRewards.UnionWith(data.collectedRewards);
        equippedSkills.AddRange(data.equippedSkills);
        return true;
    }

    // Forget everything and let go of the slot. The file is not touched.
    public static void ResetAll()
    {
        Slot = NoSlot;
        HasCheckpoint = false;
        CheckpointScene = null;
        CheckpointPosition = Vector3.zero;
        CheckpointYaw = 0f;
        CheckpointPitch = 0f;
        SetLastSpot(null, Vector3.zero, 0f, 0f);
        defeatedIds.Clear();
        unlockedSkills.Clear();
        collectedRewards.Clear();
        equippedSkills.Clear();
    }

    public static void Save()
    {
        if (Slot == NoSlot) return;

        var data = new SaveData
        {
            checkpointScene = CheckpointScene,
            checkpointPosition = CheckpointPosition,
            checkpointYaw = CheckpointYaw,
            checkpointPitch = CheckpointPitch,
            lastScene = LastScene,
            lastPosition = LastPosition,
            lastYaw = LastYaw,
            lastPitch = LastPitch,
            defeatedIds = new List<string>(defeatedIds),
            unlockedSkills = new List<string>(unlockedSkills),
            collectedRewards = new List<string>(collectedRewards),
            equippedSkills = new List<string>(equippedSkills)
        };
        SaveSystem.Save(Slot, data);
    }

    // Editor with Reload Domain off keeps statics between play sessions, so clear on start.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlayStart()
    {
        ResetAll();
    }
}
