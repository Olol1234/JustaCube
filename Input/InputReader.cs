using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Single entry point for player input. Gameplay scripts reference this asset
// instead of touching the Input System directly.
[CreateAssetMenu(fileName = "InputReader", menuName = "TheOneCube/Input Reader")]
public class InputReader : ScriptableObject
{
    [SerializeField] private InputActionAsset actions;
    [SerializeField] private string moveActionPath = "Player/Move";
    [SerializeField] private string lookActionPath = "Player/Look";
    [SerializeField] private string jumpActionPath = "Player/Jump";
    [SerializeField] private string sprintActionPath = "Player/Sprint";
    [SerializeField] private string lockOnActionPath = "Player/LockOn";
    [SerializeField] private string dashActionPath = "Player/Dash";
    [SerializeField] private string aimActionPath = "Player/Aim";
    [SerializeField] private string fireActionPath = "Player/Fire";
    [SerializeField] private string releaseCursorActionPath = "Player/ReleaseCursor";
    [SerializeField] private string captureCursorActionPath = "Player/CaptureCursor";
    [SerializeField] private string interactActionPath = "Player/Interact";
    [SerializeField] private string pauseActionPath = "Player/Pause";

    // One action per skill slot, in slot order. The index is what SkillPerformed reports.
    [SerializeField] private string[] skillActionPaths = { "Player/Attack", "Player/Attack2", "Player/Attack3" };

    public event Action<Vector2> MoveChanged;
    public event Action JumpPerformed;
    public event Action LockOnPerformed;
    public event Action DashPerformed;
    public event Action AimPerformed;
    public event Action FirePerformed;
    public event Action ReleaseCursorPerformed;
    public event Action CaptureCursorPerformed;
    public event Action InteractPerformed;
    public event Action<int> SkillPerformed;   // slot index (0, 1, 2)
    public event Action PausePerformed;        // still raised while gameplay is blocked

    // A menu sets this: gameplay then reads no movement and hears no key presses.
    public bool GameplayBlocked { get; set; }

    public Vector2 Move => !GameplayBlocked && moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
    public Vector2 Look => !GameplayBlocked && lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
    public bool IsSprinting => !GameplayBlocked && sprintAction != null && sprintAction.IsPressed();

    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private InputAction lockOnAction;
    private InputAction dashAction;
    private InputAction aimAction;
    private InputAction fireAction;
    private InputAction releaseCursorAction;
    private InputAction captureCursorAction;
    private InputAction interactAction;
    private InputAction pauseAction;
    private InputAction[] skillActions;
    private Action<InputAction.CallbackContext>[] skillHandlers;   // kept so Disable can unsubscribe the same ones
    [NonSerialized] private int users;   // runtime only: must never be saved with the asset

    // Ref-counted so several listeners can share one reader safely.
    public void Enable()
    {
        if (users++ > 0) return;
        GameplayBlocked = false; // the asset keeps values between play sessions

        moveAction = actions.FindAction(moveActionPath, throwIfNotFound: true);
        lookAction = actions.FindAction(lookActionPath, throwIfNotFound: true);
        jumpAction = actions.FindAction(jumpActionPath, throwIfNotFound: true);

        moveAction.performed += OnMove;
        moveAction.canceled += OnMove;
        moveAction.Enable();
        lookAction.Enable();
        jumpAction.performed += OnJump;
        jumpAction.Enable();
        sprintAction = actions.FindAction(sprintActionPath, throwIfNotFound: true);
        sprintAction.Enable();
        lockOnAction = actions.FindAction(lockOnActionPath, throwIfNotFound: true);
        lockOnAction.performed += OnLockOn;
        lockOnAction.Enable();
        dashAction = actions.FindAction(dashActionPath, throwIfNotFound: true);
        dashAction.performed += OnDash;
        dashAction.Enable();
        aimAction = actions.FindAction(aimActionPath, throwIfNotFound: true);
        aimAction.performed += OnAim;
        aimAction.Enable();
        fireAction = actions.FindAction(fireActionPath, throwIfNotFound: true);
        fireAction.performed += OnFire;
        fireAction.Enable();
        releaseCursorAction = actions.FindAction(releaseCursorActionPath, throwIfNotFound: true);
        releaseCursorAction.performed += OnReleaseCursor;
        releaseCursorAction.Enable();
        captureCursorAction = actions.FindAction(captureCursorActionPath, throwIfNotFound: true);
        captureCursorAction.performed += OnCaptureCursor;
        captureCursorAction.Enable();
        interactAction = actions.FindAction(interactActionPath, throwIfNotFound: true);
        interactAction.performed += OnInteract;
        interactAction.Enable();
        pauseAction = actions.FindAction(pauseActionPath, throwIfNotFound: true);
        pauseAction.performed += OnPause;
        pauseAction.Enable();

        skillActions = new InputAction[skillActionPaths.Length];
        skillHandlers = new Action<InputAction.CallbackContext>[skillActionPaths.Length];
        for (int i = 0; i < skillActionPaths.Length; i++)
        {
            int slot = i;   // copy, so each handler keeps its own slot number
            skillActions[i] = actions.FindAction(skillActionPaths[i], throwIfNotFound: true);
            skillHandlers[i] = ctx => { if (!GameplayBlocked) SkillPerformed?.Invoke(slot); };
            skillActions[i].performed += skillHandlers[i];
            skillActions[i].Enable();
        }
    }

    public void Disable()
    {
        if (users == 0 || --users > 0) return;

        moveAction.performed -= OnMove;
        moveAction.canceled -= OnMove;
        moveAction.Disable();
        lookAction.Disable();
        jumpAction.performed -= OnJump;
        jumpAction.Disable();
        sprintAction.Disable();
        lockOnAction.performed -= OnLockOn;
        lockOnAction.Disable();
        dashAction.performed -= OnDash;
        dashAction.Disable();
        aimAction.performed -= OnAim;
        aimAction.Disable();
        fireAction.performed -= OnFire;
        fireAction.Disable();
        releaseCursorAction.performed -= OnReleaseCursor;
        releaseCursorAction.Disable();
        captureCursorAction.performed -= OnCaptureCursor;
        captureCursorAction.Disable();
        interactAction.performed -= OnInteract;
        interactAction.Disable();
        pauseAction.performed -= OnPause;
        pauseAction.Disable();
        for (int i = 0; i < skillActions.Length; i++)
        {
            skillActions[i].performed -= skillHandlers[i];
            skillActions[i].Disable();
        }
        moveAction = null;
        lookAction = null;
        jumpAction = null;
        sprintAction = null;
        lockOnAction = null;
        dashAction = null;
        aimAction = null;
        fireAction = null;
        releaseCursorAction = null;
        captureCursorAction = null;
        interactAction = null;
        pauseAction = null;
        skillActions = null;
        skillHandlers = null;
    }

    // The key a skill slot is bound to, for on-screen labels. Only the first binding.
    public string GetSkillKeyName(int slot)
    {
        if (slot < 0 || slot >= skillActionPaths.Length) return "";

        InputAction action = actions.FindAction(skillActionPaths[slot]);
        if (action == null || action.bindings.Count == 0) return "";
        return action.GetBindingDisplayString(0);
    }

    private void OnMove(InputAction.CallbackContext ctx) { if (!GameplayBlocked) MoveChanged?.Invoke(ctx.ReadValue<Vector2>()); }
    private void OnJump(InputAction.CallbackContext ctx) => Raise(JumpPerformed);
    private void OnLockOn(InputAction.CallbackContext ctx) => Raise(LockOnPerformed);
    private void OnDash(InputAction.CallbackContext ctx) => Raise(DashPerformed);
    private void OnAim(InputAction.CallbackContext ctx) => Raise(AimPerformed);
    private void OnFire(InputAction.CallbackContext ctx) => Raise(FirePerformed);
    private void OnReleaseCursor(InputAction.CallbackContext ctx) => Raise(ReleaseCursorPerformed);
    private void OnCaptureCursor(InputAction.CallbackContext ctx) => Raise(CaptureCursorPerformed);
    private void OnInteract(InputAction.CallbackContext ctx) => Raise(InteractPerformed);
    private void OnPause(InputAction.CallbackContext ctx) => PausePerformed?.Invoke();

    private void Raise(Action gameplayEvent)
    {
        if (!GameplayBlocked) gameplayEvent?.Invoke();
    }
}
