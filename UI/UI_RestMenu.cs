using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The side menu shown while resting at any Checkpoint: Change Skills, Gear (placeholders for now)
// and Exit. Works with the mouse and with arrows + Enter (Exit is selected first).
// Put this on an object that stays active (the Canvas); `root` is a child that gets shown and hidden.
// Only the UI knows the checkpoints, the checkpoints do not know the UI.
public class UI_RestMenu : MonoBehaviour
{
    [Tooltip("The menu panel (a child holding the buttons). Not the object this script is on.")]
    [SerializeField] private GameObject root;

    [Header("Buttons")]
    [SerializeField] private Button skillsButton;
    [SerializeField] private Button gearButton;
    [SerializeField] private Button exitButton;

    private void OnEnable()
    {
        Checkpoint.RestStarted += OnRestStarted;
        Checkpoint.LeaveStarted += OnLeaveStarted;

        if (exitButton != null) exitButton.onClick.AddListener(OnExitClicked);
        Hide();
    }

    private void OnDisable()
    {
        Checkpoint.RestStarted -= OnRestStarted;
        Checkpoint.LeaveStarted -= OnLeaveStarted;

        if (exitButton != null) exitButton.onClick.RemoveListener(OnExitClicked);
        Hide();
    }

    private void OnRestStarted(Checkpoint started) => Show();

    private void OnLeaveStarted(Checkpoint leaving) => Hide();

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
        if (Checkpoint.Active != null) Checkpoint.Active.Leave();
    }
}
