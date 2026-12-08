using UnityEngine;
using UnityEngine.Rendering;

// Flashes this Volume when `health` takes damage, then fades it out.
// The Volume's profile holds the look (a red vignette); this only sets how strongly it shows.
[RequireComponent(typeof(Volume))]
public class DamageVignette : MonoBehaviour
{
    [Tooltip("Flashes when this takes damage. Set to the player's Health.")]
    [SerializeField] private Health health;

    [Tooltip("Volume weight right after a hit.")]
    [SerializeField, Range(0f, 1f)] private float peakWeight = 1f;

    [Tooltip("Seconds to fade back to nothing.")]
    [SerializeField, Min(0.05f)] private float fadeTime = 0.4f;

    private Volume volume;

    private void Awake()
    {
        volume = GetComponent<Volume>();
    }

    private void OnEnable()
    {
        volume.weight = 0f;
        if (health != null) health.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (health != null) health.Damaged -= OnDamaged;
        volume.weight = 0f;
    }

    private void OnDamaged(DamageInfo info)
    {
        volume.weight = peakWeight;
    }

    private void Update()
    {
        if (volume.weight <= 0f) return;

        volume.weight = Mathf.MoveTowards(volume.weight, 0f, peakWeight / fadeTime * Time.deltaTime);
    }
}
