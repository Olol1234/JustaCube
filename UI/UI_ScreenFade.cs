using UnityEngine;

// A full-screen black fade. It starts black when the scene loads and lifts after a short hold,
// and fades out when a Checkpoint starts leaving (so the reload is hidden).
// Put this on a Canvas with a CanvasGroup and a stretched black Image; the Canvas should sit above
// every other Canvas. Unscaled time, so it works while time is slowed or paused.
[RequireComponent(typeof(CanvasGroup))]
public class UI_ScreenFade : MonoBehaviour
{
    [Tooltip("Optional. Fades out when this checkpoint starts leaving.")]
    [SerializeField] private Checkpoint checkpoint;
    [SerializeField] private float startHold = 0.2f;
    [SerializeField] private float fadeInTime = 0.8f;
    [Tooltip("Keep this at or below the checkpoint's leave delay, or the reload cuts the fade short.")]
    [SerializeField] private float fadeOutTime = 0.5f;

    private CanvasGroup group;
    private float from;
    private float to;
    private float duration;
    private float timer;
    private bool fading;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;   // never block clicks, even while black

        group.alpha = 1f;
        FadeIn(fadeInTime, startHold);
    }

    private void OnEnable()
    {
        if (checkpoint != null) checkpoint.LeaveStarted += OnLeaveStarted;
    }

    private void OnDisable()
    {
        if (checkpoint != null) checkpoint.LeaveStarted -= OnLeaveStarted;
    }

    private void OnLeaveStarted() => FadeOut(fadeOutTime);

    public void FadeIn(float time, float delay = 0f) => StartFade(0f, time, delay);

    public void FadeOut(float time, float delay = 0f) => StartFade(1f, time, delay);

    // A negative timer is the delay: the alpha holds until the timer reaches 0.
    private void StartFade(float target, float time, float delay)
    {
        from = group.alpha;
        to = target;
        duration = Mathf.Max(time, 0.01f);
        timer = -delay;
        fading = true;
    }

    private void Update()
    {
        if (!fading) return;

        timer += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(timer / duration);
        group.alpha = Mathf.Lerp(from, to, t);

        if (t >= 1f) fading = false;
    }
}
