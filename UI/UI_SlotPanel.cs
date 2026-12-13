using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The save slot screen, shared by New Game and Load Game. It decides what a click does.
// Sits on the panel's root, which stays inactive until Open.
[RequireComponent(typeof(CanvasGroup))]
public class UI_SlotPanel : MonoBehaviour
{
    public enum Mode { NewGame, Load }

    [SerializeField] private UI_SaveSlot[] rows; // one per save slot, in order
    [SerializeField] private TMP_Text heading;
    [SerializeField] private Button backButton;
    [SerializeField] private UI_ConfirmPopup popup;
    [SerializeField] private string gameScene = "MainScene";

    private CanvasGroup group;
    private Mode mode;

    public event Action Closed;

    private void Awake() => group = GetComponent<CanvasGroup>();

    private void OnEnable()
    {
        foreach (UI_SaveSlot row in rows)
        {
            row.Chosen += OnChosen;
            row.DeleteChosen += OnDeleteChosen;
        }
        backButton.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        foreach (UI_SaveSlot row in rows)
        {
            row.Chosen -= OnChosen;
            row.DeleteChosen -= OnDeleteChosen;
        }
        backButton.onClick.RemoveListener(Close);
    }

    public void Open(Mode openAs)
    {
        mode = openAs;
        gameObject.SetActive(true);
        heading.text = mode == Mode.Load ? "Load Game" : "New Game";
        Refresh();
        SelectFirst();
    }

    private void Close()
    {
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    private void Refresh()
    {
        for (int i = 0; i < rows.Length; i++) rows[i].Show(i, mode == Mode.Load);
    }

    private void OnChosen(int slot)
    {
        if (mode == Mode.Load) Load(slot);
        else if (!SaveSystem.Exists(slot)) StartNew(slot);
        else Ask("Overwrite save " + (slot + 1) + "?", slot, () => StartNew(slot));
    }

    private void OnDeleteChosen(int slot)
    {
        Ask("Delete save " + (slot + 1) + "?", slot, () =>
        {
            SaveSystem.Delete(slot);
            Refresh();
            SelectFirst();
        });
    }

    // Locks the panel while asking, so the arrow keys can't reach behind the popup.
    private void Ask(string message, int slot, Action confirmed)
    {
        group.interactable = false;
        popup.Show(message,
            () =>
            {
                group.interactable = true;
                confirmed();
            },
            () =>
            {
                group.interactable = true;
                Select(rows[slot].SlotButton);
            });
    }

    private void StartNew(int slot)
    {
        RunState.StartNewGame(slot);
        SceneManager.LoadScene(gameScene);
    }

    // A save that never rested starts at the beginning of the game scene.
    private void Load(int slot)
    {
        if (!RunState.LoadSlot(slot))
        {
            Refresh();
            return;
        }
        SceneManager.LoadScene(RunState.HasCheckpoint ? RunState.CheckpointScene : gameScene);
    }

    private void SelectFirst()
    {
        foreach (UI_SaveSlot row in rows)
        {
            if (!row.SlotButton.interactable) continue;
            Select(row.SlotButton);
            return;
        }
        Select(backButton);
    }

    private static void Select(Button button) => EventSystem.current.SetSelectedGameObject(button.gameObject);
}
