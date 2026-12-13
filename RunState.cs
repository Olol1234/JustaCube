using System.Collections.Generic;
using UnityEngine;

// Run data that must survive a scene reload (statics live in the domain, not the scene).
// With a slot picked, every change to the progress is also written to that save file.
public static class RunState
{
    public const int NoSlot = -1;

    static readonly HashSet<string> defeatedIds = new HashSet<string>();

    // NoSlot = nothing is written, e.g. after pressing Play straight into a game scene.
    public static int Slot { get; private set; } = NoSlot;

    public static bool HasCheckpoint { get; private set; }
    public static string CheckpointScene { get; private set; }
    public static Vector3 CheckpointPosition { get; private set; }

    // Camera angle (degrees) at the moment of resting, so the player continues facing the same way.
    public static float CheckpointYaw { get; private set; }
    public static float CheckpointPitch { get; private set; }

    public static void SetCheckpoint(string sceneName, Vector3 position, float yaw, float pitch)
    {
        HasCheckpoint = true;
        CheckpointScene = sceneName;
        CheckpointPosition = position;
        CheckpointYaw = yaw;
        CheckpointPitch = pitch;
        Write();
    }

    public static void MarkBossDead(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (defeatedIds.Add(id)) Write();
    }

    public static bool IsBossDead(string id)
    {
        return !string.IsNullOrEmpty(id) && defeatedIds.Contains(id);
    }

    // Writes at once, so the slot's old game is replaced even before the first rest.
    public static void StartNewGame(int slot)
    {
        ResetAll();
        Slot = slot;
        Write();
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
        defeatedIds.UnionWith(data.defeatedIds);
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
        defeatedIds.Clear();
    }

    static void Write()
    {
        if (Slot == NoSlot) return;

        var data = new SaveData
        {
            checkpointScene = CheckpointScene,
            checkpointPosition = CheckpointPosition,
            checkpointYaw = CheckpointYaw,
            checkpointPitch = CheckpointPitch,
            defeatedIds = new List<string>(defeatedIds)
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
