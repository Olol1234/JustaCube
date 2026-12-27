using System.Collections;
using UnityEngine;

// Now and then raises the shader wind (_WindGust) for a short breeze, then lets it calm down.
public class WindBreeze : MonoBehaviour
{
    [SerializeField] private float minWait = 90f;
    [SerializeField] private float maxWait = 180f;
    [SerializeField] private float riseTime = 3f;
    [SerializeField] private float holdTime = 5f;
    [SerializeField] private float fallTime = 6f;
    [SerializeField, Range(0f, 2f)] private float strength = 1f;

    private static readonly int GustId = Shader.PropertyToID("_WindGust");

    private void OnEnable() => StartCoroutine(Loop());

    private void OnDisable()
    {
        StopAllCoroutines();
        Shader.SetGlobalFloat(GustId, 0f);
    }

    // Right-click the component header in Play mode to try it without waiting.
    [ContextMenu("Blow Now")]
    private void BlowNow()
    {
        if (!Application.isPlaying) return;
        StopAllCoroutines();
        StartCoroutine(Loop(true));
    }

    private IEnumerator Loop(bool startNow = false)
    {
        while (true)
        {
            if (!startNow) yield return new WaitForSeconds(Random.Range(minWait, maxWait));
            startNow = false;

            yield return Ramp(0f, strength, riseTime);
            yield return new WaitForSeconds(holdTime);
            yield return Ramp(strength, 0f, fallTime);
        }
    }

    private IEnumerator Ramp(float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            Shader.SetGlobalFloat(GustId, Mathf.SmoothStep(from, to, t / duration));
            yield return null;
        }
        Shader.SetGlobalFloat(GustId, to);
    }
}
