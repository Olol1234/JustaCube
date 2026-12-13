using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The pause menu: freezes time, blocks gameplay input and frees the cursor.
// Sits on an object that stays active (the Canvas); `root` is the panel.
public class UI_PauseMenu : MonoBehaviour
{
    [SerializeField] private InputReader input;
    [SerializeField] private TimeScaleController timeScale;
    [SerializeField] private GameObject root;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button quitButton;
    [Tooltip("The player's health: no pausing over the death screen.")]
    [SerializeField] private Health playerHealth;

    private bool isOpen;
    private CursorLockMode lockBefore;
    private bool cursorVisibleBefore;

    private void OnEnable()
    {
        input.Enable();
        input.PausePerformed += Toggle;
        resumeButton.onClick.AddListener(Close);
        quitButton.onClick.AddListener(Quit);
        root.SetActive(false);
    }

    // Also runs when a scene load leaves the menu open, so nothing stays paused.
    private void OnDisable()
    {
        Close();
        input.PausePerformed -= Toggle;
        resumeButton.onClick.RemoveListener(Close);
        quitButton.onClick.RemoveListener(Quit);
        input.Disable();
    }

    private void Toggle()
    {
        if (isOpen) Close();
        else if (CanOpen()) Open();
    }

    // The death screen and the rest menu are menus of their own.
    private bool CanOpen() => !playerHealth.IsDead && Checkpoint.Active == null;

    private void Open()
    {
        isOpen = true;
        lockBefore = Cursor.lockState;
        cursorVisibleBefore = Cursor.visible;

        input.GameplayBlocked = true;
        timeScale.Paused = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        root.SetActive(true);
        EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    private void Close()
    {
        if (!isOpen) return;
        isOpen = false;

        if (root != null) root.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        Cursor.lockState = lockBefore;
        Cursor.visible = cursorVisibleBefore;
        timeScale.Paused = false;
        input.GameplayBlocked = false;
    }

    // Quit does nothing in the Editor, so the log shows it ran.
    private void Quit()
    {
        RunState.Save();
        Debug.Log("Quit pressed");
        Application.Quit();
    }
}
