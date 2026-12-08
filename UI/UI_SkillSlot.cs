using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One skill box on the HUD: the skill's icon or name, its key, and a grey cover
// that drains downward with the cooldown. Only reads, never changes anything.
public class UI_SkillSlot : MonoBehaviour
{
    [SerializeField] private PlayerAttacker attacker;
    [SerializeField] private InputReader input;

    [Tooltip("Which skill slot this box shows (0 = first).")]
    [SerializeField, Min(0)] private int slot;

    [Header("Parts")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text keyText;

    [Tooltip("Grey image: Filled, Vertical, origin Bottom. Needs a sprite.")]
    [SerializeField] private Image cooldownCover;

    private SkillData shown;

    private void OnEnable() => Refresh();

    private void Update()
    {
        // The slot may be re-equipped while playing.
        if (attacker.GetSkill(slot) != shown) Refresh();

        cooldownCover.fillAmount = attacker.CooldownFraction(slot);
    }

    private void Refresh()
    {
        shown = attacker.GetSkill(slot);
        keyText.text = input.GetSkillKeyName(slot);

        bool hasIcon = shown != null && shown.icon != null;
        icon.enabled = hasIcon;
        if (hasIcon) icon.sprite = shown.icon;

        if (shown == null || hasIcon) nameText.text = "";
        else nameText.text = string.IsNullOrEmpty(shown.displayName) ? shown.name : shown.displayName;
    }
}
