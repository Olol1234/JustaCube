using UnityEngine;

// Keeps this object over a target's position (rotation is never copied), by default the main
// camera. For things that should surround the view, like blowing sand or dust. The height stays
// where the object was placed, so it can sit at ground level.
public class FollowPosition : MonoBehaviour
{
    [Tooltip("What to follow. Empty = the main camera.")]
    [SerializeField] private Transform target;

    [Tooltip("Off = keep this object's own height and follow only sideways.")]
    [SerializeField] private bool followHeight = false;

    private float startHeight;

    private void Awake()
    {
        startHeight = transform.position.y;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null) return;
            target = mainCamera.transform;
        }

        Vector3 position = target.position;
        if (!followHeight) position.y = startHeight;
        transform.position = position;
    }
}
