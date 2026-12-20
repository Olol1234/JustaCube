using System;
using UnityEngine;

// Runs one action after a delay, then destroys itself. For skills (assets) that need a short
// timer but have no object of their own to run one. It uses scaled time, so slow-mo and pause apply.
public class DelayedAction : MonoBehaviour
{
    private Action action;
    private float timeLeft;

    // Creates the timer object. A delay of 0 or less runs the action right now.
    public static void Run(float delay, Action action)
    {
        if (action == null) return;

        if (delay <= 0f)
        {
            action();
            return;
        }

        var timer = new GameObject("Delayed Action").AddComponent<DelayedAction>();
        timer.action = action;
        timer.timeLeft = delay;
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft > 0f) return;

        // Clear first, so the action cannot run twice if it throws or the object lingers a frame.
        Action toRun = action;
        action = null;
        Destroy(gameObject);
        toRun?.Invoke();
    }
}
