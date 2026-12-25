using System.Collections;
using UnityEngine;

// Fades a title in and out when an enemy dies. Only shows something: the game keeps
// running and no controls are touched.
public class UI_FelledBanner : MonoBehaviour
{
    [Tooltip("The enemy whose death shows the banner.")]
    [SerializeField] private Health enemy;

    [Tooltip("Optional: no banner if the player has died too.")]
    [SerializeField] private Health player;

    [SerializeField] private CanvasGroup banner;

    [Header("Timing (seconds)")]
    [SerializeField, Min(0f)] private float delay = 1.2f;
    [SerializeField, Min(0.05f)] private float fadeInTime = 0.8f;
    [SerializeField, Min(0f)] private float holdTime = 2.5f;
    [SerializeField, Min(0.05f)] private float fadeOutTime = 1f;

    // True from the enemy's death until the banner has faded out, so others can wait for it.
    public bool IsBusy { get; private set; }

    private void Awake() => banner.alpha = 0f;

    private void OnEnable()
    {
        if (enemy != null) enemy.Died += OnDied;
    }

    private void OnDisable()
    {
        if (enemy != null) enemy.Died -= OnDied;
        IsBusy = false;
    }

    private void OnDied()
    {
        IsBusy = true;
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        yield return new WaitForSecondsRealtime(delay);
        if (player != null && player.IsDead)
        {
            IsBusy = false;
            yield break;
        }

        yield return Fade(0f, 1f, fadeInTime);
        yield return new WaitForSecondsRealtime(holdTime);
        yield return Fade(1f, 0f, fadeOutTime);
        IsBusy = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            banner.alpha = Mathf.Lerp(from, to, time / duration);
            yield return null;
        }
        banner.alpha = to;
    }
}
