using UnityEngine;

// A small editor helper: right-click this component's header and pick "Disable All Child Colliders"
// to turn off every collider on this object and its children, except the CharacterController.
// Handy for bodies built from primitives and ProBuilder shapes, which all come with a collider.
// It can be removed from the object once the colliders are off.
public class ColliderSwitch : MonoBehaviour
{
    [ContextMenu("Disable All Child Colliders")]
    private void DisableAll()
    {
        SetAll(false);
    }

    [ContextMenu("Enable All Child Colliders")]
    private void EnableAll()
    {
        SetAll(true);
    }

    // Includes inactive children. The CharacterController is a collider too, but it is the
    // body's hit area, so it is never touched.
    private void SetAll(bool enable)
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        int changed = 0;

        foreach (Collider collider in colliders)
        {
            if (collider is CharacterController) continue;
            if (collider.enabled == enable) continue;

#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(collider, enable ? "Enable colliders" : "Disable colliders");
#endif
            collider.enabled = enable;
            changed++;
        }

        Debug.Log($"{name}: {(enable ? "enabled" : "disabled")} {changed} collider(s). "
            + "The CharacterController was left alone.", this);
    }
}
