using UnityEngine;

// Anything the player can use with the Interact key (checkpoint, chest, pedestal, door).
// The interactor finds it and calls these; the thing itself decides what "use" means
// and when it is not allowed (for example, a checkpoint refuses during combat).
public interface IInteractable
{
    // Short action label for the prompt, e.g. "Rest" or "Leave". The key name is added by the UI.
    string PromptText { get; }

    // World point where the prompt floats (above the object).
    Vector3 PromptPosition { get; }

    // False = shown but refused, with a reason for the prompt ("Enemies nearby").
    // Set blockedReason to null or empty when returning true.
    bool CanInteract(out string blockedReason);

    // True while this object wants every Interact press (a checkpoint while resting,
    // so the same key can leave). The interactor then skips searching for others.
    bool HoldsFocus { get; }

    // Called when the player presses Interact. "user" is the player's object.
    void Interact(GameObject user);
}
