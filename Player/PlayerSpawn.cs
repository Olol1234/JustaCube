using UnityEngine;
using UnityEngine.SceneManagement;

// Puts the player at the last checkpoint when the scene loads. Does nothing on a fresh run.
// Runs in Awake, so the camera's Start already reads the new position (no glide-in).
public class PlayerSpawn : MonoBehaviour
{
    private void Awake()
    {
        if (!RunState.HasCheckpoint) return;
        if (RunState.CheckpointScene != SceneManager.GetActiveScene().name) return;

        transform.position = RunState.CheckpointPosition;
        Physics.SyncTransforms();
    }
}
