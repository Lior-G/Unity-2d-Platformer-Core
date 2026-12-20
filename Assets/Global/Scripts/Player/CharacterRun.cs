using UnityEngine;

/// <summary>
/// Hold-to-run. Reads Player1_Run and raises horizontal speed while the button is held.
/// Default run speed is 6.
/// </summary>
[AddComponentMenu("Character/Abilities/Character Run")]
[RequireComponent(typeof(Character))]
[RequireComponent(typeof(CharacterMotor))]
[RequireComponent(typeof(CharacterHorizontalMovement))]
[DefaultExecutionOrder(-25)]
public class CharacterRun : MonoBehaviour
{
    [Tooltip("The speed of the character when it is running.")]
    [SerializeField] private float _runSpeed = 6f;
    [Tooltip("If true, run input comes from Player1_Run. If false, another script must call ForceRun.")]
    [SerializeField] private bool _readInput = true;
    [Tooltip("How small horizontal input can be before run stops counting as movement.")]
    [SerializeField] private float _inputThreshold = 0.1f;

    public bool IsRunning { get; private set; }

    private CharacterMotor _motor;
    private CharacterHorizontalMovement _movement;
    private bool _forcedRun;

    private void Awake()
    {
        _motor = GetComponent<CharacterMotor>();
        _movement = GetComponent<CharacterHorizontalMovement>();
    }

    private void Update()
    {
        bool wantsRun = _readInput ? ReadRunHeld() : _forcedRun;
        bool moving = Mathf.Abs(ReadHorizontal()) > _inputThreshold;

        if (wantsRun && moving && (_motor.IsGrounded || IsRunning))
        {
            StartRun();
        }
        else
        {
            StopRun();
        }
    }

    /// <summary>
    /// Starts or stops run when Read Input is off.
    /// </summary>
    public void ForceRun(bool shouldRun)
    {
        _forcedRun = shouldRun;
    }

    private void StartRun()
    {
        IsRunning = true;
        _movement.IsRunning = true;
        _movement.SetMovementSpeed(_runSpeed);
    }

    private void StopRun()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;
        _movement.ResetMovementSpeed();
    }

    private static bool ReadRunHeld()
    {
        GameplayInput input = FindInput();
        return input != null && input.RunHeld;
    }

    private static float ReadHorizontal()
    {
        GameplayInput input = FindInput();
        return input != null ? input.Horizontal : 0f;
    }

    private static GameplayInput FindInput()
    {
        if (GameplayInput.Instance != null)
        {
            return GameplayInput.Instance;
        }

        return FindAnyObjectByType<GameplayInput>();
    }
}
