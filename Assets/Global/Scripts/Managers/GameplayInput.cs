using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Desktop gameplay input for Player1. Reads the project action asset and exposes move, jump, run, and vertical.
/// </summary>
[AddComponentMenu("Managers/Gameplay Input")]
[DefaultExecutionOrder(-100)]
public class GameplayInput : MonoBehaviour
{
    public const string PlayerId = "Player1";
    public const string HorizontalActionName = "Player1_Horizontal";
    public const string VerticalActionName = "Player1_Vertical";
    public const string JumpActionName = "Player1_Jump";
    public const string RunActionName = "Player1_Run";

    [Tooltip("Project input asset that contains the Player1 action map, including move, jump, and run.")]
    [SerializeField] private InputActionAsset _actions;

    public static GameplayInput Instance { get; private set; }

    public float Horizontal { get; private set; }
    public float Vertical { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool JumpHeld { get; private set; }
    public bool JumpReleased { get; private set; }
    public bool RunHeld { get; private set; }

    private InputAction _horizontalAction;
    private InputAction _verticalAction;
    private InputAction _jumpAction;
    private InputAction _runAction;
    private bool _duplicate;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            _duplicate = true;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        BindActions();
    }

    private void OnEnable()
    {
        if (_duplicate)
        {
            return;
        }

        _horizontalAction?.Enable();
        _verticalAction?.Enable();
        _jumpAction?.Enable();
        _runAction?.Enable();
    }

    private void OnDisable()
    {
        _horizontalAction?.Disable();
        _verticalAction?.Disable();
        _jumpAction?.Disable();
        _runAction?.Disable();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (_duplicate)
        {
            return;
        }

        Horizontal = _horizontalAction != null ? _horizontalAction.ReadValue<float>() : 0f;
        Vertical = _verticalAction != null ? _verticalAction.ReadValue<float>() : 0f;
        JumpPressed = _jumpAction != null && _jumpAction.WasPressedThisFrame();
        JumpHeld = _jumpAction != null && _jumpAction.IsPressed();
        JumpReleased = _jumpAction != null && _jumpAction.WasReleasedThisFrame();
        RunHeld = _runAction != null && _runAction.IsPressed();
    }

    private void BindActions()
    {
        if (_actions == null)
        {
            Debug.LogError("GameplayInput is missing the project input asset.");
            return;
        }

        InputActionMap playerMap = _actions.FindActionMap(PlayerId, throwIfNotFound: true);
        _horizontalAction = playerMap.FindAction(HorizontalActionName, throwIfNotFound: true);
        _verticalAction = playerMap.FindAction(VerticalActionName, throwIfNotFound: true);
        _jumpAction = playerMap.FindAction(JumpActionName, throwIfNotFound: true);
        _runAction = playerMap.FindAction(RunActionName, throwIfNotFound: true);
    }
}
