using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows a small panel for a few seconds whenever a reward is given. Several rewards at once
// wait in a queue. Only shows something: controls are untouched. Uses unscaled time.
// Put it on an object that stays active (the Canvas); the panel is the CanvasGroup.
public class UI_RewardPopup : MonoBehaviour
{
    [SerializeField] private RarityPalette palette;

    [Header("Panel")]
    [Tooltip("The popup panel. It rests at alpha 0, so it can stay active.")]
    [SerializeField] private CanvasGroup panel;

    [Tooltip("Optional: hidden when the reward has no icon.")]
    [SerializeField] private Image icon;

    [SerializeField] private TMP_Text title;

    [Tooltip("Optional: hidden when the reward has no description.")]
    [SerializeField] private TMP_Text description;

    [Tooltip("Optional: shows the rarity's name, in its colour.")]
    [SerializeField] private TMP_Text rarityLabel;

    [Tooltip("Optional: tinted with the rarity colour (a bar, a frame, a line).")]
    [SerializeField] private Graphic[] accents = new Graphic[0];

    [Header("Timing (seconds)")]
    [SerializeField, Min(0.05f)] private float fadeInTime = 0.3f;
    [SerializeField, Min(0f)] private float holdTime = 3f;
    [SerializeField, Min(0.05f)] private float fadeOutTime = 0.5f;

    [Tooltip("Pause between two queued popups.")]
    [SerializeField, Min(0f)] private float gapTime = 0.2f;

    [Header("Waiting")]
    [Tooltip("Optional: a reward waits while this banner is showing.")]
    [SerializeField] private UI_FelledBanner banner;

    // Each entry remembers the earliest time it may show.
    private readonly Queue<(RewardData reward, float readyTime)> queue = new Queue<(RewardData, float)>();
    private Coroutine running;

    private void Awake() => panel.alpha = 0f;

    private void OnEnable()
    {
        RewardData.Granted += OnGranted;
    }

    private void OnDisable()
    {
        RewardData.Granted -= OnGranted;

        // A disabled object cannot keep a coroutine, so drop what is left.
        queue.Clear();
        running = null;
        panel.alpha = 0f;
    }

    private void OnGranted(RewardData reward, float delay)
    {
        queue.Enqueue((reward, Time.unscaledTime + delay));
        if (running == null) running = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        while (queue.Count > 0)
        {
            var next = queue.Dequeue();

            // One frame first, so a banner that starts on the same death is already busy.
            yield return null;
            while (Time.unscaledTime < next.readyTime || (banner != null && banner.IsBusy))
                yield return null;

            Fill(next.reward);

            yield return Fade(0f, 1f, fadeInTime);
            yield return new WaitForSecondsRealtime(holdTime);
            yield return Fade(1f, 0f, fadeOutTime);
            yield return new WaitForSecondsRealtime(gapTime);
        }
        running = null;
    }

    private void Fill(RewardData reward)
    {
        Color colour = palette != null ? palette.GetColor(reward.rarity) : Color.white;

        title.text = reward.Title;

        if (description != null)
        {
            description.gameObject.SetActive(!string.IsNullOrEmpty(reward.description));
            description.text = reward.description;
        }

        if (icon != null)
        {
            icon.gameObject.SetActive(reward.icon != null);
            icon.sprite = reward.icon;
        }

        if (rarityLabel != null)
        {
            rarityLabel.text = reward.rarity.ToString().ToUpper();
            rarityLabel.color = colour;
        }

        foreach (Graphic accent in accents)
        {
            if (accent != null) accent.color = colour;
        }
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            panel.alpha = Mathf.Lerp(from, to, time / duration);
            yield return null;
        }
        panel.alpha = to;
    }
}
