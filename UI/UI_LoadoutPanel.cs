using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The loadout screen: pick a slot at the top, then Equip or Swap a skill from the list.
// Put this on an object that stays active (the Canvas); `root` is the panel it shows and hides.
public class UI_LoadoutPanel : MonoBehaviour
{
    [SerializeField] private PlayerLoadout loadout;
    [SerializeField] private GameObject root;

    [Header("Top")]
    [Tooltip("The equipped skills, one per slot, in slot order. Each needs a button.")]
    [SerializeField] private UI_SkillEntry[] slotEntries;
    [Tooltip("Describes the picked slot's skill.")]
    [SerializeField] private UI_SkillEntry detail;

    [Header("List")]
    [Tooltip("An inactive row inside the scroll content. One copy is made per unlocked skill.")]
    [SerializeField] private UI_SkillEntry rowTemplate;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private Button backButton;

    [Tooltip("Background of the picked slot. Keep it dark enough for the letter.")]
    [SerializeField] private Color selectedColor = new Color(0.55f, 0.4f, 0.1f);

    private readonly List<UI_SkillEntry> rows = new List<UI_SkillEntry>();
    private readonly List<SkillData> rowSkills = new List<SkillData>(); // same order as rows
    private Action closed;
    private int selectedSlot;
    private Color normalColor; // the slot buttons' own background, put back when not picked

    private void Awake()
    {
        normalColor = slotEntries[0].Button.image.color;

        for (int i = 0; i < slotEntries.Length; i++)
        {
            int slot = i; // each listener needs its own copy
            slotEntries[i].Button.onClick.AddListener(() => SelectSlot(slot));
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
        scroll.content.anchoredPosition = Vector2.zero;
        Focus(slotEntries[0].Button);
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

    private void Equip(SkillData skill)
    {
        loadout.Equip(selectedSlot, skill);
        Refresh();

        // The pressed button is greyed out now, so the keyboard goes back to the slot.
        Focus(slotEntries[selectedSlot].Button);
    }

    // Rebuilt on every open, since skills can be unlocked in between.
    private void BuildList()
    {
        foreach (UI_SkillEntry row in rows)
        {
            row.gameObject.SetActive(false); // Destroy waits a frame, the layout shouldn't count it
            Destroy(row.gameObject);
        }
        rows.Clear();
        rowSkills.Clear();

        foreach (SkillData skill in loadout.GetUnlockedSkills())
        {
            UI_SkillEntry row = Instantiate(rowTemplate, rowTemplate.transform.parent);
            row.Show(skill);
            row.Button.onClick.AddListener(() => Equip(skill));
            row.gameObject.SetActive(true);

            rows.Add(row);
            rowSkills.Add(skill);
        }
    }

    private void Refresh()
    {
        for (int i = 0; i < slotEntries.Length; i++)
        {
            slotEntries[i].Show(loadout.GetSkill(i));
            slotEntries[i].Button.image.color = i == selectedSlot ? selectedColor : normalColor;
        }
        detail.Show(loadout.GetSkill(selectedSlot));

        for (int i = 0; i < rows.Count; i++)
        {
            int at = SlotOf(rowSkills[i]);

            if (at == selectedSlot) rows[i].SetButton("Equipped", false);
            else rows[i].SetButton(at >= 0 ? "Swap" : "Equip", true);
        }
    }

    // -1 = not in any slot.
    private int SlotOf(SkillData skill)
    {
        for (int i = 0; i < slotEntries.Length; i++)
        {
            if (loadout.GetSkill(i) == skill) return i;
        }
        return -1;
    }

    private static void Focus(Button button)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}
