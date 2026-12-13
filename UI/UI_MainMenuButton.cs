using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Put on a Button in a game scene: saves, lets go of the slot and returns to the main menu.
[RequireComponent(typeof(Button))]
public class UI_MainMenuButton : MonoBehaviour
{
    [SerializeField] private string menuScene = "MainMenuScene";

    private Button button;

    private void Awake() => button = GetComponent<Button>();

    private void OnEnable() => button.onClick.AddListener(Leave);

    private void OnDisable() => button.onClick.RemoveListener(Leave);

    private void Leave()
    {
        RunState.Save();
        RunState.ResetAll(); // nothing may write to the slot after leaving
        SceneManager.LoadScene(menuScene);
    }
}
