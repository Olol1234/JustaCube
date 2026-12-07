using UnityEngine;

// Editor helper: right-click this component's header and pick "Apply Material To Children".
// It can be removed from the object once the materials are set.
public class MaterialSwitch : MonoBehaviour
{
    [SerializeField] private Material material;

    // Renderers already using one of these are left alone, e.g. the eyes.
    [SerializeField] private Material[] keep;

    [ContextMenu("Apply Material To Children")]
    private void Apply()
    {
        if (material == null)
        {
            Debug.LogWarning($"{name}: no material assigned.", this);
            return;
        }

        int changed = 0;

        // Mesh renderers only, so particles and lines are not touched.
        foreach (MeshRenderer meshRenderer in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (UsesKeptMaterial(meshRenderer)) continue;

            Material[] slots = meshRenderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++) slots[i] = material;

#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(meshRenderer, "Apply material");
#endif
            meshRenderer.sharedMaterials = slots;
            changed++;
        }

        Debug.Log($"{name}: applied {material.name} to {changed} renderer(s).", this);
    }

    private bool UsesKeptMaterial(MeshRenderer meshRenderer)
    {
        if (keep == null) return false;

        foreach (Material slot in meshRenderer.sharedMaterials)
        {
            if (slot != null && System.Array.IndexOf(keep, slot) >= 0) return true;
        }

        return false;
    }
}
