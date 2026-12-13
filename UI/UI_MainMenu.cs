using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The main menu's buttons. New Game and Load Game both open the slot screen.
public class UI_MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject mainPanel; // holds the three buttons
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button loadButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private UI_SlotPanel slotPanel;

    private void OnEnable()
    {
        newGameButton.onClick.AddListener(OpenNewGame);
        loadButton.onClick.AddListener(OpenLoad);
        quitButton.onClick.AddListener(Quit);
        slotPanel.Closed += ShowMain;
    }

    private void OnDisable()
    {
        newGameButton.onClick.RemoveListener(OpenNewGame);
        loadButton.onClick.RemoveListener(OpenLoad);
        quitButton.onClick.RemoveListener(Quit);
        slotPanel.Closed -= ShowMain;
    }

    // The game's camera locks the cursor, so free it when coming back here.
    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowMain();
    }

    // Load Game is checked each time, because saves can be deleted on the slot screen.
    private void ShowMain()
    {
        mainPanel.SetActive(true);
        loadButton.interactable = HasAnySave();

        // Lets the arrow keys and Enter work without a click first.
        EventSystem.current.SetSelectedGameObject(newGameButton.gameObject);
    }

    private static bool HasAnySave()
    {
        for (int slot = 0; slot < SaveSystem.SlotCount; slot++)
            if (SaveSystem.Load(slot) != null) return true;
        return false;
    }

    private void OpenNewGame() => Open(UI_SlotPanel.Mode.NewGame);

    private void OpenLoad() => Open(UI_SlotPanel.Mode.Load);

    private void Open(UI_SlotPanel.Mode mode)
    {
        mainPanel.SetActive(false);
        slotPanel.Open(mode);
    }

    // Quit does nothing in the Editor, so the log shows it ran.
    private void Quit()
    {
        Debug.Log("Quit pressed");
        Application.Quit();
    }
}
