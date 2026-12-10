using TMPro;
using UnityEngine;

// A floating prompt above whatever the player would use right now, read from the PlayerInteractor:
// "E   Rest", or the refusal reason ("Enemies nearby") in another colour. One prompt serves every
// interactable: each frame it moves to the screen position of the focus's PromptPosition.
// Put this on an object that stays active, on a Screen Space - Overlay Canvas; `root` is a child
// that gets shown, hidden and moved (its pivot decides how it sits on the point).
// Runs after the camera, so it does not lag behind it.
[DefaultExecutionOrder(100)]
public class UI_InteractPrompt : MonoBehaviour
{
    [SerializeField] private PlayerInteractor interactor;
    [Tooltip("The prompt object (a child holding the label). Not the object this script is on.")]
    [SerializeField] private RectTransform root;
    [SerializeField] private TMP_Text label;
    [Tooltip("Empty = the main camera.")]
    [SerializeField] private Camera cam;
    [Tooltip("Extra shift in screen pixels.")]
    [SerializeField] private Vector2 screenOffset = Vector2.zero;

    [Header("Text")]
    [Tooltip("Plain text, not read from the key binding.")]
    [SerializeField] private string keyText = "E";
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color blockedColor = new Color(1f, 0.55f, 0.45f);

    private bool hasContent;

    private void OnEnable()
    {
        if (interactor == null) return;

        interactor.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (interactor != null) interactor.Changed -= Refresh;
        hasContent = false;
        SetVisible(false);
    }

    private void LateUpdate()
    {
        UpdatePosition();
    }

    // Reads the interactor's state and sets the text, or marks the prompt as empty.
    private void Refresh()
    {
        hasContent = false;

        if (interactor != null && interactor.Focus != null && !string.IsNullOrEmpty(interactor.PromptText))
        {
            if (!interactor.IsBlocked)
            {
                SetText($"{keyText}   {interactor.PromptText}", normalColor);
                hasContent = true;
            }
            else if (!string.IsNullOrEmpty(interactor.BlockedReason))
            {
                SetText(interactor.BlockedReason, blockedColor);
                hasContent = true;
            }
        }

        UpdatePosition();
    }

    // Moves the prompt onto the focus's point, and hides it if there is nothing to show
    // or the point is behind the camera.
    private void UpdatePosition()
    {
        if (!hasContent || interactor == null || interactor.Focus == null)
        {
            SetVisible(false);
            return;
        }

        if (cam == null) cam = Camera.main;
        if (cam == null || root == null)
        {
            SetVisible(false);
            return;
        }

        Vector3 screen = cam.WorldToScreenPoint(interactor.Focus.PromptPosition);
        if (screen.z <= 0f)
        {
            SetVisible(false);
            return;
        }

        // On an overlay canvas, a RectTransform's position is in screen pixels.
        root.position = new Vector3(screen.x + screenOffset.x, screen.y + screenOffset.y, 0f);
        SetVisible(true);
    }

    private void SetText(string text, Color color)
    {
        if (label == null) return;
        label.text = text;
        label.color = color;
    }

    private void SetVisible(bool visible)
    {
        if (root != null && root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
    }
}
