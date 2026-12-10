using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The side menu shown while resting at a Checkpoint: Change Skills, Gear (placeholders for now)
// and Exit. Works with the mouse and with arrows + Enter (Exit is selected first).
// Put this on an object that stays active (the Canvas); `root` is a child that gets shown and hidden.
// Only the UI knows the checkpoint, the checkpoint does not know the UI.
public class UI_RestMenu : MonoBehaviour
{
    [SerializeField] private Checkpoint checkpoint;
    [Tooltip("The menu panel (a child holding the buttons). Not the object this script is on.")]
    [SerializeField] private GameObject root;

    [Header("Buttons")]
    [SerializeField] private Button skillsButton;
    [SerializeField] private Button gearButton;
    [SerializeField] private Button exitButton;

    private void OnEnable()
    {
        if (checkpoint != null)
        {
            checkpoint.RestStarted += Show;
            checkpoint.LeaveStarted += Hide;
        }

        if (exitButton != null) exitButton.onClick.AddListener(OnExitClicked);
        Hide();
    }

    private void OnDisable()
    {
        if (checkpoint != null)
        {
            checkpoint.RestStarted -= Show;
            checkpoint.LeaveStarted -= Hide;
        }

        if (exitButton != null) exitButton.onClick.RemoveListener(OnExitClicked);
        Hide();
    }

    private void Show()
    {
        if (root != null) root.SetActive(true);

        // Placeholders until the loadout exists: greyed out and skipped by the arrow keys.
        if (skillsButton != null) skillsButton.interactable = false;
        if (gearButton != null) gearButton.interactable = false;

        // A selected button is what the arrow keys and Enter work on.
        if (exitButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(exitButton.gameObject);
    }

    private void Hide()
    {
        if (root != null) root.SetActive(false);
    }

    private void OnExitClicked()
    {
        if (checkpoint != null) checkpoint.Leave();
    }
}
