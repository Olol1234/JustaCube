using UnityEngine;
using UnityEngine.InputSystem;

// TEST TOOL, delete or disable before release. Keys 1 / 2 / 3 = speed x1 / x0.8 / x0.3.
// Editor only: it does nothing in a build.
public class DebugSlowMo : MonoBehaviour
{
    [SerializeField] private TimeScaleController timeScale;

#if UNITY_EDITOR
    // Static, so the chosen speed is kept through rests and respawns (scene reloads).
    private static float speed = 1f;
    private int handle;

    // Every new Play starts at x1, even with Reload Domain off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSpeed() => speed = 1f;

    private void OnEnable() => SetSpeed(speed);

    private void OnDisable()
    {
        if (timeScale != null) timeScale.Release(handle);
        handle = 0;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.digit1Key.wasPressedThisFrame) SetSpeed(1f);
        else if (keyboard.digit2Key.wasPressedThisFrame) SetSpeed(0.8f);
        else if (keyboard.digit3Key.wasPressedThisFrame) SetSpeed(0.3f);
    }

    // A reminder on screen, so a slowed game is not mistaken for the real feel.
    private void OnGUI()
    {
        if (speed < 1f) GUI.Label(new Rect(10f, 10f, 200f, 20f), $"TEST SPEED x{speed}");
    }

    private void SetSpeed(float newSpeed)
    {
        if (timeScale == null) return;

        speed = newSpeed;
        timeScale.Release(handle);
        handle = speed < 1f ? timeScale.RequestSlowMo(speed) : 0;
    }
#endif
}
