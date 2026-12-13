using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One row of the slot screen: shows what a slot holds and reports the clicks.
// It doesn't decide what a click means; UI_SlotPanel does.
public class UI_SaveSlot : MonoBehaviour
{
    [SerializeField] private Button slotButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private TMP_Text label;

    private int slot;

    public event Action<int> Chosen;
    public event Action<int> DeleteChosen;

    public Button SlotButton => slotButton;

    private void OnEnable()
    {
        slotButton.onClick.AddListener(Choose);
        deleteButton.onClick.AddListener(ChooseDelete);
    }

    private void OnDisable()
    {
        slotButton.onClick.RemoveListener(Choose);
        deleteButton.onClick.RemoveListener(ChooseDelete);
    }

    // In load mode only a readable save can be picked. Any file can be deleted.
    public void Show(int slotIndex, bool loadMode)
    {
        slot = slotIndex;
        bool used = SaveSystem.Exists(slot);
        SaveData data = used ? SaveSystem.Load(slot) : null;

        label.text = (slot + 1) + "   " + Describe(used, data);
        slotButton.interactable = !loadMode || data != null;
        deleteButton.interactable = used; // always shown, greyed out on an empty slot
    }

    private static string Describe(bool used, SaveData data)
    {
        if (!used) return "Empty";
        if (data == null) return "Damaged";

        string place = !string.IsNullOrEmpty(data.lastScene) ? data.lastScene : data.checkpointScene;
        if (string.IsNullOrEmpty(place)) place = "Not started";
        return place + "   " + data.savedAt;
    }

    private void Choose() => Chosen?.Invoke(slot);

    private void ChooseDelete() => DeleteChosen?.Invoke(slot);
}
