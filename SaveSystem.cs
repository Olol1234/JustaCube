using System;
using System.IO;
using UnityEngine;

// Reads, writes and deletes the save slot files. It knows nothing about the game or the UI.
// Files are save_0.json and so on, in Application.persistentDataPath.
public static class SaveSystem
{
    public const int SlotCount = 3;

    public static bool Exists(int slot) => File.Exists(GetPath(slot));

    // Writes to a temporary file first, so a crash mid-write can't ruin the old save.
    public static bool Save(int slot, SaveData data)
    {
        string path = GetPath(slot);
        string tempPath = path + ".tmp";
        data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        try
        {
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));

            if (File.Exists(path)) File.Replace(tempPath, path, null);
            else File.Move(tempPath, path);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Could not save slot " + slot + ": " + e.Message);
            return false;
        }
    }

    // Null means there is nothing usable: no file, a broken one, or one from a newer build.
    public static SaveData Load(int slot)
    {
        string path = GetPath(slot);
        if (!File.Exists(path)) return null;

        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (data != null && data.version <= SaveData.CurrentVersion) return data;

            Debug.LogWarning("Save slot " + slot + " is empty or from a newer version.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not load slot " + slot + ": " + e.Message);
        }
        return null;
    }

    public static void Delete(int slot)
    {
        string path = GetPath(slot);
        if (File.Exists(path)) File.Delete(path);
    }

    // A slot outside the range is a coding mistake, so it throws.
    private static string GetPath(int slot)
    {
        if (slot < 0 || slot >= SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
        return Path.Combine(Application.persistentDataPath, "save_" + slot + ".json");
    }
}
