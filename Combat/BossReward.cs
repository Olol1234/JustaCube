using UnityEngine;

// Hands out one reward when this enemy dies. Knows nothing about the banner,
// the popup or saving: RewardData.Give handles those.
[RequireComponent(typeof(Health))]
public class BossReward : MonoBehaviour
{
    [Tooltip("The reward given on death. Each reward can only be collected once.")]
    [SerializeField] private RewardData reward;

    [Tooltip("Who receives it. Empty = the object tagged Player.")]
    [SerializeField] private GameObject player;

    [Tooltip("Seconds the popup waits after the kill. It also waits for a banner that is showing, so 0 is fine for a boss with one.")]
    [SerializeField, Min(0f)] private float popupDelay = 2.5f;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();

        if (reward == null)
            Debug.LogWarning($"{name}: BossReward has no reward assigned.", this);

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player");
    }

    private void OnEnable()
    {
        health.Died += OnDied;
    }

    private void OnDisable()
    {
        health.Died -= OnDied;
    }

    private void OnDied()
    {
        if (reward == null || player == null) return;

        // False = already collected earlier, so nothing happens.
        reward.Give(player, popupDelay);
    }
}
