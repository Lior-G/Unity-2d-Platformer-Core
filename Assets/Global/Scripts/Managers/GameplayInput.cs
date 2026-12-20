using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Desktop gameplay input for Player1. Reads the project action asset and exposes move.
/// </summary>
[AddComponentMenu("Managers/Gameplay Input")]
[DefaultExecutionOrder(-100)]
public class GameplayInput : MonoBehaviour
{
    public const string PlayerId = "Player1";
    public const string HorizontalActionName = "Player1_Horizontal";

    [Tooltip("Project input asset that contains the Player1 action map, including Player1_Horizontal.")]
    [SerializeField] private InputActionAsset _actions;

    public static GameplayInput Instance { get; private set; }

    public float Horizontal { get; private set; }

    private InputAction _horizontalAction;
    private float _lastLoggedHorizontal = float.NaN;

    private void Awake()
    {
        Instance = this;
        BindActions();
    }

    private void OnEnable()
    {
        _horizontalAction?.Enable();
    }

    private void OnDisable()
    {
        _horizontalAction?.Disable();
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
        Horizontal = _horizontalAction != null ? _horizontalAction.ReadValue<float>() : 0f;

        if (!Mathf.Approximately(Horizontal, _lastLoggedHorizontal))
        {
            _lastLoggedHorizontal = Horizontal;
            Debug.Log($"Player1_Horizontal: {Horizontal:0.00}");
        }
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(12f, 12f, 320f, 24f), $"Player1_Horizontal: {Horizontal:0.00}");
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
    }
}
