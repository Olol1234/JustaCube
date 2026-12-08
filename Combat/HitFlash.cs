using System.Collections.Generic;
using UnityEngine;

// Blinks this object's meshes with another material when its Health takes damage.
// Knows nothing about the body's shape, so any enemy can use it.
[RequireComponent(typeof(Health))]
public class HitFlash : MonoBehaviour
{
    [SerializeField] private Material flashMaterial;

    [Tooltip("Seconds the flash stays.")]
    [SerializeField, Min(0.01f)] private float duration = 0.1f;

    [Tooltip("Meshes using one of these keep their look (e.g. the eyes).")]
    [SerializeField] private Material[] keep = new Material[0];

    private Health health;
    private readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
    private readonly List<Material[]> normalLooks = new List<Material[]>();
    private readonly List<Material[]> flashLooks = new List<Material[]>();
    private float timer;

    private void Awake()
    {
        health = GetComponent<Health>();

        // Both looks are built once, so a hit only has to swap them.
        foreach (MeshRenderer meshRenderer in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (System.Array.IndexOf(keep, meshRenderer.sharedMaterial) >= 0) continue;

            Material[] normal = meshRenderer.sharedMaterials;
            var flash = new Material[normal.Length];
            for (int i = 0; i < flash.Length; i++) flash[i] = flashMaterial;

            renderers.Add(meshRenderer);
            normalLooks.Add(normal);
            flashLooks.Add(flash);
        }
    }

    private void OnEnable()
    {
        health.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        health.Damaged -= OnDamaged;
        timer = 0f;
        Show(normalLooks);
    }

    private void OnDamaged(DamageInfo info) => Flash();

    // Public so other effects can blink it too (e.g. during a death).
    public void Flash()
    {
        if (flashMaterial == null) return;

        timer = duration;
        Show(flashLooks);
    }

    private void Update()
    {
        if (timer <= 0f) return;

        timer -= Time.deltaTime;
        if (timer <= 0f) Show(normalLooks);
    }

    private void Show(List<Material[]> looks)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] != null) renderers[i].sharedMaterials = looks[i];
        }
    }
}
