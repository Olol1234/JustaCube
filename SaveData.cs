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

    public string checkpointScene; // empty = never rested
    public Vector3 checkpointPosition;
    public float checkpointYaw;
    public float checkpointPitch;

    // Bosses and one-off enemies that must stay gone.
    public List<string> defeatedIds = new List<string>();
}
