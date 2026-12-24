using UnityEngine;

// A reward that unlocks one skill. The skill shows up in the loadout panel at the next checkpoint rest.
// The skill must be in the SkillLibrary, or it cannot be found again after a load.
[CreateAssetMenu(menuName = "TheOneCube/Reward/Skill Reward", fileName = "SkillReward")]
public class SkillRewardData : RewardData
{
    [Header("Skill")]
    [Tooltip("The skill to unlock. It needs an ID and an entry in the SkillLibrary.")]
    public SkillData skill;

    protected override void Grant(GameObject player)
    {
        if (skill == null || string.IsNullOrEmpty(skill.Id))
        {
            Debug.LogWarning("SkillRewardData '" + name + "': no skill or the skill has no ID, nothing unlocked.", this);
            return;
        }

        RunState.UnlockSkill(skill.Id);
    }
}
