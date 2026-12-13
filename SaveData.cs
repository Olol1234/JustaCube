using System;
using System.Collections.Generic;
using UnityEngine;

// Everything one save slot holds, written to disk as JSON by JsonUtility.
// Only public fields are saved, and assets are stored as string IDs.
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public string savedAt; // local date and time, for the slot list

    public string checkpointScene; // where death sends you; empty = never rested
    public Vector3 checkpointPosition;
    public float checkpointYaw;
    public float checkpointPitch;

    public string lastScene; // where Load Game puts you; empty = use the checkpoint
    public Vector3 lastPosition;
    public float lastYaw;
    public float lastPitch;

    // Bosses and one-off enemies that must stay gone.
    public List<string> defeatedIds = new List<string>();

    public List<string> unlockedSkills = new List<string>(); // skill IDs the player has earned
    public List<string> equippedSkills = new List<string>(); // slot order, "" = empty slot; no items = never set
    public List<string> collectedRewards = new List<string>(); // pickups already taken
}
