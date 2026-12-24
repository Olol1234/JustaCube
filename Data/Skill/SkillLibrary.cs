using System.Collections.Generic;
using UnityEngine;

// Turns a saved skill ID back into its asset. It lists the player's gainable skills.
[CreateAssetMenu(menuName = "TheOneCube/Skill Library")]
public class SkillLibrary : ScriptableObject
{
    [SerializeField] private SkillData[] skills;

    public IReadOnlyList<SkillData> Skills => skills;

    // Null for an empty or unknown ID.
    public SkillData Find(string id)
    {
        if (string.IsNullOrEmpty(id) || skills == null) return null;

        foreach (SkillData skill in skills)
        {
            if (skill != null && skill.Id == id) return skill;
        }
        return null;
    }

    // Catches setup mistakes. It runs when this asset is edited, not when a skill is,
    // so after changing a skill's ID use "Check IDs" in this asset's context menu.
    [ContextMenu("Check IDs")]
    private void OnValidate()
    {
        if (skills == null) return;

        // ID -> the first skill that used it, so a clash can name both.
        Dictionary<string, SkillData> seen = new Dictionary<string, SkillData>();
        foreach (SkillData skill in skills)
        {
            if (skill == null) continue;

            if (string.IsNullOrEmpty(skill.Id))
            {
                Debug.LogWarning(skill.name + " has no skill ID.", skill);
            }
            else if (seen.TryGetValue(skill.Id, out SkillData first))
            {
                Debug.LogWarning("Two skills share the ID '" + skill.Id + "': " + first.name + " and " + skill.name + ".", skill);
            }
            else
            {
                seen.Add(skill.Id, skill);
            }
        }
    }
}
