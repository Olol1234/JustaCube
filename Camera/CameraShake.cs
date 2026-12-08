using UnityEngine;

// Shakes the camera. Runs after ThirdPersonCamera, which rewrites the pose every frame,
// so the shake never builds up. Other scripts can call AddShake.
[DefaultExecutionOrder(50)]
public class CameraShake : MonoBehaviour
{
    [Header("Trigger")]
    [Tooltip("Shakes when this takes damage. Set to the player's Health.")]
    [SerializeField] private Health health;

    [Tooltip("Shake added by one hit.")]
    [SerializeField, Range(0f, 1f)] private float hitShake = 0.7f;

    [Header("Feel")]
    [Tooltip("Furthest the camera moves at full shake (world units).")]
    [SerializeField, Min(0f)] private float maxOffset = 0.4f;

    [Tooltip("Most the camera tilts at full shake (degrees).")]
    [SerializeField, Min(0f)] private float maxRoll = 3f;

    [Tooltip("How fast it jitters.")]
    [SerializeField, Min(0f)] private float frequency = 25f;

    [Tooltip("Shake lost per second. 2 = a full shake lasts half a second.")]
    [SerializeField, Min(0.1f)] private float decay = 2f;

    // 0 = still, 1 = strongest. Hits add to it and it drains over time.
    private float trauma;

    private void OnEnable()
    {
        if (health != null) health.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (health != null) health.Damaged -= OnDamaged;
        trauma = 0f;
    }

    public void AddShake(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    private void OnDamaged(DamageInfo info) => AddShake(hitShake);

    private void LateUpdate()
    {
        if (trauma <= 0f) return;

        // Squared, so small shakes stay gentle and big ones kick hard.
        float strength = trauma * trauma;
        float time = Time.time * frequency;

        Vector3 offset = transform.right * Noise(0.5f, time) + transform.up * Noise(10.5f, time);
        transform.position += offset * (maxOffset * strength);

        // Roll only: it leaves the screen centre where it was, so aiming is not thrown off.
        transform.rotation *= Quaternion.Euler(0f, 0f, Noise(20.5f, time) * maxRoll * strength);

        trauma = Mathf.Max(0f, trauma - decay * Time.deltaTime);
    }

    // A smooth random value from -1 to 1. Each row gives an independent wobble.
    private static float Noise(float row, float time) => Mathf.PerlinNoise(row, time) * 2f - 1f;
}
