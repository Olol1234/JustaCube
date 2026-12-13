using System.Collections.Generic;
using UnityEngine;

// Puts the saved skills into the attacker's slots when the scene starts, and saves changes.
// The slots as set in the Inspector are the starting skills, which count as unlocked.
[RequireComponent(typeof(PlayerAttacker))]
public class PlayerLoadout : MonoBehaviour
{
    [SerializeField] private SkillLibrary library;

    private PlayerAttacker attacker;

    private void Awake()
    {
        attacker = GetComponent<PlayerAttacker>();
    }

    // Start, not Awake, so the attacker has finished setting itself up.
    private void Start()
    {
        UnlockStartingSkills();
        ApplySaved();
    }

    public int SlotCount => attacker.SlotCount;
    public SkillData GetSkill(int slot) => attacker.GetSkill(slot);

    // In library order, so the list on screen doesn't jump around.
    public List<SkillData> GetUnlockedSkills()
    {
        var unlocked = new List<SkillData>();

        foreach (SkillData skill in library.Skills)
        {
            if (skill != null && RunState.IsSkillUnlocked(skill.Id)) unlocked.Add(skill);
        }
        return unlocked;
    }

    // Puts an unlocked skill in a slot (null empties it) and saves.
    // A skill that is already in another slot swaps places with this one.
    public void Equip(int slot, SkillData skill)
    {
        if (slot < 0 || slot >= attacker.SlotCount) return;
        if (skill != null && !RunState.IsSkillUnlocked(skill.Id)) return;

        if (skill != null)
        {
            for (int i = 0; i < attacker.SlotCount; i++)
            {
                if (i != slot && attacker.GetSkill(i) == skill) attacker.SetSkill(i, attacker.GetSkill(slot));
            }
        }

        attacker.SetSkill(slot, skill);
        Save();
    }

    private void UnlockStartingSkills()
    {
        for (int i = 0; i < attacker.SlotCount; i++)
        {
            SkillData skill = attacker.GetSkill(i);
            if (skill == null) continue;

            if (library.Find(skill.Id) == skill) RunState.UnlockSkill(skill.Id);
            else Debug.LogWarning(skill.name + " isn't in the skill library, so it can't be saved.", skill);
        }
    }

    private void ApplySaved()
    {
        // No items = the player never changed anything, so the starting skills stay.
        IReadOnlyList<string> saved = RunState.EquippedSkills;

        for (int i = 0; i < saved.Count && i < attacker.SlotCount; i++)
        {
            SkillData skill = library.Find(saved[i]);
            if (skill == null && saved[i] != "") Debug.LogWarning("Unknown saved skill ID: " + saved[i], this);
            attacker.SetSkill(i, skill);
        }
    }

    private void Save()
    {
        var ids = new string[attacker.SlotCount];

        for (int i = 0; i < ids.Length; i++)
        {
            SkillData skill = attacker.GetSkill(i);
            ids[i] = skill != null ? skill.Id : "";
        }
        RunState.SetEquipped(ids);
    }
}
