using UnityEditor;

// The on/off switch for DebugShapes (Tools > Debug > Draw Skill Hitboxes).
// It sits in an Editor folder, so builds never include it.
public static class DebugShapesMenu
{
    private const string Path = "Tools/Debug/Draw Skill Hitboxes";

    [MenuItem(Path, false, 0)]
    private static void Toggle()
    {
        bool on = !EditorPrefs.GetBool(DebugShapes.PrefKey, false);
        EditorPrefs.SetBool(DebugShapes.PrefKey, on);
        DebugShapes.Enabled = on;
    }

    // Runs before the menu opens, so the tick always matches the saved setting.
    [MenuItem(Path, true)]
    private static bool Validate()
    {
        Menu.SetChecked(Path, EditorPrefs.GetBool(DebugShapes.PrefKey, false));
        return true;
    }
}
