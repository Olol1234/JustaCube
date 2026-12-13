using UnityEditor;
using UnityEngine;

// Debug menu for the save slot files (Tools > Save Files).
// It sits in an Editor folder, so builds never include it.
public static class SaveFileTools
{
    private const string Root = "Tools/Save Files/";

    [MenuItem(Root + "Open Save Folder", false, 0)]
    private static void OpenFolder() => EditorUtility.OpenWithDefaultApp(Application.persistentDataPath);

    // Each slot has a second method that greys its item out while there is no file.
    [MenuItem(Root + "Open Slot 1", false, 20)]
    private static void OpenSlot1() => Open(0);

    [MenuItem(Root + "Open Slot 1", true)]
    private static bool HasSlot1() => SaveSystem.Exists(0);

    [MenuItem(Root + "Open Slot 2", false, 21)]
    private static void OpenSlot2() => Open(1);

    [MenuItem(Root + "Open Slot 2", true)]
    private static bool HasSlot2() => SaveSystem.Exists(1);

    [MenuItem(Root + "Open Slot 3", false, 22)]
    private static void OpenSlot3() => Open(2);

    [MenuItem(Root + "Open Slot 3", true)]
    private static bool HasSlot3() => SaveSystem.Exists(2);

    [MenuItem(Root + "Delete All Saves", false, 40)]
    private static void DeleteAll()
    {
        bool confirmed = EditorUtility.DisplayDialog(
            "Delete all saves?", "This removes every save slot file and can't be undone.", "Delete", "Cancel");
        if (!confirmed) return;

        for (int slot = 0; slot < SaveSystem.SlotCount; slot++) SaveSystem.Delete(slot);
        Debug.Log("All save slots deleted.");
    }

    // Not while playing: the running game would write its own slot straight back.
    [MenuItem(Root + "Delete All Saves", true)]
    private static bool CanDeleteAll() => !EditorApplication.isPlaying;

    private static void Open(int slot) => EditorUtility.OpenWithDefaultApp(SaveSystem.GetPath(slot));
}
