using UnityEngine;

// Floats over a target, bobbing and spinning. It never copies the target's rotation,
// so don't parent it to the cube. Looks only: no stats.
public class FloatingAccessory : MonoBehaviour
{
    [SerializeField] private Transform target;

    [Tooltip("Where it floats, in world space from the target's centre.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.2f, 0f);

    [Header("Bob")]
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("Spin")]
    [Tooltip("Degrees per second around the world's up axis.")]
    [SerializeField] private float spinSpeed = 45f;

    // LateUpdate so the target has already moved this frame.
    private void LateUpdate()
    {
        if (target == null) return;

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = target.position + offset + Vector3.up * bob;
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }
}
