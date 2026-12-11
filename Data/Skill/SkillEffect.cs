using System;
using UnityEngine;

// One extra visual a skill spawns at a moment of its choosing (cast, impact, a second burst).
// It does not know when to play: the skill or its runner calls Spawn. Lives inside skill assets.
[Serializable]
public class SkillEffect
{
    [Tooltip("The effect to spawn, e.g. a particle prefab. Empty = nothing happens.")]
    public GameObject prefab;

    [Tooltip("Added to the spawn position, in world units.")]
    public Vector3 offset;

    [Tooltip("Safety timer: the effect is destroyed after this many seconds even if its own Stop Action did not.")]
    [Min(0.1f)] public float lifetime = 5f;

    // Spawned in world space with no parent, so it does not follow a moving or leaning body.
    public GameObject Spawn(Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        GameObject instance = UnityEngine.Object.Instantiate(prefab, position + offset, rotation);
        UnityEngine.Object.Destroy(instance, lifetime);
        return instance;
    }
}
