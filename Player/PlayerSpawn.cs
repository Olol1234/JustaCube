using UnityEngine;
using UnityEngine.SceneManagement;

// Puts the player at the saved spot when the scene loads. Does nothing on a fresh run.
// Runs in Awake, so the camera's Start already reads the new position (no glide-in).
public class PlayerSpawn : MonoBehaviour
{
    private void Awake()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (!RunState.TryGetSpawn(scene, out Vector3 position, out _, out _)) return;

        transform.position = position;
        Physics.SyncTransforms();
    }
}
