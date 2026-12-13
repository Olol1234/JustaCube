using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The side menu shown while resting at any Checkpoint: Change Skills, Gear (placeholder for now)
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

    [Header("Screens")]
    [Tooltip("Opened by Change Skills. Empty = the button is greyed out.")]
    [SerializeField] private UI_LoadoutPanel loadoutPanel;

    private void OnEnable()
    {
        Checkpoint.RestStarted += OnRestStarted;
        Checkpoint.LeaveStarted += OnLeaveStarted;

        if (exitButton != null) exitButton.onClick.AddListener(OnExitClicked);
        if (skillsButton != null) skillsButton.onClick.AddListener(OnSkillsClicked);
        Hide();
    }

    private void OnDisable()
    {
        Checkpoint.RestStarted -= OnRestStarted;
        Checkpoint.LeaveStarted -= OnLeaveStarted;

        if (exitButton != null) exitButton.onClick.RemoveListener(OnExitClicked);
        if (skillsButton != null) skillsButton.onClick.RemoveListener(OnSkillsClicked);
        Hide();
    }

    private void OnRestStarted(Checkpoint started) => Show(exitButton);

    private void OnLeaveStarted(Checkpoint leaving) => Hide();

    private void Show(Button first)
    {
        if (root != null) root.SetActive(true);

        if (skillsButton != null) skillsButton.interactable = loadoutPanel != null;

        // Placeholder until gear exists: greyed out and skipped by the arrow keys.
        if (gearButton != null) gearButton.interactable = false;

        // A selected button is what the arrow keys and Enter work on.
        if (first != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    private void Hide()
    {
        if (root != null) root.SetActive(false);
        if (loadoutPanel != null) loadoutPanel.Close();
    }

    // The side menu steps aside while the loadout is up, and comes back on Back.
    private void OnSkillsClicked()
    {
        if (loadoutPanel == null) return;

        if (root != null) root.SetActive(false);
        loadoutPanel.Open(() => Show(skillsButton));
    }

    private void OnExitClicked()
    {
        if (Checkpoint.Active != null) Checkpoint.Active.Leave();
    }
}
