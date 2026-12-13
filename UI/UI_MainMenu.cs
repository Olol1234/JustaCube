using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The main menu's buttons: start a new run or quit.
// The game scene must be in the Scene List.
public class UI_MainMenu : MonoBehaviour
{
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private string gameScene = "MainScene";

    private void OnEnable()
    {
        newGameButton.onClick.AddListener(StartNewGame);
        quitButton.onClick.AddListener(Quit);
    }

    private void OnDisable()
    {
        newGameButton.onClick.RemoveListener(StartNewGame);
        quitButton.onClick.RemoveListener(Quit);
    }

    // The game's camera locks the cursor, so free it when coming back here.
    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Lets the arrow keys and Enter work without a click first.
        EventSystem.current.SetSelectedGameObject(newGameButton.gameObject);
    }

    // RunState survives scene loads, so an earlier run must be cleared.
    private void StartNewGame()
    {
        RunState.ResetAll();
        SceneManager.LoadScene(gameScene);
    }

    // Quit does nothing in the Editor, so the log shows it ran.
    private void Quit()
    {
        Debug.Log("Quit pressed");
        Application.Quit();
    }
}
