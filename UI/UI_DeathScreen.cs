using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The death screen: waits, darkens the view and fades the title in, then offers a respawn.
// Stays active the whole time and only changes how visible its parts are.
public class UI_DeathScreen : MonoBehaviour
{
    [SerializeField] private PlayerDeath playerDeath;

    [Header("Parts")]
    [Tooltip("Volume with the dark look. Its weight is faded in.")]
    [SerializeField] private Volume deathVolume;
    [SerializeField] private CanvasGroup title;
    [SerializeField] private CanvasGroup buttons;
    [SerializeField] private Button respawnButton;

    [Header("Switched off on death")]
    [Tooltip("The camera script: it would lock the cursor again on click.")]
    [SerializeField] private Behaviour cameraControl;
    [Tooltip("Optional: the in-game HUD.")]
    [SerializeField] private Canvas hud;

    [Header("Timing (seconds)")]
    [SerializeField, Min(0f)] private float delay = 1.2f;
    [SerializeField, Min(0.05f)] private float titleFadeTime = 1.5f;
    [SerializeField, Min(0.05f)] private float buttonFadeTime = 0.5f;

    private void Awake()
    {
        title.alpha = 0f;
        buttons.alpha = 0f;
        SetClickable(false);
        if (deathVolume != null) deathVolume.weight = 0f;
    }

    private void OnEnable()
    {
        if (playerDeath != null) playerDeath.PlayerDied += OnPlayerDied;
        respawnButton.onClick.AddListener(Respawn);
    }

    private void OnDisable()
    {
        if (playerDeath != null) playerDeath.PlayerDied -= OnPlayerDied;
        respawnButton.onClick.RemoveListener(Respawn);
    }

    private void OnPlayerDied() => StartCoroutine(Show());

    // Unscaled time, so a slow-mo or pause cannot stall the screen.
    private IEnumerator Show()
    {
        yield return new WaitForSecondsRealtime(delay);
        if (hud != null) hud.enabled = false;

        for (float time = 0f; time < titleFadeTime; time += Time.unscaledDeltaTime)
        {
            SetDarkness(time / titleFadeTime);
            yield return null;
        }
        SetDarkness(1f);

        // Turning the camera script off also frees the cursor.
        if (cameraControl != null) cameraControl.enabled = false;
        SetClickable(true);
        respawnButton.Select(); // so Enter or a gamepad works too

        for (float time = 0f; time < buttonFadeTime; time += Time.unscaledDeltaTime)
        {
            buttons.alpha = time / buttonFadeTime;
            yield return null;
        }
        buttons.alpha = 1f;
    }

    private void SetDarkness(float amount)
    {
        title.alpha = amount;
        if (deathVolume != null) deathVolume.weight = amount;
    }

    private void SetClickable(bool clickable)
    {
        buttons.interactable = clickable;
        buttons.blocksRaycasts = clickable;
    }

    // Reloading the scene resets the player and the enemies together.
    private void Respawn()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
