using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A yes-or-back question. Whoever opens it says what each answer does.
// Sits on the popup's root, which stays inactive until Show.
public class UI_ConfirmPopup : MonoBehaviour
{
    [SerializeField] private TMP_Text messageLabel;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button backButton;

    private Action onConfirm;
    private Action onBack;

    private void OnEnable()
    {
        confirmButton.onClick.AddListener(Confirm);
        backButton.onClick.AddListener(Back);
    }

    private void OnDisable()
    {
        confirmButton.onClick.RemoveListener(Confirm);
        backButton.onClick.RemoveListener(Back);
    }

    // Back is selected first, so a double press of Enter can't destroy anything.
    public void Show(string message, Action confirmed, Action cancelled)
    {
        onConfirm = confirmed;
        onBack = cancelled;
        messageLabel.text = message;
        gameObject.SetActive(true);
        EventSystem.current.SetSelectedGameObject(backButton.gameObject);
    }

    private void Confirm() => Close(onConfirm);

    private void Back() => Close(onBack);

    // Hides first, so the answer is free to open the popup again.
    private void Close(Action answer)
    {
        onConfirm = null;
        onBack = null;
        gameObject.SetActive(false);
        answer?.Invoke();
    }
}
