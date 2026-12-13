using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One skill on screen. Every part is optional, so the same script serves the loadout's
// slot icons, the picked skill's details and the rows of the list.
public class UI_SkillEntry : MonoBehaviour
{
    [SerializeField] private Image icon;
    [Tooltip("The first letter, standing in while a skill has no icon.")]
    [SerializeField] private TMP_Text letterText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private Button button;

    public Button Button => button;

    // Null = an empty slot.
    public void Show(SkillData skill)
    {
        bool hasIcon = skill != null && skill.icon != null;

        if (icon != null)
        {
            icon.enabled = hasIcon;
            if (hasIcon) icon.sprite = skill.icon;
        }

        if (letterText != null)
            letterText.text = hasIcon ? "" : skill != null ? skill.Title.Substring(0, 1) : "-";

        if (nameText != null) nameText.text = skill != null ? skill.Title : "Empty";
        if (descriptionText != null) descriptionText.text = skill != null ? skill.description : "";
        if (statsText != null) statsText.text = skill != null ? skill.GetStats() : "";
    }

    public void SetButton(string label, bool usable)
    {
        button.GetComponentInChildren<TMP_Text>(true).text = label;
        button.interactable = usable;
    }
}
