using UnityEngine;

// Put on the hammer prefab's root: draws the box that actually hurts, from a hammer asset.
// Visual aid only, the damage code never reads it.
public class HammerHitGizmo : MonoBehaviour
{
    [SerializeField] private HammerSlamData data;
    [SerializeField] private bool draw = true;

    private void OnDrawGizmos()
    {
        if (!draw || data == null) return;

        // Scale is left out, because the real hit box ignores the prefab's scale too.
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Vector3 head = Vector3.forward * data.reach;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(head, data.headSize);

        // The swing's centre and the reach out to the head.
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(Vector3.zero, 0.1f);
        Gizmos.DrawLine(Vector3.zero, head);
    }
}
