using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The loadout screen: click a slot, then the skill to put in it.
// Put this on an object that stays active (the Canvas); `root` is the panel it shows and hides.
public class UI_LoadoutPanel : MonoBehaviour
{
    [SerializeField] private PlayerLoadout loadout;
    [SerializeField] private GameObject root;

    [Header("Buttons")]
    [Tooltip("One per slot, in slot order.")]
    [SerializeField] private Button[] slotButtons;

    [Tooltip("An inactive button inside the list. One copy is made per unlocked skill.")]
    [SerializeField] private Button skillTemplate;
    [SerializeField] private Button backButton;

    [Tooltip("Background of the selected slot. Keep it dark enough for the label.")]
    [SerializeField] private Color selectedColor = new Color(0.55f, 0.4f, 0.1f);

    private readonly List<Button> skillButtons = new List<Button>();
    private Action closed;
    private int selectedSlot;
    private Color normalColor; // the slot buttons' own background, put back when not selected

    private void Awake()
    {
        normalColor = slotButtons[0].image.color;

        for (int i = 0; i < slotButtons.Length; i++)
        {
            int slot = i; // each listener needs its own copy
            slotButtons[i].onClick.AddListener(() => SelectSlot(slot));
        }
        backButton.onClick.AddListener(Back);
        root.SetActive(false);
    }

    // onBack runs when the player presses Back, not when Close is called.
    public void Open(Action onBack)
    {
        closed = onBack;
        root.SetActive(true);
        BuildList();
        SelectSlot(0);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(slotButtons[0].gameObject);
    }

    public void Close()
    {
        closed = null;
        if (root != null) root.SetActive(false);
    }

    private void Back()
    {
        Action done = closed;
        Close();
        done?.Invoke();
    }

    private void SelectSlot(int slot)
    {
        selectedSlot = slot;
        Refresh();
    }

    private void Choose(SkillData skill)
    {
        loadout.Equip(selectedSlot, skill);
        Refresh();
    }

    // Rebuilt on every open, since skills can be unlocked in between.
    private void BuildList()
    {
        foreach (Button button in skillButtons) Destroy(button.gameObject);
        skillButtons.Clear();

        foreach (SkillData skill in loadout.GetUnlockedSkills())
        {
            Button button = Instantiate(skillTemplate, skillTemplate.transform.parent);
            SetLabel(button, NameOf(skill));
            button.onClick.AddListener(() => Choose(skill));
            button.gameObject.SetActive(true);
            skillButtons.Add(button);
        }
    }

    private void Refresh()
    {
        for (int i = 0; i < slotButtons.Length; i++)
        {
            SetLabel(slotButtons[i], (i + 1) + ": " + NameOf(loadout.GetSkill(i)));
            slotButtons[i].image.color = i == selectedSlot ? selectedColor : normalColor;
        }
    }

    private static string NameOf(SkillData skill)
    {
        if (skill == null) return "Empty";
        return string.IsNullOrEmpty(skill.displayName) ? skill.name : skill.displayName;
    }

    private static void SetLabel(Button button, string text)
    {
        button.GetComponentInChildren<TMP_Text>(true).text = text;
    }
}
