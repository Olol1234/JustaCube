using System.Collections.Generic;
using UnityEngine;

// Run data that must survive a scene reload (statics live in the domain, not the scene).
public static class RunState
{
    static readonly HashSet<string> deadBosses = new HashSet<string>();

    public static bool HasCheckpoint { get; private set; }
    public static string CheckpointScene { get; private set; }
    public static Vector3 CheckpointPosition { get; private set; }

    public static void SetCheckpoint(string sceneName, Vector3 position)
    {
        HasCheckpoint = true;
        CheckpointScene = sceneName;
        CheckpointPosition = position;
    }

    public static void MarkBossDead(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        deadBosses.Add(id);
    }

    public static bool IsBossDead(string id)
    {
        return !string.IsNullOrEmpty(id) && deadBosses.Contains(id);
    }

    // New game: forget everything.
    public static void ResetAll()
    {
        HasCheckpoint = false;
        CheckpointScene = null;
        CheckpointPosition = Vector3.zero;
        deadBosses.Clear();
    }

    // Editor with Reload Domain off keeps statics between play sessions, so clear on start.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlayStart()
    {
        ResetAll();
    }
}
