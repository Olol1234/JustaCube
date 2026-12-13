using UnityEditor;
using UnityEngine;

// Testing menu (Tools > Skills). Editor only, so builds never include it.
public static class SkillTestTools
{
    private const string UnlockAllPath = "Tools/Skills/Unlock All (Play mode)";

    // With a save slot loaded, the unlocks are written into that save.
    [MenuItem(UnlockAllPath)]
    private static void UnlockAll()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:SkillLibrary"))
        {
            var library = AssetDatabase.LoadAssetAtPath<SkillLibrary>(AssetDatabase.GUIDToAssetPath(guid));

            foreach (SkillData skill in library.Skills)
            {
                if (skill != null) RunState.UnlockSkill(skill.Id);
            }
        }

        Debug.Log(RunState.Slot == RunState.NoSlot
            ? "All skills unlocked for this play session."
            : "All skills unlocked and written to save slot " + (RunState.Slot + 1) + ".");
    }

    [MenuItem(UnlockAllPath, true)]
    private static bool CanUnlockAll() => EditorApplication.isPlaying;
}
