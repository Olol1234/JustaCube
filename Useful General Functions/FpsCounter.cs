using UnityEngine;

// Frame rate at the top middle of the screen while playing, in every scene.
// It creates itself, so nothing needs wiring. Release builds don't create it.
public class FpsCounter : MonoBehaviour
{
    private const float Interval = 0.5f; // seconds between updates of the number

    private int frames;
    private float time;
    private string text = "";
    private GUIStyle style;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var host = new GameObject("FPS Counter");
        DontDestroyOnLoad(host);
        host.AddComponent<FpsCounter>();
    }
#endif

    private void Update()
    {
        frames++;
        time += Time.unscaledDeltaTime; // real time, so slow-mo and pause don't skew it
        if (time < Interval) return;

        text = $"{frames / time:0} FPS   {time / frames * 1000f:0.0} ms";
        frames = 0;
        time = 0f;
    }

    private void OnGUI()
    {
        if (style == null)
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };

        // same size on screen at any resolution
        float scale = Screen.height / 1080f;
        style.fontSize = Mathf.Max(12, Mathf.RoundToInt(24f * scale));
        var area = new Rect(0f, 8f, Screen.width, style.fontSize * 2f);

        // a black copy behind keeps it readable against a bright sky
        style.normal.textColor = Color.black;
        GUI.Label(new Rect(area.x + 2f, area.y + 2f, area.width, area.height), text, style);
        style.normal.textColor = Color.white;
        GUI.Label(area, text, style);
    }
}
