using TMPro;
using UnityEngine;

// Shows a prompt for one Checkpoint: the rest text while the player is in range, the leave text
// while resting, nothing otherwise (and nothing once leaving has started).
// Put this on an object that stays active (the Canvas); `root` is a child that gets shown and hidden.
// Only the UI knows the checkpoint, the checkpoint does not know the UI.
public class UI_CheckpointPrompt : MonoBehaviour
{
    [SerializeField] private Checkpoint checkpoint;
    [Tooltip("The prompt object (a child holding the label). Not the object this script is on.")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text label;
    [SerializeField] private string restText = "E   Rest";
    [SerializeField] private string leaveText = "E   Leave";

    private bool leaving;

    private void OnEnable()
    {
        if (checkpoint == null) return;

        checkpoint.PlayerEntered += Refresh;
        checkpoint.PlayerLeft += Refresh;
        checkpoint.RestStarted += Refresh;
        checkpoint.LeaveStarted += OnLeaveStarted;
        Refresh();
    }

    private void OnDisable()
    {
        if (checkpoint != null)
        {
            checkpoint.PlayerEntered -= Refresh;
            checkpoint.PlayerLeft -= Refresh;
            checkpoint.RestStarted -= Refresh;
            checkpoint.LeaveStarted -= OnLeaveStarted;
        }
        SetVisible(false);
    }

    private void OnLeaveStarted()
    {
        leaving = true;
        Refresh();
    }

    // Reads the checkpoint's state and shows the matching text, or hides.
    private void Refresh()
    {
        if (checkpoint == null || leaving)
        {
            SetVisible(false);
            return;
        }

        if (checkpoint.IsResting)
        {
            Show(leaveText);
        }
        else if (checkpoint.PlayerInRange)
        {
            Show(restText);
        }
        else
        {
            SetVisible(false);
        }
    }

    private void Show(string text)
    {
        if (label != null) label.text = text;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        if (root != null) root.SetActive(visible);
    }
}
