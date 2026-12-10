using TMPro;
using UnityEngine;

// Shows what the player would use right now, read from the PlayerInteractor: "E   Rest", or the
// refusal reason ("Enemies nearby") in another colour. Hidden when there is nothing to show.
// Put this on an object that stays active (the Canvas); `root` is a child that gets shown and hidden.
// Only the UI knows the interactor, the interactor does not know the UI.
public class UI_InteractPrompt : MonoBehaviour
{
    [SerializeField] private PlayerInteractor interactor;
    [Tooltip("The prompt object (a child holding the label). Not the object this script is on.")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text label;
    [Tooltip("Plain text, not read from the key binding.")]
    [SerializeField] private string keyText = "E";
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color blockedColor = new Color(1f, 0.55f, 0.45f);

    private void OnEnable()
    {
        if (interactor == null) return;

        interactor.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (interactor != null) interactor.Changed -= Refresh;
        SetVisible(false);
    }

    // Reads the interactor's state and shows the matching text, or hides.
    private void Refresh()
    {
        if (interactor == null || interactor.Focus == null || string.IsNullOrEmpty(interactor.PromptText))
        {
            SetVisible(false);
            return;
        }

        if (!interactor.IsBlocked)
        {
            Show($"{keyText}   {interactor.PromptText}", normalColor);
        }
        else if (!string.IsNullOrEmpty(interactor.BlockedReason))
        {
            Show(interactor.BlockedReason, blockedColor);
        }
        else
        {
            SetVisible(false);
        }
    }

    private void Show(string text, Color color)
    {
        if (label != null)
        {
            label.text = text;
            label.color = color;
        }
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        if (root != null) root.SetActive(visible);
    }
}
